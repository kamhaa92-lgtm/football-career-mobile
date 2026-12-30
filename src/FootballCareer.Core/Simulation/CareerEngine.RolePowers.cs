using System;
using System.Collections.Generic;
using System.Linq;
using FootballCareer.Core.Models;

namespace FootballCareer.Core.Simulation
{
    public partial class CareerEngine
    {
        // ============================================================
        // 1. MATCH CONTROL MODE (ALL 4 CAREERS)
        // ============================================================

        public (bool ok, string message) SetMatchControlMode(CareerSave save, MatchControlMode controlMode)
        {
            if (!CareerControlRules.IsControlModeAllowed(save.Mode, controlMode))
            {
                var allowed = string.Join(", ", CareerControlRules.GetAllowedControlModes(save.Mode));
                return (false, $"Control mode '{controlMode}' is not allowed in {save.Mode} career. Allowed: {allowed}.");
            }

            save.PreferredControlMode = controlMode;
            var msg = $"Match control mode switched to {controlMode}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public void SetDifficultyLevel(CareerSave save, DifficultyLevel level)
        {
            save.Difficulty = level;
            var profile = DifficultyProfile.ForLevel(level);
            save.NewsFeed.Add($"Difficulty set to {profile.NameEn} ({profile.NameAr}).");
        }

        public void UpdateControlButtonLayout(CareerSave save, ControlButtonId buttonId, float anchorX, float anchorY, float scale, float opacity = 0.88f, bool isVisible = true)
        {
            save.ControlLayout ??= ControlLayoutConfig.CreateDefaultFcMobileLayout();
            save.ControlLayout.UpdateButton(buttonId, anchorX, anchorY, scale, opacity, isVisible);
        }

        public void ResetControlLayout(CareerSave save, bool leftHanded = false)
        {
            save.ControlLayout ??= ControlLayoutConfig.CreateDefaultFcMobileLayout(leftHanded);
            save.ControlLayout.ResetToDefault(leftHanded);
        }

        // ============================================================
        // 2. MANAGER POWERS (FORMATION, POSITIONS, TACTICS, SUBS)
        // ============================================================

        public void InitializeDefaultLineup(Club club)
        {
            club.Lineup.Clear();
            var gk = club.Squad.Where(p => p.Position == Position.GK).OrderByDescending(p => p.Overall).FirstOrDefault();
            var used = new HashSet<string>();
            int slot = 0;

            if (gk != null)
            {
                club.Lineup.Add(new LineupAssignment { PlayerId = gk.Id, AssignedPosition = Position.GK, IsStarter = true, SlotOrder = slot++ });
                used.Add(gk.Id);
            }

            foreach (var p in club.Squad.Where(x => !used.Contains(x.Id)).OrderByDescending(x => x.Overall))
            {
                club.Lineup.Add(new LineupAssignment
                {
                    PlayerId = p.Id,
                    AssignedPosition = p.Position,
                    IsStarter = slot < 11,
                    SlotOrder = slot++
                });
            }
        }

        public (bool ok, string message) UpdateTacticalPlan(CareerSave save, TacticalInstructions plan)
        {
            if (save.Mode != CareerMode.Manager && save.Mode != CareerMode.President)
                return (false, "Only Manager or Club President can change the team's tactical plan.");

            var club = GetControlledClub(save);
            plan.Tempo = Math.Max(1, Math.Min(100, plan.Tempo));
            plan.Width = Math.Max(1, Math.Min(100, plan.Width));
            club.TacticalPlan = plan;
            club.Tactics = plan.Style;

            var msg = $"{club.Name} updated tactics: {plan.Formation} | {plan.Style} | {plan.Mentality} | Pressing: {plan.Pressing}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) ChangePlayerPosition(CareerSave save, string playerId, Position newPosition)
        {
            if (save.Mode != CareerMode.Manager && save.Mode != CareerMode.President)
                return (false, "Only Manager or Club President can reassign player positions.");

            var club = GetControlledClub(save);
            var player = club.Squad.FirstOrDefault(p => p.Id == playerId);
            if (player == null) return (false, "Player not found in club squad.");

            var oldPos = player.Position;
            player.Position = newPosition;

            if (club.Lineup.Count == 0) InitializeDefaultLineup(club);
            var slot = club.Lineup.FirstOrDefault(l => l.PlayerId == playerId);
            if (slot != null) slot.AssignedPosition = newPosition;

            var msg = $"Moved {player.Name} from {oldPos} to {newPosition} (New OVR: {player.Overall}).";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) SubstitutePlayer(CareerSave save, string outPlayerId, string inPlayerId)
        {
            if (save.Mode != CareerMode.Manager && save.Mode != CareerMode.President)
                return (false, "Only Manager or Club President can make substitutions.");

            var club = GetControlledClub(save);
            if (club.Lineup.Count == 0) InitializeDefaultLineup(club);

            var outSlot = club.Lineup.FirstOrDefault(l => l.PlayerId == outPlayerId && l.IsStarter);
            var inSlot = club.Lineup.FirstOrDefault(l => l.PlayerId == inPlayerId && !l.IsStarter);
            if (outSlot == null || inSlot == null)
                return (false, "Substitution requires one active starter and one bench player.");

            var inPlayer = club.Squad.FirstOrDefault(p => p.Id == inPlayerId);
            var outPlayer = club.Squad.FirstOrDefault(p => p.Id == outPlayerId);
            if (inPlayer == null || outPlayer == null || !inPlayer.IsAvailable)
                return (false, "Incoming player is unavailable (injured or suspended).");

            var slotPos = outSlot.AssignedPosition;
            int outOrder = outSlot.SlotOrder;
            outSlot.IsStarter = false;
            outSlot.SlotOrder = inSlot.SlotOrder;

            inSlot.IsStarter = true;
            inSlot.SlotOrder = outOrder;
            inSlot.AssignedPosition = slotPos;

            var msg = $"SUB: {inPlayer.Name} replaces {outPlayer.Name} ({slotPos}).";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        // ============================================================
        // 3. CLUB PRESIDENT POWERS (MANAGERS, SPONSORS, TICKETS, YOUTH)
        // ============================================================

        public (bool ok, string message) HireManager(CareerSave save, string managerId)
        {
            if (save.Mode != CareerMode.President)
                return (false, "Only the Club President can hire a manager.");

            var candidate = save.AvailableManagers.FirstOrDefault(m => m.Id == managerId);
            if (candidate == null) return (false, "Manager candidate not found.");

            var club = GetControlledClub(save);
            long severance = club.Manager.WeeklySalary * 4;
            if (club.Budget < severance)
                return (false, $"Insufficient budget for previous manager severance (${severance:N0}).");

            var oldName = club.Manager.Name;
            club.Budget -= severance;
            save.AvailableManagers.Remove(candidate);
            club.Manager = candidate;
            club.Tactics = candidate.PreferredStyle;
            club.TacticalPlan.Style = candidate.PreferredStyle;
            club.FanMood = Math.Clamp(club.FanMood + (candidate.Rating >= 76 ? 6 : 2), 15, 100);

            var msg = $"PRESIDENT: {oldName} replaced by {candidate.Name} (Rating {candidate.Rating}, {candidate.PreferredStyle}). Severance: ${severance:N0}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) FireManager(CareerSave save)
        {
            if (save.Mode != CareerMode.President)
                return (false, "Only the Club President can dismiss a manager.");

            var club = GetControlledClub(save);
            long severance = club.Manager.WeeklySalary * 4;
            if (club.Budget < severance)
                return (false, $"Not enough budget to pay severance (${severance:N0}).");

            var oldName = club.Manager.Name;
            club.Budget -= severance;
            club.Manager = new ManagerProfile
            {
                Id = $"interim_{Guid.NewGuid():N}",
                Name = "Interim Coach",
                Rating = 60,
                Motivation = 65,
                PreferredStyle = TacticalStyle.Balanced,
                WeeklySalary = 10_000
            };
            club.FanMood = Math.Max(15, club.FanMood - 5);

            var msg = $"PRESIDENT: Dismissed {oldName} (severance ${severance:N0}). Interim Coach appointed.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) SignSponsorFromMarket(CareerSave save, string sponsorId)
        {
            if (save.Mode != CareerMode.President)
                return (false, "Only the Club President can negotiate sponsor agreements.");

            var deal = save.AvailableSponsors.FirstOrDefault(s => s.Id == sponsorId);
            if (deal == null) return (false, "Sponsor deal not available.");

            var result = SignSponsorDeal(save, deal);
            if (result.ok)
            {
                var club = GetControlledClub(save);
                club.ActiveSponsorNames.Add(deal.SponsorName);
                save.AvailableSponsors.Remove(deal);
            }
            return result;
        }

        public (bool ok, string message) SetTicketPriceTier(CareerSave save, int tier)
        {
            if (save.Mode != CareerMode.President)
                return (false, "Only the Club President can set ticket pricing.");
            if (tier < 1 || tier > 4)
                return (false, "Ticket price tier must be between 1 (Budget) and 4 (Premium).");

            var club = GetControlledClub(save);
            int delta = club.TicketPriceTier - tier;
            club.TicketPriceTier = tier;
            club.FanMood = Math.Clamp(club.FanMood + delta * 4, 15, 100);

            var msg = $"Ticket pricing set to Tier {tier}. Projected matchday revenue: ${club.MatchdayRevenue:N0} (Fan Mood: {club.FanMood}).";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message) UpgradeYouthAcademy(CareerSave save)
        {
            if (save.Mode != CareerMode.President)
                return (false, "Only the Club President can upgrade the youth academy.");

            var club = GetControlledClub(save);
            if (club.YouthAcademyLevel >= 5) return (false, "Youth Academy is already at max level (5).");

            long cost = 2_000_000L * club.YouthAcademyLevel;
            if (club.Budget < cost) return (false, $"Not enough budget. Required: ${cost:N0}.");

            club.Budget -= cost;
            club.YouthAcademyLevel++;
            var msg = $"Upgraded Youth Academy to Level {club.YouthAcademyLevel}! Higher quality prospects unlocked.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        public (bool ok, string message, Player? youth) PromoteYouthProspect(CareerSave save, Position position)
        {
            if (save.Mode != CareerMode.President && save.Mode != CareerMode.Manager)
                return (false, "Only President or Manager can promote academy players.", null);

            var club = GetControlledClub(save);
            int baseRating = 55 + club.YouthAcademyLevel * 3 + _rng.Next(0, 6);
            int potential = Math.Min(96, baseRating + 14 + club.YouthAcademyLevel * 2);
            var prospect = new Player
            {
                Id = $"youth_{club.ShortCode.ToLowerInvariant()}_{_rng.Next(100, 999)}",
                Name = $"Academy Talent {_rng.Next(10, 99)}",
                Age = 17,
                Nationality = "Egypt",
                Position = position,
                Potential = potential,
                WeeklyWage = 3_000,
                ContractYears = 4,
                Attributes = position == Position.GK
                    ? new PlayerAttributes
                    {
                        Pace = 42, Shooting = 20, Passing = 50, Dribbling = 38, Defending = 32, Physical = 60,
                        Diving = baseRating + 1, Handling = baseRating - 1, Reflexes = baseRating + 2, Positioning = baseRating, Kicking = baseRating - 4
                    }
                    : new PlayerAttributes
                    {
                        Pace = baseRating + 2, Shooting = baseRating - 2, Passing = baseRating, Dribbling = baseRating + 1, Defending = Math.Max(30, baseRating - 12), Physical = baseRating - 4
                    }
            };

            club.Squad.Add(prospect);
            club.Lineup.Add(new LineupAssignment
            {
                PlayerId = prospect.Id,
                AssignedPosition = position,
                IsStarter = false,
                SlotOrder = club.Lineup.Count
            });

            var msg = $"ACADEMY: Promoted {prospect.Name} ({position}, OVR {prospect.Overall}, POT {prospect.Potential}) to senior squad!";
            save.NewsFeed.Add(msg);
            return (true, msg, prospect);
        }

        // ============================================================
        // 4. PLAYER & GOALKEEPER COACH OBEDIENCE / TRUST
        // ============================================================

        public CoachInstruction IssueNextCoachInstruction(CareerSave save)
        {
            var isGk = save.Mode == CareerMode.Goalkeeper;
            int seq = save.CoachInstructions.Count + 1;
            var instruction = isGk
                ? new CoachInstruction
                {
                    Id = $"ins_r{save.CurrentRound}_{seq}_gk",
                    Type = save.CurrentRound % 2 == 0 ? CoachInstructionType.BuildFromBack : CoachInstructionType.CommandBox,
                    TitleAr = save.CurrentRound % 2 == 0 ? "ابنِ الهجمة بتمريرات دقيقة من الخلف" : "اخرج لالتقاط العرضيات وسيطر على منطقة الجزاء",
                    TitleEn = save.CurrentRound % 2 == 0 ? "Build play calmly from the back" : "Command your box and claim crosses",
                    TrustReward = 9,
                    TrustPenalty = 10,
                    RoundIssued = save.CurrentRound
                }
                : new CoachInstruction
                {
                    Id = $"ins_r{save.CurrentRound}_{seq}_pl",
                    Type = save.CurrentRound % 2 == 0 ? CoachInstructionType.PressHigh : CoachInstructionType.PassSimple,
                    TitleAr = save.CurrentRound % 2 == 0 ? "نفّذ الضغط العالي والتزم بمركزك التكتيكي" : "العب تمريرات بسيطة والتزم بخطة المدرب",
                    TitleEn = save.CurrentRound % 2 == 0 ? "Press high and hold your tactical shape" : "Keep passing simple and follow the game plan",
                    TrustReward = 8,
                    TrustPenalty = 10,
                    RoundIssued = save.CurrentRound
                };

            save.CoachInstructions.Add(instruction);
            return instruction;
        }

        public (bool ok, string message) ResolveCoachInstruction(CareerSave save, string instructionId, bool followed)
        {
            if (save.Mode != CareerMode.Player && save.Mode != CareerMode.Goalkeeper)
                return (false, "Coach instructions only apply to Player and Goalkeeper careers.");

            var instruction = save.CoachInstructions.FirstOrDefault(i => i.Id == instructionId);
            if (instruction == null) return (false, "Instruction not found.");
            if (instruction.Completed.HasValue) return (false, "Instruction already resolved.");

            instruction.Completed = followed;
            var hero = GetControlledPlayer(save);

            if (followed)
            {
                save.CoachTrust = Math.Min(100, save.CoachTrust + instruction.TrustReward);
                if (hero != null) hero.Morale = Math.Min(100, hero.Morale + 4);
            }
            else
            {
                save.CoachTrust = Math.Max(0, save.CoachTrust - instruction.TrustPenalty);
                if (hero != null) hero.Morale = Math.Max(15, hero.Morale - 5);
            }

            UpdateSquadRoleFromTrust(save);
            var status = followed ? "FOLLOWED" : "IGNORED";
            var msg = $"Coach Instruction {status}: \"{instruction.TitleEn}\" | Coach Trust: {save.CoachTrust} | Role: {save.SquadRole}.";
            save.NewsFeed.Add(msg);
            return (true, msg);
        }

        private static void UpdateSquadRoleFromTrust(CareerSave save)
        {
            save.SquadRole = save.CoachTrust switch
            {
                >= 85 => SquadRoleStatus.KeyStarter,
                >= 70 => SquadRoleStatus.Starter,
                >= 50 => SquadRoleStatus.Rotation,
                >= 30 => SquadRoleStatus.Bench,
                _ => SquadRoleStatus.Reserves
            };
        }

        private static List<ManagerProfile> CreateDefaultManagerMarket()
        {
            return new List<ManagerProfile>
            {
                new ManagerProfile { Id = "m_elmasry", Name = "Sherif El-Naggar", Rating = 81, Motivation = 84, PreferredStyle = TacticalStyle.Possession, WeeklySalary = 48_000 },
                new ManagerProfile { Id = "m_santos", Name = "Rafael Mendez", Rating = 78, Motivation = 79, PreferredStyle = TacticalStyle.HighPress, WeeklySalary = 40_000 },
                new ManagerProfile { Id = "m_taha", Name = "Hossam Abdelrahman", Rating = 74, Motivation = 86, PreferredStyle = TacticalStyle.CounterAttack, WeeklySalary = 30_000 },
                new ManagerProfile { Id = "m_keller", Name = "Jonas Richter", Rating = 76, Motivation = 75, PreferredStyle = TacticalStyle.Balanced, WeeklySalary = 34_000 }
            };
        }

        private static List<SponsorDeal> CreateDefaultSponsorMarket()
        {
            return new List<SponsorDeal>
            {
                new SponsorDeal { Id = "sp_nile_air", SponsorName = "Mediterranean Air", SigningBonus = 3_000_000, WeeklyIncome = 520_000, RequiredReputation = 70 },
                new SponsorDeal { Id = "sp_desert_tel", SponsorName = "Oasis Telecom", SigningBonus = 2_200_000, WeeklyIncome = 420_000, RequiredReputation = 62 },
                new SponsorDeal { Id = "sp_solar_egy", SponsorName = "Helios Energy", SigningBonus = 4_500_000, WeeklyIncome = 680_000, RequiredReputation = 78 },
                new SponsorDeal { Id = "sp_port_log", SponsorName = "Harbor Logistics", SigningBonus = 1_500_000, WeeklyIncome = 330_000, RequiredReputation = 55 }
            };
        }
    }
}
