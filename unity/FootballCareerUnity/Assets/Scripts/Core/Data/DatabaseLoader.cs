using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Data
{
    public class LeagueDatabase
    {
        public string LeagueName { get; set; } = "Mediterranean Premier League";
        public int Version { get; set; } = 1;
        public List<Club> Clubs { get; set; } = new List<Club>();
    }

    public static class DatabaseLoader
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public static LeagueDatabase LoadFromFile(string path)
        {
            var json = File.ReadAllText(path);
            return LoadFromJson(json);
        }

        public static LeagueDatabase LoadFromJson(string json)
        {
            var db = JsonSerializer.Deserialize<LeagueDatabase>(json, JsonOptions);
            if (db == null || db.Clubs.Count < 2)
            {
                throw new InvalidDataException("League database must contain at least 2 clubs.");
            }
            return db;
        }

        public static void SaveToFile(LeagueDatabase db, string path)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, JsonSerializer.Serialize(db, JsonOptions));
        }

        /// <summary>
        /// Generates a 100% fictional, copyright-safe starter league for instant offline testing or fallback.
        /// </summary>
        public static LeagueDatabase CreateDefaultFictionalLeague(int seed = 42)
        {
            var rng = new Random(seed);
            var clubSpecs = new (string id, string name, string code, string city, string color, string stadium, int rep, long budget, int target)[]
            {
                ("cairo_pharaohs", "Cairo Sun FC", "CSN", "Cairo", "#C62828", "Nile Crown Arena", 80, 35_000_000, 1),
                ("alex_harbor", "Alexandria Harbor SC", "AHB", "Alexandria", "#1565C0", "Lighthouse Park", 76, 26_000_000, 2),
                ("giza_obelisks", "Giza Pyramids Utd", "GPU", "Giza", "#2E7D32", "Golden Horizon Stadium", 74, 24_000_000, 3),
                ("delta_knights", "Delta Knights", "DLK", "Mansoura", "#6A1B9A", "Green Valley Ground", 70, 16_000_000, 4),
                ("canal_anchors", "Canal Anchors", "CNA", "Ismailia", "#F9A825", "Suez Breeze Stadium", 68, 13_000_000, 5),
                ("luxor_eagles", "Luxor Eagles", "LXE", "Luxor", "#00838F", "Temple View Arena", 66, 11_000_000, 6),
                ("coastal_waves", "Red Sea Waves", "RSW", "Hurghada", "#EF6C00", "Coral Bay Park", 64, 9_500_000, 7),
                ("oasis_lions", "Oasis Lions", "OSL", "Siwa", "#455A64", "Palm Citadel", 62, 8_000_000, 8),
            };

            var firstNames = new[]
            {
                "Karim", "Omar", "Youssef", "Tarek", "Ziad", "Hassan", "Rami", "Fares",
                "Amr", "Adel", "Mina", "Saif", "Marwan", "Kareem", "Nader", "Bassam",
                "Mostafa", "Hany", "Sherif", "Ayman", "Mahmoud", "Walid", "Eyad", "Gamal"
            };
            var lastNames = new[]
            {
                "Mansour", "Soliman", "Hegazi", "Kamel", "Fawzy", "Gaber", "Nasser", "Shaker",
                "Sami", "Hamdy", "Farouk", "Zaki", "Badr", "Amer", "Salama", "Dawoud",
                "Radi", "Morsi", "Shawky", "Ezzat", "Sabry", "Lutfi", "Awad", "Hatem"
            };

            var positions = new[]
            {
                Position.GK, Position.GK,
                Position.CB, Position.CB, Position.CB,
                Position.LB, Position.RB,
                Position.CDM, Position.CM, Position.CM, Position.CAM,
                Position.LW, Position.RW,
                Position.ST, Position.ST, Position.ST
            };

            var styles = Enum.GetValues(typeof(TacticalStyle));
            var db = new LeagueDatabase { LeagueName = "Mediterranean Premier League", Version = 1 };

            foreach (var spec in clubSpecs)
            {
                var club = new Club
                {
                    Id = spec.id,
                    Name = spec.name,
                    ShortCode = spec.code,
                    City = spec.city,
                    PrimaryColorHex = spec.color,
                    StadiumName = spec.stadium,
                    Reputation = spec.rep,
                    FanMood = rng.Next(62, 85),
                    BoardConfidence = rng.Next(65, 82),
                    Budget = spec.budget,
                    StadiumLevel = Math.Max(1, (spec.rep - 50) / 8),
                    TrainingFacilityLevel = Math.Max(1, (spec.rep - 52) / 8),
                    YouthAcademyLevel = Math.Max(1, (spec.rep - 54) / 8),
                    SponsorIncomePerWeek = 120_000L + spec.rep * 3_500L,
                    TargetLeaguePosition = spec.target,
                    Tactics = (TacticalStyle)(styles.GetValue(rng.Next(styles.Length)) ?? TacticalStyle.Balanced),
                    Manager = new ManagerProfile
                    {
                        Id = $"mgr_{spec.id}",
                        Name = $"{firstNames[rng.Next(firstNames.Length)]} {lastNames[rng.Next(lastNames.Length)]}",
                        Rating = Math.Max(55, spec.rep - rng.Next(2, 10)),
                        Motivation = rng.Next(60, 88),
                        PreferredStyle = (TacticalStyle)(styles.GetValue(rng.Next(styles.Length)) ?? TacticalStyle.Balanced),
                        WeeklySalary = 12_000L + spec.rep * 350L
                    }
                };

                for (int i = 0; i < positions.Length; i++)
                {
                    var pos = positions[i];
                    int age = pos == Position.GK ? rng.Next(20, 34) : rng.Next(18, 32);
                    int baseRating = spec.rep - rng.Next(0, 12);
                    int potential = Math.Min(96, baseRating + (age <= 22 ? rng.Next(6, 16) : rng.Next(0, 6)));

                    var attrs = BuildAttributesForPosition(pos, baseRating, rng);
                    var player = new Player
                    {
                        Id = $"{spec.code.ToLowerInvariant()}_p{i + 1:D2}",
                        Name = $"{firstNames[rng.Next(firstNames.Length)]} {lastNames[rng.Next(lastNames.Length)]}",
                        Age = age,
                        Nationality = "Egypt",
                        Position = pos,
                        Potential = potential,
                        Attributes = attrs,
                        Stamina = rng.Next(88, 100),
                        Morale = rng.Next(68, 86),
                        Form = rng.Next(62, 82),
                        Reputation = Math.Max(35, baseRating - rng.Next(5, 18)),
                        ContractYears = rng.Next(1, 5),
                        WeeklyWage = Math.Max(5_000L, (long)Math.Pow(Math.Max(1, baseRating - 45), 1.8) * 180L)
                    };
                    club.Squad.Add(player);
                }

                db.Clubs.Add(club);
            }

            return db;
        }

        private static PlayerAttributes BuildAttributesForPosition(Position pos, int target, Random rng)
        {
            int V(int delta = 0) => PlayerAttributes.Clamp(target + delta + rng.Next(-6, 7));

            if (pos == Position.GK)
            {
                return new PlayerAttributes
                {
                    Pace = V(-25),
                    Shooting = V(-40),
                    Passing = V(-18),
                    Dribbling = V(-28),
                    Defending = V(-25),
                    Physical = V(-8),
                    Diving = V(2),
                    Handling = V(0),
                    Reflexes = V(3),
                    Positioning = V(1),
                    Kicking = V(-4)
                };
            }

            return pos switch
            {
                Position.CB => new PlayerAttributes { Pace = V(-6), Shooting = V(-22), Passing = V(-8), Dribbling = V(-16), Defending = V(5), Physical = V(5) },
                Position.LB or Position.RB => new PlayerAttributes { Pace = V(4), Shooting = V(-14), Passing = V(-2), Dribbling = V(-4), Defending = V(2), Physical = V(0) },
                Position.CDM => new PlayerAttributes { Pace = V(-5), Shooting = V(-12), Passing = V(2), Dribbling = V(-6), Defending = V(4), Physical = V(4) },
                Position.CM => new PlayerAttributes { Pace = V(-2), Shooting = V(-5), Passing = V(5), Dribbling = V(2), Defending = V(-4), Physical = V(-2) },
                Position.CAM => new PlayerAttributes { Pace = V(1), Shooting = V(1), Passing = V(5), Dribbling = V(5), Defending = V(-22), Physical = V(-8) },
                Position.LW or Position.RW => new PlayerAttributes { Pace = V(6), Shooting = V(0), Passing = V(-1), Dribbling = V(5), Defending = V(-28), Physical = V(-10) },
                Position.ST => new PlayerAttributes { Pace = V(3), Shooting = V(6), Passing = V(-8), Dribbling = V(1), Defending = V(-32), Physical = V(1) },
                _ => new PlayerAttributes { Pace = V(), Shooting = V(), Passing = V(), Dribbling = V(), Defending = V(), Physical = V() }
            };
        }
    }
}
