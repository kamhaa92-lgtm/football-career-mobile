using System.Collections.Generic;
using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Handles all 4 match control modes on mobile touch/virtual joystick or keyboard.
    /// Fixed:
    ///   - Decoupled SetSprint(bool) so Sprint doesn't wipe moveInput to Vector2.zero
    ///   - Fixed ActionGoalkeeperDive(0f) where Mathf.Sign(0f) falsely dived right
    ///   - Pitch boundary clamping so actors never leave the field
    ///   - Full null-safety
    /// </summary>
    public class PitchInputController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private BallPhysicsController ball;
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private List<Transform> homeTeamPlayers = new List<Transform>();
        [SerializeField] private Transform homeGoalkeeper;
        [SerializeField] private Transform heroPlayer;

        [Header("Movement Tuning")]
        [SerializeField] private float runSpeed = 7.4f;
        [SerializeField] private float sprintMultiplier = 1.32f;
        [SerializeField] private float gkDiveImpulse = 8.5f;
        [SerializeField] private bool readKeyboardFallback = true;

        public MatchControlMode ActiveControlMode { get; private set; } = MatchControlMode.FullTeam;
        public Transform ActiveControlledActor { get; private set; }
        public Vector2 MoveInput => _moveInput;
        public bool IsSprinting => _isSprinting;
        public System.Collections.Generic.List<Transform> HomePlayers => homeTeamPlayers;

        public void SetControlledActor(Transform actor)
        {
            if (actor != null && actor.gameObject.activeInHierarchy) ActiveControlledActor = actor;
        }

        private Vector2 _moveInput;
        private bool _isSprinting;
        // v2.6 human movement: smoothed velocity, not instant teleport-speed.
        private Vector3 _vel;
        private Transform _velActor;
        private float _skillCdUntil;
        private int _skillSide = 1;
        private GameObject _passMarker;
        private float _passMarkerUntil;
        private readonly Dictionary<Transform, Vector3> _prevMatePos = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, Vector3> _mateVel = new Dictionary<Transform, Vector3>();
        private List<Transform> _awayCache;
        public Vector3 ControlledVelocity => _vel;
        public bool SkillReady => Time.time >= _skillCdUntil;

        public void ApplyControlMode(MatchControlMode mode)
        {
            ActiveControlMode = mode;

            switch (mode)
            {
                case MatchControlMode.Spectate:
                    ActiveControlledActor = null;
                    break;
                case MatchControlMode.LockToGoalkeeper:
                    ActiveControlledActor = homeGoalkeeper != null ? homeGoalkeeper : GetClosestPlayerToBall();
                    break;
                case MatchControlMode.LockToPlayer:
                    ActiveControlledActor = heroPlayer != null ? heroPlayer : GetClosestPlayerToBall();
                    break;
                case MatchControlMode.FullTeam:
                default:
                    ActiveControlledActor = GetClosestPlayerToBall();
                    break;
            }

            if (cameraRig != null)
            {
                cameraRig.ConfigureForMode(mode, ActiveControlledActor, ball != null ? ball.transform : null);
            }
        }

        public void SetMoveInput(Vector2 input, bool sprint)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
            _isSprinting = sprint;
        }

        public void SetMoveDirection(Vector2 input)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetSprint(bool sprint)
        {
            _isSprinting = sprint;
        }

        public void ActionShoot(float charge01)
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ball == null) return;
            var phase2 = MatchPhase2Controller.Instance;
            if (phase2 != null && phase2.TryPenaltyShoot(charge01, _moveInput)) return;
            if (phase2 != null && phase2.TryRestartDelivery("shoot", charge01)) return;
            if (ActiveControlledActor == null) return;
            if (phase2 != null && phase2.TryHeader(ActiveControlledActor, shoot: true)) return;
            if (MatchPhase2Controller.IsPlayStopped) return;
            if (!IsActorNearBall(2.6f)) return;

            float power = Mathf.Lerp(13f, 27f, Mathf.Clamp01(charge01));
            if (ActiveControlledActor == homeGoalkeeper)
            {
                // GK punt upfield.
                ball.Kick(new Vector3(1f, 0.55f, _moveInput.y * 0.4f), 24f, Vector3.zero, ActiveControlledActor);
                return;
            }
            // Aimed finish: joystick width picks the corner, charge picks height/power.
            float aimZ = Mathf.Clamp(_moveInput.y, -1f, 1f) * 3.0f;
            if (Mathf.Abs(_moveInput.y) < 0.15f) aimZ = ActiveControlledActor.position.z > 0 ? -2.4f : 2.4f;
            Vector3 target = new Vector3(52.5f, 0.35f + charge01 * 1.75f, aimZ);
            Vector3 dir = target - ball.transform.position;
            dir.y += dir.magnitude * 0.045f;
            ball.Kick(dir, power, Vector3.up * (_moveInput.y * 7f), ActiveControlledActor);
        }

        public void ActionCross()
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ball == null) return;
            var phase2 = MatchPhase2Controller.Instance;
            if (phase2 != null && phase2.TryRestartDelivery("cross", 0.6f)) return;
            if (ActiveControlledActor == null || MatchPhase2Controller.IsPlayStopped) return;
            if (phase2 != null && phase2.TryHeader(ActiveControlledActor, shoot: false)) return;
            if (!IsActorNearBall(2.8f)) return;
            // Whipped cross to the penalty spot area for a header.
            Vector3 target = new Vector3(45.8f, 2.0f, Mathf.Clamp(_moveInput.y, -1f, 1f) * 4f);
            Vector3 dir = target - ball.transform.position;
            float dist = dir.magnitude;
            dir.y += dist * 0.16f;
            ball.Kick(dir, Mathf.Clamp(dist * 0.95f, 13f, 21f),
                Vector3.up * -Mathf.Sign(ActiveControlledActor.position.z == 0 ? 1 : ActiveControlledActor.position.z) * 8f,
                ActiveControlledActor);
            phase2?.ShowBanner(ArabicShaper.Shape("عرضية!") + "  •  CROSS!", 1.2f);
        }

        public void ActionPass(bool throughBall)
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ball == null) return;
            var phase2 = MatchPhase2Controller.Instance;
            if (phase2 != null && phase2.TryRestartDelivery("pass", 0.5f)) return;
            if (ActiveControlledActor == null) return;
            if (phase2 != null && phase2.TryHeader(ActiveControlledActor, shoot: false)) return;
            if (MatchPhase2Controller.IsPlayStopped) return;
            if (!IsActorNearBall(2.8f)) return;

            // v2.6 aim assist: direction + lane openness + receiver space +
            // lead the receiver by his run, so passes arrive in stride.
            Vector3 wantDir = _moveInput.sqrMagnitude > 0.08f
                ? new Vector3(_moveInput.x, 0f, _moveInput.y).normalized
                : ActiveControlledActor.forward;
            if (_awayCache == null || _awayCache.Count == 0)
            {
                _awayCache = new List<Transform>();
                var away = GameObject.Find("AwayTeam");
                if (away != null) foreach (Transform t in away.transform) _awayCache.Add(t);
            }
            Transform best = null; float bestScore = float.MinValue; Vector3 bestTarget = Vector3.zero;
            foreach (var mate in homeTeamPlayers)
            {
                if (mate == null || mate == ActiveControlledActor || !mate.gameObject.activeInHierarchy) continue;
                Vector3 to = mate.position - ActiveControlledActor.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist < 2.5f || dist > 48f) continue;
                float align = Vector3.Dot(wantDir, to.normalized);
                if (align < -0.25f && _moveInput.sqrMagnitude > 0.08f) continue; // never pass opposite the stick
                float progress = mate.position.x - ActiveControlledActor.position.x;
                // Lane openness: nearest opponent to the pass line.
                float lane = 6f;
                foreach (var opp in _awayCache)
                {
                    if (opp == null || !opp.gameObject.activeInHierarchy) continue;
                    float dLane = DistancePointToSegment(opp.position, ActiveControlledActor.position, mate.position);
                    if (dLane < lane) lane = dLane;
                }
                // Receiver space: nearest opponent to the receiver.
                float space = 8f;
                foreach (var opp in _awayCache)
                {
                    if (opp == null || !opp.gameObject.activeInHierarchy) continue;
                    float dSpace = Vector3.Distance(opp.position, mate.position);
                    if (dSpace < space) space = dSpace;
                }
                float score = align * 30f - dist * 0.28f + Mathf.Min(lane, 5f) * 2.2f
                            + Mathf.Min(space, 7f) * 1.1f
                            + (throughBall ? progress * 0.65f : progress * 0.10f);
                if (mate == homeGoalkeeper) score -= 16f;
                if (score > bestScore)
                {
                    bestScore = score; best = mate;
                    Vector3 mv = _mateVel.TryGetValue(mate, out var v) ? v : Vector3.zero;
                    float travel = Mathf.Clamp(dist / 11f, 0.25f, 1.6f);
                    bestTarget = mate.position + mv * travel * (throughBall ? 1.15f : 0.75f)
                               + (throughBall ? new Vector3(5.5f, 0f, 0f) : Vector3.zero);
                }
            }
            if (best == null)
            {
                ball.Kick(ActiveControlledActor.forward, throughBall ? 16.5f : 11.5f, Vector3.zero, ActiveControlledActor);
                return;
            }
            bestTarget.x = Mathf.Clamp(bestTarget.x, -51f, 51f);
            bestTarget.z = Mathf.Clamp(bestTarget.z, -33f, 33f);
            Vector3 dir = bestTarget - ball.transform.position; dir.y = 0f;
            float d = dir.magnitude;
            // Ground pass that arrives playable; loft only on long switches.
            dir.y = d > 26f ? d * 0.035f : d * 0.008f;
            float power = Mathf.Clamp(4.2f + d * (throughBall ? 0.72f : 0.60f), 7.5f, 22f);
            ShowPassMarker(bestTarget);
            ball.Kick(dir, power, Vector3.zero, ActiveControlledActor);
        }

        private static float DistancePointToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a; ab.y = 0f;
            float len2 = ab.sqrMagnitude;
            if (len2 < 0.001f) return Vector3.Distance(p, a);
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            Vector3 q = a + ab * t; q.y = p.y;
            return Vector3.Distance(p, q);
        }

        /// <summary>v2.6 dribble skill: knock the ball diagonally past a defender
        /// (joystick side chooses direction) with a body burst. Cooldown 1.1s.</summary>
        public void ActionSkill()
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ball == null || ActiveControlledActor == null) return;
            if (MatchPhase2Controller.IsPlayStopped || Time.time < _skillCdUntil) return;
            if (!IsActorNearBall(2.4f)) return;
            _skillCdUntil = Time.time + 1.1f;
            float side = Mathf.Abs(_moveInput.y) > 0.25f ? Mathf.Sign(_moveInput.y) : (_skillSide = -_skillSide);
            Vector3 fwd = ActiveControlledActor.forward; fwd.y = 0f; fwd.Normalize();
            Vector3 dir = (fwd + Vector3.Cross(Vector3.up, fwd) * (-side * 0.85f)).normalized;
            ball.Kick(dir + Vector3.up * 0.04f, 8.6f, Vector3.up * side * 5f, ActiveControlledActor, force: true);
            _vel += dir * 3.4f; // burst after the touch
            ActiveControlledActor.GetComponent<PlayerAnimationController>()?.PlayPass();
        }

        private void ShowPassMarker(Vector3 target)
        {
            if (_passMarker == null)
            {
                _passMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _passMarker.name = "PassTargetMarker";
                var col = _passMarker.GetComponent<Collider>(); if (col != null) Destroy(col);
                var mat = new Material(Shader.Find("Standard")) { color = new Color(1f, 0.85f, 0.15f, 0.9f) };
                _passMarker.GetComponent<Renderer>().sharedMaterial = mat;
            }
            _passMarker.SetActive(true);
            _passMarker.transform.position = new Vector3(target.x, 0.07f, target.z);
            _passMarker.transform.localScale = new Vector3(1.15f, 0.03f, 1.15f);
            _passMarkerUntil = Time.time + 0.75f;
        }

        public void ActionTackle()
        {
            if (ActiveControlledActor == null) return;
            var anim = ActiveControlledActor.GetComponent<PlayerAnimationController>();
            if (anim != null) anim.PlayTackle();
            var phase2 = MatchPhase2Controller.Instance;
            if (phase2 != null && phase2.RegisterTackle(ActiveControlledActor)) return; // clean / foul / card
            if (MatchPhase2Controller.IsPlayStopped) return;
            if (ball != null && IsActorNearBall(2.8f))
                ball.Kick(ActiveControlledActor.forward + Vector3.up * 0.05f, 9f, Vector3.zero, ActiveControlledActor, animateKicker: false);
        }

        public void ActionSwitchPlayer()
        {
            if (ActiveControlMode != MatchControlMode.FullTeam || ball == null) return;
            var sorted = new System.Collections.Generic.List<Transform>();
            foreach (var p in homeTeamPlayers)
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                if (p == homeGoalkeeper && ball.transform.position.x > -30f) continue; // don't switch to GK needlessly
                sorted.Add(p);
            }
            sorted.Sort((a, b) => Vector3.SqrMagnitude(a.position - ball.transform.position)
                .CompareTo(Vector3.SqrMagnitude(b.position - ball.transform.position)));
            if (sorted.Count == 0) return;
            int idx = sorted.IndexOf(ActiveControlledActor);
            ActiveControlledActor = sorted[(idx + 1) % Mathf.Min(sorted.Count, 5)]; // cycle 5 nearest
        }

        public void ActionGoalkeeperDive(float horizontalDirection)
        {
            if (ActiveControlledActor != homeGoalkeeper && ActiveControlMode != MatchControlMode.FullTeam) return;
            var gk = homeGoalkeeper;
            if (gk == null) return;

            bool isHighClaim = Mathf.Abs(horizontalDirection) < 0.1f;
            var anim = gk.GetComponent<PlayerAnimationController>();
            if (anim != null)
            {
                if (isHighClaim) anim.PlayCatch(); else anim.PlayDive();
            }

            MatchPhase2Controller.Instance?.RegisterGkDive(gk);
            var rb = gk.GetComponent<Rigidbody>();
            if (rb != null)
            {
                // FIX: Mathf.Sign(0f) returns +1f in Unity! Keep high claim vertical, not sideways.
                Vector3 diveDir = isHighClaim
                    ? Vector3.up * 0.9f + gk.forward * 0.25f
                    : gk.right * Mathf.Sign(horizontalDirection) + Vector3.up * 0.22f;
                rb.AddForce(diveDir.normalized * (isHighClaim ? gkDiveImpulse * 0.55f : gkDiveImpulse), ForceMode.Impulse);
            }
        }

        private void Update()
        {
            if (ActiveControlMode == MatchControlMode.Spectate) return;
            if (MatchPhase2Controller.IsPlayStopped) return;

            if (ActiveControlMode == MatchControlMode.FullTeam && ActiveControlledActor == null)
            {
                ActiveControlledActor = GetClosestPlayerToBall();
            }

            Vector2 input = _moveInput;
            bool sprinting = _isSprinting;

            // Optional Editor/keyboard testing fallback when touch joystick is idle
            if (readKeyboardFallback && input.sqrMagnitude < 0.01f)
            {
                float h = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                float v = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                        - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                if (Mathf.Abs(h) > 0f || Mathf.Abs(v) > 0f)
                {
                    input = Vector2.ClampMagnitude(new Vector2(h, v), 1f);
                    sprinting = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                }
            }

            // Track teammate velocities for pass leading.
            foreach (var mate in homeTeamPlayers)
            {
                if (mate == null) continue;
                if (_prevMatePos.TryGetValue(mate, out var pp) && Time.deltaTime > 0.0001f)
                {
                    Vector3 inst = (mate.position - pp) / Time.deltaTime; inst.y = 0f;
                    if (inst.magnitude > 11f) inst = inst.normalized * 11f;
                    _mateVel[mate] = _mateVel.TryGetValue(mate, out var old)
                        ? Vector3.Lerp(old, inst, 0.35f) : inst;
                }
                _prevMatePos[mate] = mate.position;
            }
            if (_passMarker != null && _passMarker.activeSelf && Time.time > _passMarkerUntil)
                _passMarker.SetActive(false);

            if (ActiveControlledActor != null)
            {
                if (_velActor != ActiveControlledActor) { _velActor = ActiveControlledActor; _vel = Vector3.zero; }
                bool hasBall = ball != null && Vector3.Distance(ActiveControlledActor.position, ball.transform.position) < 1.9f
                               && ball.Body != null && ball.Body.linearVelocity.magnitude < 11f;
                float mag = Mathf.Clamp01(input.magnitude);
                Vector3 desired = Vector3.zero;
                if (mag > 0.06f)
                {
                    float speedFactor = MatchPhase2Controller.Instance != null
                        ? MatchPhase2Controller.Instance.GetSpeedFactor(ActiveControlledActor) : 1f;
                    // Analog pace: slight stick = walk/jog, full = run.
                    // Close control with the ball; sprint dribble knocks it ahead (riskier).
                    float top = runSpeed * speedFactor;
                    if (hasBall) top *= sprinting ? 1.16f : 0.84f;
                    else if (sprinting) top *= sprintMultiplier;
                    float pace = Mathf.Pow(mag, 0.82f);
                    desired = new Vector3(input.x, 0f, input.y).normalized * (top * pace);
                }
                // Acceleration / braking / turn penalty (human, not sliding).
                float accel = desired.sqrMagnitude < 0.01f ? 34f : 27f;
                if (_vel.sqrMagnitude > 4f && desired.sqrMagnitude > 0.01f &&
                    Vector3.Dot(_vel.normalized, desired.normalized) < 0f) accel = 20f;
                _vel = Vector3.MoveTowards(_vel, desired, accel * Time.deltaTime);
                if (_vel.sqrMagnitude > 0.0004f)
                {
                    Vector3 nextPos = ActiveControlledActor.position + _vel * Time.deltaTime;
                    nextPos.x = Mathf.Clamp(nextPos.x, -51.5f, 51.5f);
                    nextPos.z = Mathf.Clamp(nextPos.z, -33.0f, 33.0f);
                    nextPos.y = Mathf.Max(0f, nextPos.y);
                    ActiveControlledActor.position = nextPos;
                    Vector3 face = desired.sqrMagnitude > 0.25f ? desired : _vel;
                    face.y = 0f;
                    if (face.sqrMagnitude > 0.01f)
                    {
                        float turnRate = Mathf.Lerp(720f, 300f, Mathf.Clamp01(_vel.magnitude / 9f));
                        ActiveControlledActor.rotation = Quaternion.RotateTowards(
                            ActiveControlledActor.rotation,
                            Quaternion.LookRotation(face.normalized, Vector3.up),
                            turnRate * Time.deltaTime);
                    }
                }
            }
        }

        private bool IsActorNearBall(float maxDist)
        {
            if (ActiveControlledActor == null || ball == null) return false;
            return Vector3.Distance(ActiveControlledActor.position, ball.transform.position) <= maxDist;
        }

        private Transform GetClosestPlayerToBall()
        {
            if (homeTeamPlayers.Count == 0 || ball == null) return homeGoalkeeper;
            Transform best = null;
            float bestDist = float.MaxValue;
            foreach (var p in homeTeamPlayers)
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                float d = Vector3.SqrMagnitude(p.position - ball.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best ?? homeGoalkeeper;
        }
    }
}
