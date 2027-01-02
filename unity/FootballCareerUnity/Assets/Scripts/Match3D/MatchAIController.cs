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
        private readonly Dictionary<Transform, Vector3> _vel = new Dictionary<Transform, Vector3>();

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

        private bool _userDifficultyLocked;
        public void SetDifficulty(DifficultyLevel level)
        {
            Difficulty = level;
            _diffProfile = DifficultyProfile.ForLevel(level);
            _userDifficultyLocked = true; // menu choice wins over legacy save sync
        }

        private static readonly Position[][] FormationSlots =
        {
            // F433, F442, F4231, F352, F532, F4141 (enum order)
            new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.CM, Position.CM, Position.LW, Position.ST, Position.RW },
            new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.LW, Position.CM, Position.CM, Position.RW, Position.ST, Position.ST },
            new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.CDM, Position.LW, Position.CAM, Position.RW, Position.ST },
            new[] { Position.GK, Position.CB, Position.CB, Position.CB, Position.LW, Position.CM, Position.CDM, Position.CM, Position.RW, Position.ST, Position.ST },
            new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.CB, Position.RB, Position.CM, Position.CDM, Position.CM, Position.ST, Position.ST },
            new[] { Position.GK, Position.LB, Position.CB, Position.CB, Position.RB, Position.CDM, Position.LW, Position.CM, Position.CM, Position.RW, Position.ST },
        };

        public void SetFormations(Formation home, Formation away)
        {
            HomeTactics = new TacticalInstructions { Formation = home, Mentality = Mentality.Balanced, Pressing = PressingIntensity.MidBlock };
            AwayTactics = new TacticalInstructions
            {
                Formation = away,
                Mentality = away == Formation.F532 ? Mentality.Defensive : Mentality.Balanced,
                Pressing = _diffProfile != null && _diffProfile.PressingAggression > 0.7f ? PressingIntensity.HighPress : PressingIntensity.MidBlock
            };
            ApplySlots(_homeStates, home);
            ApplySlots(_awayStates, away);
        }

        private static void ApplySlots(System.Collections.Generic.List<AiAgentState> states, Formation f)
        {
            var slots = FormationSlots[Mathf.Clamp((int)f, 0, FormationSlots.Length - 1)];
            for (int i = 0; i < states.Count && i < slots.Length; i++) states[i].Position = slots[i];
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
            if (MatchPhase2Controller.IsPlayStopped) return; // laws: hold shape at restarts

            var save = GameManager.Instance?.ActiveSave;
            if (save != null)
            {
                if (!_userDifficultyLocked && save.Difficulty != Difficulty)
                {
                    Difficulty = save.Difficulty;
                    _diffProfile = DifficultyProfile.ForLevel(Difficulty);
                }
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
                states[i].WorldPos = transforms[i].gameObject.activeInHierarchy
                    ? ToPitchVec2(transforms[i].position)
                    : new Vec2(-100f, -100f); // sent off: out of every decision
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
                if (actor == null || actor == humanActor || !actor.gameObject.activeInHierarchy) continue;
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
                            // Phase 2: wide player in final third whips a cross for a header.
                            bool wideFinalThird = Mathf.Abs(actor.position.z) > 19f &&
                                (state.IsHomeTeam ? actor.position.x > 27f : actor.position.x < -27f);
                            if (wideFinalThird && decision.Action != AiDecisionType.Shoot && decision.Action != AiDecisionType.ClearBall)
                            {
                                float sign = state.IsHomeTeam ? 1f : -1f;
                                Vector3 crossTarget = new Vector3(sign * 45.8f, 2.0f, Random.Range(-4f, 4f));
                                Vector3 crossDir = crossTarget - actor.position;
                                crossDir.y += crossDir.magnitude * 0.16f;
                                ball.Kick(crossDir, Mathf.Clamp(crossDir.magnitude * 0.95f, 13f, 21f),
                                    Vector3.up * -Mathf.Sign(actor.position.z) * 8f, actor);
                                state.HasBall = false;
                                continue;
                            }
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
                        float distT = toTarget.magnitude;
                        float speed = (state.SlotIndex == 0 ? gkSpeed : basePlayerSpeed) * (state.IsHomeTeam ? 1f : _diffProfile.SprintSpeedMultiplier) * (MatchPhase2Controller.Instance != null ? MatchPhase2Controller.Instance.GetSpeedFactor(actor) : 1f);
                        // v2.6 human movement: arrive-slowing + acceleration +
                        // separation so players don't slide, jitter or overlap.
                        Vector3 desired = distT > 0.15f
                            ? toTarget.normalized * (speed * Mathf.Clamp01(distT / 2.6f))
                            : Vector3.zero;
                        foreach (var other in (state.IsHomeTeam ? homePlayers : awayPlayers))
                        {
                            if (other == null || other == actor || !other.gameObject.activeInHierarchy) continue;
                            Vector3 away = actor.position - other.position; away.y = 0f;
                            float d = away.magnitude;
                            if (d > 0.01f && d < 1.15f) desired += away.normalized * ((1.15f - d) * 3.2f);
                        }
                        Vector3 vel = _vel.TryGetValue(actor, out var vv) ? vv : Vector3.zero;
                        vel = Vector3.MoveTowards(vel, desired, 19f * Time.deltaTime);
                        _vel[actor] = vel;
                        if (vel.sqrMagnitude > 0.0004f)
                        {
                            Vector3 nextPos = actor.position + vel * Time.deltaTime;
                            nextPos.x = Mathf.Clamp(nextPos.x, -51.5f, 51.5f);
                            nextPos.z = Mathf.Clamp(nextPos.z, -33.0f, 33.0f);
                            nextPos.y = Mathf.Max(0f, nextPos.y);
                            actor.position = nextPos;
                            Vector3 face = desired.sqrMagnitude > 0.2f ? desired : vel; face.y = 0f;
                            if (face.sqrMagnitude > 0.01f)
                                actor.rotation = Quaternion.RotateTowards(actor.rotation,
                                    Quaternion.LookRotation(face.normalized, Vector3.up),
                                    Mathf.Lerp(650f, 280f, Mathf.Clamp01(vel.magnitude / 8f)) * Time.deltaTime);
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
