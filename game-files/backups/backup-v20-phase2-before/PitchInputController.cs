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
            if (ActiveControlMode == MatchControlMode.Spectate || ActiveControlledActor == null || ball == null) return;
            if (!IsActorNearBall(2.6f)) return;

            float power = Mathf.Lerp(12f, 26f, Mathf.Clamp01(charge01));
            Vector3 dir = ActiveControlledActor.forward + Vector3.up * Mathf.Lerp(0.10f, 0.28f, charge01);
            ball.Kick(dir, power, Vector3.up * (_moveInput.x * 6f), ActiveControlledActor);
        }

        public void ActionPass(bool throughBall)
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ActiveControlledActor == null || ball == null) return;
            if (!IsActorNearBall(2.8f)) return;

            float power = throughBall ? 16.5f : 11.5f;
            Vector3 dir = ActiveControlledActor.forward;
            ball.Kick(dir, power, Vector3.zero, ActiveControlledActor);
        }

        public void ActionTackle()
        {
            if (ActiveControlledActor == null) return;
            var anim = ActiveControlledActor.GetComponent<PlayerAnimationController>();
            if (anim != null) anim.PlayTackle();
            if (ball != null && IsActorNearBall(2.8f))
                ball.Kick(ActiveControlledActor.forward + Vector3.up * 0.05f, 9f, Vector3.zero, ActiveControlledActor, animateKicker: false);
        }

        public void ActionSwitchPlayer()
        {
            if (ActiveControlMode != MatchControlMode.FullTeam) return;
            ActiveControlledActor = GetClosestPlayerToBall();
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
                float speed = runSpeed * (sprinting ? sprintMultiplier : 1f);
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
                if (p == null) continue;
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
