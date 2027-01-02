using System;
using System.Collections.Generic;
using System.Linq;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Simulation
{
    public class MatchEngine
    {
        private readonly Random _rng;

        public MatchEngine(int? seed = null)
        {
            _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        }

        public MatchResult Simulate(Fixture fixture, Club home, Club away, string? controlledClubId = null, DifficultyLevel difficulty = DifficultyLevel.SemiPro)
        {
            var result = new MatchResult
            {
                FixtureId = fixture.Id,
                Round = fixture.Round,
                HomeClubId = home.Id,
                AwayClubId = away.Id
            };

            var diffProfile = DifficultyProfile.ForLevel(difficulty);

            // Home advantage + manager + tactics + difficulty offset for AI opponent
            double homeAtk = home.CalculateLineStrength(Position.ST, Position.LW, Position.RW, Position.CAM) + 2.5;
            double homeMid = home.CalculateLineStrength(Position.CM, Position.CDM, Position.CAM) + 2.0;
            double homeDef = home.CalculateLineStrength(Position.CB, Position.LB, Position.RB, Position.CDM) + 2.0;

            double awayAtk = away.CalculateLineStrength(Position.ST, Position.LW, Position.RW, Position.CAM);
            double awayMid = away.CalculateLineStrength(Position.CM, Position.CDM, Position.CAM);
            double awayDef = away.CalculateLineStrength(Position.CB, Position.LB, Position.RB, Position.CDM);

            if (!string.IsNullOrEmpty(controlledClubId))
            {
                if (home.Id == controlledClubId)
                {
                    awayAtk += diffProfile.SimulationStrengthOffset;
                    awayMid += diffProfile.SimulationStrengthOffset;
                    awayDef += diffProfile.SimulationStrengthOffset;
                }
                else if (away.Id == controlledClubId)
                {
                    homeAtk += diffProfile.SimulationStrengthOffset;
                    homeMid += diffProfile.SimulationStrengthOffset;
                    homeDef += diffProfile.SimulationStrengthOffset;
                }
            }

            ApplyTacticalModifiers(home.Tactics, ref homeAtk, ref homeMid, ref homeDef);
            ApplyTacticalModifiers(away.Tactics, ref awayAtk, ref awayMid, ref awayDef);

            homeMid += (home.Manager.Rating - 65) * 0.10;
            awayMid += (away.Manager.Rating - 65) * 0.10;

            var homeGk = home.GetStartingGoalkeeper();
            var awayGk = away.GetStartingGoalkeeper();

            double possessionRatio = 0.50 + Math.Clamp((homeMid - awayMid) * 0.012, -0.22, 0.22);
            result.HomePossession = (int)Math.Round(possessionRatio * 100);
            result.AwayPossession = 100 - result.HomePossession;

            var perfMap = new Dictionary<string, MatchPlayerPerformance>();
            void RegisterXI(Club club, Player gk)
            {
                var xi = GetStartingOutfield(club).Append(gk).Distinct();
                foreach (var p in xi)
                {
                    perfMap[p.Id] = new MatchPlayerPerformance
                    {
                        PlayerId = p.Id,
                        PlayerName = p.Name,
                        ClubId = club.Id,
                        Position = p.Position,
                        Rating = 6.2
                    };
                }
            }

            RegisterXI(home, homeGk);
            RegisterXI(away, awayGk);

            result.Highlights.Add(new MatchHighlight
            {
                Minute = 1,
                EventType = MatchEventType.Kickoff,
                ClubId = home.Id,
                Description = $"Kickoff at {home.StadiumName}: {home.Name} vs {away.Name}."
            });

            // Simulate 90 minutes in 3-minute tactical slices (30 slices)
            for (int minute = 3; minute <= 90; minute += 3)
            {
                bool homeAttacks = _rng.NextDouble() < possessionRatio;
                var atkClub = homeAttacks ? home : away;
                var defClub = homeAttacks ? away : home;
                var defGk = homeAttacks ? awayGk : homeGk;
                double atkPower = homeAttacks ? homeAtk : awayAtk;
                double defPower = homeAttacks ? awayDef : homeDef;

                double chanceProb = 0.26 + Math.Clamp((atkPower - defPower) * 0.008, -0.10, 0.16);
                if (_rng.NextDouble() < chanceProb)
                {
                    ResolveAttack(minute, homeAttacks, atkClub, defClub, defGk, atkPower, defPower, result, perfMap);
                }
                else if (_rng.NextDouble() < 0.07)
                {
                    ResolveDisciplineOrInjury(minute, defClub, result, perfMap);
                }
            }

            result.Highlights.Add(new MatchHighlight
            {
                Minute = 90,
                EventType = MatchEventType.FullTime,
                ClubId = home.Id,
                Description = $"Full time: {home.Name} {result.HomeGoals} - {result.AwayGoals} {away.Name}."
            });

            result.HomeXg = Math.Round(result.HomeXg, 2);
            result.AwayXg = Math.Round(result.AwayXg, 2);

            // Finalize ratings (clean sheet & win/loss adjustments)
            ApplyTeamResultToRatings(home, away, result, homeGk, awayGk, perfMap);
            result.PlayerPerformances = perfMap.Values.ToList();

            // Persist stats to fixture & player season records
            fixture.Played = true;
            fixture.HomeGoals = result.HomeGoals;
            fixture.AwayGoals = result.AwayGoals;

            ApplyMatchToSquads(home, away, result);
            return result;
        }

        private void ResolveAttack(
            int minute,
            bool homeAttacks,
            Club atkClub,
            Club defClub,
            Player defGk,
            double atkPower,
            double defPower,
            MatchResult result,
            Dictionary<string, MatchPlayerPerformance> perfMap)
        {
            var shooter = PickShooter(atkClub);
            var assister = PickAssister(atkClub, shooter.Id);

            // Small chance of a penalty awarded
            if (_rng.NextDouble() < 0.055)
            {
                if (homeAttacks) { result.HomeShots++; result.HomeShotsOnTarget++; result.HomeXg += 0.78; }
                else { result.AwayShots++; result.AwayShotsOnTarget++; result.AwayXg += 0.78; }

                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.PenaltyAwarded,
                    ClubId = atkClub.Id,
                    PrimaryPlayerId = shooter.Id,
                    Description = $"{minute}' Penalty awarded to {atkClub.Name}! {shooter.Name} steps up."
                });

                double gkPenSkill = (defGk.Attributes.Reflexes * 0.45 + defGk.Attributes.Positioning * 0.35 + defGk.Attributes.Diving * 0.20);
                double saveProb = Math.Clamp(0.16 + (gkPenSkill - shooter.Attributes.Shooting) * 0.0045, 0.10, 0.42);

                if (_rng.NextDouble() < saveProb)
                {
                    if (homeAttacks) result.AwaySaves++; else result.HomeSaves++;
                    if (perfMap.TryGetValue(defGk.Id, out var gkPerf))
                    {
                        gkPerf.Saves++;
                        gkPerf.PenaltiesSaved++;
                        gkPerf.Rating += 1.4;
                    }
                    if (perfMap.TryGetValue(shooter.Id, out var sPerf)) sPerf.Rating -= 0.6;

                    result.Highlights.Add(new MatchHighlight
                    {
                        Minute = minute,
                        EventType = MatchEventType.PenaltySaved,
                        ClubId = defClub.Id,
                        PrimaryPlayerId = defGk.Id,
                        SecondaryPlayerId = shooter.Id,
                        Description = $"{minute}' INCREDIBLE! {defGk.Name} saves {shooter.Name}'s penalty!"
                    });
                }
                else
                {
                    if (homeAttacks) result.HomeGoals++; else result.AwayGoals++;
                    if (perfMap.TryGetValue(shooter.Id, out var sPerf))
                    {
                        sPerf.Goals++;
                        sPerf.Rating += 1.0;
                    }
                    if (perfMap.TryGetValue(defGk.Id, out var gkPerf)) gkPerf.Rating -= 0.3;

                    result.Highlights.Add(new MatchHighlight
                    {
                        Minute = minute,
                        EventType = MatchEventType.PenaltyScored,
                        ClubId = atkClub.Id,
                        PrimaryPlayerId = shooter.Id,
                        Description = $"{minute}' GOAL! {shooter.Name} buries the penalty for {atkClub.Name}."
                    });
                }
                return;
            }

            if (homeAttacks) result.HomeShots++; else result.AwayShots++;
            double xg = Math.Clamp(0.06 + _rng.NextDouble() * 0.20 + (atkPower - defPower) * 0.0025, 0.03, 0.45);
            if (homeAttacks) result.HomeXg += xg; else result.AwayXg += xg;

            double onTargetProb = Math.Clamp(0.36 + (shooter.Attributes.Shooting - 60) * 0.005, 0.22, 0.65);
            if (_rng.NextDouble() > onTargetProb)
            {
                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = xg >= 0.22 ? MatchEventType.BigChanceMissed : MatchEventType.ShotOffTarget,
                    ClubId = atkClub.Id,
                    PrimaryPlayerId = shooter.Id,
                    Description = xg >= 0.22
                        ? $"{minute}' Big chance missed by {shooter.Name} ({atkClub.Name})!"
                        : $"{minute}' {shooter.Name} fires wide."
                });
                return;
            }

            if (homeAttacks) result.HomeShotsOnTarget++; else result.AwayShotsOnTarget++;

            double gkSaveRating = defGk.Overall + (defGk.Form - 70) * 0.15;
            double goalProb = Math.Clamp(xg * 1.45 + (shooter.Attributes.Shooting - gkSaveRating) * 0.006, 0.08, 0.62);

            if (_rng.NextDouble() < goalProb)
            {
                if (homeAttacks) result.HomeGoals++; else result.AwayGoals++;

                if (perfMap.TryGetValue(shooter.Id, out var sPerf))
                {
                    sPerf.Goals++;
                    sPerf.Rating += 1.1;
                }
                if (assister != null && perfMap.TryGetValue(assister.Id, out var aPerf))
                {
                    aPerf.Assists++;
                    aPerf.Rating += 0.65;
                }
                if (perfMap.TryGetValue(defGk.Id, out var gkPerf)) gkPerf.Rating -= 0.35;

                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.Goal,
                    ClubId = atkClub.Id,
                    PrimaryPlayerId = shooter.Id,
                    SecondaryPlayerId = assister?.Id,
                    Description = assister != null
                        ? $"{minute}' GOAL! {shooter.Name} scores for {atkClub.Name} (assist: {assister.Name})."
                        : $"{minute}' GOAL! {shooter.Name} finds the net for {atkClub.Name}!"
                });
            }
            else
            {
                if (homeAttacks) result.AwaySaves++; else result.HomeSaves++;
                if (perfMap.TryGetValue(defGk.Id, out var gkPerf))
                {
                    gkPerf.Saves++;
                    gkPerf.Rating += 0.35;
                }
                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.GoalkeeperSave,
                    ClubId = defClub.Id,
                    PrimaryPlayerId = defGk.Id,
                    SecondaryPlayerId = shooter.Id,
                    Description = $"{minute}' Great save by {defGk.Name} to deny {shooter.Name}!"
                });
            }
        }

        private void ResolveDisciplineOrInjury(
            int minute,
            Club club,
            MatchResult result,
            Dictionary<string, MatchPlayerPerformance> perfMap)
        {
            var available = club.Squad.Where(p => p.IsAvailable && p.Position != Position.GK).ToList();
            if (available.Count == 0) return;
            var player = available[_rng.Next(available.Count)];

            double roll = _rng.NextDouble();
            if (roll < 0.08)
            {
                player.InjuryWeeks = _rng.Next(1, 5);
                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.Injury,
                    ClubId = club.Id,
                    PrimaryPlayerId = player.Id,
                    Description = $"{minute}' Injury blow: {player.Name} ({club.Name}) is forced off ({player.InjuryWeeks}w)."
                });
            }
            else if (roll < 0.16)
            {
                if (perfMap.TryGetValue(player.Id, out var pPerf))
                {
                    pPerf.RedCards++;
                    pPerf.Rating -= 1.5;
                }
                player.IsSuspended = true;
                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.RedCard,
                    ClubId = club.Id,
                    PrimaryPlayerId = player.Id,
                    Description = $"{minute}' RED CARD! {player.Name} ({club.Name}) is sent off!"
                });
            }
            else
            {
                if (perfMap.TryGetValue(player.Id, out var pPerf))
                {
                    pPerf.YellowCards++;
                    pPerf.Rating -= 0.15;
                }
                result.Highlights.Add(new MatchHighlight
                {
                    Minute = minute,
                    EventType = MatchEventType.YellowCard,
                    ClubId = club.Id,
                    PrimaryPlayerId = player.Id,
                    Description = $"{minute}' Yellow card for {player.Name} ({club.Name})."
                });
            }
        }

        private void ApplyTeamResultToRatings(
            Club home, Club away, MatchResult result,
            Player homeGk, Player awayGk,
            Dictionary<string, MatchPlayerPerformance> perfMap)
        {
            double homeBonus = result.HomeGoals > result.AwayGoals ? 0.45 : result.HomeGoals == result.AwayGoals ? 0.10 : -0.35;
            double awayBonus = result.AwayGoals > result.HomeGoals ? 0.45 : result.HomeGoals == result.AwayGoals ? 0.10 : -0.35;

            if (result.AwayGoals == 0 && perfMap.TryGetValue(homeGk.Id, out var hGkPerf)) hGkPerf.Rating += 0.85;
            if (result.HomeGoals == 0 && perfMap.TryGetValue(awayGk.Id, out var aGkPerf)) aGkPerf.Rating += 0.85;

            foreach (var perf in perfMap.Values)
            {
                double teamBonus = perf.ClubId == home.Id ? homeBonus : awayBonus;
                double noise = (_rng.NextDouble() - 0.5) * 0.5;
                perf.Rating = Math.Round(Math.Clamp(perf.Rating + teamBonus + noise, 4.0, 10.0), 1);
            }
        }

        private void ApplyMatchToSquads(Club home, Club away, MatchResult result)
        {
            var players = home.Squad.Concat(away.Squad).ToDictionary(p => p.Id);
            foreach (var perf in result.PlayerPerformances)
            {
                if (!players.TryGetValue(perf.PlayerId, out var p)) continue;

                p.Appearances++;
                p.Goals += perf.Goals;
                p.Assists += perf.Assists;
                p.Saves += perf.Saves;
                p.PenaltiesSaved += perf.PenaltiesSaved;
                p.YellowCards += perf.YellowCards;
                p.RedCards += perf.RedCards;
                p.RatingSum += perf.Rating;

                if (p.Position == Position.GK)
                {
                    bool cleanSheet = (perf.ClubId == home.Id && result.AwayGoals == 0) ||
                                      (perf.ClubId == away.Id && result.HomeGoals == 0);
                    if (cleanSheet) p.CleanSheets++;
                }

                // Stamina drain, form & morale updates
                int drain = p.Position == Position.GK ? 6 : _rng.Next(12, 20);
                p.Stamina = Math.Max(30, p.Stamina - drain);
                p.Form = Math.Clamp(p.Form + (int)Math.Round((perf.Rating - 6.5) * 5.0), 30, 99);
                p.Morale = Math.Clamp(p.Morale + (int)Math.Round((perf.Rating - 6.4) * 3.0), 25, 99);
            }

            UpdateClubMood(home, result.HomeGoals, result.AwayGoals);
            UpdateClubMood(away, result.AwayGoals, result.HomeGoals);
        }

        private static void UpdateClubMood(Club club, int scored, int conceded)
        {
            if (scored > conceded)
            {
                club.FanMood = Math.Min(100, club.FanMood + 4);
                club.BoardConfidence = Math.Min(100, club.BoardConfidence + 3);
            }
            else if (scored < conceded)
            {
                club.FanMood = Math.Max(15, club.FanMood - 4);
                club.BoardConfidence = Math.Max(15, club.BoardConfidence - 3);
            }
            else
            {
                club.FanMood = Math.Clamp(club.FanMood + (club.Reputation >= 75 ? -1 : 1), 15, 100);
            }
        }

        private static void ApplyTacticalModifiers(TacticalStyle style, ref double atk, ref double mid, ref double def)
        {
            switch (style)
            {
                case TacticalStyle.Possession:
                    mid += 3.5; atk += 1.0; def -= 0.5; break;
                case TacticalStyle.CounterAttack:
                    atk += 2.5; mid -= 2.0; def += 2.0; break;
                case TacticalStyle.HighPress:
                    atk += 3.0; mid += 2.0; def -= 3.0; break;
                case TacticalStyle.ParkTheBus:
                    atk -= 3.5; mid -= 1.0; def += 4.5; break;
                case TacticalStyle.Balanced:
                default:
                    break;
            }
        }

        private IEnumerable<Player> GetStartingOutfield(Club club)
        {
            return club.Squad
                .Where(p => p.Position != Position.GK && p.IsAvailable)
                .OrderByDescending(p => p.Overall + p.Stamina * 0.1)
                .Take(10);
        }

        private Player PickShooter(Club club)
        {
            var candidates = GetStartingOutfield(club).ToList();
            if (candidates.Count == 0) return club.Squad.First();

            double Weight(Player p) => p.Position switch
            {
                Position.ST => 5.0,
                Position.LW or Position.RW => 3.5,
                Position.CAM => 3.0,
                Position.CM => 1.6,
                Position.CDM => 0.9,
                Position.LB or Position.RB => 0.8,
                _ => 0.6
            };

            return WeightedPick(candidates, Weight);
        }

        private Player? PickAssister(Club club, string shooterId)
        {
            if (_rng.NextDouble() < 0.22) return null; // unassisted goal/chance
            var candidates = GetStartingOutfield(club).Where(p => p.Id != shooterId).ToList();
            if (candidates.Count == 0) return null;

            double Weight(Player p) => p.Position switch
            {
                Position.CAM => 4.2,
                Position.LW or Position.RW => 3.8,
                Position.CM => 3.2,
                Position.LB or Position.RB => 2.2,
                Position.ST => 1.8,
                Position.CDM => 1.4,
                _ => 0.6
            };

            return WeightedPick(candidates, Weight);
        }

        private Player WeightedPick(List<Player> players, Func<Player, double> weightFn)
        {
            double total = players.Sum(weightFn);
            double roll = _rng.NextDouble() * total;
            double acc = 0;
            foreach (var p in players)
            {
                acc += weightFn(p);
                if (roll <= acc) return p;
            }
            return players[players.Count - 1];
        }
    }
}
