namespace FootballCareer.Core.Models
{
    public enum CareerMode
    {
        Player,
        Goalkeeper,
        Manager,
        President
    }

    /// <summary>
    /// Defines how the user controls a match inside Unity 3D.
    /// - FullTeam: Available in all 4 career modes.
    /// - Spectate: Additional option for Manager & President (watch match, adjust tactics/subs).
    /// - LockToPlayer: Additional option for Player Career.
    /// - LockToGoalkeeper: Additional option for Goalkeeper Career.
    /// </summary>
    public enum MatchControlMode
    {
        FullTeam,
        Spectate,
        LockToPlayer,
        LockToGoalkeeper
    }

    public enum Formation
    {
        F433,
        F442,
        F4231,
        F352,
        F532,
        F4141
    }

    public enum Mentality
    {
        VeryDefensive,
        Defensive,
        Balanced,
        Attacking,
        AllOutAttack
    }

    public enum PressingIntensity
    {
        LowBlock,
        MidBlock,
        HighPress
    }

    public enum PassingDirectness
    {
        Short,
        Mixed,
        Direct
    }

    public enum SquadRoleStatus
    {
        KeyStarter,
        Starter,
        Rotation,
        Bench,
        Reserves
    }

    public enum CoachInstructionType
    {
        AttendTraining,
        FollowTacticalShape,
        PressHigh,
        PassSimple,
        FinishChances,
        CommandBox,
        BuildFromBack,
        HoldDefensiveLine
    }

    public enum Position
    {
        GK,
        CB,
        LB,
        RB,
        CDM,
        CM,
        CAM,
        LW,
        RW,
        ST
    }

    public enum TacticalStyle
    {
        Balanced,
        Possession,
        CounterAttack,
        HighPress,
        ParkTheBus
    }

    public enum TrainingFocus
    {
        Balanced,
        Attacking,
        Defending,
        Physical,
        Passing,
        GoalkeepingReflexes,
        GoalkeepingPositioning,
        GoalkeepingDistribution
    }

    public enum MatchEventType
    {
        Kickoff,
        ShotOnTarget,
        ShotOffTarget,
        Goal,
        PenaltyAwarded,
        PenaltyScored,
        PenaltySaved,
        GoalkeeperSave,
        YellowCard,
        RedCard,
        Injury,
        BigChanceMissed,
        Substitution,
        TacticalChange,
        FullTime
    }

    public enum OfferStatus
    {
        Pending,
        Accepted,
        Rejected,
        Expired
    }
}
