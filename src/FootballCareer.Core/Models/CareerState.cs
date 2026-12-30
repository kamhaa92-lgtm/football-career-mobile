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
        public string ControlledClubId { get; set; } = string.Empty;
        public string? ControlledPlayerId { get; set; }
        public string ControlledPersonName { get; set; } = string.Empty;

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
