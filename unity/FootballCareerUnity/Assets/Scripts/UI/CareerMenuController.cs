using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// FOOTBALL EMPIRE — Commercial Mobile uGUI Career & Menu System.
    /// Replaces legacy IMGUI OnGUI() with:
    ///   - Responsive CanvasScaler (1920x1080 landscape) + Android Safe Area inset
    ///   - Royal Navy / Gold / Emerald visual system matching official logo
    ///   - Rounded card/button sprites generated procedurally at runtime
    ///   - Epic animated Intro (skippable) + official Logo display
    ///   - 4 Career Roles (Player / Goalkeeper / Manager / President) + Role Switching/Progression
    ///   - 4 Fictional Divisions (8 clubs each = 32 clubs), TRUE paired round-robin fixtures, Promotion/Relegation
    ///   - Domestic Knockout Cup, Awards, Trophies & Achievements
    ///   - Persistent Transfer Market (Buy / Sell / Loan / Counter-offer wage negotiation)
    ///   - Club Budget, Wages, Sponsorships, Ticket Revenue, Facility Upgrades
    ///   - Training, Fitness, Morale, Injuries & Suspensions
    ///   - Atomic checksum-verified Save/Load (.tmp/.bak + SHA-256)
    ///   - Arabic/English instant toggle with mixed-string-safe RTL ArabicShaper
    ///   - AudioMixer-friendly volume channels + AndroidAutoQualityManager tier selector
    ///   - On-screen VirtualJoystick during Match play wired to PitchInputController
    /// </summary>
    public partial class CareerMenuController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<CareerMenuController>() == null)
                new GameObject("CareerMenus_uGUI").AddComponent<CareerMenuController>();
        }

        // ---------- Colors matching football_empir_logo.jpg ----------
        private static readonly Color BgDeep = new Color(0.03f, 0.06f, 0.14f, 1f);
        private static readonly Color CardBg = new Color(0.07f, 0.12f, 0.24f, 0.95f);
        private static readonly Color CardBgAlt = new Color(0.10f, 0.17f, 0.32f, 0.96f);
        private static readonly Color Gold = new Color(0.95f, 0.72f, 0.08f, 1f);
        private static readonly Color GoldDark = new Color(0.68f, 0.48f, 0.05f, 1f);
        private static readonly Color Emerald = new Color(0.10f, 0.62f, 0.34f, 1f);
        private static readonly Color RoyalBlue = new Color(0.12f, 0.39f, 0.82f, 1f);
        private static readonly Color Danger = new Color(0.80f, 0.20f, 0.22f, 1f);
        private static readonly Color TextMain = new Color(0.97f, 0.98f, 1f, 1f);
        private static readonly Color TextMuted = new Color(0.72f, 0.79f, 0.90f, 1f);

        // ---------- Save Data (JsonUtility-safe: Lists, no Dictionaries) ----------
        [Serializable] public class TeamRow { public string name; public int tier; public int played, w, d, l, gf, ga; public int Pts => w * 3 + d; public int GD => gf - ga; }
        [Serializable] public class PairFixture { public int tier; public int round; public string home; public string away; public bool played; public int hg; public int ag; }
        [Serializable] public class SquadPlayer { public string name; public string pos; public int age; public int rating; public int potential; public int fitness = 100; public int morale = 75; public int value; public int wage; public int contractYears = 3; public int injuredWeeks; public int suspended; public bool onLoan; public int goals; public int saves; public int pace, shooting, passing, dribbling, defending, physical; public string injuryType = ""; public int appearances; }
        [Serializable] public class MarketListing { public string name; public string pos; public int age; public int rating; public int value; public int wage; public string sellerClub; public bool isLoanAvailable; public bool isFreeAgent; public int potential; }
        [Serializable] public class CupMatch { public string stage; public string home; public string away; public bool played; public int hg; public int ag; public string winner; }
        [Serializable]
        public class SaveEnvelopeFE
        {
            public int schema = 2;
            public string sha256 = "";
            public string payload = "";
        }
        [Serializable]
        public class CareerData
        {
            public string career = "Player"; // Player, Goalkeeper, Manager, President
            public string playerName = "Mohammed";
            public int number = 10;
            public string position = "ST";
            public string nationality = "Egypt";
            public int tier = 3; // 0 Premier, 1 Second, 2 Third, 3 Fourth
            public string club = "Street Stars";
            public int budget = 1200; // in $K
            public int sponsorPerWeek = 80;
            public int stadiumLevel = 1;
            public int trainingLevel = 1;
            public int academyLevel = 1;
            public int week = 1;
            public int season = 1;
            public int myRating = 62;
            public int myFitness = 100;
            public int myMorale = 80;
            public int coachTrust = 65;
            public int goals;
            public int cleanSheets;
            public int trophies;
            public int fans = 5000;
            public int reputation = 45;
            public List<TeamRow> allTables = new List<TeamRow>();
            public List<PairFixture> fixtures = new List<PairFixture>();
            public List<SquadPlayer> squad = new List<SquadPlayer>();
            public List<MarketListing> market = new List<MarketListing>();
            public List<CupMatch> cup = new List<CupMatch>();
            public List<string> trophyList = new List<string>();
            public List<string> awardsList = new List<string>();
            public List<string> roleHistory = new List<string>();
            public string lang = "ar";
            public bool soundOn = true;
            public float volMaster = 1f, volMusic = 0.55f, volCrowd = 0.35f, volSfx = 0.9f;
            public int qualityTier = -1; // -1 = auto
            // Phase 2 gameplay settings
            public int difficulty = 1;      // 0 Amateur .. 3 Legendary
            public int formation = 1;       // Formation enum index (1 = 4-4-2)
            public int controlOverride = 0; // 0 career default, 1 full team, 2 single player, 3 goalkeeper, 4 spectate
            public int matchMode = 0;       // 0 full match, 1 decisive moments
            public int matchLength = 0;     // 0 = 3 min, 1 = 5 min, 2 = 8 min real time
            public int cameraMode = 0;      // v2.6: 0 Tele 1 Wide 2 ClosePro 3 EndToEnd
            // Phase 3 career progression
            public int schemaVersion = 3;
            public int myAge = 18;
            public int myPotential = 82;
            public int pace = 68, shooting = 62, passing = 60, dribbling = 64, defending = 48, physical = 58;
            public int myWage = 25; // $K/week personal wage
            public int myMoney = 100; // $K personal savings
            public int myContractYears = 3;
            public int releaseClause = 2500;
            public int appearances;
            public int assists;
            public int boardConfidence = 65;
            public int boardTarget = 4;
            public int fanMood = 65;
            public int ticketPrice = 20;
            public string sponsorName = "";
            public int sponsorWeeksLeft;
            public int sponsorBonusObjective; // target position for bonus
            public int sponsorBonus;
            public int pendingEvent = -1;
            public int lastEventWeek;
            public string incomingOfferClub = "";
            public int incomingOfferValue;
            public string incomingOfferPlayer = "";
            public int nationalCaps;
            public int nationalGoals;
            public bool nationalCalled;
            public string nationalLastResult = "";
            public int cupWins;
            public int legacyScore;
            public bool retired;
            public List<string> financeLog = new List<string>();
            public List<string> seasonHistory = new List<string>();
            public List<string> eventLog = new List<string>();
        }

        private enum Page { Intro, Main, Career, Create, Hub, Table, Transfers, Training, Squad, Finances, Trophies, Roles, Settings, Match, Saves, Profile, Events, National, Legacy }
        private Page _page = Page.Intro;
        private float _introTimer;
        private CareerData _save;
        private bool _hasSave;
        private bool _forceDecisive;
        private bool _decisiveActive;
        private string _toast = "";

        // creation temp
        private string _tmpCareer = "Player", _tmpName = "Mohammed", _tmpPos = "ST", _tmpNat = "Egypt";
        private int _tmpNumber = 10, _tmpTier = 3, _tmpClubIdx;
        private int _viewTableTier = -1;

        private static readonly string[] Positions = { "GK", "LB", "CB", "RB", "CDM", "CM", "CAM", "LW", "RW", "ST" };
        private static readonly string[] Nations = { "Egypt", "Morocco", "Algeria", "Tunisia", "Saudi Arabia", "UAE", "England", "Spain", "France", "Brazil", "Argentina" };
        private static readonly string[][] TierClubs =
        {
            GddData.ClubNames, // Premier: Mohammed GDD 8 fictional Egyptian clubs
            new[] { "River Town", "Iron Works", "Palm City", "Mountain FC", "Coastal United", "Old Bridge", "Starlight FC", "Union Park" },
            new[] { "Village Rovers", "Canal FC", "Sunrise Town", "Granite City", "Oasis United", "Market FC", "Hilltop Rovers", "Portside FC" },
            new[] { "Street Stars", "Farmers FC", "Bridge Town", "Sand Rovers", "Youth United", "Corner FC", "Valley Boys", "Dockside FC" }
        };
        private static readonly string[] FirstNames = { "Omar", "Youssef", "Karim", "Ali", "Hassan", "Tarek", "Samir", "Nabil", "Rami", "Fady", "Ziad", "Adel", "Bassem", "Sherif", "Mostafa", "Amr", "Marwan", "Hany", "Saif", "Walid" };
        private static readonly string[] LastNames = { "Hassan", "Ibrahim", "Mahmoud", "Saleh", "Nasser", "Farouk", "Aziz", "Rashid", "Khalil", "Mansour", "Saber", "Gaber", "Soliman", "Kamel", "Fawzy", "Hamdy" };

        // uGUI references
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _contentRoot;
        private RectTransform _matchOverlayRoot;
        private Font _font;
        private Sprite _cardSprite;
        private Sprite _pillSprite;
        private Sprite _circleSprite;
        private Sprite _logoSprite;
        private Text _introTitle;
        private CanvasGroup _introGroup;
        private MatchAudioDirector _audio;
        private MatchBootstrap _matchBootstrap;
        private PitchInputController _pitchInput;
        private MatchAIController _matchAI;
        private RectTransform _attackCluster;
        private RectTransform _defenseCluster;
        private RectTransform _walkoutRoot;
        private float _walkoutTimer;
        private float _shootCharge;
        private bool _shootCharging;
        private List<Vector3> _lineupSavedPos;
        private List<Quaternion> _lineupSavedRot;
        private List<Transform> _lineupPlayers;
        // P0 HUD: score bar + radar + controlled-player indicator
        private Text _scoreBarText;
        private Text _cameraBtnText;
        private RectTransform _radarRoot;
        private readonly List<RectTransform> _radarDots = new List<RectTransform>();
        private GameObject _playerRing;
        private Vector2Int _lastScreen;
        private Rect _lastSafeArea;

        private int _activeSlot = 1;
        private string SlotPath(int slot, string ext) => Path.Combine(Application.persistentDataPath, $"fe_career_slot{Mathf.Clamp(slot,1,3)}.{ext}");
        private string SavePath => SlotPath(_activeSlot, "sav");
        private string BackupPath => SlotPath(_activeSlot, "bak");
        private string TempPath => SlotPath(_activeSlot, "tmp");

        private bool Ar => _save != null && _save.lang == "ar";
        private string T(string en, string ar) => Ar ? ArabicShaper.Shape(ar) : en;
        private string TierName(int t) => t == 0 ? T("Premier Division", "الدوري الممتاز") : t == 1 ? T("Second Division", "الدرجة الثانية") : t == 2 ? T("Third Division", "الدرجة الثالثة") : T("Fourth Division", "الدرجة الرابعة");
        private string ClubDisplay(string n) { if (!Ar) return n; var g = GddData.FindClub(n); return g != null ? ArabicShaper.Shape(g.arabic) : n; }
        private string CareerName(string c) => c == "Manager" ? T("Manager", "مدرب") : c == "Goalkeeper" ? T("Goalkeeper", "حارس مرمى") : c == "President" ? T("Club President", "رئيس نادي") : T("Player", "لاعب");

        private void Awake()
        {
            Input.multiTouchEnabled = true; // joystick + buttons simultaneously (FC Mobile)
            _font = Resources.Load<Font>("ArabicFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _logoSprite = LoadLogoSprite();
            _cardSprite = CreateRoundedSprite(64, 64, 14);
            _pillSprite = CreateRoundedSprite(64, 32, 16);
            _circleSprite = CreateCircleSprite(96);

            _activeSlot = Mathf.Clamp(PlayerPrefs.GetInt("fe_active_slot", 1), 1, 3);
            MigrateLegacySaveToSlot1();
            _save = LoadSave(out _hasSave) ?? new CareerData();
            _save.allTables ??= new List<TeamRow>();
            _save.fixtures ??= new List<PairFixture>();
            _save.squad ??= new List<SquadPlayer>();
            _save.market ??= new List<MarketListing>();
            _save.cup ??= new List<CupMatch>();
            _save.trophyList ??= new List<string>();
            _save.awardsList ??= new List<string>();
            _save.roleHistory ??= new List<string>();
            EnsurePhase3Defaults(_save);
            if (string.IsNullOrEmpty(_save.lang)) _save.lang = "ar";
            if (string.IsNullOrEmpty(_save.club)) _save.club = "Street Stars";
            if (string.IsNullOrEmpty(_save.career)) _save.career = "Player";
            _save.difficulty = Mathf.Clamp(_save.difficulty, 0, 3);
            _save.formation = Mathf.Clamp(_save.formation, 0, 5);
            _save.controlOverride = Mathf.Clamp(_save.controlOverride, 0, 4);
            _save.matchMode = Mathf.Clamp(_save.matchMode, 0, 1);
            _save.matchLength = Mathf.Clamp(_save.matchLength, 0, 2);
            _save.cameraMode = Mathf.Clamp(_save.cameraMode, 0, 3);
            PlayerPrefs.SetString("fe_lang", _save.lang); PlayerPrefs.SetInt("fe_camera_mode", _save.cameraMode); PlayerPrefs.Save();
            if (_save.allTables.Count == 0) BuildAllDivisions(_save);
            if (_save.squad.Count == 0) GenerateSquad(_save);
            if (_save.market.Count == 0) RefreshMarket(_save);
            if (_save.cup.Count == 0) BuildCupBracket(_save);
            EnsurePhase3Defaults(_save);
            _viewTableTier = _save.tier;

            _audio = FindFirstObjectByType<MatchAudioDirector>();
            _matchBootstrap = FindFirstObjectByType<MatchBootstrap>();
            _pitchInput = FindFirstObjectByType<PitchInputController>();

            if (_matchBootstrap != null)
            {
                _matchBootstrap.OnMatchFinished += Handle3DMatchFinished;
            }

            if (_audio != null)
            {
                _audio.SetChannelVolumes(_save.volMaster, _save.volMusic, _save.volCrowd, _save.volSfx, _save.soundOn);
                _audio.PlayIntroMusic();
            }

            EnsureEventSystem();
            BuildCanvas();
            ShowPage(Page.Intro);
            Time.timeScale = 0f;
        }

        private void OnDestroy()
        {
            if (_matchBootstrap != null)
                _matchBootstrap.OnMatchFinished -= Handle3DMatchFinished;
        }

        private void Update()
        {
            // Safe area can change with notch/orientation: re-apply live.
            if (_safeRoot != null && (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y || Screen.safeArea != _lastSafeArea))
            {
                _lastScreen = new Vector2Int(Screen.width, Screen.height);
                _lastSafeArea = Screen.safeArea;
                ApplySafeArea(_safeRoot);
                if (_matchOverlayRoot != null) ApplySafeArea(_matchOverlayRoot);
            }
            if (_page == Page.Match) UpdateMatchHud();
            if (_walkoutTimer > 0f)
            {
                _walkoutTimer -= Time.unscaledDeltaTime;
                if (_walkoutTimer <= 0f) EndWalkout();
            }
            if (_page == Page.Match && _attackCluster != null && _defenseCluster != null)
            {
                if (_matchAI == null) _matchAI = FindFirstObjectByType<MatchAIController>();
                bool attacking = _matchAI == null || _matchAI.HomeHasPossession;
                if (_attackCluster.gameObject.activeSelf != attacking)
                    _attackCluster.gameObject.SetActive(attacking);
                if (_defenseCluster.gameObject.activeSelf == attacking)
                    _defenseCluster.gameObject.SetActive(!attacking);
            }
            if (_shootCharging)
                _shootCharge = Mathf.Clamp01(_shootCharge + Time.unscaledDeltaTime * 1.4f);
            if (_page == Page.Intro && _introGroup != null)
            {
                _introTimer += Time.unscaledDeltaTime;
                _introGroup.alpha = 1f;
                if (_introTitle != null)
                {
                    float pulse = 1f + Mathf.Sin(_introTimer * 2.2f) * 0.025f;
                    _introTitle.transform.localScale = Vector3.one * pulse;
                }
            }
        }

        // ============================================================
        // ATOMIC CHECKSUM-VERIFIED SAVE / LOAD
        // ============================================================
        private void PersistSave()
        {
            try
            {
                string payload = JsonUtility.ToJson(_save, false);
                var env = new SaveEnvelopeFE
                {
                    schema = 3,
                    payload = payload,
                    sha256 = Sha256(payload)
                };
                string json = JsonUtility.ToJson(env, false);

                using (var fs = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var sw = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    sw.Write(json);
                    sw.Flush();
                    fs.Flush(true);
                }

                if (File.Exists(SavePath))
                {
                    File.Copy(SavePath, BackupPath, true);
                    File.Delete(SavePath);
                }
                File.Move(TempPath, SavePath);
                _hasSave = true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FE Save] Failed: {ex.Message}");
            }
        }

        private CareerData LoadSave(out bool exists)
        {
            exists = false;
            var d = TryReadEnvelope(SavePath) ?? TryReadEnvelope(BackupPath);
            if (d != null) { exists = true; return d; }
            // Legacy fallback from old PlayerPrefs key
            if (PlayerPrefs.HasKey("fe_save"))
            {
                try
                {
                    var old = JsonUtility.FromJson<CareerData>(PlayerPrefs.GetString("fe_save"));
                    if (old != null) { exists = true; return old; }
                }
                catch { }
            }
            return null;
        }

        private static CareerData TryReadEnvelope(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var env = JsonUtility.FromJson<SaveEnvelopeFE>(File.ReadAllText(path, Encoding.UTF8));
                if (env == null || string.IsNullOrEmpty(env.payload)) return null;
                if (!string.Equals(env.sha256, Sha256(env.payload), StringComparison.OrdinalIgnoreCase)) return null;
                return JsonUtility.FromJson<CareerData>(env.payload);
            }
            catch { return null; }
        }

        private static string Sha256(string s)
        {
            using var sha = SHA256.Create();
            byte[] b = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
            var sb = new StringBuilder(b.Length * 2);
            foreach (byte x in b) sb.Append(x.ToString("x2"));
            return sb.ToString();
        }

        // ============================================================
        // CAREER SIMULATION (4 DIVISIONS, PAIRED FIXTURES, CUP, MARKET)
        // ============================================================
        private void StartNewCareer()
        {
            var s = new CareerData
            {
                career = _tmpCareer,
                playerName = string.IsNullOrWhiteSpace(_tmpName) ? "Mohammed" : _tmpName.Trim(),
                number = _tmpNumber,
                nationality = _tmpNat,
                tier = _tmpTier,
                position = _tmpCareer == "Goalkeeper" ? "GK" : _tmpPos,
                club = TierClubs[_tmpTier][Mathf.Clamp(_tmpClubIdx, 0, 7)],
                lang = _save.lang,
                soundOn = _save.soundOn,
                volMaster = _save.volMaster,
                volMusic = _save.volMusic,
                volCrowd = _save.volCrowd,
                volSfx = _save.volSfx,
                qualityTier = _save.qualityTier,
                difficulty = _save.difficulty, formation = _save.formation, controlOverride = _save.controlOverride,
                matchMode = _save.matchMode, matchLength = _save.matchLength,
                week = 1,
                season = 1
            };
            s.budget = s.career == "President" ? 22000 : s.career == "Manager" ? (4 - s.tier) * 2200 : 450;
            s.sponsorPerWeek = (4 - s.tier) * 65;
            s.myRating = 58 + (3 - s.tier) * 5;
            s.reputation = 40 + (3 - s.tier) * 12;
            var gdd = GddData.FindClub(s.club);
            if (gdd != null) { s.budget = gdd.budgetK; s.sponsorPerWeek = gdd.sponsorK; s.stadiumLevel = gdd.stadiumLevel; s.trainingLevel = gdd.trainingLevel; s.academyLevel = gdd.academyLevel; s.reputation = gdd.reputation; }
            s.roleHistory.Add($"S1: {s.career} @ {s.club}");

            BuildAllDivisions(s);
            GenerateSquad(s);
            RefreshMarket(s);
            BuildCupBracket(s);
            InitPhase3ForNewCareer(s);

            _save = s;
            _viewTableTier = s.tier;
            PersistSave();
            _toast = T("New empire begun! Lead your club to glory.", "بدأت إمبراطوريتك! قُد ناديك للمجد.");
            ShowPage(Page.Hub);
        }

        private static void BuildAllDivisions(CareerData s)
        {
            s.allTables.Clear();
            s.fixtures.Clear();
            for (int tier = 0; tier < 4; tier++)
            {
                var clubs = TierClubs[tier];
                foreach (var c in clubs) s.allTables.Add(new TeamRow { name = c, tier = tier });

                // True double round-robin pairing (14 rounds for 8 teams)
                var rot = new List<string>(clubs);
                int n = rot.Count;
                for (int r = 0; r < n - 1; r++)
                {
                    for (int m = 0; m < n / 2; m++)
                    {
                        string h = rot[m], a = rot[n - 1 - m];
                        s.fixtures.Add(new PairFixture { tier = tier, round = r + 1, home = h, away = a });
                        s.fixtures.Add(new PairFixture { tier = tier, round = r + n, home = a, away = h });
                    }
                    string last = rot[n - 1];
                    rot.RemoveAt(n - 1);
                    rot.Insert(1, last);
                }
            }
        }

        private static void GenerateSquad(CareerData s)
        {
            s.squad.Clear();
            if (GddData.FindClub(s.club) != null)
            {
                foreach (var gp in GddData.Players.Where(x => x.club == s.club))
                    s.squad.Add(new SquadPlayer { name = gp.name, pos = gp.pos, age = gp.age, rating = gp.rating, potential = gp.potential, value = gp.valueK, wage = gp.wageK, contractYears = gp.contractYears });
                return;
            }
            var rng = new System.Random(1000 + s.tier * 97 + s.club.GetHashCode());
            string[] squadPositions = { "GK", "GK", "LB", "CB", "CB", "CB", "RB", "CDM", "CM", "CM", "CAM", "LW", "RW", "ST", "ST", "ST" };
            foreach (var pos in squadPositions)
            {
                int age = rng.Next(18, 32);
                int r = 54 + (3 - s.tier) * 6 + rng.Next(0, 12);
                s.squad.Add(new SquadPlayer
                {
                    name = FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)],
                    pos = pos,
                    age = age,
                    rating = r,
                    potential = Mathf.Min(95, r + (age <= 22 ? rng.Next(6, 15) : rng.Next(0, 5))),
                    value = Mathf.Max(80, (r - 40) * 35),
                    wage = Mathf.Max(8, (r - 40) * 2),
                    contractYears = rng.Next(1, 5)
                });
            }
        }

        private static void RefreshMarket(CareerData s)
        {
            s.market.Clear();
            if (GddData.FindClub(s.club) != null)
            {
                var pool = GddData.Players.Where(x => x.club != s.club).ToList();
                var mrng = new System.Random(s.season * 1000 + s.week * 53 + 7);
                for (int i = 0; i < 8 && pool.Count > 0; i++)
                {
                    var gp = pool[mrng.Next(pool.Count)]; pool.Remove(gp);
                    s.market.Add(new MarketListing { name = gp.name, pos = gp.pos, age = gp.age, rating = gp.rating, value = gp.valueK, wage = gp.wageK, sellerClub = gp.club, isLoanAvailable = gp.age <= 24 });
                }
                return;
            }
            var rng = new System.Random(s.season * 1000 + s.week * 53 + 7);
            for (int i = 0; i < 8; i++)
            {
                string pos = Positions[rng.Next(Positions.Length)];
                int age = rng.Next(18, 31);
                int rating = Mathf.Clamp(58 + (3 - s.tier) * 5 + rng.Next(-4, 15), 52, 92);
                int val = Mathf.Max(120, (rating - 42) * 45);
                s.market.Add(new MarketListing
                {
                    name = FirstNames[rng.Next(FirstNames.Length)] + " " + LastNames[rng.Next(LastNames.Length)],
                    pos = pos,
                    age = age,
                    rating = rating,
                    value = val,
                    wage = Mathf.Max(10, (rating - 42) * 3),
                    sellerClub = TierClubs[rng.Next(4)][rng.Next(8)],
                    isLoanAvailable = age <= 24 || rng.NextDouble() < 0.4
                });
            }
        }

        private static void BuildCupBracket(CareerData s)
        {
            s.cup.Clear();
            var pool = new List<string> { s.club };
            var rng = new System.Random(s.season * 331);
            while (pool.Count < 8)
            {
                string pick = TierClubs[rng.Next(4)][rng.Next(8)];
                if (!pool.Contains(pick)) pool.Add(pick);
            }
            for (int i = 0; i < 8; i += 2)
                s.cup.Add(new CupMatch { stage = "QF", home = pool[i], away = pool[i + 1] });
        }

        private void SimulateWeek(int? overrideHomeGoals = null, int? overrideAwayGoals = null)
        {
            var rng = new System.Random(Environment.TickCount ^ (_save.week * 31));
            var roundFx = _save.fixtures.Where(f => f.round == _save.week && !f.played).ToList();

            foreach (var fx in roundFx)
            {
                int hg = PoissonGoals(rng, 1.25f + GddData.HomeAdvantageAttackBonus / 10f);
                int ag = PoissonGoals(rng, 1.15f);
                bool involvesUser = fx.tier == _save.tier && (fx.home == _save.club || fx.away == _save.club);

                if (involvesUser)
                {
                    if (overrideHomeGoals.HasValue && overrideAwayGoals.HasValue)
                    {
                        hg = overrideHomeGoals.Value;
                        ag = overrideAwayGoals.Value;
                    }
                    else
                    {
                        int strBoost = Mathf.Clamp((TeamStrength() - 62) / 10, -1, 2);
                        if (fx.home == _save.club) hg = Mathf.Clamp(hg + strBoost, 0, 5);
                        else ag = Mathf.Clamp(ag + strBoost, 0, 5);
                    }
                    int myG = fx.home == _save.club ? hg : ag;
                    int oppG = fx.home == _save.club ? ag : hg;
                    _save.budget += GddData.MatchdayBaseRevenueK + 120 * _save.stadiumLevel + (int)(1.5f * _save.coachTrust) + _save.sponsorPerWeek + (myG > oppG ? 120 : myG == oppG ? 50 : 0);
                    _save.fans = Mathf.Max(800, _save.fans + (myG > oppG ? 420 : myG == oppG ? 80 : -180));
                    if (_save.career == "Player") _save.goals += _save.position == "GK" ? 0 : Mathf.Min(myG, rng.Next(0, 2));
                    if (_save.career == "Goalkeeper" && oppG == 0) _save.cleanSheets++;
                    _save.coachTrust = Mathf.Clamp(_save.coachTrust + (myG > oppG ? 4 : myG == oppG ? 1 : -2), 10, 100);
                    _toast = T($"W{_save.week}: {fx.home} {hg}-{ag} {fx.away}", $"الجولة {_save.week}: {fx.home} {hg}-{ag} {fx.away}");
                    Phase3OnUserResult(myG, oppG, rng);
                }

                fx.played = true; fx.hg = hg; fx.ag = ag;
                ApplyTableResult(fx.tier, fx.home, hg, ag);
                ApplyTableResult(fx.tier, fx.away, ag, hg);
            }

            // Deduct weekly wages
            int totalWages = _save.squad.Sum(p => p.wage);
            _save.budget = Mathf.Max(0, _save.budget - totalWages / 4);
            Phase3WeeklyFinance(totalWages / 4);

            // Recovery & random injury/suspension
            foreach (var p in _save.squad)
            {
                if (p.injuredWeeks > 0) { p.injuredWeeks--; if (p.injuredWeeks == 0) p.injuryType = ""; }
                if (p.suspended > 0) p.suspended--;
                p.fitness = Mathf.Min(100, p.fitness + 8 + _save.trainingLevel * 2);
            }
            if (rng.NextDouble() < 0.22 && _save.squad.Count > 0)
            {
                var p = _save.squad[rng.Next(_save.squad.Count)];
                if (p.injuredWeeks == 0) { p.injuredWeeks = rng.Next(1, 5); p.injuryType = InjuryTypes[rng.Next(InjuryTypes.Length)]; p.fitness = Mathf.Min(p.fitness, 55); }
            }
            if (rng.NextDouble() < 0.14 && _save.squad.Count > 0)
                _save.squad[rng.Next(_save.squad.Count)].suspended = 1;

            AdvanceCupRound(rng);
            Phase3WeeklySystems(rng);
            if (_save.week % 3 == 0) RefreshMarket(_save);

            _save.week++;
            if (_save.week > 14) EndSeason();
            PersistSave();
        }

        private static int PoissonGoals(System.Random rng, float lambda)
        {
            double l = Math.Exp(-lambda), p = 1.0; int k = 0;
            do { k++; p *= rng.NextDouble(); } while (p > l && k < 6);
            return Math.Min(5, k - 1);
        }
        private void ApplyTableResult(int tier, string clubName, int gf, int ga)
        {
            var row = _save.allTables.FirstOrDefault(r => r.tier == tier && r.name == clubName);
            if (row == null) return;
            row.played++; row.gf += gf; row.ga += ga;
            if (gf > ga) row.w++; else if (gf == ga) row.d++; else row.l++;
        }

        private void AdvanceCupRound(System.Random rng)
        {
            var open = _save.cup.Where(c => !c.played).ToList();
            if (open.Count == 0 || _save.week % 4 != 0) return;

            var winners = new List<string>();
            foreach (var m in open)
            {
                int hg = rng.Next(0, 4), ag = rng.Next(0, 4);
                if (hg == ag) { if (rng.Next(2) == 0) hg++; else ag++; }
                m.played = true; m.hg = hg; m.ag = ag; m.winner = hg > ag ? m.home : m.away;
                winners.Add(m.winner);
            }
            string stage = open[0].stage;
            if (winners.Count == 1)
            {
                if (winners[0] == _save.club)
                {
                    _save.trophies++; _save.cupWins++;
                    _save.trophyList.Add($"S{_save.season} Empire Cup");
                    _save.budget += 1200;
                    _toast += T(" | CUP CHAMPIONS!", " | بطل الكأس!");
                }
            }
            else
            {
                string nextStage = stage == "QF" ? "SF" : "FINAL";
                for (int i = 0; i + 1 < winners.Count; i += 2)
                    _save.cup.Add(new CupMatch { stage = nextStage, home = winners[i], away = winners[i + 1] });
            }
        }

        private void EndSeason()
        {
            var myTable = _save.allTables.Where(r => r.tier == _save.tier)
                .OrderByDescending(r => r.Pts).ThenByDescending(r => r.GD).ThenByDescending(r => r.gf).ToList();
            int pos = myTable.FindIndex(r => r.name == _save.club) + 1;

            if (pos == 1)
            {
                _save.trophies++;
                _save.trophyList.Add($"S{_save.season} - {TierName(_save.tier)}");
                _save.awardsList.Add($"S{_save.season} Golden Trophy");
                _save.budget += (4 - _save.tier) * 1000;
                _save.reputation = Mathf.Min(99, _save.reputation + 10);
            }
            if (_save.goals >= 10)
            {
                _save.awardsList.Add($"S{_save.season} Top Scorer ({_save.goals})");
            }

            if (pos <= 2 && _save.tier > 0) { _save.tier--; _toast = T("PROMOTED!", "تهانينا! صعدت!"); }
            else if (pos >= 7 && _save.tier < 3) { _save.tier++; _toast = T("Relegated.", "هبط الفريق."); }
            else _toast = T($"Season {_save.season} ended (#{pos}).", $"انتهى الموسم {_save.season} (المركز {pos}).");

            Phase3EndSeason(pos);
            foreach (var p in _save.squad) { p.age++; if (p.age <= GddData.YouthGrowthEndAge && p.rating < p.potential) p.rating++; if (p.age >= GddData.PlayerAgeDeclineStart && p.rating > 45) p.rating--; p.contractYears = Mathf.Max(0, p.contractYears - 1); p.fitness = 100; }
            // Expired contracts leave on a free (keep at least 11); loans return
            var leaving = _save.squad.Where(p => p.onLoan || p.contractYears <= 0).ToList();
            foreach (var p in leaving) { if (_save.squad.Count <= 11) break; _save.squad.Remove(p); AddFinanceLog($"OUT free/loan return: {p.name}"); }
            while (_save.squad.Count < 16) AddYouthPlayer();
            _save.season++; _save.week = 1;
            BuildAllDivisions(_save);
            BuildCupBracket(_save);
            RefreshMarket(_save);
            // Keep user's club in its new tier if promoted/relegated
            if (!_save.allTables.Any(r => r.tier == _save.tier && r.name == _save.club))
            {
                var slot = _save.allTables.FirstOrDefault(r => r.tier == _save.tier);
                if (slot != null)
                {
                    string oldName = slot.name;
                    slot.name = _save.club;
                    foreach (var f in _save.fixtures.Where(x => x.tier == _save.tier))
                    {
                        if (f.home == oldName) f.home = _save.club;
                        if (f.away == oldName) f.away = _save.club;
                    }
                }
            }
        }

        private void Handle3DMatchFinished(int hg, int ag)
        {
            MatchPhase2Controller.Instance?.SetMatchActive(false);
            if (_decisiveActive)
            {
                _decisiveActive = false;
                _toast = T($"Decisive moment finished {hg}-{ag}", $"انتهت اللحظة الحاسمة {hg}-{ag}");
                Time.timeScale = 0f;
                ShowPage(_hasSave ? Page.Hub : Page.Main);
                return;
            }
            if (!_hasSave || _save.fixtures.Count == 0)
            {
                Time.timeScale = 0f;
                ShowPage(Page.Main);
                return;
            }
            SimulateWeek(hg, ag);
            Time.timeScale = 0f;
            ShowPage(Page.Hub);
        }

        private int TeamStrength()
        {
            if (_save.squad.Count == 0) return _save.myRating;
            return Mathf.RoundToInt((float)_save.squad.Average(p => p.rating));
        }

        private void EnsureEventSystem()
        {
            // Scene EventSystem uses InputSystemUIInputModule; guarantee a working
            // module exists so uGUI buttons (PLAY MATCH etc.) receive touches.
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                go.AddComponent<StandaloneInputModule>();
            }
            else if (es.GetComponent<BaseInputModule>() == null)
            {
                es.gameObject.AddComponent<StandaloneInputModule>();
            }
            es.enabled = true;
        }

        private void SetSceneMatchHudVisible(bool visible)
        {
            // Hide the scene match HUD canvas (score/clock/PASS/SHOOT/CREDITS)
            // behind menu pages; show it only during the match.
            foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (c == _canvas) continue;
                if (c.gameObject.name == "FootballEmpire_Canvas") continue;
                c.gameObject.SetActive(visible);
            }
        }

        private void EnterMatch()
        {
            try
            {
                if (_pitchInput == null) _pitchInput = FindFirstObjectByType<PitchInputController>();
                if (_matchBootstrap == null) _matchBootstrap = FindFirstObjectByType<MatchBootstrap>();
                if (_save == null) _save = new CareerData();
                if (_save.fixtures == null) _save.fixtures = new List<PairFixture>();

                MatchControlMode ctrlMode = _save.controlOverride switch
                {
                    1 => MatchControlMode.FullTeam,
                    2 => MatchControlMode.LockToPlayer,
                    3 => MatchControlMode.LockToGoalkeeper,
                    4 => MatchControlMode.Spectate,
                    _ => _save.career switch
                    {
                        "Goalkeeper" => MatchControlMode.LockToGoalkeeper,
                        "Player" => MatchControlMode.LockToPlayer,
                        "President" => MatchControlMode.Spectate,
                        _ => MatchControlMode.FullTeam
                    }
                };

                var fx = _save.fixtures.FirstOrDefault(f => f.tier == _save.tier && f.round == _save.week && (f.home == _save.club || f.away == _save.club));
                if (_matchBootstrap != null)
                {
                    _matchBootstrap.SetTeamNames(fx != null ? fx.home : _save.club, fx != null ? fx.away : "RIVALS");
                    _matchBootstrap.ResetMatch();
                }
                _pitchInput?.ApplyControlMode(ctrlMode);
                FindFirstObjectByType<CameraRigController>()?.SetViewMode((MatchCameraMode)Mathf.Clamp(_save.cameraMode, 0, 3));
                // Phase 2: difficulty / formations / laws / decisive moments.
                _decisiveActive = _forceDecisive || _save.matchMode == 1;
                _forceDecisive = false;
                var awayFormation = (Formation)((_save.week + _save.season * 2) % 6);
                float realMinutes = _save.matchLength == 1 ? 5f : _save.matchLength == 2 ? 8f : 3f;
                MatchPhase2Controller.Instance?.Configure(
                    (DifficultyLevel)_save.difficulty, (Formation)_save.formation, awayFormation,
                    _decisiveActive, ctrlMode, realMinutes);
                _audio?.StopMusic();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FE] EnterMatch setup failed, opening match anyway: {ex}");
            }
            finally
            {
                // Always open the match page even if setup hiccups.
                ShowPage(Page.Match);
                StartWalkout();
            }
        }

        // ============================================================
        // COMMERCIAL uGUI BUILDER (SAFE AREA + ROUNDED CARDS + RTL)
        // ============================================================
        private void BuildCanvas()
        {
            var cGo = new GameObject("FootballEmpire_Canvas");
            if (Application.isPlaying) DontDestroyOnLoad(cGo);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 50;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Backdrop for menu pages
            _contentRoot = MakeRect("MenuRoot", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bgImg = _contentRoot.gameObject.AddComponent<Image>();
            bgImg.color = BgDeep;

            // Safe area inset inside menu
            _safeRoot = MakeRect("SafeArea", _contentRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ApplySafeArea(_safeRoot);

            // Match HUD overlay (transparent, only MENU button + VirtualJoystick)
            _matchOverlayRoot = MakeRect("MatchOverlay", cGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ApplySafeArea(_matchOverlayRoot);
            BuildMatchOverlay();
        }

        private void BuildMatchOverlay()
        {
            ClearChildren(_matchOverlayRoot);
            var menuBtn = MakeButton(_matchOverlayRoot, T("PAUSE / MENU", "القائمة"), CardBgAlt, Gold, () =>
            {
                _audio?.PlayUiClick();
                Time.timeScale = 0f;
                MatchPhase2Controller.Instance?.SetMatchActive(false);
                ShowPage(Page.Hub);
            }, 220f, 64f);
            var rt = menuBtn.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.02f, 0.96f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = Vector2.zero;

            // v2.6 camera selector (4 modes) top-right, tap to cycle.
            var camBtn = MakeButton(_matchOverlayRoot, "", CardBgAlt, Gold, () =>
            {
                _audio?.PlayUiClick();
                var rig = FindFirstObjectByType<CameraRigController>();
                if (rig != null)
                {
                    var mode = rig.CycleViewMode();
                    _save.cameraMode = (int)mode; PersistSave();
                }
                RefreshCameraButtonLabel();
            }, 300f, 64f);
            var crt = camBtn.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.98f, 0.96f);
            crt.pivot = new Vector2(1f, 1f);
            crt.anchoredPosition = Vector2.zero;
            _cameraBtnText = camBtn.GetComponentInChildren<Text>();
            RefreshCameraButtonLabel();

            // Floating Touch Joystick on bottom-left (missing in original MatchScene.unity!)
            var joyBg = MakeRect("TouchJoystick", _matchOverlayRoot, new Vector2(0.04f, 0.08f), new Vector2(0.04f, 0.08f), new Vector2(100f, 100f), new Vector2(210f, 210f));
            var joyBgImg = joyBg.gameObject.AddComponent<Image>();
            joyBgImg.sprite = _circleSprite;
            joyBgImg.color = new Color(1f, 1f, 1f, 0.16f);

            var joyKnob = MakeRect("Handle", joyBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88f, 88f));
            var knobImg = joyKnob.gameObject.AddComponent<Image>();
            knobImg.sprite = _circleSprite;
            knobImg.color = new Color(Gold.r, Gold.g, Gold.b, 0.85f);

            var vj = joyBg.gameObject.AddComponent<VirtualJoystick>();
            vj.background = joyBg;
            vj.handle = joyKnob;
            vj.handleRange = 64f;
            vj.pitchInput = _pitchInput ?? FindFirstObjectByType<PitchInputController>();
            BuildScoreBarAndRadar();
            BuildFcClusters();
        }


        // ---------- P0: score bar, radar, controlled-player ring ----------
        private void RefreshCameraButtonLabel()
        {
            if (_cameraBtnText == null) return;
            var rig = FindFirstObjectByType<CameraRigController>();
            var mode = rig != null ? rig.ViewMode : (MatchCameraMode)Mathf.Clamp(_save != null ? _save.cameraMode : 0, 0, 3);
            _cameraBtnText.text = Ar ? ArabicShaper.Shape("الكاميرا: " + CameraRigController.ModeLabel(mode, true)) : "CAMERA: " + CameraRigController.ModeLabel(mode, false);
        }

        private void BuildScoreBarAndRadar()
        {
            // Score bar top-center inside safe area
            var bar = MakeRect("ScoreBar", _matchOverlayRoot, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(760f, 72f));
            var barImg = bar.gameObject.AddComponent<Image>();
            barImg.sprite = _pillSprite; barImg.type = Image.Type.Sliced;
            barImg.color = new Color(0.03f, 0.06f, 0.14f, 0.88f);
            barImg.raycastTarget = false;
            _scoreBarText = MakeText(bar, "", 34, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetStretch(_scoreBarText.rectTransform, 16f);
            _scoreBarText.raycastTarget = false;

            // Radar bottom-center (FC Mobile style): pitch outline + dots
            _radarRoot = MakeRect("Radar", _matchOverlayRoot, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(300f, 196f));
            var radarImg = _radarRoot.gameObject.AddComponent<Image>();
            radarImg.sprite = _cardSprite; radarImg.type = Image.Type.Sliced;
            radarImg.color = new Color(0.02f, 0.16f, 0.07f, 0.72f);
            radarImg.raycastTarget = false;
            var half = MakeRect("HalfLine", _radarRoot, new Vector2(0.5f, 0.04f), new Vector2(0.5f, 0.96f), Vector2.zero, new Vector2(3f, 0f));
            var halfImg = half.gameObject.AddComponent<Image>();
            halfImg.color = new Color(1f, 1f, 1f, 0.45f); halfImg.raycastTarget = false;
            _radarDots.Clear();
            for (int i = 0; i < 23; i++) // 22 players + ball
            {
                var dot = MakeRect("Dot" + i, _radarRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13f, 13f));
                var dImg = dot.gameObject.AddComponent<Image>();
                dImg.sprite = _circleSprite; dImg.raycastTarget = false;
                dImg.color = i == 22 ? Color.white : (i < 11 ? new Color(0.25f, 0.55f, 1f) : new Color(1f, 0.30f, 0.28f));
                _radarDots.Add(dot);
            }
            EnsurePlayerRing();
            UpdateMatchHud(); // populate score/radar immediately, not next frame
        }

        private void EnsurePlayerRing()
        {
            if (_playerRing != null) return;
            _playerRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _playerRing.name = "ControlledPlayerRing";
            var col = _playerRing.GetComponent<Collider>();
            if (col != null) Destroy(col);
            _playerRing.transform.localScale = new Vector3(1.5f, 0.03f, 1.5f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = new Color(1f, 0.78f, 0.10f, 0.9f);
            _playerRing.GetComponent<Renderer>().material = mat;
            _playerRing.SetActive(false);
        }

        private void UpdateMatchHud()
        {
            if (_matchBootstrap == null) _matchBootstrap = FindFirstObjectByType<MatchBootstrap>();
            if (_scoreBarText != null && _matchBootstrap != null)
                _scoreBarText.text = $"{ClubDisplay(_matchBootstrap.HomeLabel)}  {_matchBootstrap.HomeGoals} - {_matchBootstrap.AwayGoals}  {ClubDisplay(_matchBootstrap.AwayLabel)}    {_matchBootstrap.ClockLabel}";

            // Radar dots from live transforms (pitch 105x68 -> radar rect)
            if (_radarRoot != null && _radarDots.Count == 23)
            {
                int idx = 0;
                foreach (var teamName in new[] { "HomeTeam", "AwayTeam" })
                {
                    var team = GameObject.Find(teamName);
                    for (int i = 0; i < 11; i++, idx++)
                    {
                        var dot = _radarDots[idx];
                        if (team == null || i >= team.transform.childCount) { dot.gameObject.SetActive(false); continue; }
                        dot.gameObject.SetActive(true);
                        var pos = team.transform.GetChild(i).position;
                        dot.anchoredPosition = new Vector2(
                            Mathf.Clamp(pos.x / 105f, -0.48f, 0.48f) * 300f,
                            Mathf.Clamp(pos.z / 68f, -0.46f, 0.46f) * 196f);
                    }
                }
                var ball = GameObject.Find("Ball");
                var ballDot = _radarDots[22];
                ballDot.gameObject.SetActive(ball != null);
                if (ball != null)
                    ballDot.anchoredPosition = new Vector2(
                        Mathf.Clamp(ball.transform.position.x / 105f, -0.48f, 0.48f) * 300f,
                        Mathf.Clamp(ball.transform.position.z / 68f, -0.46f, 0.46f) * 196f);
            }

            // Gold ring under the controlled player, pulsing
            EnsurePlayerRing();
            if (_pitchInput == null) _pitchInput = FindFirstObjectByType<PitchInputController>();
            var actor = _pitchInput != null ? _pitchInput.ActiveControlledActor : null;
            if (_playerRing != null)
            {
                _playerRing.SetActive(actor != null && _walkoutTimer <= 0f);
                if (actor != null)
                {
                    var p = actor.position;
                    _playerRing.transform.position = new Vector3(p.x, 0.06f, p.z);
                    float pulse = 1.45f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f;
                    _playerRing.transform.localScale = new Vector3(pulse, 0.03f, pulse);
                }
            }
        }

        // Fast first play: one tap from intro straight into a match (offline, defaults if no save)
        private void QuickPlay()
        {
            try
            {
                if (_save.allTables.Count == 0) BuildAllDivisions(_save);
                if (_save.squad.Count == 0) GenerateSquad(_save);
                if (_save.market.Count == 0) RefreshMarket(_save);
                if (_save.cup.Count == 0) BuildCupBracket(_save);
            }
            catch (Exception ex) { Debug.LogError($"[FE] QuickPlay setup: {ex.Message}"); }
            EnterMatch();
            EndWalkout(); // skip ceremony: playing within seconds
        }

        private void DecisivePlay()
        {
            _forceDecisive = true;
            QuickPlay();
        }

        // ---------- FC Mobile attack / defense button clusters ----------
        private void BuildFcClusters()
        {
            // Hide the old rectangular scene buttons; score/clock stay.
            foreach (var name in new[] { "PassButton", "ShootButton", "TackleButton", "SwitchButton", "CreditsButton" })
            {
                var old = GameObject.Find(name);
                if (old != null) old.SetActive(false);
            }
            if (_pitchInput == null) _pitchInput = FindFirstObjectByType<PitchInputController>();
            if (_matchAI == null) _matchAI = FindFirstObjectByType<MatchAIController>();

            _attackCluster = MakeRect("AttackCluster", _matchOverlayRoot, new Vector2(1f,0f), new Vector2(1f,0f), Vector2.zero, Vector2.zero);
            _defenseCluster = MakeRect("DefenseCluster", _matchOverlayRoot, new Vector2(1f,0f), new Vector2(1f,0f), Vector2.zero, Vector2.zero);

            // Attack (FC Mobile layout): SHOOT big, PASS, THROUGH, SPRINT/SKILL
            MakeFcButton(_attackCluster, T("SHOOT", "تسديد"), new Color(0.85f, 0.16f, 0.18f, 0.88f),
                new Vector2(-150f, 170f), 185f,
                onDown: () => { _shootCharging = true; _shootCharge = 0.25f; },
                onUp: () => { _shootCharging = false; _pitchInput?.ActionShoot(Mathf.Max(0.45f, _shootCharge)); });
            MakeFcButton(_attackCluster, T("PASS", "تمرير"), new Color(0.10f, 0.62f, 0.34f, 0.88f),
                new Vector2(-330f, 120f), 145f,
                onDown: () => _pitchInput?.ActionPass(false), onUp: null);
            MakeFcButton(_attackCluster, T("THROUGH", "بينية"), new Color(0.12f, 0.39f, 0.82f, 0.88f),
                new Vector2(-270f, 285f), 135f,
                onDown: () => _pitchInput?.ActionPass(true), onUp: null);
            MakeFcButton(_attackCluster, T("CROSS", "عرضية"), new Color(0.55f, 0.28f, 0.78f, 0.88f),
                new Vector2(-465f, 275f), 122f,
                onDown: () => _pitchInput?.ActionCross(), onUp: null);
            MakeFcButton(_attackCluster, T("SPRINT", "سرعة"), new Color(0.95f, 0.72f, 0.08f, 0.88f),
                new Vector2(-110f, 360f), 125f,
                onDown: () => _pitchInput?.SetSprint(true),
                onUp: () => _pitchInput?.SetSprint(false));

            MakeFcButton(_attackCluster, T("SKILL", "مهارة"), new Color(0.85f, 0.45f, 0.10f, 0.88f),
                new Vector2(-585f, 150f), 118f,
                onDown: () => _pitchInput?.ActionSkill(), onUp: null);

            // Defense: PRESS/TACKLE big, SWITCH, CONTAIN, 2ND DEF
            MakeFcButton(_defenseCluster, T("PRESS", "ضغط"), new Color(0.85f, 0.16f, 0.18f, 0.88f),
                new Vector2(-150f, 170f), 185f,
                onDown: () => _pitchInput?.ActionTackle(), onUp: null);
            MakeFcButton(_defenseCluster, T("SWITCH", "تبديل"), new Color(0.10f, 0.62f, 0.34f, 0.88f),
                new Vector2(-330f, 120f), 145f,
                onDown: () => _pitchInput?.ActionSwitchPlayer(), onUp: null);
            MakeFcButton(_defenseCluster, T("CONTAIN", "احتواء"), new Color(0.12f, 0.39f, 0.82f, 0.88f),
                new Vector2(-270f, 285f), 135f,
                onDown: () => _pitchInput?.SetSprint(true),
                onUp: () => _pitchInput?.SetSprint(false));
            MakeFcButton(_defenseCluster, T("2ND DEF", "مدافع 2"), new Color(0.95f, 0.72f, 0.08f, 0.88f),
                new Vector2(-110f, 360f), 125f,
                onDown: () => _matchAI?.TriggerSecondDefenderPress(true),
                onUp: () => _matchAI?.TriggerSecondDefenderPress(false));

            _defenseCluster.gameObject.SetActive(false);
        }

        private void MakeFcButton(RectTransform cluster, string label, Color bg,
                                  Vector2 pos, float size, Action onDown, Action onUp)
        {
            // EnsureVisible: never clipped by safe-area edge on any aspect ratio
            pos.x = Mathf.Min(pos.x, -size * 0.5f - 14f);
            pos.y = Mathf.Max(pos.y, size * 0.5f + 14f);
            var rt = MakeRect("FcBtn_" + label, cluster, new Vector2(1f,0f), new Vector2(1f,0f), pos, new Vector2(size, size));
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _circleSprite;
            img.color = bg;
            var ring = MakeRect("Ring", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var ringImg = ring.gameObject.AddComponent<Image>();
            ringImg.sprite = _circleSprite;
            ringImg.color = new Color(1f, 1f, 1f, 0.18f);
            ring.localScale = Vector3.one * 1.07f;
            ring.SetAsFirstSibling();
            var t = MakeText(rt, label, 27, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetStretch(t.rectTransform, 6f);
            var trigger = rt.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => { _audio?.PlayUiClick(); onDown?.Invoke(); });
            trigger.triggers.Add(down);
            if (onUp != null)
            {
                var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                up.callback.AddListener(_ => onUp.Invoke());
                trigger.triggers.Add(up);
                // Multi-touch safety: sliding off a hold-button releases it (no stuck sprint)
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
                exit.callback.AddListener(_ => { if (!_shootCharging) onUp.Invoke(); });
                trigger.triggers.Add(exit);
            }
        }

        // ---------- Team walkout with club crests ----------
        private void StartWalkout()
        {
            try
            {
                Time.timeScale = 0f;
                _walkoutTimer = 4.2f;
                var fx = _save.fixtures.FirstOrDefault(f => f.tier == _save.tier && f.round == _save.week && (f.home == _save.club || f.away == _save.club));
                string home = fx != null ? fx.home : _save.club;
                string away = fx != null ? fx.away : "RIVALS";

                // Line both teams up at the center circle facing the camera.
                _lineupPlayers = new List<Transform>();
                _lineupSavedPos = new List<Vector3>();
                _lineupSavedRot = new List<Quaternion>();
                LineUpTeam("HomeTeam", -1.6f);
                LineUpTeam("AwayTeam", 1.6f);

                if (_walkoutRoot != null) Destroy(_walkoutRoot.gameObject);
                _walkoutRoot = MakeRect("Walkout", _canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var dim = _walkoutRoot.gameObject.AddComponent<Image>();
                dim.color = new Color(0.02f, 0.04f, 0.10f, 0.55f);

                var title = MakeText(_walkoutRoot, T("MATCHDAY", "يوم المباراة"), 44, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
                SetAnchor(title.rectTransform, new Vector2(0.5f, 0.86f), new Vector2(900f, 80f));

                MakeCrest(_walkoutRoot, home, new Vector2(0.30f, 0.58f));
                MakeCrest(_walkoutRoot, away, new Vector2(0.70f, 0.58f));

                var vs = MakeText(_walkoutRoot, "VS", 72, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
                SetAnchor(vs.rectTransform, new Vector2(0.5f, 0.58f), new Vector2(220f, 110f));

                var homeTxt = MakeText(_walkoutRoot, home, 40, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
                SetAnchor(homeTxt.rectTransform, new Vector2(0.30f, 0.36f), new Vector2(640f, 70f));
                var awayTxt = MakeText(_walkoutRoot, away, 40, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
                SetAnchor(awayTxt.rectTransform, new Vector2(0.70f, 0.36f), new Vector2(640f, 70f));

                var div = MakeText(_walkoutRoot, TierName(_save.tier) + "  •  " + T("Week ", "الأسبوع ") + _save.week,
                    30, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
                SetAnchor(div.rectTransform, new Vector2(0.5f, 0.24f), new Vector2(900f, 60f));

                var skip = MakeButton(_walkoutRoot, T("KICK OFF", "ابدأ المباراة"), Gold, BgDeep, EndWalkout, 320f, 76f);
                SetAnchor(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0.12f), new Vector2(320f, 76f));
                _audio?.PlayIntroMusic();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FE] Walkout failed, kicking off: {ex}");
                EndWalkout();
            }
        }

        private void LineUpTeam(string teamName, float x)
        {
            var team = GameObject.Find(teamName);
            if (team == null) return;
            for (int i = 0; i < team.transform.childCount && i < 11; i++)
            {
                var p = team.transform.GetChild(i);
                _lineupPlayers.Add(p);
                _lineupSavedPos.Add(p.position);
                _lineupSavedRot.Add(p.rotation);
                p.position = new Vector3(x, 0f, -16f + i * 3.2f);
                p.rotation = Quaternion.Euler(0f, 180f, 0f); // face broadcast camera
            }
        }

        private void EndWalkout()
        {
            _walkoutTimer = 0f;
            if (_lineupPlayers != null)
            {
                for (int i = 0; i < _lineupPlayers.Count; i++)
                {
                    if (_lineupPlayers[i] == null) continue;
                    _lineupPlayers[i].position = _lineupSavedPos[i];
                    _lineupPlayers[i].rotation = _lineupSavedRot[i];
                }
                _lineupPlayers = null;
            }
            if (_walkoutRoot != null) { Destroy(_walkoutRoot.gameObject); _walkoutRoot = null; }
            if (_page == Page.Match) Time.timeScale = 1f;
        }

        private void MakeCrest(RectTransform parent, string club, Vector2 anchor)
        {
            var rt = MakeRect("Crest_" + club, parent, anchor, anchor, Vector2.zero, new Vector2(300f, 340f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = CreateCrestSprite(club);
            string initials = string.Join("", club.Split(' ').Where(w => w.Length > 0).Take(2).Select(w => w[0].ToString()));
            var t = MakeText(rt, initials.ToUpperInvariant(), 84, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetStretch(t.rectTransform, 10f);
            t.rectTransform.anchoredPosition = new Vector2(0f, 26f);
        }

        private static Sprite CreateCrestSprite(string club)
        {
            int hash = 0;
            foreach (char c in club) hash = hash * 31 + c;
            var palette = new[]
            {
                new Color(0.78f, 0.08f, 0.12f), new Color(0.08f, 0.28f, 0.85f),
                new Color(0.05f, 0.50f, 0.30f), new Color(0.95f, 0.55f, 0.08f),
                new Color(0.45f, 0.15f, 0.65f), new Color(0.05f, 0.55f, 0.65f)
            };
            var main = palette[Mathf.Abs(hash) % palette.Length];
            const int w = 160, h = 180;
            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float nx = (x - w / 2f) / (w / 2f);
                float ny = y / (float)h; // 0 bottom, 1 top
                float halfWidth = ny > 0.35f ? 0.92f : Mathf.Lerp(0.08f, 0.92f, ny / 0.35f);
                bool inside = Mathf.Abs(nx) < halfWidth && ny < 0.97f;
                bool border = inside && (Mathf.Abs(nx) > halfWidth - 0.10f || ny > 0.90f);
                bool stripe = inside && Mathf.Abs(nx) < 0.22f;
                tex.SetPixel(x, y, !inside ? Color.clear
                    : border ? new Color(0.95f, 0.72f, 0.08f)
                    : stripe ? Color.white : main);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        private void ShowPage(Page page)
        {
            _page = page;
            bool inMatch = (page == Page.Match);
            if (!inMatch && _playerRing != null) _playerRing.SetActive(false);
            _contentRoot.gameObject.SetActive(!inMatch);
            _matchOverlayRoot.gameObject.SetActive(inMatch);
            SetSceneMatchHudVisible(inMatch);
            if (inMatch)
            {
                BuildMatchOverlay();
                return;
            }

            ClearChildren(_safeRoot);
            // Gold top accent bar
            var bar = MakeRect("GoldBar", _safeRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -4f), new Vector2(0f, 8f));
            bar.gameObject.AddComponent<Image>().color = Gold;

            switch (page)
            {
                case Page.Intro: RenderIntro(); break;
                case Page.Main: RenderMain(); break;
                case Page.Career: RenderCareerSelect(); break;
                case Page.Create: RenderCreate(); break;
                case Page.Hub: RenderHub(); break;
                case Page.Table: RenderTable(); break;
                case Page.Transfers: RenderTransfers(); break;
                case Page.Training: RenderTraining(); break;
                case Page.Squad: RenderSquad(); break;
                case Page.Finances: RenderFinances(); break;
                case Page.Trophies: RenderTrophies(); break;
                case Page.Roles: RenderRoles(); break;
                case Page.Settings: RenderSettings(); break;
                case Page.Saves: RenderSaves(); break;
                case Page.Profile: RenderProfile(); break;
                case Page.Events: RenderEvents(); break;
                case Page.National: RenderNational(); break;
                case Page.Legacy: RenderLegacy(); break;
            }
        }

        private void RenderIntro()
        {
            _introTimer = 0f;
            var wrap = MakeRect("IntroWrap", _safeRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _introGroup = wrap.gameObject.AddComponent<CanvasGroup>();
            _introGroup.alpha = 1f;

            if (_logoSprite != null)
            {
                var logoRt = MakeRect("Logo", wrap, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(360f, 360f));
                var img = logoRt.gameObject.AddComponent<Image>();
                img.sprite = _logoSprite;
                img.preserveAspect = true;
            }

            _introTitle = MakeText(wrap, "FOOTBALL EMPIRE", 64, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
            SetAnchor(_introTitle.rectTransform, new Vector2(0.5f, 0.34f), new Vector2(1100f, 92f));

            var sub = MakeText(wrap, T("Your career. Your club. Your empire.", "مسيرتك.. ناديك.. إمبراطوريتك."), 30, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            SetAnchor(sub.rectTransform, new Vector2(0.5f, 0.25f), new Vector2(1000f, 52f));

            var quick = MakeButton(wrap, T("▶ QUICK PLAY", "▶ العب على طول"), Emerald, TextMain, () => { _audio?.PlayUiClick(); QuickPlay(); }, 460f, 88f);
            SetAnchor(quick.GetComponent<RectTransform>(), new Vector2(0.5f, 0.185f), new Vector2(460f, 88f));
            var btn = MakeButton(wrap, T("TAP TO ENTER", "اضغط للدخول"), Gold, BgDeep, () => { _audio?.PlayUiClick(); ShowPage(Page.Main); }, 420f, 76f);
            SetAnchor(btn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.105f), new Vector2(420f, 76f));

            // Language choice up front: Arabic / English
            var arBtn = MakeButton(wrap, ArabicShaper.Shape("العربية"), Ar ? Gold : CardBgAlt, Ar ? BgDeep : TextMain, () => { _save.lang = "ar"; PlayerPrefs.SetString("fe_lang", "ar"); PlayerPrefs.Save(); PersistSave(); ShowPage(Page.Intro); }, 200f, 64f);
            SetAnchor(arBtn.GetComponent<RectTransform>(), new Vector2(0.075f, 0.94f), new Vector2(200f, 64f));
            var enBtn = MakeButton(wrap, "ENGLISH", !Ar ? Gold : CardBgAlt, !Ar ? BgDeep : TextMain, () => { _save.lang = "en"; PlayerPrefs.SetString("fe_lang", "en"); PlayerPrefs.Save(); PersistSave(); ShowPage(Page.Intro); }, 200f, 64f);
            SetAnchor(enBtn.GetComponent<RectTransform>(), new Vector2(0.925f, 0.94f), new Vector2(200f, 64f));
        }

        private void RenderMain()
        {
            AddHeader("FOOTBALL EMPIRE", T("Commercial Career Edition • Unity 6", "نسخة المسيرة الاحترافية"), showBack: false, Page.Main);

            var col = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(640f, 640f), 14f);
            if (_logoSprite != null)
            {
                var l = MakeRect("SmallLogo", col, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(160f, 160f));
                var li = l.gameObject.AddComponent<Image>(); li.sprite = _logoSprite; li.preserveAspect = true;
                l.gameObject.AddComponent<LayoutElement>().preferredHeight = 160f;
            }

            if (_hasSave)
                AddRowBtn(col, T($"CONTINUE • {_save.club} (S{_save.season} W{_save.week})", $"متابعة • {_save.club} (م{_save.season} ج{_save.week})"), Gold, BgDeep, () => ShowPage(Page.Hub));
            AddRowBtn(col, T("NEW CAREER", "مسيرة جديدة"), RoyalBlue, TextMain, () => ShowPage(Page.Career));
            AddRowBtn(col, T("QUICK MATCH 3D", "مباراة سريعة 3D"), Emerald, TextMain, EnterMatch);
            AddRowBtn(col, T("⚡ DECISIVE MOMENTS", "⚡ لحظات حاسمة"), new Color(0.55f, 0.28f, 0.78f), TextMain, DecisivePlay);
            AddRowBtn(col, T($"SAVE SLOTS (active {_activeSlot}/3) • EXPORT / RESTORE", $"خانات الحفظ (الحالية {_activeSlot}/3) • تصدير واسترجاع"), CardBgAlt, Gold, () => ShowPage(Page.Saves));
            AddRowBtn(col, T("SETTINGS (AR/EN • AUDIO • QUALITY)", "الإعدادات (عربي/EN • الصوت • الجودة)"), CardBgAlt, TextMain, () => ShowPage(Page.Settings));
        }

        private void RenderCareerSelect()
        {
            AddHeader(T("CHOOSE YOUR ROLE", "اختر دورك في المسيرة"), T("Switch or advance between roles anytime in your career", "يمكنك التبديل والترقي بين الأدوار داخل المسيرة"), true, Page.Main);

            var grid = MakeRect("RoleGrid", _safeRoot, new Vector2(0.5f, 0.44f), new Vector2(0.5f, 0.44f), Vector2.zero, new Vector2(1640f, 660f));
            var h = grid.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24f; h.childControlWidth = true; h.childControlHeight = true; h.childForceExpandWidth = true; h.childForceExpandHeight = true;

            MakeRoleCard(grid, "Player", T("PLAYER", "لاعب كرة"), T("Score goals, train stats, earn big transfers.", "سجّل الأهداف وطوّر مهاراتك وانتقل لأكبر الأندية."), RoyalBlue);
            MakeRoleCard(grid, "Goalkeeper", T("GOALKEEPER", "حارس مرمى"), T("Command the box, dive, keep clean sheets.", "احمِ العرين وتصدَّ لركلات الجزاء وحافظ على شباكك."), Emerald);
            MakeRoleCard(grid, "Manager", T("MANAGER", "مدرب / مدير"), T("Tactics, transfers, squad rotation & titles.", "التكتيك، التشكيل، الصفقات والتتويج بالبطولات."), new Color(0.55f, 0.28f, 0.78f));
            MakeRoleCard(grid, "President", T("PRESIDENT", "رئيس نادي"), T("Budget, sponsors, stadium, academy & coaches.", "الميزانية، الرعاة، تطوير الملعب وتعيين المدربين."), GoldDark);
        }

        private void MakeRoleCard(Transform parent, string roleKey, string title, string desc, Color accent)
        {
            var card = MakeCard(parent, CardBg);
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(28, 28, 32, 28); v.spacing = 18f;
            v.childAlignment = TextAnchor.MiddleCenter; v.childControlHeight = false; v.childControlWidth = true;

            var badge = MakeRect("Accent", card, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(0f, 12f));
            badge.gameObject.AddComponent<Image>().color = accent;
            badge.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;

            // v2.6 generated career icon per role.
            var iconSprite = LoadCareerIcon(roleKey);
            if (iconSprite != null)
            {
                var iconRt = MakeRect("CareerIcon", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 230f));
                var iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = iconSprite; iconImg.preserveAspect = true; iconImg.raycastTarget = false;
                var iconLe = iconRt.gameObject.AddComponent<LayoutElement>(); iconLe.preferredHeight = 230f; iconLe.preferredWidth = 260f;
            }

            var t = MakeText(card, title, 34, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;

            var d = MakeText(card, desc, 22, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            d.gameObject.AddComponent<LayoutElement>().preferredHeight = 120f;

            var b = MakeButton(card, T("SELECT", "اختيار"), accent, TextMain, () =>
            {
                _tmpCareer = roleKey;
                _tmpPos = roleKey == "Goalkeeper" ? "GK" : "ST";
                ShowPage(Page.Create);
            }, 260f, 68f);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
        }

        private static readonly Dictionary<string, Sprite> _careerIcons = new Dictionary<string, Sprite>();
        private static Sprite LoadCareerIcon(string roleKey)
        {
            if (_careerIcons.TryGetValue(roleKey, out var cached)) return cached;
            string file = roleKey == "Goalkeeper" ? "goalkeeper" : roleKey == "Manager" ? "manager"
                        : roleKey == "President" ? "president" : "player";
            var tex = Resources.Load<Texture2D>("CareerIcons/" + file);
            Sprite sprite = tex != null
                ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f))
                : null;
            _careerIcons[roleKey] = sprite;
            return sprite;
        }
        public static string QaCareerIconsSelfTest()
        {
            int ok = 0;
            foreach (var r in new[] { "Player", "Goalkeeper", "Manager", "President" })
                if (LoadCareerIcon(r) != null) ok++;
            return ok == 4 ? "QA_CAREER_ICONS_OK icons=4" : "QA_CAREER_ICONS_FAIL loaded=" + ok;
        }

        private void RenderCreate()
        {
            AddHeader(CareerName(_tmpCareer), T("Customize your profile & starting club", "خصّص ملفك والنادي الذي تبدأ منه"), true, Page.Career);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.45f), new Vector2(760f, 640f), 14f);

            AddLabel(box, T("Name", "الاسم"), 24, TextMuted);
            var inputGo = MakeCard(box, CardBgAlt);
            inputGo.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;
            var txt = MakeText(inputGo, _tmpName, 28, FontStyle.Bold, TextMain, TextAnchor.MiddleCenter);
            SetStretch(txt.rectTransform, 16f);
            var field = inputGo.gameObject.AddComponent<InputField>();
            field.textComponent = txt;
            field.text = _tmpName;
            field.characterLimit = 22;
            field.onValueChanged.AddListener(v => _tmpName = v);

            if (_tmpCareer == "Player")
                AddRowBtn(box, T($"Position: {_tmpPos}", $"المركز: {_tmpPos}"), CardBgAlt, TextMain, () => { _tmpPos = Positions[(Array.IndexOf(Positions, _tmpPos) + 1) % Positions.Length]; ShowPage(Page.Create); });
            if (_tmpCareer == "Player" || _tmpCareer == "Goalkeeper")
            {
                AddRowBtn(box, T($"Shirt #: {_tmpNumber}", $"رقم القميص: {_tmpNumber}"), CardBgAlt, TextMain, () => { _tmpNumber = _tmpNumber >= 99 ? 1 : _tmpNumber + 1; ShowPage(Page.Create); });
                AddRowBtn(box, T($"Nationality: {_tmpNat}", $"الجنسية: {_tmpNat}"), CardBgAlt, TextMain, () => { _tmpNat = Nations[(Array.IndexOf(Nations, _tmpNat) + 1) % Nations.Length]; ShowPage(Page.Create); });
            }

            AddRowBtn(box, T($"Starting League: {TierName(_tmpTier)}", $"الدوري: {TierName(_tmpTier)}"), CardBgAlt, Gold, () => { _tmpTier = (_tmpTier + 1) % 4; _tmpClubIdx = 0; ShowPage(Page.Create); });
            AddRowBtn(box, T($"Club: {TierClubs[_tmpTier][_tmpClubIdx]}", $"النادي: {ClubDisplay(TierClubs[_tmpTier][_tmpClubIdx])}"), CardBgAlt, TextMain, () => { _tmpClubIdx = (_tmpClubIdx + 1) % 8; ShowPage(Page.Create); });
            AddRowBtn(box, T($"Save slot: {_activeSlot}/3 {(SlotOccupied(_activeSlot) ? "(will overwrite)" : "(empty)")}", $"خانة الحفظ: {_activeSlot}/3 {(SlotOccupied(_activeSlot) ? "(هتكتب فوق القديم)" : "(فاضية)")}"), CardBgAlt, Gold, () => { _activeSlot = _activeSlot % 3 + 1; PlayerPrefs.SetInt("fe_active_slot", _activeSlot); PlayerPrefs.Save(); ShowPage(Page.Create); });
            AddRowBtn(box, T("START CAREER", "ابدأ المسيرة"), Gold, BgDeep, StartNewCareer);
        }

        private void RenderHub()
        {
            var nextFx = _save.fixtures.FirstOrDefault(f => f.tier == _save.tier && f.round == _save.week && (f.home == _save.club || f.away == _save.club));
            string sub = $"{CareerName(_save.career)} • {_save.playerName} • {TierName(_save.tier)} • S{_save.season} W{_save.week}";
            AddHeader(ClubDisplay(_save.club), sub, true, Page.Main);

            // Top KPI strip
            var kpi = MakeRect("KPIs", _safeRoot, new Vector2(0.5f, 0.77f), new Vector2(0.5f, 0.77f), Vector2.zero, new Vector2(1660f, 96f));
            var kh = kpi.gameObject.AddComponent<HorizontalLayoutGroup>();
            kh.spacing = 16f; kh.childForceExpandWidth = true; kh.childControlHeight = true; kh.childControlWidth = true;
            MakeKpi(kpi, T("BUDGET", "الميزانية"), $"${_save.budget:N0}K", Gold);
            MakeKpi(kpi, T("RATING / OVR", "التقييم"), $"{_save.myRating} / {TeamStrength()}", Emerald);
            MakeKpi(kpi, T("FANS", "الجماهير"), $"{_save.fans:N0}", RoyalBlue);
            MakeKpi(kpi, T("TROPHIES", "البطولات"), $"{_save.trophies}", Gold);
            MakeKpi(kpi, T("BOARD", "مجلس الإدارة"), $"{_save.boardConfidence}%", TextMain);
            MakeKpi(kpi, T("FAN MOOD", "مزاج الجماهير"), $"{_save.fanMood}%", Emerald);

            if (!string.IsNullOrEmpty(_toast))
            {
                var toastTxt = MakeText(_safeRoot, _toast, 22, FontStyle.Bold, Emerald, TextAnchor.MiddleCenter);
                SetAnchor(toastTxt.rectTransform, new Vector2(0.5f, 0.675f), new Vector2(1600f, 40f));
            }

            // Action Grid (3 x 3 commercial dashboard)
            var grid = MakeRect("HubGrid", _safeRoot, new Vector2(0.5f, 0.36f), new Vector2(0.5f, 0.36f), Vector2.zero, new Vector2(1660f, 470f));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(398f, 104f); g.spacing = new Vector2(18f, 16f); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 4;

            string matchLabel = nextFx != null
                ? T($"PLAY MATCH ({nextFx.home} vs {nextFx.away})", $"العب المباراة ({nextFx.home} × {nextFx.away})")
                : T("PLAY MATCH 3D", "العب المباراة 3D");
            MakeTile(grid, matchLabel, Gold, BgDeep, EnterMatch);
            MakeTile(grid, T("SIMULATE WEEK", "محاكاة الجولة"), Emerald, TextMain, () => { SimulateWeek(); ShowPage(Page.Hub); });
            MakeTile(grid, T("LEAGUE TABLE (4 TIERS)", "جدول الدوري (4 درجات)"), RoyalBlue, TextMain, () => { _viewTableTier = _save.tier; ShowPage(Page.Table); });
            MakeTile(grid, T("TRANSFERS & LOANS", "الانتقالات والإعارات"), CardBgAlt, Gold, () => ShowPage(Page.Transfers));
            MakeTile(grid, T("TRAINING & FITNESS", "التدريب واللياقة"), CardBgAlt, TextMain, () => ShowPage(Page.Training));
            MakeTile(grid, T("SQUAD & INJURIES", "الفريق والإصابات"), CardBgAlt, TextMain, () => ShowPage(Page.Squad));
            MakeTile(grid, T("BUDGET & SPONSORS", "الميزانية والرعاة"), CardBgAlt, Gold, () => ShowPage(Page.Finances));
            MakeTile(grid, T("CUPS & TROPHIES", "الكؤوس والجوائز"), CardBgAlt, TextMain, () => ShowPage(Page.Trophies));
            MakeTile(grid, T("SWITCH ROLE / CAREER", "تبديل الدور / المسيرة"), CardBgAlt, Emerald, () => ShowPage(Page.Roles));
            MakeTile(grid, T("MY PROFILE & ATTRIBUTES", "ملفي وقدراتي"), RoyalBlue, TextMain, () => ShowPage(Page.Profile));
            MakeTile(grid, _save.pendingEvent >= 0 ? T("⚠ DECISION EVENT!", "⚠ قرار مستنيك!") : T("EVENTS & DECISIONS", "الأحداث والقرارات"), _save.pendingEvent >= 0 ? Danger : CardBgAlt, TextMain, () => ShowPage(Page.Events));
            MakeTile(grid, T("NATIONAL TEAM & CUP", "المنتخب والكأس"), Emerald, TextMain, () => ShowPage(Page.National));
            MakeTile(grid, T("LEGACY & RECORDS", "الإرث والسجل"), GoldDark, TextMain, () => ShowPage(Page.Legacy));
            MakeTile(grid, T($"SAVE SLOTS {_activeSlot}/3", $"خانات الحفظ {_activeSlot}/3"), CardBgAlt, Gold, () => ShowPage(Page.Saves));
        }

        private void RenderTable()
        {
            if (_viewTableTier < 0) _viewTableTier = _save.tier;
            AddHeader(TierName(_viewTableTier), T("Top 2 Promoted • Bottom 2 Relegated", "الأول والثاني صعود • الأخيران هبوط"), true, Page.Hub);

            var tabs = MakeRect("TierTabs", _safeRoot, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1400f, 62f));
            var th = tabs.gameObject.AddComponent<HorizontalLayoutGroup>(); th.spacing = 12f; th.childForceExpandWidth = true;
            for (int t = 0; t < 4; t++)
            {
                int tierCopy = t;
                MakeButton(tabs, TierName(t), t == _viewTableTier ? Gold : CardBgAlt, t == _viewTableTier ? BgDeep : TextMain, () => { _viewTableTier = tierCopy; ShowPage(Page.Table); }, 300f, 60f);
            }

            var list = MakeScrollBox(_safeRoot, new Vector2(0.5f, 0.39f), new Vector2(1500f, 590f));
            var rows = _save.allTables.Where(r => r.tier == _viewTableTier)
                .OrderByDescending(r => r.Pts).ThenByDescending(r => r.GD).ThenByDescending(r => r.gf).ToList();

            AddListRow(list, T("#   CLUB                  P   W   D   L   GD   PTS", "الترتيب | النادي | لعب | ف | ت | خ | فرق | نقاط"), Gold, CardBgAlt);
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                Color c = r.name == _save.club ? new Color(0.14f, 0.30f, 0.52f) : (i < 2 ? new Color(0.08f, 0.25f, 0.16f) : (i >= 6 ? new Color(0.30f, 0.10f, 0.12f) : CardBg));
                string line = $"{i + 1,2}.  {ClubDisplay(r.name),-20}  {r.played,2}  {r.w,2}  {r.d,2}  {r.l,2}  {r.GD,3}   {r.Pts,3}";
                AddListRow(list, line, TextMain, c);
            }
        }

        private void RenderTransfers()
        {
            AddHeader(T("TRANSFER MARKET", "سوق الانتقالات والإعارات"), T($"Budget: ${_save.budget:N0}K • Squad: {_save.squad.Count}", $"الميزانية: ${_save.budget:N0}K • اللاعبين: {_save.squad.Count}"), true, Page.Hub);
            var list = MakeScrollBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1620f, 650f));
            RenderIncomingOffer(list);
            foreach (var m in _save.market.ToList())
            {
                var row = MakeCard(list, CardBg);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 82f;
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(20, 20, 10, 10); h.spacing = 14f; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true;

                var info = MakeText(row, $"{m.name}  •  {m.pos}  •  OVR {m.rating}  •  Age {m.age}  •  ${m.value}K ({m.sellerClub})", 22, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
                info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                var buy = MakeButton(row, T("BUY", "شراء"), Emerald, TextMain, () =>
                {
                    if (_save.budget < m.value) { _toast = T("Insufficient budget!", "الميزانية غير كافية!"); ShowPage(Page.Transfers); return; }
                    _save.budget -= m.value;
                    var signed = new SquadPlayer { name = m.name, pos = m.pos, age = m.age, rating = m.rating, potential = m.potential > 0 ? m.potential : m.rating + 5, value = m.value, wage = m.wage, contractYears = m.isFreeAgent ? 2 : 3 }; FillAttributes(signed); _save.squad.Add(signed); AddFinanceLog($"SIGN {m.name} -${m.value}K");
                    _save.market.Remove(m);
                    _toast = T($"Signed {m.name} ({m.pos})!", $"تم التعاقد مع {m.name} ({m.pos})!");
                    PersistSave(); ShowPage(Page.Transfers);
                }, 150f, 56f);
                buy.gameObject.AddComponent<LayoutElement>().preferredWidth = 150f;

                if (m.isLoanAvailable)
                {
                    int loanFee = Mathf.Max(40, m.value / 5);
                    var loan = MakeButton(row, T($"LOAN ${loanFee}K", $"إعارة ${loanFee}K"), RoyalBlue, TextMain, () =>
                    {
                        if (_save.budget < loanFee) { _toast = T("Insufficient budget!", "الميزانية غير كافية!"); ShowPage(Page.Transfers); return; }
                        _save.budget -= loanFee;
                        var loaned = new SquadPlayer { name = m.name, pos = m.pos, age = m.age, rating = m.rating, potential = m.rating + 3, value = m.value, wage = m.wage / 2, contractYears = 1, onLoan = true }; FillAttributes(loaned); _save.squad.Add(loaned);
                        _save.market.Remove(m);
                        _toast = T($"Loaned {m.name} for 1 season!", $"تمت إعارة {m.name} لموسم واحد!");
                        PersistSave(); ShowPage(Page.Transfers);
                    }, 180f, 56f);
                    loan.gameObject.AddComponent<LayoutElement>().preferredWidth = 180f;
                }
            }
        }

        private void RenderTraining()
        {
            AddHeader(T("TRAINING & PROGRESSION", "التدريب والتطور"), T($"Your OVR: {_save.myRating} • Fitness: {_save.myFitness}% • Facility Lv.{_save.trainingLevel}", $"تقييمك: {_save.myRating} • اللياقة: {_save.myFitness}% • المركز م.{_save.trainingLevel}"), true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(980f, 650f), 12f);
            AddLabel(box, T($"PAC {_save.pace} • SHO {_save.shooting} • PAS {_save.passing} • DRI {_save.dribbling} • DEF {_save.defending} • PHY {_save.physical} • POT {_save.myPotential}", $"سرعة {_save.pace} • تسديد {_save.shooting} • تمرير {_save.passing} • مراوغة {_save.dribbling} • دفاع {_save.defending} • قوة {_save.physical} • إمكانات {_save.myPotential}"), 23, Gold);
            AddRowBtn(box, T("Pace & Dribbling ($50K)", "سرعة ومراوغة ($50K)"), RoyalBlue, TextMain, () => RunAttributeTraining(0));
            AddRowBtn(box, T("Shooting & Finishing ($50K)", "تسديد وإنهاء ($50K)"), Danger, TextMain, () => RunAttributeTraining(1));
            AddRowBtn(box, T("Passing & Vision ($50K)", "تمرير ورؤية ($50K)"), Emerald, TextMain, () => RunAttributeTraining(2));
            AddRowBtn(box, T("Defending & GK ($50K)", "دفاع وحراسة ($50K)"), CardBgAlt, TextMain, () => RunAttributeTraining(3));
            AddRowBtn(box, T("Strength & Stamina ($50K)", "قوة ولياقة بدنية ($50K)"), GoldDark, TextMain, () => RunAttributeTraining(4));
            AddRowBtn(box, T("Recovery & Physio ($30K)", "استشفاء وعلاج طبيعي ($30K)"), CardBgAlt, Gold, () => RunTraining(30, 0));
            if (!string.IsNullOrEmpty(_toast)) AddLabel(box, _toast, 24, Emerald);
        }

        private void RunTraining(int cost, int focus)
        {
            if (_save.budget < cost) { _toast = T("Not enough budget!", "الميزانية غير كافية!"); ShowPage(Page.Training); return; }
            _save.budget -= cost;
            if (focus == 0)
            {
                _save.myFitness = 100;
                foreach (var p in _save.squad) p.fitness = Mathf.Min(100, p.fitness + 15);
                _toast = T("Team recovered! Fitness boosted.", "تم الاستشفاء ورفع اللياقة.");
            }
            else
            {
                _save.myRating = Mathf.Min(99, _save.myRating + 1);
                _save.myFitness = Mathf.Max(40, _save.myFitness - 10);
                if (_save.squad.Count > 0)
                {
                    var boosted = _save.squad[UnityEngine.Random.Range(0, _save.squad.Count)];
                    boosted.rating = Mathf.Min(99, boosted.rating + 1);
                }
                _toast = T($"Great session! Rating now {_save.myRating}.", $"تدريب رائع! التقييم الآن {_save.myRating}.");
            }
            PersistSave(); ShowPage(Page.Training);
        }

        private void RenderSquad()
        {
            AddHeader(T("SQUAD & INJURIES", "تشكيل الفريق والإصابات"), T($"Average OVR: {TeamStrength()} • Players: {_save.squad.Count}", $"متوسط القوة: {TeamStrength()} • العدد: {_save.squad.Count}"), true, Page.Hub);
            var list = MakeScrollBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1620f, 650f));
            foreach (var p in _save.squad.ToList())
            {
                string status = p.injuredWeeks > 0 ? T($" [INJ {p.injuredWeeks}w]", $" [مصاب {p.injuredWeeks}أ]") : p.suspended > 0 ? T(" [SUSP]", " [موقوف]") : p.onLoan ? T(" [LOAN]", " [إعارة]") : "";
                var row = MakeCard(list, p.injuredWeeks > 0 ? new Color(0.32f, 0.10f, 0.12f) : CardBg);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                h.padding = new RectOffset(20, 20, 8, 8); h.spacing = 12f; h.childAlignment = TextAnchor.MiddleCenter; h.childControlWidth = true; h.childForceExpandWidth = false; h.childControlHeight = true;

                var info = MakeText(row, $"{p.name} • {p.pos} • OVR {p.rating} POT {p.potential} • Age {p.age} • FIT {p.fitness}% • Contract {p.contractYears}y • ${p.wage}K/wk{status}{(p.injuredWeeks>0 ? " " + p.injuryType : "")}", 20, FontStyle.Bold, TextMain, TextAnchor.MiddleLeft);
                info.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

                if (p.injuredWeeks > 0)
                {
                    var treat = MakeButton(row, T("HEAL $40K", "علاج $40K"), Emerald, TextMain, () =>
                    {
                        if (_save.budget >= 40) { _save.budget -= 40; p.injuredWeeks = 0; _toast = T("Player recovered!", "تعافى اللاعب!"); PersistSave(); ShowPage(Page.Squad); }
                    }, 160f, 50f);
                    treat.gameObject.AddComponent<LayoutElement>().preferredWidth = 160f;
                }

                var renew = MakeButton(row, T("RENEW", "تجديد"), RoyalBlue, TextMain, () => RenewContract(p), 130f, 50f);
                renew.gameObject.AddComponent<LayoutElement>().preferredWidth = 130f;
                var sell = MakeButton(row, T("SELL", "بيع"), Danger, TextMain, () =>
                {
                    if (_save.squad.Count <= 11) { _toast = T("Need at least 11 players!", "يجب إبقاء 11 لاعبًا على الأقل!"); ShowPage(Page.Squad); return; }
                    _save.budget += p.value;
                    _save.squad.Remove(p);
                    _toast = T($"Sold {p.name} for ${p.value}K.", $"تم بيع {p.name} مقابل ${p.value}K.");
                    PersistSave(); ShowPage(Page.Squad);
                }, 130f, 50f);
                sell.gameObject.AddComponent<LayoutElement>().preferredWidth = 130f;
            }
        }

        private void RenderFinances()
        {
            AddHeader(T("BUDGET & CLUB EMPIRE", "الميزانية وتطوير النادي"), T($"Cash: ${_save.budget:N0}K • Weekly Sponsor: +${_save.sponsorPerWeek}K", $"السيولة: ${_save.budget:N0}K • الرعاية الأسبوعية: +${_save.sponsorPerWeek}K"), true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.42f), new Vector2(980f, 680f), 12f);
            AddRowBtn(box, T($"Upgrade Stadium (Lv.{_save.stadiumLevel}/5) • ${(GddData.FindClub(_save.club) != null ? GddData.StadiumUpgradeBaseCostK * _save.stadiumLevel : 800)}K", $"تطوير الملعب (م.{_save.stadiumLevel}/5)"), GoldDark, TextMain, () => Upgrade("stadium", GddData.FindClub(_save.club) != null ? GddData.StadiumUpgradeBaseCostK * _save.stadiumLevel : 800));
            AddRowBtn(box, T($"Upgrade Training Complex (Lv.{_save.trainingLevel}/5) • ${(GddData.FindClub(_save.club) != null ? GddData.TrainingUpgradeBaseCostK * _save.trainingLevel : 600)}K", $"تطوير التدريب (م.{_save.trainingLevel}/5)"), RoyalBlue, TextMain, () => Upgrade("training", GddData.FindClub(_save.club) != null ? GddData.TrainingUpgradeBaseCostK * _save.trainingLevel : 600));
            AddRowBtn(box, T($"Upgrade Youth Academy (Lv.{_save.academyLevel}/5) • $500K", $"تطوير الأكاديمية (م.{_save.academyLevel}/5) • $500K"), Emerald, TextMain, () => Upgrade("academy", 500));
            AddRowBtn(box, T($"Board target: finish top {_save.boardTarget} • Confidence {_save.boardConfidence}%", $"هدف الإدارة: أول {_save.boardTarget} • الثقة {_save.boardConfidence}%"), CardBgAlt, TextMain, () => ShowPage(Page.Finances));
            AddRowBtn(box, T($"Ticket price: ${_save.ticketPrice} (tap to change) • Fan mood {_save.fanMood}%", $"سعر التذكرة: ${_save.ticketPrice} (اضغط للتغيير) • مزاج الجماهير {_save.fanMood}%"), Emerald, TextMain, CycleTicketPrice);
            RenderSponsorOffers(box);
            if (_save.financeLog.Count > 0) AddLabel(box, string.Join("  |  ", _save.financeLog.TakeLast(3)), 19, TextMuted);
        }

        private void Upgrade(string kind, int cost)
        {
            if (_save.budget < cost) { _toast = T("Insufficient budget!", "الميزانية غير كافية!"); ShowPage(Page.Finances); return; }
            if (kind == "stadium" && _save.stadiumLevel < 5) { _save.budget -= cost; _save.stadiumLevel++; _save.fans += 2000; }
            else if (kind == "training" && _save.trainingLevel < 5) { _save.budget -= cost; _save.trainingLevel++; }
            else if (kind == "academy" && _save.academyLevel < 5) { _save.budget -= cost; _save.academyLevel++; }
            PersistSave(); ShowPage(Page.Finances);
        }

        private void RenderTrophies()
        {
            AddHeader(T("CUPS, TROPHIES & AWARDS", "الكؤوس والبطولات والجوائز"), T($"Total Trophies: {_save.trophies}", $"إجمالي البطولات: {_save.trophies}"), true, Page.Hub);
            var list = MakeScrollBox(_safeRoot, new Vector2(0.5f, 0.43f), new Vector2(1400f, 620f));
            AddListRow(list, T("TROPHIES WON", "البطولات المتوَّج بها"), Gold, CardBgAlt);
            if (_save.trophyList.Count == 0) AddListRow(list, T("Win the league or cup to earn your first trophy!", "فُز بالدوري أو الكأس للحصول على أول لقب!"), TextMuted, CardBg);
            foreach (var t in _save.trophyList) AddListRow(list, "★ " + t, Gold, CardBg);

            AddListRow(list, T("ACTIVE CUP BRACKET", "مباريات الكأس الحالية"), Emerald, CardBgAlt);
            foreach (var c in _save.cup)
                AddListRow(list, $"[{c.stage}] {c.home} vs {c.away}" + (c.played ? $"  ({c.hg}-{c.ag}) -> {c.winner}" : ""), TextMain, CardBg);
        }

        private void RenderRoles()
        {
            AddHeader(T("CAREER ROLE PROGRESSION", "التقدم والتحول بين الأدوار"), T($"Current Role: {CareerName(_save.career)}", $"الدور الحالي: {CareerName(_save.career)}"), true, Page.Hub);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.45f), new Vector2(820f, 520f), 16f);
            foreach (var role in new[] { "Player", "Goalkeeper", "Manager", "President" })
            {
                string rCopy = role;
                bool current = _save.career == role;
                AddRowBtn(box, (current ? "✓ " : "") + CareerName(role), current ? Gold : CardBgAlt, current ? BgDeep : TextMain, () =>
                {
                    _save.career = rCopy;
                    _save.roleHistory.Add($"S{_save.season}W{_save.week}: Switched to {rCopy}");
                    _toast = T($"Now playing as {rCopy}!", $"أصبحت الآن تلعب بدور {rCopy}!");
                    PersistSave(); ShowPage(Page.Hub);
                });
            }
        }

        private void RenderSettings()
        {
            AddHeader(T("SETTINGS", "الإعدادات"), T("Language • Audio • Quality • Gameplay", "اللغة • الصوت • الجودة • أسلوب اللعب"), true, _hasSave ? Page.Hub : Page.Main);
            var box = MakeVerticalBox(_safeRoot, new Vector2(0.5f, 0.42f), new Vector2(920f, 850f), 9f);

            AddRowBtn(box, T("Language: English  (Tap for Arabic)", "اللغة: العربية (اضغط للإنجليزية)"), RoyalBlue, TextMain, () =>
            {
                _save.lang = Ar ? "en" : "ar";
                PlayerPrefs.SetString("fe_lang", _save.lang); PlayerPrefs.Save();
                PersistSave();
                ShowPage(Page.Settings);
            });

            AddRowBtn(box, T($"Sound: {(_save.soundOn ? "ON" : "MUTED")}", $"الصوت: {(_save.soundOn ? "مفعّل" : "مكتوم")}"), _save.soundOn ? Emerald : Danger, TextMain, () =>
            {
                _save.soundOn = !_save.soundOn;
                _audio?.SetChannelVolumes(_save.volMaster, _save.volMusic, _save.volCrowd, _save.volSfx, _save.soundOn);
                PersistSave(); ShowPage(Page.Settings);
            });

            string qLabel = _save.qualityTier < 0
                ? $"AUTO ({AndroidAutoQualityManager.Instance?.CurrentTier})"
                : ((QualityTier)_save.qualityTier).ToString().ToUpperInvariant();
            AddRowBtn(box, T($"Graphics Quality: {qLabel}", $"جودة الرسومات: {qLabel}"), CardBgAlt, Gold, () =>
            {
                _save.qualityTier = _save.qualityTier >= 2 ? -1 : _save.qualityTier + 1;
                if (_save.qualityTier >= 0) AndroidAutoQualityManager.Instance?.ApplyTier((QualityTier)_save.qualityTier);
                else AndroidAutoQualityManager.Instance?.ApplyTier(AndroidAutoQualityManager.DetectBestTier(), persist: false);
                PersistSave(); ShowPage(Page.Settings);
            });

            string[] diffEn = { "Amateur", "Semi-Pro", "Professional", "Legendary" };
            string[] diffAr = { "مبتدئ", "شبه محترف", "محترف", "أسطوري" };
            AddRowBtn(box, T($"Difficulty: {diffEn[_save.difficulty]}", $"الصعوبة: {diffAr[_save.difficulty]}"), Danger, TextMain, () =>
            {
                _save.difficulty = (_save.difficulty + 1) % 4;
                PersistSave(); ShowPage(Page.Settings);
            });

            string[] formNames = { "4-3-3", "4-4-2", "4-2-3-1", "3-5-2", "5-3-2", "4-1-4-1" };
            AddRowBtn(box, T($"Formation: {formNames[_save.formation]}", $"التشكيل: {formNames[_save.formation]}"), Emerald, TextMain, () =>
            {
                _save.formation = (_save.formation + 1) % 6;
                PersistSave(); ShowPage(Page.Settings);
            });

            string[] ctrlEn = { "Career default", "Full team", "Single player", "Goalkeeper", "Spectate" };
            string[] ctrlAr = { "حسب المسيرة", "الفريق كله", "لاعب واحد", "حارس مرمى", "مشاهدة" };
            AddRowBtn(box, T($"Match control: {ctrlEn[_save.controlOverride]}", $"التحكم في المباراة: {ctrlAr[_save.controlOverride]}"), RoyalBlue, TextMain, () =>
            {
                _save.controlOverride = (_save.controlOverride + 1) % 5;
                PersistSave(); ShowPage(Page.Settings);
            });

            AddRowBtn(box, T(_save.matchMode == 1 ? "Match mode: DECISIVE MOMENTS ⚡" : "Match mode: Full match",
                             _save.matchMode == 1 ? "نوع المباراة: لحظات حاسمة ⚡" : "نوع المباراة: مباراة كاملة"),
                new Color(0.55f, 0.28f, 0.78f), TextMain, () =>
            {
                _save.matchMode = (_save.matchMode + 1) % 2;
                PersistSave(); ShowPage(Page.Settings);
            });

            string[] lenNames = { "3 min", "5 min", "8 min" };
            AddRowBtn(box, T($"Match length: {lenNames[_save.matchLength]}", $"مدة المباراة: {lenNames[_save.matchLength]}"), CardBgAlt, TextMain, () =>
            {
                _save.matchLength = (_save.matchLength + 1) % 3;
                PersistSave(); ShowPage(Page.Settings);
            });

            AddRowBtn(box, T($"Camera: {CameraRigController.ModeLabel((MatchCameraMode)_save.cameraMode, false)} (4 modes)",
                             $"الكاميرا: {CameraRigController.ModeLabel((MatchCameraMode)_save.cameraMode, true)} (4 أوضاع)"),
                RoyalBlue, Gold, () =>
            {
                _save.cameraMode = (_save.cameraMode + 1) % 4;
                PlayerPrefs.SetInt("fe_camera_mode", _save.cameraMode); PlayerPrefs.Save();
                FindFirstObjectByType<CameraRigController>()?.SetViewMode((MatchCameraMode)_save.cameraMode);
                PersistSave(); ShowPage(Page.Settings);
            });
        }

        // ============================================================
        // UI HELPERS
        // ============================================================
        private void AddHeader(string title, string subtitle, bool showBack, Page backTarget)
        {
            if (showBack)
            {
                var back = MakeButton(_safeRoot, T("← BACK", "رجوع →"), CardBgAlt, TextMain, () => { _audio?.PlayUiClick(); ShowPage(backTarget); }, 180f, 60f);
                var brt = back.GetComponent<RectTransform>();
                brt.anchorMin = brt.anchorMax = new Vector2(0.02f, 0.96f);
                brt.pivot = new Vector2(0f, 1f); brt.anchoredPosition = Vector2.zero;
            }

            var tt = MakeText(_safeRoot, title, 48, FontStyle.Bold, Gold, TextAnchor.MiddleCenter);
            SetAnchor(tt.rectTransform, new Vector2(0.5f, 0.91f), new Vector2(1300f, 70f));
            var st = MakeText(_safeRoot, subtitle, 23, FontStyle.Normal, TextMuted, TextAnchor.MiddleCenter);
            SetAnchor(st.rectTransform, new Vector2(0.5f, 0.855f), new Vector2(1400f, 40f));
        }

        private void MakeKpi(Transform parent, string label, string val, Color valColor)
        {
            var card = MakeCard(parent, CardBg);
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(10, 10, 8, 8); v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlHeight = false; v.childControlWidth = true; v.spacing = 2f;
            var lt = MakeText(card, label, 16, FontStyle.Bold, TextMuted, TextAnchor.MiddleCenter);
            lt.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
            var vt = MakeText(card, val, 28, FontStyle.Bold, valColor, TextAnchor.MiddleCenter);
            vt.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
        }

        private void MakeTile(Transform parent, string label, Color bg, Color fg, Action onClick)
        {
            MakeButton(parent, label, bg, fg, () => { _audio?.PlayUiClick(); onClick?.Invoke(); }, 500f, 130f);
        }

        private RectTransform MakeVerticalBox(Transform parent, Vector2 anchor, Vector2 size, float spacing)
        {
            var rt = MakeRect("VBox", parent, anchor, anchor, Vector2.zero, size);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing; v.childControlHeight = false; v.childControlWidth = true; v.childAlignment = TextAnchor.UpperCenter;
            return rt;
        }

        private RectTransform MakeScrollBox(Transform parent, Vector2 anchor, Vector2 size)
        {
            var root = MakeRect("ScrollRoot", parent, anchor, anchor, Vector2.zero, size);
            var bg = root.gameObject.AddComponent<Image>(); bg.color = new Color(0f, 0f, 0f, 0.25f);
            var sr = root.gameObject.AddComponent<ScrollRect>(); sr.horizontal = false; sr.vertical = true;
            var mask = root.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;

            var content = MakeRect("Content", root, new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            content.pivot = new Vector2(0.5f, 1f);
            var v = content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(12, 12, 12, 12); v.spacing = 10f; v.childControlHeight = false; v.childControlWidth = true;
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>(); fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = root; sr.content = content;
            return content;
        }

        private void AddListRow(Transform parent, string text, Color fg, Color bg)
        {
            var row = MakeCard(parent, bg);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;
            var t = MakeText(row, text, 21, FontStyle.Bold, fg, TextAnchor.MiddleLeft);
            SetStretch(t.rectTransform, 18f);
        }

        private void AddRowBtn(Transform parent, string label, Color bg, Color fg, Action onClick)
        {
            var b = MakeButton(parent, label, bg, fg, () => { _audio?.PlayUiClick(); onClick?.Invoke(); }, 600f, 68f);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
        }

        private void AddLabel(Transform parent, string text, int size, Color color)
        {
            var t = MakeText(parent, text, size, FontStyle.Normal, color, TextAnchor.MiddleCenter);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = size + 14;
        }

        private RectTransform MakeCard(Transform parent, Color bg)
        {
            var rt = MakeRect("Card", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 80f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _cardSprite; img.type = Image.Type.Sliced; img.color = bg;
            return rt;
        }

        private Button MakeButton(Transform parent, string label, Color bg, Color fg, Action onClick, float w, float h)
        {
            var rt = MakeRect("Btn", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _pillSprite; img.type = Image.Type.Sliced; img.color = bg;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var t = MakeText(rt, label, 24, FontStyle.Bold, fg, TextAnchor.MiddleCenter);
            SetStretch(t.rectTransform, 10f);
            return btn;
        }

        private Text MakeText(Transform parent, string value, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var rt = MakeRect("Txt", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = _font; t.text = value; t.fontSize = fontSize; t.fontStyle = style; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = min; rt.anchorMax = max; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        private static void SetAnchor(RectTransform rt, Vector2 anchor, Vector2 size)
        {
            rt.anchorMin = anchor; rt.anchorMax = anchor; rt.anchoredPosition = Vector2.zero; rt.sizeDelta = size;
        }

        private static void SetStretch(RectTransform rt, float pad)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, 2f); rt.offsetMax = new Vector2(-pad, -2f);
        }

        private static void ApplySafeArea(RectTransform rt)
        {
            Rect sa = Screen.safeArea;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            rt.anchorMin = new Vector2(sa.x / Screen.width, sa.y / Screen.height);
            rt.anchorMax = new Vector2((sa.x + sa.width) / Screen.width, (sa.y + sa.height) / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                child.SetActive(false); // hide instantly; Destroy is deferred to end of frame
                Destroy(child);
            }
        }

        private static Sprite LoadLogoSprite()
        {
            var tex = Resources.Load<Texture2D>("football_empir_logo");
            if (tex == null) return null;
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateRoundedSprite(int w, int h, int r)
        {
            var tex = new Texture2D(w, h, TextureFormat.ARGB32, false);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int dx = Mathf.Max(r - x, 0, x - (w - 1 - r));
                int dy = Mathf.Max(r - y, 0, y - (h - 1 - r));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, d <= r ? Color.white : Color.clear);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
        }

        private static Sprite CreateCircleSprite(int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
            float c = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float a = Mathf.Clamp01(c - d + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>
    /// Improved Arabic reshaper + RTL ordering that preserves embedded Latin words,
    /// numbers, and score tokens (e.g. "OVR 82", "3-1") without reversing them backwards.
    /// </summary>
    public static class ArabicShaper
    {
        private static readonly Dictionary<char, char[]> Forms = new Dictionary<char, char[]>
        {
            {'ا', new[]{'ﺍ','ﺎ','ﺍ','ﺎ'}}, {'ب', new[]{'ﺏ','ﺐ','ﺑ','ﺒ'}}, {'ت', new[]{'ﺕ','ﺖ','ﺗ','ﺘ'}},
            {'ث', new[]{'ﺙ','ﺚ','ﺛ','ﺜ'}}, {'ج', new[]{'ﺝ','ﺞ','ﺟ','ﺠ'}}, {'ح', new[]{'ﺡ','ﺢ','ﺣ','ﺤ'}},
            {'خ', new[]{'ﺥ','ﺦ','ﺧ','ﺨ'}}, {'د', new[]{'ﺩ','ﺪ','ﺩ','ﺪ'}}, {'ذ', new[]{'ﺫ','ﺬ','ﺫ','ﺬ'}},
            {'ر', new[]{'ﺭ','ﺮ','ﺭ','ﺮ'}}, {'ز', new[]{'ﺯ','ﺰ','ﺯ','ﺰ'}}, {'س', new[]{'ﺱ','ﺲ','ﺳ','ﺴ'}},
            {'ش', new[]{'ﺵ','ﺶ','ﺷ','ﺸ'}}, {'ص', new[]{'ﺹ','ﺺ','ﺻ','ﺼ'}}, {'ض', new[]{'ﺽ','ﺾ','ﺿ','ﻀ'}},
            {'ط', new[]{'ﻁ','ﻂ','ﻃ','ﻄ'}}, {'ظ', new[]{'ﻅ','ﻆ','ﻇ','ﻈ'}}, {'ع', new[]{'ﻉ','ﻊ','ﻋ','ﻌ'}},
            {'غ', new[]{'ﻍ','ﻎ','ﻏ','ﻐ'}}, {'ف', new[]{'ﻑ','ﻒ','ﻓ','ﻔ'}}, {'ق', new[]{'ﻕ','ﻖ','ﻗ','ﻘ'}},
            {'ك', new[]{'ﻙ','ﻚ','ﻛ','ﻜ'}}, {'ل', new[]{'ﻝ','ﻞ','ﻟ','ﻠ'}}, {'م', new[]{'ﻡ','ﻢ','ﻣ','ﻤ'}},
            {'ن', new[]{'ﻥ','ﻦ','ﻧ','ﻨ'}}, {'ه', new[]{'ﻩ','ﻪ','ﻫ','ﻬ'}}, {'و', new[]{'ﻭ','ﻮ','ﻭ','ﻮ'}},
            {'ي', new[]{'ﻱ','ﻲ','ﻳ','ﻴ'}}, {'ة', new[]{'ﺓ','ﺔ','ﺓ','ﺔ'}}, {'ى', new[]{'ﻯ','ﻰ','ﻯ','ﻰ'}},
            {'ؤ', new[]{'ﺅ','ﺆ','ﺅ','ﺆ'}}, {'ئ', new[]{'ﺉ','ﺊ','ﺋ','ﺌ'}}, {'ء', new[]{'ﺀ','ﺀ','ﺀ','ﺀ'}},
            {'أ', new[]{'ﺃ','ﺄ','ﺃ','ﺄ'}}, {'إ', new[]{'ﺇ','ﺈ','ﺇ','ﺈ'}}, {'آ', new[]{'ﺁ','ﺂ','ﺁ','ﺂ'}}
        };

        private static bool ConnectsBefore(char c) => Forms.ContainsKey(c);
        private static bool ConnectsAfter(char c) => Forms.ContainsKey(c) && "ااأإآدذرزوؤةى".IndexOf(c) < 0;
        private static bool IsLtrChar(char c) => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || char.IsDigit(c) || c == '$' || c == '%' || c == '.' || c == ':';

        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var chars = new List<char>(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == 'ل' && i + 1 < s.Length && "اأإآ".IndexOf(s[i + 1]) >= 0)
                {
                    bool prev = i > 0 && ConnectsAfter(s[i - 1]);
                    char lig = s[i + 1] == 'آ' ? (prev ? 'ﻶ' : 'ﻵ') : s[i + 1] == 'أ' ? (prev ? 'ﻸ' : 'ﻷ') : s[i + 1] == 'إ' ? (prev ? 'ﻺ' : 'ﻹ') : (prev ? 'ﻼ' : 'ﻻ');
                    chars.Add(lig); i++; continue;
                }
                if (!Forms.TryGetValue(c, out var f)) { chars.Add(c); continue; }
                bool joinPrev = i > 0 && ConnectsAfter(s[i - 1]) && ConnectsBefore(c);
                bool joinNext = i + 1 < s.Length && ConnectsAfter(c) && ConnectsBefore(s[i + 1]);
                chars.Add(f[joinPrev && joinNext ? 3 : joinPrev ? 1 : joinNext ? 2 : 0]);
            }

            chars.Reverse();
            // Swap mirrored brackets
            for (int i = 0; i < chars.Count; i++)
            {
                if (chars[i] == '(') chars[i] = ')';
                else if (chars[i] == ')') chars[i] = '(';
            }
            // Restore embedded LTR runs (English words, numbers, $ values)
            for (int i = 0; i < chars.Count;)
            {
                if (IsLtrChar(chars[i]))
                {
                    int j = i;
                    while (j < chars.Count && (IsLtrChar(chars[j]) || chars[j] == '-' || chars[j] == '_')) j++;
                    chars.Reverse(i, j - i);
                    i = j;
                }
                else i++;
            }
            return new string(chars.ToArray());
        }
    }
}
