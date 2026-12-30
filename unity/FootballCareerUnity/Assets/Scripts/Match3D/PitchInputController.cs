using System.Collections.Generic;
using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Handles all 4 match control modes on mobile touch/virtual joystick or keyboard:
    /// - FullTeam: Full control of all outfield players + GK (auto-switch closest to ball).
    /// - Spectate: AI plays both teams (Manager/President watches, tweaks tactics & makes subs).
    /// - LockToPlayer: Controls only the user's career player (follows coach instructions).
    /// - LockToGoalkeeper: Controls only the user's career GK (dive, claim, rush, distribution).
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
                    ActiveControlledActor = homeGoalkeeper;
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

        // Called by mobile virtual joystick / Input System
        public void SetMoveInput(Vector2 input, bool sprint)
        {
            _moveInput = Vector2.ClampMagnitude(input, 1f);
            _isSprinting = sprint;
        }

        public void ActionShoot(float charge01)
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ActiveControlledActor == null || ball == null) return;
            if (!IsActorNearBall(2.2f)) return;

            float power = Mathf.Lerp(12f, 26f, Mathf.Clamp01(charge01));
            Vector3 dir = ActiveControlledActor.forward + Vector3.up * Mathf.Lerp(0.10f, 0.28f, charge01);
            ball.Kick(dir, power, Vector3.up * (_moveInput.x * 6f), ActiveControlledActor);
        }

        public void ActionPass(bool throughBall)
        {
            if (ActiveControlMode == MatchControlMode.Spectate || ActiveControlledActor == null || ball == null) return;
            if (!IsActorNearBall(2.4f)) return;

            float power = throughBall ? 16f : 11f;
            Vector3 dir = ActiveControlledActor.forward;
            ball.Kick(dir, power, Vector3.zero, ActiveControlledActor);
        }

        public void ActionSwitchPlayer()
        {
            if (ActiveControlMode != MatchControlMode.FullTeam) return;
            ActiveControlledActor = GetClosestPlayerToBall();
        }

        /// <summary>
        /// Goalkeeper-specific dive action (left / right / high claim) for GK Career & FullTeam.
        /// </summary>
        public void ActionGoalkeeperDive(float horizontalDirection)
        {
            if (ActiveControlledActor != homeGoalkeeper && ActiveControlMode != MatchControlMode.FullTeam) return;
            var gk = homeGoalkeeper;
            if (gk == null) return;

            var rb = gk.GetComponent<Rigidbody>();
            if (rb != null)
            {
                Vector3 diveDir = gk.right * Mathf.Sign(horizontalDirection) + Vector3.up * 0.22f;
                rb.AddForce(diveDir.normalized * gkDiveImpulse, ForceMode.Impulse);
            }
        }

        private void Update()
        {
            if (ActiveControlMode == MatchControlMode.Spectate)
            {
                // AI drives both sides while Manager/President observes and tweaks tactics
                return;
            }

            if (ActiveControlMode == MatchControlMode.FullTeam && ActiveControlledActor == null)
            {
                ActiveControlledActor = GetClosestPlayerToBall();
            }

            if (ActiveControlledActor != null && _moveInput.sqrMagnitude > 0.01f)
            {
                float speed = runSpeed * (_isSprinting ? sprintMultiplier : 1f);
                Vector3 move = new Vector3(_moveInput.x, 0f, _moveInput.y) * (speed * Time.deltaTime);
                ActiveControlledActor.Translate(move, Space.World);
                ActiveControlledActor.forward = Vector3.Slerp(ActiveControlledActor.forward, move.normalized, Time.deltaTime * 12f);
            }
        }

        private bool IsActorNearBall(float maxDist)
        {
            return Vector3.Distance(ActiveControlledActor.position, ball.transform.position) <= maxDist;
        }

        private Transform GetClosestPlayerToBall()
        {
            if (homeTeamPlayers.Count == 0 || ball == null) return homeGoalkeeper;
            Transform best = homeTeamPlayers[0];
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
            return best;
        }
    }
}
