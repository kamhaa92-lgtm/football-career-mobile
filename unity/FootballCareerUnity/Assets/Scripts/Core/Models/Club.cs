using System;
using System.Collections.Generic;
using System.Linq;

namespace FootballCareer.Core.Models
{
    public class ManagerProfile
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Rating { get; set; } = 68;            // 40-99 tactical ability
        public int Motivation { get; set; } = 70;        // 40-99 locker room impact
        public TacticalStyle PreferredStyle { get; set; } = TacticalStyle.Balanced;
        public long WeeklySalary { get; set; } = 25000;
    }

    public class Club
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string ShortCode { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string PrimaryColorHex { get; set; } = "#1E88E5";
        public string StadiumName { get; set; } = "City Arena";
        public int Reputation { get; set; } = 65;               // 30-99
        public int FanMood { get; set; } = 70;                  // 0-100
        public int BoardConfidence { get; set; } = 70;          // 0-100

        // Economy & Infrastructure (President Career core levers)
        public long Budget { get; set; } = 15_000_000;
        public int StadiumLevel { get; set; } = 1;              // 1-5
        public int TrainingFacilityLevel { get; set; } = 1;     // 1-5
        public int YouthAcademyLevel { get; set; } = 1;         // 1-5
        public int TicketPriceTier { get; set; } = 2;           // 1 (Low) - 4 (Premium)
        public long SponsorIncomePerWeek { get; set; } = 250_000;
        public int TargetLeaguePosition { get; set; } = 4;

        public TacticalStyle Tactics { get; set; } = TacticalStyle.Balanced;
        public TacticalInstructions TacticalPlan { get; set; } = new TacticalInstructions();
        public List<LineupAssignment> Lineup { get; set; } = new List<LineupAssignment>();
        public List<string> ActiveSponsorNames { get; set; } = new List<string>();
        public ManagerProfile Manager { get; set; } = new ManagerProfile();
        public List<Player> Squad { get; set; } = new List<Player>();

        public long WeeklyWageBill => Squad.Sum(p => p.WeeklyWage) + Manager.WeeklySalary;
        public long MatchdayRevenue
        {
            get
            {
                double tierMult = TicketPriceTier switch { 1 => 0.78, 2 => 1.0, 3 => 1.22, _ => 1.38 };
                return (long)Math.Round((180_000L + StadiumLevel * 120_000L + FanMood * 1_500L) * tierMult);
            }
        }

        public double CalculateLineStrength(params Position[] positions)
        {
            var matched = Squad.Where(p => p.IsAvailable && positions.Contains(p.Position)).ToList();
            if (matched.Count == 0)
            {
                matched = Squad.Where(p => p.IsAvailable).ToList();
            }
            if (matched.Count == 0) return 55.0;

            return matched
                .OrderByDescending(p => p.Overall + (p.Form - 70) * 0.12 + (p.Morale - 70) * 0.08 - Math.Max(0, 80 - p.Stamina) * 0.15)
                .Take(Math.Min(4, matched.Count))
                .Average(p => p.Overall + (p.Form - 70) * 0.12 + (p.Morale - 70) * 0.08 - Math.Max(0, 80 - p.Stamina) * 0.15);
        }

        public Player GetStartingGoalkeeper()
        {
            return Squad
                .Where(p => p.Position == Position.GK && p.IsAvailable)
                .OrderByDescending(p => p.Overall)
                .FirstOrDefault()
                ?? Squad.OrderBy(p => p.Position == Position.GK ? 0 : 1).ThenByDescending(p => p.Overall).First();
        }
    }
}
