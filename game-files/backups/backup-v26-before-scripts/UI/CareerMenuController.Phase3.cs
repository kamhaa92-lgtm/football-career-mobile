using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Phase 3 — career progression: 3 safe save slots + export/restore,
    /// attributes, contracts, incoming offers, free agents, sponsor deals,
    /// board/fans, decision events, national team, legacy/retirement.
    /// </summary>
    public partial class CareerMenuController
    {
        private static readonly string[] InjuryTypes = { "Hamstring", "Ankle sprain", "Knee knock", "Muscle fatigue", "Shoulder", "Calf strain" };
        private static readonly string[] SponsorNames = { "Nile Cola", "Pyramid Bank", "Delta Air", "Sahara Motors", "Cairo Telecom", "Red Sea Resorts" };

        // ---------------- defaults / migration ----------------
        private void MigrateLegacySaveToSlot1()
        {
            try
            {
                string legacy = Path.Combine(Application.persistentDataPath, "fe_career_v2.sav");
                string slot1 = SlotPath(1, "sav");
                if (!File.Exists(slot1) && File.Exists(legacy)) File.Copy(legacy, slot1);
                string legacyBak = Path.Combine(Application.persistentDataPath, "fe_career_v2.bak");
                string slot1Bak = SlotPath(1, "bak");
                if (!File.Exists(slot1Bak) && File.Exists(legacyBak)) File.Copy(legacyBak, slot1Bak);
            }
            catch (Exception ex) { Debug.LogWarning($"[FE] save migration: {ex.Message}"); }
        }

        private bool SlotOccupied(int slot) => TryReadEnvelope(SlotPath(slot, "sav")) != null || TryReadEnvelope(SlotPath(slot, "bak")) != null;

        private static void FillAttributes(SquadPlayer p)
        {
            if (p.pace > 0) return;
            var rng = new System.Random((p.name ?? "x").GetHashCode() ^ (p.rating * 131));
            int B(int mod) => Mathf.Clamp(p.rating + mod + rng.Next(-6, 7), 30, 99);
            bool att = p.pos == "ST" || p.pos == "LW" || p.pos == "RW";
            bool def = p.pos == "CB" || p.pos == "LB" || p.pos == "RB" || p.pos == "CDM" || p.pos == "GK";
            p.pace = B(att ? 8 : def ? -4 : 2);
            p.shooting = B(att ? 7 : def ? -18 : -2);
            p.passing = B(def ? -4 : 4);
            p.dribbling = B(att ? 7 : def ? -10 : 3);
            p.defending = B(def ? 9 : att ? -22 : -4);
            p.physical = B(def ? 6 : 0);
            if (p.potential <= 0) p.potential = Mathf.Min(95, p.rating + 5);
        }

        private void EnsurePhase3Defaults(CareerData s)
        {
            s.financeLog ??= new List<string>();
            s.seasonHistory ??= new List<string>();
            s.eventLog ??= new List<string>();
            if (s.myAge <= 0) s.myAge = 18;
            if (s.myPotential <= 0) s.myPotential = Mathf.Min(95, s.myRating + 16);
            if (s.pace <= 0) { s.pace = s.myRating + 6; s.shooting = s.myRating; s.passing = s.myRating - 2; s.dribbling = s.myRating + 2; s.defending = Mathf.Max(35, s.myRating - 14); s.physical = s.myRating - 4; }
            if (s.myWage <= 0) s.myWage = 25;
            if (s.myContractYears <= 0 && !s.retired) s.myContractYears = 3;
            if (s.releaseClause <= 0) s.releaseClause = 2500;
            if (s.boardConfidence <= 0) s.boardConfidence = s.coachTrust > 0 ? s.coachTrust : 65;
            if (s.boardTarget <= 0) s.boardTarget = s.tier == 0 ? 4 : 2;
            if (s.fanMood <= 0) s.fanMood = 65;
            if (s.ticketPrice <= 0) s.ticketPrice = 20;
            s.schemaVersion = 3;
            foreach (var p in s.squad) FillAttributes(p);
            s.legacyScore = ComputeLegacyScore(s);
        }

        private void InitPhase3ForNewCareer(CareerData s)
        {
            s.myAge = 18;
            s.myPotential = Mathf.Min(95, s.myRating + 18);
            s.pace = s.myRating + 8; s.shooting = s.myRating + 2; s.passing = s.myRating;
            s.dribbling = s.myRating + 4; s.defending = s.position == "GK" ? s.myRating + 4 : Mathf.Max(35, s.myRating - 14);
            s.physical = s.myRating - 2;
            s.myWage = 10 + (3 - s.tier) * 15;
            s.myMoney = 100;
            s.myContractYears = 3;
            s.releaseClause = 800 + (3 - s.tier) * 1500;
            s.boardConfidence = 65;
            s.boardTarget = s.tier == 0 ? 4 : 2;
            s.fanMood = 65; s.ticketPrice = 20;
            s.sponsorName = ""; s.sponsorWeeksLeft = 0;
            s.pendingEvent = -1; s.incomingOfferClub = ""; s.incomingOfferPlayer = "";
            EnsurePhase3Defaults(s);
            AddFinanceLogTo(s, $"Career started at {s.club}");
        }

        private static int ComputeLegacyScore(CareerData s) =>
            s.trophies * 500 + s.cupWins * 300 + s.goals * 25 + s.cleanSheets * 40 +
            s.nationalCaps * 30 + s.nationalGoals * 60 + s.appearances * 5 + s.reputation * 4 + (s.season - 1) * 120;

        private void AddFinanceLog(string line) => AddFinanceLogTo(_save, line);
        private static void AddFinanceLogTo(CareerData s, string line)
        {
            s.financeLog ??= new List<string>();
            s.financeLog.Add($"S{s.season}W{s.week} {line}");
            while (s.financeLog.Count > 40) s.financeLog.RemoveAt(0);
        }

        private void AddYouthPlayer()
        {
            var rng = new System.Random(Environment.TickCount ^ _save.squad.Count * 77);
            string pos = Positions[rng.Next(Positions.Length)];
            int r = 50 + _save.academyLevel * 3 + rng.Next(0, 8);
            var p = new SquadPlayer
            {
                name = FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)],
                pos = pos, age = rng.Next(17, 20), rating = r,
                potential = Mathf.Min(95, r + 10 + _save.academyLevel * 2),
                value = Mathf.Max(60, (r - 40) * 30), wage = 8, contractYears = 3
            };
            FillAttributes(p);
            _save.squad.Add(p);
            AddFinanceLog($"Academy promotion: {p.name} ({pos}, POT {p.potential})");
        }

        // ---------------- weekly systems ----------------
        private void Phase3OnUserResult(int myG, int oppG, System.Random rng)
        {
            _save.appearances++;
            if (myG > oppG) { _save.boardConfidence = Mathf.Clamp(_save.boardConfidence + 4, 0, 100); _save.fanMood = Mathf.Clamp(_save.fanMood + 6, 0, 100); }
            else if (myG == oppG) { _save.boardConfidence = Mathf.Clamp(_save.boardConfidence + 1, 0, 100); _save.fanMood = Mathf.Clamp(_save.fanMood + 1, 0, 100); }
            else { _save.boardConfidence = Mathf.Clamp(_save.boardConfidence - 4, 0, 100); _save.fanMood = Mathf.Clamp(_save.fanMood - 6, 0, 100); }
            // Match growth toward potential
            if ((_save.career == "Player" || _save.career == "Goalkeeper") && _save.myRating < _save.myPotential && rng.NextDouble() < 0.30)
            {
                _save.myRating++;
                _toast += T($" | OVR up to {_save.myRating}!", $" | التقييم بقى {_save.myRating}!");
            }
            foreach (var p in _save.squad) { p.appearances++; p.morale = Mathf.Clamp(p.morale + (myG > oppG ? 3 : myG < oppG ? -3 : 0), 10, 100); }
        }

        private void Phase3WeeklyFinance(int wagesPaid)
        {
            // Ticket income depends on price, fans and mood; sponsor paid weekly while deal active
            int attendanceK = Mathf.RoundToInt(_save.fans * (0.35f + _save.fanMood / 200f) * Mathf.Clamp(28f / Mathf.Max(5, _save.ticketPrice), 0.45f, 1.5f) / 1000f);
            int tickets = attendanceK * _save.ticketPrice / 10;
            int sponsor = _save.sponsorWeeksLeft > 0 ? _save.sponsorPerWeek : _save.sponsorPerWeek / 2;
            _save.budget += tickets + sponsor;
            _save.myMoney += _save.myWage;
            if (_save.sponsorWeeksLeft > 0) _save.sponsorWeeksLeft--;
            AddFinanceLog($"+tickets ${tickets}K +sponsor ${sponsor}K -wages ${wagesPaid}K (cash ${_save.budget}K)");
        }

        private void Phase3WeeklySystems(System.Random rng)
        {
            // Decision event every ~3 weeks
            if (_save.pendingEvent < 0 && _save.week - _save.lastEventWeek >= 3 && rng.NextDouble() < 0.75)
            {
                _save.pendingEvent = rng.Next(0, 6);
                _toast += T(" | A decision awaits in EVENTS!", " | قرار مستنيك في الأحداث!");
            }
            // Incoming transfer offer (for you, or for a squad player)
            if (string.IsNullOrEmpty(_save.incomingOfferClub) && rng.NextDouble() < 0.30)
            {
                var allClubs = TierClubs.SelectMany(x => x).Where(c => c != _save.club).ToList();
                _save.incomingOfferClub = allClubs[rng.Next(allClubs.Count)];
                bool forMe = (_save.career == "Player" || _save.career == "Goalkeeper") && rng.NextDouble() < 0.5;
                if (forMe)
                {
                    _save.incomingOfferPlayer = _save.playerName;
                    _save.incomingOfferValue = Mathf.Max(300, (_save.myRating - 40) * 90 + rng.Next(0, 600));
                }
                else if (_save.squad.Count > 12)
                {
                    var target = _save.squad.OrderByDescending(p => p.rating).Skip(rng.Next(0, 4)).First();
                    _save.incomingOfferPlayer = target.name;
                    _save.incomingOfferValue = Mathf.RoundToInt(target.value * (0.9f + (float)rng.NextDouble() * 0.5f));
                }
                else { _save.incomingOfferClub = ""; }
                if (!string.IsNullOrEmpty(_save.incomingOfferClub))
                    _toast += T($" | Transfer offer from {_save.incomingOfferClub}!", $" | عرض انتقال من {_save.incomingOfferClub}!");
            }
            // National team call-up check (weeks 4/8/12 fixtures)
            int threshold = 66 + (3 - _save.tier) * 2;
            _save.nationalCalled = (_save.career == "Player" || _save.career == "Goalkeeper") && _save.myRating >= threshold && !_save.retired;
            if (_save.nationalCalled && (_save.week == 4 || _save.week == 8 || _save.week == 12))
                PlayNationalMatch(rng);
            // Free agents refresh into market
            if (_save.week % 4 == 0) AddFreeAgents(rng);
            _save.legacyScore = ComputeLegacyScore(_save);
        }

        private void AddFreeAgents(System.Random rng)
        {
            for (int i = 0; i < 2; i++)
            {
                int rating = Mathf.Clamp(56 + (3 - _save.tier) * 5 + rng.Next(-3, 12), 50, 90);
                _save.market.Add(new MarketListing
                {
                    name = FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)],
                    pos = Positions[rng.Next(Positions.Length)], age = rng.Next(20, 34), rating = rating,
                    potential = rating + rng.Next(0, 6), value = 0, wage = Mathf.Max(8, (rating - 42) * 3),
                    sellerClub = "FREE AGENT", isLoanAvailable = false, isFreeAgent = true
                });
            }
        }

        private void PlayNationalMatch(System.Random rng)
        {
            _save.nationalCaps++;
            int gf = PoissonGoals(rng, 1.5f), ga = PoissonGoals(rng, 1.1f);
            int myGoals = 0;
            if (_save.position != "GK" && gf > 0 && rng.NextDouble() < 0.45) myGoals = Mathf.Min(gf, 1 + (rng.NextDouble() < 0.2 ? 1 : 0));
            _save.nationalGoals += myGoals;
            if (_save.position == "GK" && ga == 0) _save.cleanSheets++;
            _save.reputation = Mathf.Min(99, _save.reputation + (gf > ga ? 2 : 0) + myGoals * 2);
            _save.fanMood = Mathf.Clamp(_save.fanMood + 4, 0, 100);
            _save.nationalLastResult = $"{_save.nationality} {gf}-{ga} (cap #{_save.nationalCaps}{(myGoals > 0 ? $", you scored {myGoals}" : "")})";
            _toast += T($" | National: {_save.nationalLastResult}", $" | المنتخب: {_save.nationalLastResult}");
            AddFinanceLog($"National cap #{_save.nationalCaps}: {_save.nationalLastResult}");
        }

        private void Phase3EndSeason(int pos)
        {
            string summary = $"S{_save.season}: {_save.club} finished #{pos} ({TierName(_save.tier)}) • OVR {_save.myRating} • Goals {_save.goals} • Trophies {_save.trophies} • Caps {_save.nationalCaps}";
            _save.seasonHistory.Add(summary);
            // Board review vs target
            if (pos <= _save.boardTarget)
            {
                _save.boardConfidence = Mathf.Clamp(_save.boardConfidence + 12, 0, 100);
                _save.budget += 600;
                if (_save.sponsorWeeksLeft > 0 && _save.sponsorBonus > 0 && pos <= _save.sponsorBonusObjective)
                {
                    _save.budget += _save.sponsorBonus;
                    AddFinanceLog($"Sponsor bonus +${_save.sponsorBonus}K ({_save.sponsorName})");
                }
                AddFinanceLog($"Board pleased (#{pos} vs target {_save.boardTarget}) +$600K");
            }
            else
            {
                _save.boardConfidence = Mathf.Clamp(_save.boardConfidence - 14, 0, 100);
                AddFinanceLog($"Board disappointed (#{pos} vs target {_save.boardTarget})");
                if (_save.boardConfidence <= 15)
                    _toast = T("BOARD WARNING: one more bad season and you are out!", "تحذير الإدارة: موسم وحش تاني وهتمشي!");
            }
            _save.boardTarget = _save.tier == 0 ? 4 : 2;
            // My contract / age / decline
            _save.myAge++;
            if (_save.myContractYears > 0) _save.myContractYears--;
            if (_save.myAge >= 31)
            {
                _save.pace = Mathf.Max(35, _save.pace - 2);
                _save.physical = Mathf.Max(35, _save.physical - 1);
                if (_save.myRating > 50) _save.myRating--;
            }
            if (_save.myAge >= 38 && !_save.retired)
            {
                _save.retired = true;
                _save.career = "Manager";
                _save.roleHistory.Add($"S{_save.season}: Retired at {_save.myAge}, became Manager");
                _toast = T("You retired as a legend and became Manager!", "اعتزلت كأسطورة وبقيت مدرب!");
            }
            _save.legacyScore = ComputeLegacyScore(_save);
        }

        // ---------------- actions ----------------
        private void RunAttributeTraining(int focus)
        {
            const int cost = 50;
            if (_save.budget < cost) { _toast = T("Not enough budget!", "الميزانية غير كافية!"); ShowPage(Page.Training); return; }
            _save.budget -= cost;
            var rng = new System.Random(Environment.TickCount);
            bool injured = rng.NextDouble() < 0.06 && _save.myFitness < 60;
            switch (focus)
            {
                case 0: _save.pace = Mathf.Min(99, _save.pace + 1); _save.dribbling = Mathf.Min(99, _save.dribbling + 1); break;
                case 1: _save.shooting = Mathf.Min(99, _save.shooting + 2); break;
                case 2: _save.passing = Mathf.Min(99, _save.passing + 2); break;
                case 3: _save.defending = Mathf.Min(99, _save.defending + 2); break;
                default: _save.physical = Mathf.Min(99, _save.physical + 2); break;
            }
            // Squad group training in same focus + morale/fitness cost
            foreach (var p in _save.squad.Where(p => p.injuredWeeks == 0))
            {
                if (rng.NextDouble() < 0.35)
                {
                    if (focus == 0) p.pace = Mathf.Min(99, p.pace + 1);
                    else if (focus == 1) p.shooting = Mathf.Min(99, p.shooting + 1);
                    else if (focus == 2) p.passing = Mathf.Min(99, p.passing + 1);
                    else if (focus == 3) p.defending = Mathf.Min(99, p.defending + 1);
                    else p.physical = Mathf.Min(99, p.physical + 1);
                    if (p.rating < p.potential && rng.NextDouble() < 0.25) p.rating++;
                }
                p.fitness = Mathf.Max(35, p.fitness - 6);
                p.morale = Mathf.Clamp(p.morale + 1, 10, 100);
            }
            _save.myFitness = Mathf.Max(35, _save.myFitness - 10);
            int avg = (_save.pace + _save.shooting + _save.passing + _save.dribbling + _save.physical) / 5;
            if (avg > _save.myRating && _save.myRating < _save.myPotential) _save.myRating++;
            _toast = injured
                ? T("Training done, but you picked up a knock — recover next!", "التدريب خلص بس جالك شد بسيط — اعمل استشفاء!")
                : T($"Great session! OVR {_save.myRating}, fitness {_save.myFitness}%.", $"تدريب رائع! التقييم {_save.myRating} واللياقة {_save.myFitness}%.");
            if (injured) _save.myFitness = Mathf.Min(_save.myFitness, 45);
            PersistSave(); ShowPage(Page.Training);
        }

        private void RenewContract(SquadPlayer p)
        {
            int signing = Mathf.Max(30, p.value / 10);
            if (_save.budget < signing) { _toast = T("Not enough for signing bonus!", "الميزانية مش كفاية لمكافأة التجديد!"); ShowPage(Page.Squad); return; }
            _save.budget -= signing;
            p.contractYears += 2;
            p.wage = Mathf.RoundToInt(p.wage * 1.2f) + 2;
            p.morale = Mathf.Clamp(p.morale + 10, 10, 100);
            _toast = T($"Renewed {p.name}: {p.contractYears}y, ${p.wage}K/wk.", $"اتجدد عقد {p.name}: {p.contractYears} سنين، ${p.wage}K/أسبوع.");
            AddFinanceLog($"RENEW {p.name} -${signing}K bonus");
            PersistSave(); ShowPage(Page.Squad);
        }

        private void CycleTicketPrice()
        {
            int[] prices = { 10, 15, 20, 30, 45, 60 };
            int i = Array.IndexOf(prices, _save.ticketPrice);
            _save.ticketPrice = prices[(i + 1) % prices.Length];
            _save.fanMood = Mathf.Clamp(_save.fanMood + (_save.ticketPrice >= 45 ? -5 : _save.ticketPrice <= 15 ? 4 : 0), 0, 100);
            _toast = T($"Ticket price now ${_save.ticketPrice}.", $"سعر التذكرة بقى ${_save.ticketPrice}.");
            PersistSave(); ShowPage(Page.Finances);
        }

        private void RenderSponsorOffers(RectTransform box)
        {
            if (_save.sponsorWeeksLeft > 0)
            {
                AddLabel(box, T($"Sponsor: {_save.sponsorName} • +${_save.sponsorPerWeek}K/wk • {_save.sponsorWeeksLeft} weeks left • bonus ${_save.sponsorBonus}K if top {_save.sponsorBonusObjective}",
                    $"الراعي: {_save.sponsorName} • +${_save.sponsorPerWeek}K/أسبوع • فاضل {_save.sponsorWeeksLeft} أسبوع • مكافأة ${_save.sponsorBonus}K لو أول {_save.sponsorBonusObjective}"), 21, Gold);
                return;
            }
            var rng = new System.Random(_save.season * 997 + _save.reputation);
            for (int i = 0; i < 3; i++)
            {
                string name = SponsorNames[(rng.Next(SponsorNames.Length) + i) % SponsorNames.Length];
                int weekly = 40 + _save.reputation + i * 35 + (3 - _save.tier) * 20;
                int weeks = 14 * (i + 1);
                int bonus = 300 + i * 400;
                int objective = i == 0 ? 6 : i == 1 ? 4 : 2;
                string nCopy = name; int wCopy = weekly, wkCopy = weeks, bCopy = bonus, oCopy = objective;
                AddRowBtn(box, T($"Sponsor {name}: +${weekly}K/wk x {weeks}w, bonus ${bonus}K if top {objective}",
                    $"راعي {name}: +${weekly}K/أسبوع × {weeks} أسبوع، مكافأة ${bonus}K لو أول {objective}"),
                    i == 2 ? GoldDark : CardBgAlt, TextMain, () =>
                    {
                        _save.sponsorName = nCopy; _save.sponsorPerWeek = wCopy; _save.sponsorWeeksLeft = wkCopy;
                        _save.sponsorBonus = bCopy; _save.sponsorBonusObjective = oCopy;
                        _save.budget += 200;
                        _toast = T($"Signed {nCopy}! +$200K signing bonus.", $"وقّعت مع {nCopy}! مكافأة توقيع +$200K.");
                        AddFinanceLog($"SPONSOR {nCopy} +${wCopy}K/wk x{wkCopy}");
                        PersistSave(); ShowPage(Page.Finances);
                    });
            }
        }

        private void RenderIncomingOffer(RectTransform list)
        {
            if (string.IsNullOrEmpty(_save.incomingOfferClub)) return;
            var row = MakeCard(list, new Color(0.30f, 0.22f, 0.05f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 92f;
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(20, 20, 10, 10); h.spacing = 12f; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true;
            var info = MakeText(row, T($"OFFER: {_save.incomingOfferClub} wants {_save.incomingOfferPlayer} for ${_save.incomingOfferValue:N0}K",
                $"عرض: {_save.incomingOfferClub} عايز {_save.incomingOfferPlayer} مقابل ${_save.incomingOfferValue:N0}K"), 22, FontStyle.Bold, Gold, TextAnchor.MiddleLeft);
            info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var accept = MakeButton(row, T("ACCEPT", "قبول"), Emerald, TextMain, () => ResolveOffer(true), 140f, 56f);
            accept.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
            var counter = MakeButton(row, T("COUNTER +30%", "اطلب +30%"), RoyalBlue, TextMain, CounterOffer, 180f, 56f);
            counter.gameObject.AddComponent<LayoutElement>().preferredWidth = 180f;
            var reject = MakeButton(row, T("REJECT", "رفض"), Danger, TextMain, () => ResolveOffer(false), 140f, 56f);
            reject.gameObject.AddComponent<LayoutElement>().preferredWidth = 140f;
        }

        private void CounterOffer()
        {
            var rng = new System.Random(Environment.TickCount);
            if (rng.NextDouble() < 0.55)
            {
                _save.incomingOfferValue = Mathf.RoundToInt(_save.incomingOfferValue * 1.3f);
                _toast = T($"They agreed: ${_save.incomingOfferValue:N0}K. Accept now?", $"وافقوا: ${_save.incomingOfferValue:N0}K. تقبل؟");
            }
            else
            {
                _toast = T("They walked away from the deal.", "انسحبوا من الصفقة.");
                _save.incomingOfferClub = ""; _save.incomingOfferPlayer = "";
            }
            PersistSave(); ShowPage(Page.Transfers);
        }

        private void ResolveOffer(bool accept)
        {
            if (!accept)
            {
                _toast = T("Offer rejected. Loyalty noted.", "اترفض العرض. الولاء اتسجل.");
                _save.fanMood = Mathf.Clamp(_save.fanMood + 3, 0, 100);
            }
            else if (_save.incomingOfferPlayer == _save.playerName && (_save.career == "Player" || _save.career == "Goalkeeper"))
            {
                // You transfer: move club, new contract, signing bonus to personal money
                string from = _save.club;
                _save.club = _save.incomingOfferClub;
                // Find tier of new club
                for (int t = 0; t < 4; t++) if (TierClubs[t].Contains(_save.club)) _save.tier = t;
                _save.myMoney += _save.incomingOfferValue / 10;
                _save.myWage = Mathf.RoundToInt(_save.myWage * 1.5f) + 5;
                _save.myContractYears = 4;
                _save.releaseClause = _save.incomingOfferValue * 2;
                _save.roleHistory.Add($"S{_save.season}W{_save.week}: Transferred {from} -> {_save.club} (${_save.incomingOfferValue}K)");
                GenerateSquad(_save); RefreshMarket(_save);
                _toast = T($"You signed for {_save.club}! Wage ${_save.myWage}K/wk.", $"وقّعت لـ{_save.club}! مرتبك ${_save.myWage}K/أسبوع.");
                AddFinanceLog($"YOU transferred to {_save.club}");
            }
            else
            {
                var p = _save.squad.FirstOrDefault(x => x.name == _save.incomingOfferPlayer);
                if (p != null && _save.squad.Count > 11)
                {
                    _save.budget += _save.incomingOfferValue;
                    _save.squad.Remove(p);
                    _toast = T($"Sold {p.name} for ${_save.incomingOfferValue:N0}K.", $"بعت {p.name} مقابل ${_save.incomingOfferValue:N0}K.");
                    AddFinanceLog($"SOLD {p.name} +${_save.incomingOfferValue}K");
                }
                else _toast = T("Cannot sell: squad too small.", "مش هينفع تبيع: الفريق صغير.");
            }
            _save.incomingOfferClub = ""; _save.incomingOfferPlayer = ""; _save.incomingOfferValue = 0;
            PersistSave(); ShowPage(Page.Transfers);
        }

        // ---------------- pages ----------------
        private void RenderSaves()
        {
            AddHeader(T("SAVE SLOTS", "خانات الحفظ"), T("3 safe slots • checksum + backup • export / restore code", "3 خانات آمنة • بصمة تحقق ونسخة احتياطية • كود تصدير واسترجاع"), true, _hasSave ? Page.Hub : Page.Main);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1050f, 680f), 13f);
            for (int slot = 1; slot <= 3; slot++)
            {
                int sCopy = slot;
                var data = TryReadEnvelope(SlotPath(slot, "sav")) ?? TryReadEnvelope(SlotPath(slot, "bak"));
                string label = data == null
                    ? T($"Slot {slot}: EMPTY", $"خانة {slot}: فاضية")
                    : T($"Slot {slot}: {data.club} • {data.career} • S{data.season} W{data.week} • OVR {data.myRating}",
                        $"خانة {slot}: {data.club} • {data.career} • موسم {data.season} جولة {data.week} • تقييم {data.myRating}");
                if (slot == _activeSlot) label = "▶ " + label;
                AddRowBtn(box, label, slot == _activeSlot ? Gold : CardBgAlt, slot == _activeSlot ? BgDeep : TextMain, () => SwitchSlot(sCopy));
            }
            AddRowBtn(box, T("EXPORT SAVE CODE (copy)", "تصدير كود الحفظ (نسخ)"), Emerald, TextMain, ExportSaveCode);
            AddRowBtn(box, T("RESTORE FROM CLIPBOARD CODE", "استرجاع من كود منسوخ"), RoyalBlue, TextMain, ImportSaveCode);
            AddRowBtn(box, T($"DELETE SLOT {_activeSlot}", $"حذف خانة {_activeSlot}"), Danger, TextMain, DeleteActiveSlot);
            if (!string.IsNullOrEmpty(_toast)) AddLabel(box, _toast, 22, Emerald);
        }

        private void SwitchSlot(int slot)
        {
            if (slot == _activeSlot) { ShowPage(Page.Saves); return; }
            if (_hasSave) PersistSave();
            _activeSlot = slot;
            PlayerPrefs.SetInt("fe_active_slot", slot); PlayerPrefs.Save();
            var loaded = LoadSave(out _hasSave);
            _save = loaded ?? new CareerData { lang = _save.lang };
            EnsurePhase3Defaults(_save);
            if (_save.allTables.Count == 0) BuildAllDivisions(_save);
            if (_save.squad.Count == 0) GenerateSquad(_save);
            if (_save.market.Count == 0) RefreshMarket(_save);
            if (_save.cup.Count == 0) BuildCupBracket(_save);
            _viewTableTier = _save.tier;
            _toast = T($"Switched to slot {slot}.", $"بدّلت لخانة {slot}.");
            ShowPage(Page.Saves);
        }

        private void DeleteActiveSlot()
        {
            try
            {
                foreach (var ext in new[] { "sav", "bak", "tmp" })
                {
                    string f = SlotPath(_activeSlot, ext);
                    if (File.Exists(f)) File.Delete(f);
                }
            }
            catch (Exception ex) { Debug.LogWarning(ex.Message); }
            _hasSave = false;
            string lang = _save.lang;
            _save = new CareerData { lang = lang };
            EnsurePhase3Defaults(_save);
            BuildAllDivisions(_save); GenerateSquad(_save); RefreshMarket(_save); BuildCupBracket(_save);
            _toast = T($"Slot {_activeSlot} deleted.", $"خانة {_activeSlot} اتحذفت.");
            ShowPage(Page.Saves);
        }

        private string MakeExportCode(CareerData data)
        {
            string payload = JsonUtility.ToJson(data, false);
            var env = new SaveEnvelopeFE { schema = 3, payload = payload, sha256 = Sha256(payload) };
            return "FE3." + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonUtility.ToJson(env, false)));
        }

        private CareerData ParseExportCode(string code)
        {
            try
            {
                code = (code ?? "").Trim();
                if (!code.StartsWith("FE3.")) return null;
                string json = Encoding.UTF8.GetString(Convert.FromBase64String(code.Substring(4)));
                var env = JsonUtility.FromJson<SaveEnvelopeFE>(json);
                if (env == null || env.sha256 != Sha256(env.payload)) return null;
                return JsonUtility.FromJson<CareerData>(env.payload);
            }
            catch { return null; }
        }

        private void ExportSaveCode()
        {
            GUIUtility.systemCopyBuffer = MakeExportCode(_save);
            _toast = T("Save code copied! Paste it anywhere safe.", "كود الحفظ اتنسخ! الصقه في مكان آمن.");
            ShowPage(Page.Saves);
        }

        private void ImportSaveCode()
        {
            var data = ParseExportCode(GUIUtility.systemCopyBuffer);
            if (data == null)
            {
                _toast = T("Clipboard has no valid FE3 save code.", "المنسوخ مش كود حفظ FE3 سليم.");
                ShowPage(Page.Saves);
                return;
            }
            _save = data;
            EnsurePhase3Defaults(_save);
            _hasSave = true;
            PersistSave();
            _toast = T($"Restored into slot {_activeSlot}: {_save.club} S{_save.season}W{_save.week}.", $"اتسترجع في خانة {_activeSlot}: {_save.club} موسم {_save.season} جولة {_save.week}.");
            ShowPage(Page.Saves);
        }

        private void RenderProfile()
        {
            AddHeader(T("MY PROFILE", "ملفي الشخصي"), $"{_save.playerName} • {CareerName(_save.career)} • {_save.position} #{_save.number} • {_save.nationality}", true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(980f, 680f), 12f);
            AddLabel(box, T($"Age {_save.myAge} • OVR {_save.myRating} • Potential {_save.myPotential} • Fitness {_save.myFitness}% • Morale {_save.myMorale}",
                $"العمر {_save.myAge} • التقييم {_save.myRating} • الإمكانات {_save.myPotential} • اللياقة {_save.myFitness}% • المعنويات {_save.myMorale}"), 25, Gold);
            AddLabel(box, T($"PAC {_save.pace}   SHO {_save.shooting}   PAS {_save.passing}   DRI {_save.dribbling}   DEF {_save.defending}   PHY {_save.physical}",
                $"سرعة {_save.pace}   تسديد {_save.shooting}   تمرير {_save.passing}   مراوغة {_save.dribbling}   دفاع {_save.defending}   قوة {_save.physical}"), 27, TextMain);
            AddLabel(box, T($"Contract: {_save.myContractYears} years • Wage ${_save.myWage}K/wk • Release clause ${_save.releaseClause:N0}K • Savings ${_save.myMoney:N0}K",
                $"العقد: {_save.myContractYears} سنين • المرتب ${_save.myWage}K/أسبوع • الشرط الجزائي ${_save.releaseClause:N0}K • مدخراتك ${_save.myMoney:N0}K"), 23, TextMuted);
            AddLabel(box, T($"Apps {_save.appearances} • Goals {_save.goals} • Clean sheets {_save.cleanSheets} • National caps {_save.nationalCaps} • National goals {_save.nationalGoals}",
                $"مباريات {_save.appearances} • أهداف {_save.goals} • شباك نظيفة {_save.cleanSheets} • مباريات دولية {_save.nationalCaps} • أهداف دولية {_save.nationalGoals}"), 23, TextMuted);
            AddRowBtn(box, T("Negotiate new contract (+wage, +2 years)", "تفاوض على عقد جديد (مرتب أعلى + سنتين)"), Emerald, TextMain, NegotiateMyContract);
            AddRowBtn(box, T("Train attributes", "درّب قدراتك"), RoyalBlue, TextMain, () => ShowPage(Page.Training));
            if (!string.IsNullOrEmpty(_toast)) AddLabel(box, _toast, 22, Emerald);
        }

        private void NegotiateMyContract()
        {
            var rng = new System.Random(Environment.TickCount);
            double chance = 0.35 + _save.boardConfidence / 200.0 + (_save.myRating - 60) / 100.0;
            if (rng.NextDouble() < chance)
            {
                _save.myWage = Mathf.RoundToInt(_save.myWage * 1.4f) + 3;
                _save.myContractYears += 2;
                _save.releaseClause = Mathf.RoundToInt(_save.releaseClause * 1.5f);
                _toast = T($"New deal! Wage ${_save.myWage}K/wk, {_save.myContractYears} years.", $"عقد جديد! المرتب ${_save.myWage}K/أسبوع، {_save.myContractYears} سنين.");
            }
            else
            {
                _save.boardConfidence = Mathf.Clamp(_save.boardConfidence - 3, 0, 100);
                _toast = T("Club said: prove it on the pitch first.", "النادي قال: اثبت نفسك في الملعب الأول.");
            }
            PersistSave(); ShowPage(Page.Profile);
        }

        private (string titleEn, string titleAr, string aEn, string aAr, string bEn, string bAr) EventText(int id)
        {
            switch (id % 6)
            {
                case 0: return ("Fans demand lower ticket prices", "الجماهير بتطالب بتخفيض التذاكر", "Cut prices (fan mood +12, less income)", "خفّض الأسعار (مزاج +12)", "Refuse (fan mood -8, board +4)", "ارفض (مزاج -8، إدارة +4)");
                case 1: return ("A youngster begs for first-team minutes", "ناشئ بيطلب فرصة مع الفريق الأول", "Promote him (squad +1 youth)", "رقّيه (ناشئ جديد للفريق)", "Loan him out (+$150K)", "أعره (+$150K)");
                case 2: return ("Local sponsor offers a quick deal", "راعي محلي عارض صفقة سريعة", "Take $400K now", "خد $400K دلوقتي", "Hold out for a bigger sponsor", "استنى راعي أكبر");
                case 3: return ("Dressing room tension after training", "توتر في أوضة اللبس بعد التدريب", "Team dinner -$60K (morale +10)", "عزومة فريق -$60K (معنويات +10)", "Hard line (morale -6, board +5)", "حزم (معنويات -6، إدارة +5)");
                case 4: return ("Media asks about your future", "الإعلام بيسأل عن مستقبلك", "Declare loyalty (fans +10)", "أعلن الولاء (جماهير +10)", "Keep options open (reputation +3)", "سيب الباب مفتوح (سمعة +3)");
                default: return ("Physio asks for new equipment", "العلاج الطبيعي طالب أجهزة جديدة", "Invest $120K (fewer injuries)", "استثمر $120K (إصابات أقل)", "Skip it (fitness -5 squad)", "عدّيها (لياقة الفريق -5)");
            }
        }

        private void RenderEvents()
        {
            AddHeader(T("EVENTS & DECISIONS", "الأحداث والقرارات"), T("Your choices move fans, board, money and morale", "قراراتك بتحرك الجماهير والإدارة والفلوس والمعنويات"), true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1020f, 680f), 14f);
            if (_save.pendingEvent < 0)
            {
                AddLabel(box, T("No pending decision. Play/simulate weeks and one will arrive.", "مفيش قرار مستني. العب أو حاكي الجولات وهيجيلك قرار."), 25, TextMuted);
            }
            else
            {
                var e = EventText(_save.pendingEvent);
                AddLabel(box, T(e.titleEn, e.titleAr), 32, Gold);
                AddRowBtn(box, T(e.aEn, e.aAr), Emerald, TextMain, () => ResolveEvent(true));
                AddRowBtn(box, T(e.bEn, e.bAr), RoyalBlue, TextMain, () => ResolveEvent(false));
            }
            foreach (var line in _save.eventLog.TakeLast(5)) AddLabel(box, line, 20, TextMuted);
            if (!string.IsNullOrEmpty(_toast)) AddLabel(box, _toast, 22, Emerald);
        }

        private void ResolveEvent(bool choseA)
        {
            int id = _save.pendingEvent % 6;
            string result = "";
            switch (id)
            {
                case 0:
                    if (choseA) { _save.ticketPrice = Mathf.Max(10, _save.ticketPrice - 5); _save.fanMood = Mathf.Clamp(_save.fanMood + 12, 0, 100); result = "Ticket prices cut, fans delighted."; }
                    else { _save.fanMood = Mathf.Clamp(_save.fanMood - 8, 0, 100); _save.boardConfidence = Mathf.Clamp(_save.boardConfidence + 4, 0, 100); result = "Prices kept, fans grumble."; }
                    break;
                case 1:
                    if (choseA) { AddYouthPlayer(); result = "Youngster promoted to first team."; }
                    else { _save.budget += 150; result = "Youngster loaned out +$150K."; }
                    break;
                case 2:
                    if (choseA) { _save.budget += 400; result = "Quick sponsor cash +$400K."; }
                    else { _save.reputation = Mathf.Min(99, _save.reputation + 2); result = "Held out for a bigger sponsor."; }
                    break;
                case 3:
                    if (choseA) { _save.budget = Mathf.Max(0, _save.budget - 60); foreach (var p in _save.squad) p.morale = Mathf.Clamp(p.morale + 10, 10, 100); result = "Team dinner fixed the mood."; }
                    else { foreach (var p in _save.squad) p.morale = Mathf.Clamp(p.morale - 6, 10, 100); _save.boardConfidence = Mathf.Clamp(_save.boardConfidence + 5, 0, 100); result = "Hard line taken."; }
                    break;
                case 4:
                    if (choseA) { _save.fanMood = Mathf.Clamp(_save.fanMood + 10, 0, 100); _save.fans += 600; result = "Loyalty declared, fans love it."; }
                    else { _save.reputation = Mathf.Min(99, _save.reputation + 3); result = "Future kept open."; }
                    break;
                default:
                    if (choseA) { _save.budget = Mathf.Max(0, _save.budget - 120); foreach (var p in _save.squad) if (p.injuredWeeks > 0) p.injuredWeeks = Mathf.Max(0, p.injuredWeeks - 1); result = "Physio upgraded, recovery faster."; }
                    else { foreach (var p in _save.squad) p.fitness = Mathf.Max(35, p.fitness - 5); result = "Physio request skipped."; }
                    break;
            }
            _save.eventLog.Add($"S{_save.season}W{_save.week}: {result}");
            while (_save.eventLog.Count > 30) _save.eventLog.RemoveAt(0);
            _save.lastEventWeek = _save.week;
            _save.pendingEvent = -1;
            _toast = result;
            PersistSave(); ShowPage(Page.Events);
        }

        private void RenderNational()
        {
            AddHeader(T("NATIONAL TEAM & CUP", "المنتخب والكأس"), $"{_save.nationality} • {ClubDisplay(_save.club)}", true, Page.Hub);
            var list = MakeScrollBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1450f, 660f));
            int threshold = 66 + (3 - _save.tier) * 2;
            AddListRow(list, _save.nationalCalled
                ? T($"CALLED UP! Caps {_save.nationalCaps} • Goals {_save.nationalGoals} • Fixtures weeks 4/8/12", $"مستدعى للمنتخب! مباريات {_save.nationalCaps} • أهداف {_save.nationalGoals} • المباريات جولات 4/8/12")
                : T($"Not called yet: need OVR {threshold} (you {_save.myRating}) as Player/GK", $"لسه مش مستدعى: محتاج تقييم {threshold} (انت {_save.myRating}) كلاعب/حارس"), Gold, CardBgAlt);
            if (!string.IsNullOrEmpty(_save.nationalLastResult))
                AddListRow(list, T($"Last: {_save.nationalLastResult}", $"آخر مباراة: {_save.nationalLastResult}"), TextMain, CardBg);
            AddListRow(list, T($"EMPIRE CUP • Wins {_save.cupWins} • Rounds every 4 weeks", $"كأس الإمبراطورية • مرات الفوز {_save.cupWins} • الأدوار كل 4 جولات"), Emerald, CardBgAlt);
            foreach (var c in _save.cup)
                AddListRow(list, $"[{c.stage}] {ClubDisplay(c.home)} vs {ClubDisplay(c.away)}" + (c.played ? $"  ({c.hg}-{c.ag}) -> {ClubDisplay(c.winner)}" : ""), c.home == _save.club || c.away == _save.club ? Gold : TextMain, CardBg);
        }

        private void RenderLegacy()
        {
            AddHeader(T("LEGACY & RECORDS", "الإرث والسجل"), T($"Legacy score {_save.legacyScore:N0}", $"نقاط الإرث {_save.legacyScore:N0}"), true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1080f, 690f), 11f);
            AddLabel(box, T($"Trophies {_save.trophies} (Cup {_save.cupWins}) • Goals {_save.goals} • Caps {_save.nationalCaps} • Apps {_save.appearances} • Rep {_save.reputation}",
                $"بطولات {_save.trophies} (كأس {_save.cupWins}) • أهداف {_save.goals} • دولي {_save.nationalCaps} • مباريات {_save.appearances} • سمعة {_save.reputation}"), 24, Gold);
            foreach (var line in _save.seasonHistory.TakeLast(6)) AddLabel(box, line, 20, TextMuted);
            foreach (var line in _save.roleHistory.TakeLast(4)) AddLabel(box, line, 20, TextMuted);
            if (!_save.retired && (_save.career == "Player" || _save.career == "Goalkeeper"))
                AddRowBtn(box, T($"Retire as legend (age {_save.myAge}) -> become Manager", $"اعتزل كأسطورة (العمر {_save.myAge}) وبقى مدرب"), Danger, TextMain, RetireNow);
            else
                AddLabel(box, _save.retired ? T("Retired legend. The empire continues under your management.", "أسطورة معتزلة. الإمبراطورية مكملة تحت إدارتك.") : T("Build your legacy season by season.", "ابنِ إرثك موسم ورا موسم."), 22, Emerald);
            if (!string.IsNullOrEmpty(_toast)) AddLabel(box, _toast, 22, Emerald);
        }

        private void RetireNow()
        {
            _save.retired = true;
            _save.career = "Manager";
            _save.roleHistory.Add($"S{_save.season}W{_save.week}: Retired at {_save.myAge} (legacy {_save.legacyScore}), became Manager");
            _save.legacyScore = ComputeLegacyScore(_save);
            _toast = T("Legend status sealed. Now manage the empire!", "مكانة الأسطورة اتختمت. دلوقتي دير الإمبراطورية!");
            PersistSave(); ShowPage(Page.Legacy);
        }

        // ---------------- QA self-test (pure, no save mutation) ----------------
        public static string QaPhase3SelfTest()
        {
            var ctrl = new GameObject("QAPhase3Tmp").AddComponent<CareerMenuController>();
            try
            {
                var data = new CareerData { club = "Street Stars", myRating = 70, trophies = 2, goals = 15, nationalCaps = 5 };
                ctrl.EnsurePhase3Defaults(data);
                string code = ctrl.MakeExportCode(data);
                var back = ctrl.ParseExportCode(code);
                bool exportOk = back != null && back.club == "Street Stars" && back.myRating == 70;
                bool tamperOk = ctrl.ParseExportCode(code.Substring(0, code.Length - 4) + "AAAA") == null;
                var p = new SquadPlayer { name = "Test Striker", pos = "ST", rating = 75, potential = 84 };
                FillAttributes(p);
                bool attrOk = p.pace > 0 && p.shooting > p.defending;
                bool legacyOk = ComputeLegacyScore(data) > 1000;
                bool eventOk = ctrl.EventText(0).titleEn.Length > 0 && ctrl.EventText(5).bAr.Length > 0;
                return $"QA_PHASE3_OK export={exportOk} tamperRejected={tamperOk} attrs={attrOk} legacy={legacyOk} events={eventOk} score={ComputeLegacyScore(data)}";
            }
            finally { UnityEngine.Object.DestroyImmediate(ctrl.gameObject); }
        }
    }
}
