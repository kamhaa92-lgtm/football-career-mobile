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

            // Aim assist: best teammate in the joystick/facing direction.
            Vector3 wantDir = _moveInput.sqrMagnitude > 0.08f
                ? new Vector3(_moveInput.x, 0f, _moveInput.y).normalized
                : ActiveControlledActor.forward;
            Transform best = null; float bestScore = float.MinValue;
            foreach (var mate in homeTeamPlayers)
            {
                if (mate == null || mate == ActiveControlledActor || !mate.gameObject.activeInHierarchy) continue;
                Vector3 to = mate.position - ActiveControlledActor.position; to.y = 0f;
                float dist = to.magnitude;
                if (dist < 3f || dist > 46f) continue;
                float align = Vector3.Dot(wantDir, to.normalized);
                float progress = mate.position.x - ActiveControlledActor.position.x;
                float score = align * 26f - dist * 0.35f + (throughBall ? progress * 0.55f : progress * 0.12f);
                if (mate == homeGoalkeeper) score -= 14f;
                if (score > bestScore) { bestScore = score; best = mate; }
            }
            if (best == null)
            {
                ball.Kick(ActiveControlledActor.forward, throughBall ? 16.5f : 11.5f, Vector3.zero, ActiveControlledActor);
                return;
            }
            Vector3 target = best.position + (throughBall ? new Vector3(6.5f, 0f, 0f) : Vector3.zero);
            Vector3 dir = target - ball.transform.position;
            float d = dir.magnitude;
            dir.y += d * (throughBall ? 0.02f : 0.055f); // slight loft on longer passes
            float power = Mathf.Clamp(d * (throughBall ? 1.02f : 0.88f), 8f, 21f);
            ball.Kick(dir, power, Vector3.zero, ActiveControlledActor);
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

            if (ActiveControlledActor != null && input.sqrMagnitude > 0.01f)
            {
                float speed = runSpeed * (sprinting ? sprintMultiplier : 1f) * (MatchPhase2Controller.Instance != null ? MatchPhase2Controller.Instance.GetSpeedFactor(ActiveControlledActor) : 1f);
                Vector3 move = new Vector3(input.x, 0f, input.y) * (speed * Time.deltaTime);
                Vector3 nextPos = ActiveControlledActor.position + move;
                nextPos.x = Mathf.Clamp(nextPos.x, -51.5f, 51.5f);
                nextPos.z = Mathf.Clamp(nextPos.z, -33.0f, 33.0f);
                nextPos.y = Mathf.Max(0f, nextPos.y);
                ActiveControlledActor.position = nextPos;
                ActiveControlledActor.forward = Vector3.Slerp(ActiveControlledActor.forward, move.normalized, Time.deltaTime * 12f);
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
