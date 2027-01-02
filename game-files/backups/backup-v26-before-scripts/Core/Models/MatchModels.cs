using System;
using System.Collections.Generic;

namespace FootballCareer.Core.Models
{
    public class Fixture
    {
        public string Id { get; set; } = string.Empty;
        public int Round { get; set; }
        public string HomeClubId { get; set; } = string.Empty;
        public string AwayClubId { get; set; } = string.Empty;
        public bool Played { get; set; }
        public int HomeGoals { get; set; }
        public int AwayGoals { get; set; }
    }

    public class MatchHighlight
    {
        public int Minute { get; set; }
        public MatchEventType EventType { get; set; }
        public string ClubId { get; set; } = string.Empty;
        public string? PrimaryPlayerId { get; set; }
        public string? SecondaryPlayerId { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    public class MatchPlayerPerformance
    {
        public string PlayerId { get; set; } = string.Empty;
        public string PlayerName { get; set; } = string.Empty;
        public string ClubId { get; set; } = string.Empty;
        public Position Position { get; set; }
        public int Goals { get; set; }
        public int Assists { get; set; }
        public int Saves { get; set; }
        public int PenaltiesSaved { get; set; }
        public int YellowCards { get; set; }
        public int RedCards { get; set; }
        public double Rating { get; set; } = 6.0;
    }

    public class MatchResult
    {
        public string FixtureId { get; set; } = string.Empty;
        public int Round { get; set; }
        public string HomeClubId { get; set; } = string.Empty;
        public string AwayClubId { get; set; } = string.Empty;
        public int HomeGoals { get; set; }
        public int AwayGoals { get; set; }
        public int HomePossession { get; set; }
        public int AwayPossession { get; set; }
        public int HomeShots { get; set; }
        public int AwayShots { get; set; }
        public int HomeShotsOnTarget { get; set; }
        public int AwayShotsOnTarget { get; set; }
        public double HomeXg { get; set; }
        public double AwayXg { get; set; }
        public int HomeSaves { get; set; }
        public int AwaySaves { get; set; }
        public List<MatchHighlight> Highlights { get; set; } = new List<MatchHighlight>();
        public List<MatchPlayerPerformance> PlayerPerformances { get; set; } = new List<MatchPlayerPerformance>();
    }

    public class StandingsRow
    {
        public string ClubId { get; set; } = string.Empty;
        public string ClubName { get; set; } = string.Empty;
        public int Played { get; set; }
        public int Won { get; set; }
        public int Drawn { get; set; }
        public int Lost { get; set; }
        public int GoalsFor { get; set; }
        public int GoalsAgainst { get; set; }
        public int GoalDifference => GoalsFor - GoalsAgainst;
        public int Points => Won * 3 + Drawn;
    }
}
