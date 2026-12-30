using System;
using System.Collections.Generic;
using System.Linq;
using FootballCareer.Core.Data;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Simulation
{
    public partial class CareerEngine
    {
        private readonly MatchEngine _matchEngine;
        private readonly Random _rng;

        public CareerEngine(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
            _matchEngine = new MatchEngine(seed);
        }

        public CareerSave StartNewCareer(
            CareerMode mode,
            LeagueDatabase db,
            string clubId,
            string personName,
            Position playerPosition = Position.ST)
        {
            var club = db.Clubs.FirstOrDefault(c => c.Id == clubId) ?? db.Clubs[0];
            var save = new CareerSave
            {
                SaveName = $"{mode} - {personName}",
                Mode = mode,
                PreferredControlMode = CareerControlRules.GetDefaultControlMode(mode),
                ControlledClubId = club.Id,
                ControlledPersonName = personName,
                LeagueName = db.LeagueName,
                Clubs = db.Clubs,
                Fixtures = LeagueScheduler.GenerateDoubleRoundRobin(db.Clubs),
                AvailableManagers = CreateDefaultManagerMarket(),
                AvailableSponsors = CreateDefaultSponsorMarket()
            };

            if (mode == CareerMode.Player || mode == CareerMode.Goalkeeper)
            {
                var actualPos = mode == CareerMode.Goalkeeper ? Position.GK : playerPosition;
                var hero = new Player
                {
                    Id = "hero_player",
                    Name = personName,
                    Age = 18,
                    Nationality = "Egypt",
                    Position = actualPos,
                    Potential = 94,
                    Stamina = 100,
                    Morale = 82,
                    Form = 76,
                    Reputation = 48,
                    WeeklyWage = 8_000,
                    ContractYears = 3,
                    Attributes = actualPos == Position.GK
                        ? new PlayerAttributes
                        {
                            Pace = 45, Shooting = 22, Passing = 56, Dribbling = 40, Defending = 35, Physical = 66,
                            Diving = 72, Handling = 70, Reflexes = 74, Positioning = 69, Kicking = 65
                        }
                        : new PlayerAttributes
                        {
                            Pace = 76, Shooting = 71, Passing = 68, Dribbling = 74, Defending = 40, Physical = 68,
                            Diving = 15, Handling = 15, Reflexes = 15, Positioning = 15, Kicking = 35
                        }
                };
                club.Squad.Add(hero);
                save.ControlledPlayerId = hero.Id;
                save.PersonalFunds = 25_000;
                save.CoachTrust = 65;
                save.SquadRole = SquadRoleStatus.Rotation;
                IssueNextCoachInstruction(save);
                save.NewsFeed.Add($"Welcome! {personName} signs a youth pro contract with {club.Name} ({actualPos}).");
            }
            else if (mode == CareerMode.Manager)
            {
                club.Manager.Name = personName;
                club.Manager.Rating = 72;
                save.PersonalFunds = 100_000;
                InitializeDefaultLineup(club);
                save.NewsFeed.Add($"{personName} appointed head coach of {club.Name}. Target: Top {club.TargetLeaguePosition}.");
            }
            else if (mode == CareerMode.President)
            {
                save.PersonalFunds = 5_000_000;
                InitializeDefaultLineup(club);
                save.NewsFeed.Add($"{personName} elected club president of {club.Name}! Budget: ${club.Budget:N0}.");
            }

            return save;
        }

        /// <summary>
        /// Advances one full matchday round: simulates all fixtures, updates finances, stamina recovery,
        /// injuries, suspensions, and generates career-mode events.
        /// </summary>
        public List<MatchResult> SimulateCurrentRound(CareerSave save)
        {
            var roundFixtures = save.Fixtures.Where(f => f.Round == save.CurrentRound && !f.Played).ToList();
            if (roundFixtures.Count == 0)
            {
                return new List<MatchResult>();
            }

            var clubMap = save.Clubs.ToDictionary(c => c.Id);
            var results = new List<MatchResult>();

            foreach (var fx in roundFixtures)
            {
                var home = clubMap[fx.HomeClubId];
                var away = clubMap[fx.AwayClubId];
                var matchResult = _matchEngine.Simulate(fx, home, away, save.ControlledClubId, save.Difficulty);
                results.Add(matchResult);
                save.MatchHistory.Add(matchResult);

                // Matchday revenue goes to home club
                home.Budget += home.MatchdayRevenue;
            }

            // Weekly economy, recovery & injuries across all clubs
            foreach (var club in save.Clubs)
            {
                club.Budget += club.SponsorIncomePerWeek - club.WeeklyWageBill;
                foreach (var p in club.Squad)
                {
                    if (p.InjuryWeeks > 0) p.InjuryWeeks--;
                    if (p.IsSuspended) p.IsSuspended = false;

                    int recovery = 10 + club.TrainingFacilityLevel * 2;
                    p.Stamina = Math.Min(100, p.Stamina + recovery);
                }
            }

            // Pay personal salary for Player / GK / Manager
            if (save.Mode == CareerMode.Player || save.Mode == CareerMode.Goalkeeper)
            {
                var hero = GetControlledPlayer(save);
                if (hero != null) save.PersonalFunds += hero.WeeklyWage;
            }
            else if (save.Mode == CareerMode.Manager)
            {
                var club = GetControlledClub(save);
                save.PersonalFunds += club.Manager.WeeklySalary;
            }

            MaybeGenerateTransferOffer(save);
            save.CurrentRound++;
            save.LastSavedUtc = DateTime.UtcNow;
            return results;
        }

        public string RunTrainingSession(CareerSave save, TrainingFocus focus)
        {
            var club = GetControlledClub(save);
            int facilityBonus = Math.Max(0, club.TrainingFacilityLevel - 1);

            if (save.Mode == CareerMode.Player || save.Mode == CareerMode.Goalkeeper)
            {
                var hero = GetControlledPlayer(save) ?? throw new InvalidOperationException("Controlled player not found.");
                if (hero.Stamina < 35)
                {
                    hero.Stamina = Math.Min(100, hero.Stamina + 20);
                    return $"{hero.Name} rested instead of heavy training (stamina restored to {hero.Stamina}).";
                }

                ApplyTrainingBoost(hero, focus, facilityBonus);
                hero.Stamina = Math.Max(25, hero.Stamina - 10);
                save.TrainingStreak++;
                save.CoachTrust = Math.Min(100, save.CoachTrust + 3);
                UpdateSquadRoleFromTrust(save);
                var msg = $"{hero.Name} completed {focus} training (Streak: {save.TrainingStreak}, Coach Trust: {save.CoachTrust}). Overall is now {hero.Overall} (Stamina {hero.Stamina}).";
                save.NewsFeed.Add(msg);
                return msg;
            }

            // Manager / President squad-wide training
            foreach (var p in club.Squad.Where(x => x.IsAvailable && x.Age <= 28))
            {
                if (_rng.NextDouble() < 0.45)
                {
                    ApplyTrainingBoost(p, focus, facilityBonus);
                }
            }
            var squadMsg = $"{club.Name} finished team {focus} training (Facility Lv.{club.TrainingFacilityLevel}).";
            save.NewsFeed.Add(squadMsg);
            return squadMsg;
        }

        public void SetClubTactics(CareerSave save, TacticalStyle tactics)
        {
            var club = GetControlledClub(save);
            club.Tactics = tactics;
            save.NewsFeed.Add($"{club.Name} switched tactical style to {tactics}.");
        }

        public (bool ok, string message) UpgradeStadium(CareerSave save)
        {
            var club = GetControlledClub(save);
            if (club.StadiumLevel >= 5) return (false, "Stadium is already at maximum level (5).");
            long cost = 4_000_000L * club.StadiumLevel;
            if (club.Budget < cost) return (false, $"Not enough budget. Required: ${cost:N0}.");

            club.Budget -= cost;
            club.StadiumLevel++;
            club.FanMood = Math.Min(100, club.FanMood + 8);
            var msg = $"Upgraded {club.StadiumName} to Level {club.StadiumLevel}! Matchday revenue is now ${club.MatchdayRevenue:N0}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) UpgradeTrainingFacility(CareerSave save)
        {
            var club = GetControlledClub(save);
            if (club.TrainingFacilityLevel >= 5) return (false, "Training facility is already at max level (5).");
            long cost = 2_500_000L * club.TrainingFacilityLevel;
            if (club.Budget < cost) return (false, $"Not enough budget. Required: ${cost:N0}.");

            club.Budget -= cost;
            club.TrainingFacilityLevel++;
            var msg = $"Upgraded training complex to Level {club.TrainingFacilityLevel}. Better recovery & player growth!";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) SignSponsorDeal(CareerSave save, SponsorDeal deal)
        {
            var club = GetControlledClub(save);
            if (club.Reputation < deal.RequiredReputation)
                return (false, $"{deal.SponsorName} requires club reputation >= {deal.RequiredReputation}.");

            club.Budget += deal.SigningBonus;
            club.SponsorIncomePerWeek = Math.Max(club.SponsorIncomePerWeek, deal.WeeklyIncome);
            var msg = $"Signed {deal.SponsorName}! Bonus: ${deal.SigningBonus:N0}, Weekly: ${club.SponsorIncomePerWeek:N0}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) ExecuteTransfer(CareerSave save, string fromClubId, string toClubId, string playerId, long fee)
        {
            var fromClub = save.Clubs.FirstOrDefault(c => c.Id == fromClubId);
            var toClub = save.Clubs.FirstOrDefault(c => c.Id == toClubId);
            if (fromClub == null || toClub == null) return (false, "Invalid club.");

            var player = fromClub.Squad.FirstOrDefault(p => p.Id == playerId);
            if (player == null) return (false, "Player not found in source club.");
            if (toClub.Budget < fee) return (false, $"{toClub.Name} cannot afford ${fee:N0}.");

            toClub.Budget -= fee;
            fromClub.Budget += fee;
            fromClub.Squad.Remove(player);
            toClub.Squad.Add(player);
            player.ContractYears = 3;

            if (save.ControlledPlayerId == player.Id)
            {
                save.ControlledClubId = toClub.Id;
            }

            var msg = $"TRANSFER: {player.Name} ({player.Position}, OVR {player.Overall}) moved from {fromClub.Name} to {toClub.Name} for ${fee:N0}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public void AdvanceToNextSeason(CareerSave save)
        {
            save.Season++;
            save.CurrentRound = 1;
            save.Fixtures = LeagueScheduler.GenerateDoubleRoundRobin(save.Clubs);

            foreach (var club in save.Clubs)
            {
                foreach (var p in club.Squad)
                {
                    p.Age++;
                    p.ContractYears = Math.Max(0, p.ContractYears - 1);
                    p.Appearances = 0;
                    p.Goals = 0;
                    p.Assists = 0;
                    p.Saves = 0;
                    p.PenaltiesSaved = 0;
                    p.CleanSheets = 0;
                    p.YellowCards = 0;
                    p.RedCards = 0;
                    p.RatingSum = 0;
                    p.InjuryWeeks = 0;
                    p.IsSuspended = false;
                    p.Stamina = 100;

                    // Natural aging curve
                    if (p.Age >= 31)
                    {
                        p.Attributes.Pace = PlayerAttributes.Clamp(p.Attributes.Pace - 1);
                        p.Attributes.Physical = PlayerAttributes.Clamp(p.Attributes.Physical - 1);
                    }
                    else if (p.Age <= 22 && p.Overall < p.Potential)
                    {
                        ApplyTrainingBoost(p, p.Position == Position.GK ? TrainingFocus.GoalkeepingReflexes : TrainingFocus.Balanced, 0);
                    }
                }
            }
            save.NewsFeed.Add($"=== Season {save.Season} kickoff! ===");
        }

        public Club GetControlledClub(CareerSave save) =>
            save.Clubs.First(c => c.Id == save.ControlledClubId);

        public Player? GetControlledPlayer(CareerSave save) =>
            save.ControlledPlayerId == null
                ? null
                : save.Clubs.SelectMany(c => c.Squad).FirstOrDefault(p => p.Id == save.ControlledPlayerId);

        public List<StandingsRow> GetStandings(CareerSave save) =>
            LeagueScheduler.ComputeStandings(save.Clubs, save.Fixtures);

        private void ApplyTrainingBoost(Player p, TrainingFocus focus, int facilityBonus)
        {
            if (p.Overall >= p.Potential && p.Age >= 25) return;
            int gain = 1 + (_rng.NextDouble() < 0.25 + facilityBonus * 0.12 ? 1 : 0);

            switch (focus)
            {
                case TrainingFocus.Attacking:
                    p.Attributes.Shooting = PlayerAttributes.Clamp(p.Attributes.Shooting + gain);
                    p.Attributes.Dribbling = PlayerAttributes.Clamp(p.Attributes.Dribbling + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.Defending:
                    p.Attributes.Defending = PlayerAttributes.Clamp(p.Attributes.Defending + gain);
                    p.Attributes.Physical = PlayerAttributes.Clamp(p.Attributes.Physical + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.Physical:
                    p.Attributes.Pace = PlayerAttributes.Clamp(p.Attributes.Pace + (_rng.Next(2) == 0 ? 1 : 0));
                    p.Attributes.Physical = PlayerAttributes.Clamp(p.Attributes.Physical + gain);
                    break;
                case TrainingFocus.Passing:
                    p.Attributes.Passing = PlayerAttributes.Clamp(p.Attributes.Passing + gain);
                    p.Attributes.Dribbling = PlayerAttributes.Clamp(p.Attributes.Dribbling + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.GoalkeepingReflexes:
                    p.Attributes.Reflexes = PlayerAttributes.Clamp(p.Attributes.Reflexes + gain);
                    p.Attributes.Diving = PlayerAttributes.Clamp(p.Attributes.Diving + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.GoalkeepingPositioning:
                    p.Attributes.Positioning = PlayerAttributes.Clamp(p.Attributes.Positioning + gain);
                    p.Attributes.Handling = PlayerAttributes.Clamp(p.Attributes.Handling + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.GoalkeepingDistribution:
                    p.Attributes.Kicking = PlayerAttributes.Clamp(p.Attributes.Kicking + gain);
                    p.Attributes.Passing = PlayerAttributes.Clamp(p.Attributes.Passing + (_rng.Next(2) == 0 ? 1 : 0));
                    break;
                case TrainingFocus.Balanced:
                default:
                    if (p.Position == Position.GK)
                    {
                        p.Attributes.Reflexes = PlayerAttributes.Clamp(p.Attributes.Reflexes + (_rng.Next(2) == 0 ? 1 : 0));
                        p.Attributes.Positioning = PlayerAttributes.Clamp(p.Attributes.Positioning + (_rng.Next(2) == 0 ? 1 : 0));
                    }
                    else
                    {
                        p.Attributes.Passing = PlayerAttributes.Clamp(p.Attributes.Passing + (_rng.Next(2) == 0 ? 1 : 0));
                        p.Attributes.Dribbling = PlayerAttributes.Clamp(p.Attributes.Dribbling + (_rng.Next(2) == 0 ? 1 : 0));
                        p.Attributes.Shooting = PlayerAttributes.Clamp(p.Attributes.Shooting + (_rng.Next(2) == 0 ? 1 : 0));
                    }
                    break;
            }
        }

        private void MaybeGenerateTransferOffer(CareerSave save)
        {
            if (save.Mode != CareerMode.Player && save.Mode != CareerMode.Goalkeeper) return;
            if (save.CurrentRound < 4 || _rng.NextDouble() > 0.25) return;

            var hero = GetControlledPlayer(save);
            if (hero == null || hero.AverageRating < 6.8) return;

            var rivals = save.Clubs.Where(c => c.Id != save.ControlledClubId).ToList();
            if (rivals.Count == 0) return;

            var bidder = rivals[_rng.Next(rivals.Count)];
            long value = hero.EstimateMarketValue();
            if (bidder.Budget < value) return;

            var offer = new TransferOffer
            {
                Id = $"off_{save.CurrentRound}_{bidder.ShortCode}",
                PlayerId = hero.Id,
                PlayerName = hero.Name,
                FromClubId = save.ControlledClubId,
                ToClubId = bidder.Id,
                TransferFee = value,
                ProposedWeeklyWage = (long)Math.Round(hero.WeeklyWage * 1.25),
                ContractYears = 3,
                Status = OfferStatus.Pending
            };
            save.TransferOffers.Add(offer);
            save.NewsFeed.Add($"TRANSFER BID: {bidder.Name} offered ${offer.TransferFee:N0} for {hero.Name} (${offer.ProposedWeeklyWage:N0}/wk).");
        }
    }
}
