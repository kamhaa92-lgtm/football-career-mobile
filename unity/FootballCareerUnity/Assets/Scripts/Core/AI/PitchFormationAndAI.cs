using System;
using System.Collections.Generic;
using System.Linq;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.AI
{
    public struct Vec2
    {
        public float X; // Length: 0 (own goal) .. 105 (opponent goal)
        public float Y; // Width:  0 (left touchline) .. 68 (right touchline)

        public Vec2(float x, float y) { X = x; Y = y; }

        public float DistanceTo(Vec2 other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public float SqrDistanceTo(Vec2 other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            return dx * dx + dy * dy;
        }

        public static Vec2 ClampToPitch(Vec2 v) =>
            new Vec2(Math.Max(1.5f, Math.Min(103.5f, v.X)), Math.Max(1.5f, Math.Min(66.5f, v.Y)));
    }

    public class AiAgentState
    {
        public int SlotIndex { get; set; }         // 0 = GK, 1..10 = outfield
        public string PlayerId { get; set; } = string.Empty;
        public bool IsHomeTeam { get; set; }
        public Position Position { get; set; }
        public Vec2 WorldPos { get; set; }
        public Vec2 Velocity { get; set; }
        public int Overall { get; set; } = 70;
        public bool HasBall { get; set; }
    }

    public enum AiDecisionType
    {
        HoldPosition,
        MakeAttackingRun,
        PressBall,
        SecondDefenderCover,
        TrackRunner,
        DribbleForward,
        Pass,
        ThroughBall,
        Shoot,
        ClearBall,
        GkBisectAngle,
        GkRushOut
    }

    public class AiDecision
    {
        public AiDecisionType Action { get; set; }
        public Vec2 TargetPosition { get; set; }
        public string? TargetPlayerId { get; set; }
        public float Power01 { get; set; } = 0.5f;
        public float Confidence { get; set; } = 0.5f;
    }

    /// <summary>
    /// Pure C# tactical formation & 22-player decision engine (Unity-ready, unit-testable).
    /// Operates in canonical FIFA pitch space: 105m long x 68m wide.
    /// Team space always assumes own goal at X = 0 and attacking goal at X = 105;
    /// away-team coordinates are mirrored cleanly inside the engine.
    /// </summary>
    public static class PitchFormationAndAI
    {
        public const float PitchLength = 105f;
        public const float PitchWidth = 68f;
        public const float GoalYCenter = 34f;

        /// <summary>
        /// Returns 11 canonical base anchors (slot 0 = GK, slots 1..10 = outfield) for the given formation.
        /// </summary>
        public static Vec2[] GetBaseFormationAnchors(Formation formation)
        {
            return formation switch
            {
                Formation.F442 => new[]
                {
                    new Vec2(4, 34),                                                  // GK
                    new Vec2(20, 10), new Vec2(18, 26), new Vec2(18, 42), new Vec2(20, 58), // Back 4
                    new Vec2(44, 10), new Vec2(42, 26), new Vec2(42, 42), new Vec2(44, 58), // Mid 4
                    new Vec2(72, 24), new Vec2(72, 44)                                // ST x2
                },
                Formation.F4231 => new[]
                {
                    new Vec2(4, 34),
                    new Vec2(20, 10), new Vec2(18, 26), new Vec2(18, 42), new Vec2(20, 58),
                    new Vec2(36, 25), new Vec2(36, 43),                               // Double pivot
                    new Vec2(58, 12), new Vec2(56, 34), new Vec2(58, 56),             // LAM, CAM, RAM
                    new Vec2(78, 34)                                                  // ST
                },
                Formation.F352 => new[]
                {
                    new Vec2(4, 34),
                    new Vec2(18, 20), new Vec2(17, 34), new Vec2(18, 48),             // Back 3
                    new Vec2(44, 7),  new Vec2(40, 22), new Vec2(36, 34), new Vec2(40, 46), new Vec2(44, 61), // Wingbacks + Mid 3
                    new Vec2(74, 25), new Vec2(74, 43)
                },
                Formation.F532 => new[]
                {
                    new Vec2(4, 34),
                    new Vec2(22, 8), new Vec2(16, 21), new Vec2(15, 34), new Vec2(16, 47), new Vec2(22, 60),
                    new Vec2(42, 20), new Vec2(40, 34), new Vec2(42, 48),
                    new Vec2(72, 25), new Vec2(72, 43)
                },
                Formation.F4141 => new[]
                {
                    new Vec2(4, 34),
                    new Vec2(20, 10), new Vec2(18, 26), new Vec2(18, 42), new Vec2(20, 58),
                    new Vec2(32, 34),                                                 // CDM
                    new Vec2(52, 11), new Vec2(50, 26), new Vec2(50, 42), new Vec2(52, 57),
                    new Vec2(76, 34)
                },
                Formation.F433 => new[]
                {
                    new Vec2(4, 34),                                                  // GK
                    new Vec2(20, 10), new Vec2(18, 26), new Vec2(18, 42), new Vec2(20, 58), // Back 4
                    new Vec2(40, 34), new Vec2(46, 20), new Vec2(46, 48),             // Mid 3
                    new Vec2(70, 12), new Vec2(76, 34), new Vec2(70, 56)              // LW, ST, RW
                },
                _ => GetBaseFormationAnchors(Formation.F433)
            };
        }

        public static Vec2 MirrorForAway(Vec2 pos) => new Vec2(PitchLength - pos.X, PitchWidth - pos.Y);

        /// <summary>
        /// Computes dynamic off-ball target position shifted by ball location, possession, mentality, pressing, and width.
        /// </summary>
        public static Vec2 ComputeDynamicAnchor(
            int slotIndex,
            bool isHomeTeam,
            bool teamHasPossession,
            Vec2 ballWorldPos,
            TacticalInstructions tactics)
        {
            var anchors = GetBaseFormationAnchors(tactics.Formation);
            int idx = Math.Max(0, Math.Min(10, slotIndex));
            Vec2 basePos = anchors[idx];

            // Work in team-local space (attacking towards +X)
            Vec2 ballLocal = isHomeTeam ? ballWorldPos : MirrorForAway(ballWorldPos);

            if (idx == 0)
            {
                // Goalkeeper tracks slightly off line towards ball
                float gkX = 3.5f + Math.Max(0f, (ballLocal.X - 20f) * 0.08f);
                float gkY = GoalYCenter + (ballLocal.Y - GoalYCenter) * 0.16f;
                Vec2 gkLocal = new Vec2(Math.Min(14f, gkX), Math.Max(27f, Math.Min(41f, gkY)));
                return isHomeTeam ? gkLocal : MirrorForAway(gkLocal);
            }

            float mentalityShift = tactics.Mentality switch
            {
                Mentality.VeryDefensive => -10f,
                Mentality.Defensive => -5f,
                Mentality.Attacking => 6f,
                Mentality.AllOutAttack => 12f,
                _ => 0f
            };

            float pressShift = tactics.Pressing switch
            {
                PressingIntensity.HighPress => 6f,
                PressingIntensity.LowBlock => -6f,
                _ => 0f
            };

            float phaseShift = teamHasPossession ? 9f : -6f;
            float ballInfluenceX = (ballLocal.X - 52.5f) * (teamHasPossession ? 0.34f : 0.42f);
            float ballInfluenceY = (ballLocal.Y - GoalYCenter) * (teamHasPossession ? 0.22f : 0.36f);

            float widthScale = 0.78f + (tactics.Width / 100f) * 0.44f;
            float targetX = basePos.X + phaseShift + mentalityShift + (teamHasPossession ? 0f : pressShift) + ballInfluenceX;
            float targetY = GoalYCenter + (basePos.Y - GoalYCenter) * widthScale + ballInfluenceY;

            var localClamped = Vec2.ClampToPitch(new Vec2(targetX, targetY));
            return isHomeTeam ? localClamped : MirrorForAway(localClamped);
        }

        /// <summary>
        /// Evaluates the highest-value tactical decision for a single AI agent given all 22 players and difficulty.
        /// </summary>
        public static AiDecision DecideForAgent(
            AiAgentState agent,
            IList<AiAgentState> teammates,
            IList<AiAgentState> opponents,
            Vec2 ballWorldPos,
            bool teamHasPossession,
            TacticalInstructions tactics,
            DifficultyProfile difficulty)
        {
            Vec2 oppGoal = agent.IsHomeTeam ? new Vec2(PitchLength, GoalYCenter) : new Vec2(0f, GoalYCenter);
            Vec2 ownGoal = agent.IsHomeTeam ? new Vec2(0f, GoalYCenter) : new Vec2(PitchLength, GoalYCenter);

            // 1. Goalkeeper specialized brain
            if (agent.SlotIndex == 0 || agent.Position == Position.GK)
            {
                float ballDistToOwnGoal = ballWorldPos.DistanceTo(ownGoal);
                float agentDistToBall = agent.WorldPos.DistanceTo(ballWorldPos);
                if (!teamHasPossession && ballDistToOwnGoal < 19f && agentDistToBall < 14f && difficulty.InterceptionIQ >= 0.45f)
                {
                    return new AiDecision { Action = AiDecisionType.GkRushOut, TargetPosition = ballWorldPos, Power01 = 1f, Confidence = 0.8f };
                }

                // Bisect ball-to-goal angle
                float t = Math.Min(0.18f, 3.5f / Math.Max(4f, ballDistToOwnGoal));
                Vec2 anglePos = new Vec2(
                    ownGoal.X + (ballWorldPos.X - ownGoal.X) * t,
                    ownGoal.Y + (ballWorldPos.Y - ownGoal.Y) * t);
                return new AiDecision { Action = AiDecisionType.GkBisectAngle, TargetPosition = Vec2.ClampToPitch(anglePos), Confidence = 0.9f };
            }

            // 2. On-ball decision brain (Shoot / ThroughBall / Pass / Dribble / Clear)
            if (agent.HasBall)
            {
                return DecideOnBall(agent, teammates, opponents, oppGoal, ownGoal, tactics, difficulty);
            }

            // 3. Off-ball attacking runs & defensive pressing (nearest presser + second defender cover)
            Vec2 dynamicAnchor = ComputeDynamicAnchor(agent.SlotIndex, agent.IsHomeTeam, teamHasPossession, ballWorldPos, tactics);

            if (teamHasPossession)
            {
                // Forwards/wingers make smart forward runs into space behind defenders
                float oppGoalDist = dynamicAnchor.DistanceTo(oppGoal);
                if (oppGoalDist < 42f && agent.Position is Position.ST or Position.LW or Position.RW or Position.CAM)
                {
                    float forwardSign = agent.IsHomeTeam ? 1f : -1f;
                    Vec2 runPos = Vec2.ClampToPitch(new Vec2(dynamicAnchor.X + forwardSign * 9f, dynamicAnchor.Y));
                    return new AiDecision { Action = AiDecisionType.MakeAttackingRun, TargetPosition = runPos, Power01 = 0.85f, Confidence = 0.72f };
                }
                return new AiDecision { Action = AiDecisionType.HoldPosition, TargetPosition = dynamicAnchor, Power01 = 0.6f, Confidence = 0.65f };
            }

            // Defending: rank outfield teammates by distance to ball
            var ranked = teammates
                .Where(t => t.SlotIndex != 0)
                .OrderBy(t => t.WorldPos.SqrDistanceTo(ballWorldPos))
                .ToList();

            if (ranked.Count > 0 && ranked[0].PlayerId == agent.PlayerId)
            {
                return new AiDecision { Action = AiDecisionType.PressBall, TargetPosition = ballWorldPos, Power01 = 0.8f + difficulty.PressingAggression * 0.2f, Confidence = 0.88f };
            }

            if (ranked.Count > 1 && ranked[1].PlayerId == agent.PlayerId && difficulty.PressingAggression >= 0.50f)
            {
                // Second defender cuts passing lane between ball and own goal
                Vec2 coverPos = new Vec2(
                    ballWorldPos.X * 0.65f + ownGoal.X * 0.35f,
                    ballWorldPos.Y * 0.70f + ownGoal.Y * 0.30f);
                return new AiDecision { Action = AiDecisionType.SecondDefenderCover, TargetPosition = Vec2.ClampToPitch(coverPos), Power01 = 0.75f, Confidence = 0.78f };
            }

            return new AiDecision { Action = AiDecisionType.HoldPosition, TargetPosition = dynamicAnchor, Power01 = 0.7f, Confidence = 0.70f };
        }

        private static AiDecision DecideOnBall(
            AiAgentState agent,
            IList<AiAgentState> teammates,
            IList<AiAgentState> opponents,
            Vec2 oppGoal,
            Vec2 ownGoal,
            TacticalInstructions tactics,
            DifficultyProfile difficulty)
        {
            float distToGoal = agent.WorldPos.DistanceTo(oppGoal);
            float nearestOppDist = opponents.Count == 0 ? 99f : opponents.Min(o => o.WorldPos.DistanceTo(agent.WorldPos));

            // Shoot if in viable range & angle
            if (distToGoal <= 26f)
            {
                float shootScore = (1f - distToGoal / 28f) * difficulty.ShotPrecision + (nearestOppDist > 2.5f ? 0.2f : -0.15f);
                if (shootScore >= 0.42f || distToGoal <= 13f)
                {
                    return new AiDecision
                    {
                        Action = AiDecisionType.Shoot,
                        TargetPosition = oppGoal,
                        Power01 = Math.Max(0.45f, Math.Min(0.95f, 0.45f + distToGoal / 45f)),
                        Confidence = Math.Min(1f, shootScore)
                    };
                }
            }

            // Emergency clearance when heavily pressed near own box
            if (agent.WorldPos.DistanceTo(ownGoal) < 22f && nearestOppDist < 3.0f)
            {
                float forwardX = agent.IsHomeTeam ? agent.WorldPos.X + 35f : agent.WorldPos.X - 35f;
                return new AiDecision
                {
                    Action = AiDecisionType.ClearBall,
                    TargetPosition = Vec2.ClampToPitch(new Vec2(forwardX, agent.WorldPos.Y)),
                    Power01 = 1f,
                    Confidence = 0.85f
                };
            }

            // Evaluate best teammate pass / through ball
            AiAgentState? bestTarget = null;
            float bestPassScore = float.MinValue;
            bool isThroughBall = false;

            float directBonus = tactics.Passing switch
            {
                PassingDirectness.Direct => 1.4f,
                PassingDirectness.Short => 0.7f,
                _ => 1.0f
            };

            foreach (var mate in teammates)
            {
                if (mate.PlayerId == agent.PlayerId) continue;
                float dist = agent.WorldPos.DistanceTo(mate.WorldPos);
                if (dist < 4f || dist > 55f) continue;

                float progress = (agent.WorldPos.DistanceTo(oppGoal) - mate.WorldPos.DistanceTo(oppGoal)) * directBonus;
                float minOppNearMate = opponents.Count == 0 ? 20f : opponents.Min(o => o.WorldPos.DistanceTo(mate.WorldPos));
                float laneRisk = ComputeLaneRisk(agent.WorldPos, mate.WorldPos, opponents);

                float score = progress * 0.9f + Math.Min(12f, minOppNearMate) * 1.4f - laneRisk * (16f + difficulty.InterceptionIQ * 10f);
                if (tactics.Passing == PassingDirectness.Short && dist > 22f) score -= 6f;

                if (score > bestPassScore)
                {
                    bestPassScore = score;
                    bestTarget = mate;
                    isThroughBall = progress > 8f && minOppNearMate >= 4.5f && mate.SlotIndex != 0;
                }
            }

            if (bestTarget != null && (nearestOppDist < 6.0f || bestPassScore > 6.5f))
            {
                return new AiDecision
                {
                    Action = isThroughBall ? AiDecisionType.ThroughBall : AiDecisionType.Pass,
                    TargetPlayerId = bestTarget.PlayerId,
                    TargetPosition = bestTarget.WorldPos,
                    Power01 = Math.Max(0.35f, Math.Min(0.95f, agent.WorldPos.DistanceTo(bestTarget.WorldPos) / 40f)),
                    Confidence = difficulty.PassAccuracy
                };
            }

            // Otherwise dribble forward into open space
            float advX = agent.IsHomeTeam ? agent.WorldPos.X + 8f : agent.WorldPos.X - 8f;
            return new AiDecision
            {
                Action = AiDecisionType.DribbleForward,
                TargetPosition = Vec2.ClampToPitch(new Vec2(advX, agent.WorldPos.Y)),
                Power01 = 0.75f,
                Confidence = 0.65f
            };
        }

        private static float ComputeLaneRisk(Vec2 from, Vec2 to, IList<AiAgentState> opponents)
        {
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float segLenSq = dx * dx + dy * dy;
            if (segLenSq < 0.001f) return 0f;

            float maxRisk = 0f;
            foreach (var opp in opponents)
            {
                float t = Math.Max(0f, Math.Min(1f, ((opp.WorldPos.X - from.X) * dx + (opp.WorldPos.Y - from.Y) * dy) / segLenSq));
                var closest = new Vec2(from.X + t * dx, from.Y + t * dy);
                float d = opp.WorldPos.DistanceTo(closest);
                if (d < 4.5f)
                {
                    float risk = (4.5f - d) / 4.5f;
                    if (risk > maxRisk) maxRisk = risk;
                }
            }
            return maxRisk;
        }
    }
}
