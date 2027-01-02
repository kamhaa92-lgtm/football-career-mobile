namespace FootballCareer.Core.Models
{
    public class TransferOffer
    {
        public string Id { get; set; } = string.Empty;
        public string PlayerId { get; set; } = string.Empty;
        public string PlayerName { get; set; } = string.Empty;
        public string FromClubId { get; set; } = string.Empty;
        public string ToClubId { get; set; } = string.Empty;
        public long TransferFee { get; set; }
        public long ProposedWeeklyWage { get; set; }
        public int ContractYears { get; set; } = 3;
        public OfferStatus Status { get; set; } = OfferStatus.Pending;
    }

    public class SponsorDeal
    {
        public string Id { get; set; } = string.Empty;
        public string SponsorName { get; set; } = string.Empty;
        public long WeeklyIncome { get; set; }
        public long SigningBonus { get; set; }
        public int RequiredReputation { get; set; }
    }
}
