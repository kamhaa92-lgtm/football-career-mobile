using System.Collections.Generic;
using UnityEngine;
using FootballCareer.Core.AI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Full 22-player live tactical AI coordinator inside Unity 3D.
    /// Executes PitchFormationAndAI for both Home (11) and Away (11) teams,
    /// seamlessly handing off whichever player is currently controlled by the user.
    /// </summary>
    public class MatchAIController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private PitchInputController inputController;
        [SerializeField] private BallPhysicsController ball;
        [SerializeField] private List<Transform> homePlayers = new List<Transform>(); // Index 0 = GK, 1..10 = outfield
        [SerializeField] private List<Transform> awayPlayers = new List<Transform>(); // Index 0 = GK, 1..10 = outfield

        [Header("Tactics & Difficulty")]
        public DifficultyLevel Difficulty = DifficultyLevel.SemiPro;
        public TacticalInstructions HomeTactics = new TacticalInstructions();
        public TacticalInstructions AwayTactics = new TacticalInstructions();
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

        private void InitStates(List<Transform> transforms, List<AiAgentState> states, bool isHome)
        {
            states.Clear();
            string prefix = isHome ? "H" : "A";
            for (int i = 0; i < transforms.Count && i < 11; i++)
            {
                states.Add(new AiAgentState
                {
                    SlotIndex = i,
                    PlayerId = $"{prefix}_{i}",
                    IsHomeTeam = isHome,
                    Position = i == 0 ? Position.GK : (i <= 4 ? Position.CB : (i <= 7 ? Position.CM : Position.ST)),
                    WorldPos = ToPitchVec2(transforms[i].position)
                });
            }
        }

        private void Update()
        {
            if (ball == null) return;
            if (GameManager.Instance?.ActiveSave != null && GameManager.Instance.ActiveSave.Difficulty != Difficulty)
            {
                SetDifficulty(GameManager.Instance.ActiveSave.Difficulty);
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

            if (closest != null && best <= 4.8f) // ~2.2m control radius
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
                            Vector3 dir = (targetWorld - actor.position).normalized;
                            float loft = decision.Action == AiDecisionType.ClearBall ? 0.42f : (decision.Action == AiDecisionType.Shoot ? 0.16f : 0.04f);
                            float power = Mathf.Lerp(10f, 25f, decision.Power01);
                            float err = (1f - (decision.Action == AiDecisionType.Shoot ? _diffProfile.ShotPrecision : _diffProfile.PassAccuracy)) * 0.12f;
                            dir += new Vector3(Random.Range(-err, err), loft, Random.Range(-err, err));
                            ball.Kick(dir, power, Vector3.zero, actor);
                            state.HasBall = false;
                        }
                        break;

                    default:
                        Vector3 moveTarget = ToUnityWorld(decision.TargetPosition);
                        Vector3 toTarget = moveTarget - actor.position;
                        toTarget.y = 0f;
                        if (toTarget.sqrMagnitude > 0.25f)
                        {
                            float speed = (state.SlotIndex == 0 ? gkSpeed : basePlayerSpeed) * _diffProfile.SprintSpeedMultiplier;
                            Vector3 step = toTarget.normalized * (speed * Time.deltaTime);
                            actor.Translate(step, Space.World);
                            actor.forward = Vector3.Slerp(actor.forward, toTarget.normalized, Time.deltaTime * rotationLerpSpeed);
                        }
                        break;
                }
            }
        }

        // Map Unity world X/Z (center at 0,0) <-> FIFA pitch 105m x 68m
        private static Vec2 ToPitchVec2(Vector3 worldPos) =>
            new Vec2(worldPos.x + 52.5f, worldPos.z + 34f);

        private static Vector3 ToUnityWorld(Vec2 pitchPos) =>
            new Vector3(pitchPos.X - 52.5f, 0f, pitchPos.Y - 34f);
    }
}
