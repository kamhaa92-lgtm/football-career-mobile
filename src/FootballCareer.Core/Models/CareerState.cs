using System;
using System.Collections.Generic;

namespace FootballCareer.Core.Models
{
    public class CareerSave
    {
        public string SaveId { get; set; } = Guid.NewGuid().ToString("N");
        public string SaveName { get; set; } = "New Career";
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
        public DateTime LastSavedUtc { get; set; } = DateTime.UtcNow;
        public int SchemaVersion { get; set; } = 1;

        public CareerMode Mode { get; set; }
        public FootballCareer.Core.Localization.AppLanguage Language { get; set; } = FootballCareer.Core.Localization.AppLanguage.Arabic;
        public DifficultyLevel Difficulty { get; set; } = DifficultyLevel.SemiPro;
        public MatchControlMode PreferredControlMode { get; set; } = MatchControlMode.FullTeam;
        public ControlLayoutConfig ControlLayout { get; set; } = ControlLayoutConfig.CreateDefaultFcMobileLayout();
        public string ControlledClubId { get; set; } = string.Empty;
        public string? ControlledPlayerId { get; set; }
        public string ControlledPersonName { get; set; } = string.Empty;

        // Player & Goalkeeper obedience / coach relationship
        public int CoachTrust { get; set; } = 65;                  // 0-100
        public int TrainingStreak { get; set; } = 0;               // Consecutive sessions attended
        public SquadRoleStatus SquadRole { get; set; } = SquadRoleStatus.Rotation;
        public List<CoachInstruction> CoachInstructions { get; set; } = new List<CoachInstruction>();

        // Markets for Club President
        public List<ManagerProfile> AvailableManagers { get; set; } = new List<ManagerProfile>();
        public List<SponsorDeal> AvailableSponsors { get; set; } = new List<SponsorDeal>();

        public int Season { get; set; } = 1;
        public int CurrentRound { get; set; } = 1;
        public long PersonalFunds { get; set; } = 0;

        public string LeagueName { get; set; } = "Mediterranean Premier League";
        public List<Club> Clubs { get; set; } = new List<Club>();
        public List<Fixture> Fixtures { get; set; } = new List<Fixture>();
        public List<MatchResult> MatchHistory { get; set; } = new List<MatchResult>();
        public List<TransferOffer> TransferOffers { get; set; } = new List<TransferOffer>();
        public List<string> NewsFeed { get; set; } = new List<string>();
    }
}
