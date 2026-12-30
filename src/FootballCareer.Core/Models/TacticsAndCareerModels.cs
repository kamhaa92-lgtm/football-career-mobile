using System.Collections.Generic;

namespace FootballCareer.Core.Models
{
    public class TacticalInstructions
    {
        public Formation Formation { get; set; } = Formation.F433;
        public TacticalStyle Style { get; set; } = TacticalStyle.Balanced;
        public Mentality Mentality { get; set; } = Mentality.Balanced;
        public PressingIntensity Pressing { get; set; } = PressingIntensity.MidBlock;
        public PassingDirectness Passing { get; set; } = PassingDirectness.Mixed;
        public int Tempo { get; set; } = 50; // 1-100
        public int Width { get; set; } = 50; // 1-100
    }

    public class LineupAssignment
    {
        public string PlayerId { get; set; } = string.Empty;
        public Position AssignedPosition { get; set; }
        public bool IsStarter { get; set; }
        public int SlotOrder { get; set; }
    }

    public class CoachInstruction
    {
        public string Id { get; set; } = string.Empty;
        public CoachInstructionType Type { get; set; }
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public int TrustReward { get; set; } = 8;
        public int TrustPenalty { get; set; } = 10;
        public bool? Completed { get; set; } // null = active/pending
        public int RoundIssued { get; set; } = 1;
    }

    public class CareerControlRules
    {
        public static IReadOnlyList<MatchControlMode> GetAllowedControlModes(CareerMode mode)
        {
            return mode switch
            {
                CareerMode.Player => new[] { MatchControlMode.LockToPlayer, MatchControlMode.FullTeam },
                CareerMode.Goalkeeper => new[] { MatchControlMode.LockToGoalkeeper, MatchControlMode.FullTeam },
                CareerMode.Manager => new[] { MatchControlMode.FullTeam, MatchControlMode.Spectate },
                CareerMode.President => new[] { MatchControlMode.FullTeam, MatchControlMode.Spectate },
                _ => new[] { MatchControlMode.FullTeam }
            };
        }

        public static MatchControlMode GetDefaultControlMode(CareerMode mode)
        {
            return mode switch
            {
                CareerMode.Player => MatchControlMode.LockToPlayer,
                CareerMode.Goalkeeper => MatchControlMode.LockToGoalkeeper,
                CareerMode.Manager => MatchControlMode.FullTeam,
                CareerMode.President => MatchControlMode.Spectate,
                _ => MatchControlMode.FullTeam
            };
        }

        public static bool IsControlModeAllowed(CareerMode mode, MatchControlMode controlMode)
        {
            foreach (var allowed in GetAllowedControlModes(mode))
            {
                if (allowed == controlMode) return true;
            }
            return false;
        }
    }
}
