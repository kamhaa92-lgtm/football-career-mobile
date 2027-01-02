using System;

namespace FootballCareer.Core.Models
{
    public class PlayerAttributes
    {
        // Outfield core stats (1-99)
        public int Pace { get; set; } = 60;
        public int Shooting { get; set; } = 60;
        public int Passing { get; set; } = 60;
        public int Dribbling { get; set; } = 60;
        public int Defending { get; set; } = 60;
        public int Physical { get; set; } = 60;

        // Goalkeeper core stats (1-99)
        public int Diving { get; set; } = 20;
        public int Handling { get; set; } = 20;
        public int Reflexes { get; set; } = 20;
        public int Positioning { get; set; } = 20;
        public int Kicking { get; set; } = 40;

        public int CalculateOverall(Position pos)
        {
            double score = pos switch
            {
                Position.GK => Reflexes * 0.28 + Diving * 0.24 + Positioning * 0.22 + Handling * 0.18 + Kicking * 0.08,
                Position.CB => Defending * 0.45 + Physical * 0.25 + Passing * 0.12 + Pace * 0.10 + Dribbling * 0.05 + Shooting * 0.03,
                Position.LB or Position.RB => Defending * 0.30 + Pace * 0.24 + Passing * 0.18 + Physical * 0.14 + Dribbling * 0.11 + Shooting * 0.03,
                Position.CDM => Defending * 0.30 + Passing * 0.26 + Physical * 0.20 + Dribbling * 0.10 + Pace * 0.08 + Shooting * 0.06,
                Position.CM => Passing * 0.30 + Dribbling * 0.22 + Defending * 0.16 + Physical * 0.14 + Shooting * 0.10 + Pace * 0.08,
                Position.CAM => Passing * 0.28 + Dribbling * 0.28 + Shooting * 0.22 + Pace * 0.12 + Physical * 0.06 + Defending * 0.04,
                Position.LW or Position.RW => Pace * 0.28 + Dribbling * 0.28 + Shooting * 0.20 + Passing * 0.16 + Physical * 0.06 + Defending * 0.02,
                Position.ST => Shooting * 0.36 + Pace * 0.20 + Dribbling * 0.18 + Physical * 0.14 + Passing * 0.09 + Defending * 0.03,
                _ => (Pace + Shooting + Passing + Dribbling + Defending + Physical) / 6.0
            };

            return Math.Max(40, Math.Min(99, (int)Math.Round(score)));
        }

        public static int Clamp(int value) => Math.Max(1, Math.Min(99, value));
    }

    public class Player
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Age { get; set; } = 20;
        public string Nationality { get; set; } = "Egypt";
        public Position Position { get; set; } = Position.ST;
        public int Potential { get; set; } = 80;
        public PlayerAttributes Attributes { get; set; } = new PlayerAttributes();

        // Live condition & economy
        public int Stamina { get; set; } = 100;       // 0-100
        public int Morale { get; set; } = 75;         // 0-100
        public int Form { get; set; } = 70;           // 0-100
        public int Reputation { get; set; } = 50;     // 0-100
        public int InjuryWeeks { get; set; } = 0;
        public long WeeklyWage { get; set; } = 15000;
        public int ContractYears { get; set; } = 3;
        public bool IsSuspended { get; set; } = false;

        // Season stats
        public int Appearances { get; set; }
        public int Goals { get; set; }
        public int Assists { get; set; }
        public int Saves { get; set; }
        public int PenaltiesSaved { get; set; }
        public int CleanSheets { get; set; }
        public int YellowCards { get; set; }
        public int RedCards { get; set; }
        public double RatingSum { get; set; }

        public int Overall => Attributes.CalculateOverall(Position);
        public double AverageRating => Appearances == 0 ? 6.0 : Math.Round(RatingSum / Appearances, 2);

        public long EstimateMarketValue()
        {
            double ovrFactor = Math.Pow(Math.Max(1, Overall - 40), 2.35) * 4500.0;
            double ageFactor = Age <= 21 ? 1.35 : Age <= 25 ? 1.25 : Age <= 29 ? 1.0 : Age <= 32 ? 0.65 : 0.35;
            double potBonus = 1.0 + Math.Max(0, Potential - Overall) * 0.025;
            return Math.Max(150_000L, (long)Math.Round(ovrFactor * ageFactor * potBonus / 50_000.0) * 50_000L);
        }

        public bool IsAvailable => InjuryWeeks <= 0 && !IsSuspended;
    }
}
