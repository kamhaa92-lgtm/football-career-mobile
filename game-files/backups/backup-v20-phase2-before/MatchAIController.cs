using System.Collections.Generic;
using UnityEngine;
using FootballCareer.Core.AI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Full 22-player live tactical AI coordinator inside Unity 3D.
    /// Fixed: realistic 4-4-2 position mapping, active club TacticalPlan sync,
    /// pitch boundary clamping, and null safety on ball/transforms.
    /// </summary>
    public class MatchAIController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private PitchInputController inputController;
        [SerializeField] private BallPhysicsController ball;
        [SerializeField] private List<Transform> homePlayers = new List<Transform>();
        [SerializeField] private List<Transform> awayPlayers = new List<Transform>();

        [Header("Tactics & Difficulty")]
        public DifficultyLevel Difficulty = DifficultyLevel.SemiPro;
        public TacticalInstructions HomeTactics = new TacticalInstructions { Formation = Formation.F442 };
        public TacticalInstructions AwayTactics = new TacticalInstructions { Formation = Formation.F442 };
        public bool HomeHasPossession = true;

        [Header("Movement Tuning")]
        [SerializeField] private float basePlayerSpeed = 7.1f;
        [SerializeField] private float gkSpeed = 6.2f;
        [SerializeField] private float rotationLerpSpeed = 10f;

        private readonly List<AiAgentState> _homeStates = new List<AiAgentState>(11);
        private readonly List<AiAgentState> _awayStates = new List<AiAgentState>(11);
        private readonly Dictionary<string, AiDecision> _cachedDecisions = new Dictionary<string, AiDecision>();

        private float _decisionTimer;
        private DifficultyProfile _diffProfile;
        private bool _secondDefenderPressing;

        private static readonly Position[] DefaultSlotPositions =
        {
            Position.GK,
            Position.LB, Position.CB, Position.CB, Position.RB,
            Position.LW, Position.CM, Position.CM, Position.RW,
            Position.ST, Position.ST
        };

        private void Awake()
        {
            _diffProfile = DifficultyProfile.ForLevel(Difficulty);
            InitStates(homePlayers, _homeStates, true);
            InitStates(awayPlayers, _awayStates, false);
        }

        public void SetDifficulty(DifficultyLevel level)
        {
            Difficulty = level;
            _diffProfile = DifficultyProfile.ForLevel(level);
        }

        public void TriggerSecondDefenderPress(bool active)
        {
            _secondDefenderPressing = active;
        }

        private void InitStates(List<Transform> transforms, List<AiAgentState> states, bool isHome)
        {
            states.Clear();
            string prefix = isHome ? "H" : "A";
            for (int i = 0; i < transforms.Count && i < 11; i++)
            {
                if (transforms[i] == null) continue;
                states.Add(new AiAgentState
                {
                    SlotIndex = i,
                    PlayerId = $"{prefix}_{i}",
                    IsHomeTeam = isHome,
                    Position = DefaultSlotPositions[Mathf.Clamp(i, 0, DefaultSlotPositions.Length - 1)],
                    WorldPos = ToPitchVec2(transforms[i].position)
                });
            }
        }

        private void Update()
        {
            if (ball == null) return;

            var save = GameManager.Instance?.ActiveSave;
            if (save != null)
            {
                if (save.Difficulty != Difficulty) SetDifficulty(save.Difficulty);
                var club = save.Clubs.Find(c => c.Id == save.ControlledClubId);
                if (club?.TacticalPlan != null) HomeTactics = club.TacticalPlan;
            }

            SyncStates(homePlayers, _homeStates);
            SyncStates(awayPlayers, _awayStates);

            Vec2 ballPos = ToPitchVec2(ball.transform.position);
            DeterminePossession(ballPos);

            _decisionTimer -= Time.deltaTime;
            if (_decisionTimer <= 0f)
            {
                _decisionTimer = _diffProfile.ReactionTimeSeconds;
                RecomputeAllDecisions(ballPos);
            }

            ApplyDecisionsToTeam(homePlayers, _homeStates, skipControlledActor: true);
            ApplyDecisionsToTeam(awayPlayers, _awayStates, skipControlledActor: false);
        }

        private void SyncStates(List<Transform> transforms, List<AiAgentState> states)
        {
            for (int i = 0; i < states.Count && i < transforms.Count; i++)
            {
                if (transforms[i] == null) continue;
                states[i].WorldPos = ToPitchVec2(transforms[i].position);
                states[i].HasBall = false;
            }
        }

        private void DeterminePossession(Vec2 ballPos)
        {
            AiAgentState closest = null;
            float best = float.MaxValue;

            foreach (var s in _homeStates)
            {
                float d = s.WorldPos.SqrDistanceTo(ballPos);
                if (d < best) { best = d; closest = s; }
            }
            foreach (var s in _awayStates)
            {
                float d = s.WorldPos.SqrDistanceTo(ballPos);
                if (d < best) { best = d; closest = s; }
            }

            if (closest != null && best <= 4.8f)
            {
                closest.HasBall = true;
                HomeHasPossession = closest.IsHomeTeam;
            }
        }

        private void RecomputeAllDecisions(Vec2 ballPos)
        {
            foreach (var agent in _homeStates)
            {
                _cachedDecisions[agent.PlayerId] = PitchFormationAndAI.DecideForAgent(
                    agent, _homeStates, _awayStates, ballPos, HomeHasPossession, HomeTactics, _diffProfile);
            }
            foreach (var agent in _awayStates)
            {
                _cachedDecisions[agent.PlayerId] = PitchFormationAndAI.DecideForAgent(
                    agent, _awayStates, _homeStates, ballPos, !HomeHasPossession, AwayTactics, _diffProfile);
            }
        }

        private void ApplyDecisionsToTeam(List<Transform> transforms, List<AiAgentState> states, bool skipControlledActor)
        {
            Transform humanActor = (skipControlledActor && inputController != null && inputController.ActiveControlMode != MatchControlMode.Spectate)
                ? inputController.ActiveControlledActor
                : null;

            for (int i = 0; i < states.Count && i < transforms.Count; i++)
            {
                Transform actor = transforms[i];
                if (actor == null || actor == humanActor) continue;
                var state = states[i];

                if (!_cachedDecisions.TryGetValue(state.PlayerId, out var decision)) continue;

                switch (decision.Action)
                {
                    case AiDecisionType.Shoot:
                    case AiDecisionType.Pass:
                    case AiDecisionType.ThroughBall:
                    case AiDecisionType.ClearBall:
                        if (state.HasBall)
                        {
                            Vector3 targetWorld = ToUnityWorld(decision.TargetPosition);
                            Vector3 dir = (targetWorld - actor.position);
                            dir.y = 0f;
                            if (dir.sqrMagnitude < 0.01f) dir = actor.forward;
                            dir.Normalize();

                            float loft = decision.Action == AiDecisionType.ClearBall ? 0.38f : (decision.Action == AiDecisionType.Shoot ? 0.14f : 0.03f);
                            float power = Mathf.Lerp(10f, 25f, decision.Power01);
                            float err = (1f - (decision.Action == AiDecisionType.Shoot ? _diffProfile.ShotPrecision : _diffProfile.PassAccuracy)) * 0.10f;
                            dir += new Vector3(Random.Range(-err, err), loft, Random.Range(-err, err));
                            ball.Kick(dir, power, Vector3.zero, actor);
                            state.HasBall = false;
                        }
                        break;

                    default:
                        Vector3 moveTarget = ToUnityWorld(decision.TargetPosition);
                        if (_secondDefenderPressing && skipControlledActor && !HomeHasPossession &&
                            decision.Action == AiDecisionType.SecondDefenderCover && ball != null)
                        {
                            moveTarget = ball.transform.position;
                        }
                        Vector3 toTarget = moveTarget - actor.position;
                        toTarget.y = 0f;
                        if (toTarget.sqrMagnitude > 0.25f)
                        {
                            float speed = (state.SlotIndex == 0 ? gkSpeed : basePlayerSpeed) * _diffProfile.SprintSpeedMultiplier;
                            Vector3 nextPos = actor.position + toTarget.normalized * (speed * Time.deltaTime);
                            nextPos.x = Mathf.Clamp(nextPos.x, -51.5f, 51.5f);
                            nextPos.z = Mathf.Clamp(nextPos.z, -33.0f, 33.0f);
                            nextPos.y = Mathf.Max(0f, nextPos.y);
                            actor.position = nextPos;
                            actor.forward = Vector3.Slerp(actor.forward, toTarget.normalized, Time.deltaTime * rotationLerpSpeed);
                        }
                        break;
                }
            }
        }

        private static Vec2 ToPitchVec2(Vector3 worldPos) =>
            new Vec2(worldPos.x + 52.5f, worldPos.z + 34f);

        private static Vector3 ToUnityWorld(Vec2 pitchPos) =>
            new Vector3(pitchPos.X - 52.5f, 0f, pitchPos.Y - 34f);
    }
}
