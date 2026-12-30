namespace FootballCareer.Core.Models
{
    public enum CareerMode
    {
        Player,
        Goalkeeper,
        Manager,
        President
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
