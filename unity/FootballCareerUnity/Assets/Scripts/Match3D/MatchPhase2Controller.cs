using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FootballCareer.Core.AI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    public enum MatchPhaseState { PreMatch, InPlay, Restart, Penalty, GoalCelebration, HalfTime, FullTime }
    public enum RestartKind { Kickoff, ThrowIn, Corner, GoalKick, FreeKick, PenaltyKick }

    /// <summary>
    /// PHASE 2 GAMEPLAY (v2.1): full match laws + decisive moments on top of the
    /// existing 11v11 scene. Runtime-spawned like MatchUpgradeController so the
    /// baked scene is never edited.
    /// Laws: kickoff reset to formation, throw-in, corner, goal kick, free kick,
    /// penalty, offside (snapshot at kick moment), fouls/cards/send-offs,
    /// half-time, advantage. Play: dribbling touches, first-touch control,
    /// interceptions/steals, goalkeeper catch/parry, crosses + headers,
    /// stamina, match stats, decisive-moments scenarios with objectives.
    /// Simplified honestly: no side swap at half-time (AI attacks fixed ends),
    /// clock pauses during stoppages, auto-subs only (fresh legs at half-time).
    /// </summary>
    public class MatchPhase2Controller : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<MatchPhase2Controller>() == null)
                new GameObject("MatchPhase2").AddComponent<MatchPhase2Controller>();
        }

        public static MatchPhase2Controller Instance { get; private set; }
        public static bool IsPlayStopped =>
            Instance != null && Instance._matchActive && Instance.State != MatchPhaseState.InPlay;
        public MatchPhaseState State { get; private set; } = MatchPhaseState.PreMatch;
        public bool DecisiveMode { get; private set; }
        public string ObjectiveText { get; private set; } = "";

        private const float HalfLength = 52.5f, HalfWidth = 34f, GoalHalf = 3.66f;

        private BallPhysicsController _ball;
        private MatchBootstrap _bootstrap;
        private PitchInputController _input;
        private MatchAIController _ai;
        private MatchAudioDirector _audio;
        private readonly List<Transform> _home = new List<Transform>();
        private readonly List<Transform> _away = new List<Transform>();

        private bool _matchActive;
        private DifficultyLevel _difficulty = DifficultyLevel.SemiPro;
        private Formation _homeFormation = Formation.F442;
        private Formation _awayFormation = Formation.F433;
        private MatchControlMode _controlMode = MatchControlMode.FullTeam;
        private readonly System.Random _rng = new System.Random();

        // restart state
        private RestartKind _restartKind;
        private bool _restartForHome = true;
        private Transform _taker;
        private Vector3 _restartSpot;
        private float _restartTimer;
        private bool _penaltyKicked;
        private float _celebrationTimer;
        private bool _concededHomeKickoff;

        // touch / possession / carrier
        private Transform _lastTouch;
        private bool _lastTouchHome = true;
        private Transform _carrier;
        private readonly Dictionary<Transform, Vector3> _prevPos = new Dictionary<Transform, Vector3>();
        private readonly Dictionary<Transform, float> _stamina = new Dictionary<Transform, float>();
        private readonly Dictionary<Transform, float> _slowUntil = new Dictionary<Transform, float>();
        private readonly Dictionary<Transform, int> _yellows = new Dictionary<Transform, int>();
        private readonly Dictionary<Transform, float> _headerCd = new Dictionary<Transform, float>();
        private readonly Dictionary<Transform, float> _touchCd = new Dictionary<Transform, float>();
        private float _gkSaveCd, _stealCd, _foulCd, _gkDiveUntil;
        private Transform _gkDiver;

        // offside snapshot
        private readonly HashSet<Transform> _offsideSet = new HashSet<Transform>();
        private bool _offsideTeamHome;
        private float _offsideExpiry;
        private Transform _offsideKicker;

        // stats
        private readonly int[] _shots = new int[2];
        private readonly int[] _fouls = new int[2];
        private readonly int[] _corners = new int[2];
        private readonly int[] _offsides = new int[2];
        private readonly float[] _possession = new float[2];

        // decisive scenario
        private int _decisiveStartHome, _decisiveStartAway, _decisiveNeed; // need: 0 hold lead, 1 equalize, 2 win
        private bool _objectiveAnnounced;

        // overlay UI
        private Canvas _canvas;
        private Text _banner, _prompt, _stats;
        private Image _stamBg, _stamFill;
        private float _bannerUntil, _promptUntil;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsureRefs();
            BuildOverlay();
        }

        public void EnsureRefs()
        {
            if (_ball == null) { var b = GameObject.Find("Ball"); if (b != null) _ball = b.GetComponent<BallPhysicsController>(); }
            if (_bootstrap == null) _bootstrap = FindFirstObjectByType<MatchBootstrap>();
            if (_input == null) _input = FindFirstObjectByType<PitchInputController>();
            if (_ai == null) _ai = FindFirstObjectByType<MatchAIController>();
            if (_audio == null) _audio = FindFirstObjectByType<MatchAudioDirector>();
            CollectTeam("HomeTeam", _home);
            CollectTeam("AwayTeam", _away);
        }

        private static void CollectTeam(string name, List<Transform> list)
        {
            var team = GameObject.Find(name);
            if (team == null) return;
            list.Clear();
            for (int i = 0; i < team.transform.childCount && i < 11; i++)
                list.Add(team.transform.GetChild(i));
        }

        private bool IsHome(Transform t) => t != null && _home.Contains(t);
        private List<Transform> Team(bool home) => home ? _home : _away;
        private float AttackSign(bool home) => home ? 1f : -1f;

        // ============================================================
        // CONFIGURE / MATCH START
        // ============================================================
        public void Configure(DifficultyLevel difficulty, Formation homeFormation, Formation awayFormation,
                              bool decisive, MatchControlMode controlMode, float matchRealMinutes)
        {
            EnsureRefs();
            _difficulty = difficulty;
            _homeFormation = homeFormation;
            _awayFormation = awayFormation;
            DecisiveMode = decisive;
            _controlMode = controlMode;
            _matchActive = true;
            _objectiveAnnounced = false;
            ObjectiveText = "";
            Array.Clear(_shots, 0, 2); Array.Clear(_fouls, 0, 2);
            Array.Clear(_corners, 0, 2); Array.Clear(_offsides, 0, 2);
            Array.Clear(_possession, 0, 2);
            _yellows.Clear(); _offsideSet.Clear();
            _lastTouch = null; _carrier = null;
            foreach (var p in AllPlayers())
            {
                if (p == null) continue;
                p.gameObject.SetActive(true);
                _stamina[p] = 100f;
                _prevPos[p] = p.position;
            }
            if (_ai != null)
            {
                _ai.SetDifficulty(difficulty);
                _ai.SetFormations(homeFormation, awayFormation);
            }
            if (_canvas != null) _canvas.gameObject.SetActive(true);

            if (decisive) SetupDecisive();
            else
            {
                if (_bootstrap != null)
                    _bootstrap.SetScoreAndClock(0f, 90f * 60f / Mathf.Max(60f, matchRealMinutes * 60f), 0, 0);
                ResetPositionsToFormation();
                BeginRestart(RestartKind.Kickoff, true, Vector3.zero, 2.4f,
                    Banner("انطلاق المباراة!", "KICK OFF!"));
            }
            RefreshStats();
            Debug.Log($"[FE Phase2] configured diff={difficulty} home={homeFormation} away={awayFormation} decisive={decisive} control={controlMode}");
        }

        public void SetMatchActive(bool active)
        {
            _matchActive = active;
            if (_canvas != null) _canvas.gameObject.SetActive(active);
            if (!active) State = MatchPhaseState.PreMatch;
        }

        private void SetupDecisive()
        {
            // Scenario: late minute, scoreline, objective. Ball placed to fit.
            int pick = _rng.Next(4);
            int minute; int hg, ag;
            switch (pick)
            {
                case 0: minute = 78; hg = 0; ag = 1; _decisiveNeed = 1; break; // equalize
                case 1: minute = 82; hg = 1; ag = 1; _decisiveNeed = 2; break; // win it
                case 2: minute = 76; hg = 2; ag = 1; _decisiveNeed = 0; break; // hold lead
                default: minute = 72; hg = 1; ag = 2; _decisiveNeed = 2; break; // comeback win
            }
            _decisiveStartHome = hg; _decisiveStartAway = ag;
            float realSeconds = 105f; // ~1m45s of real play to full time
            if (_bootstrap != null)
                _bootstrap.SetScoreAndClock(minute, (90f - minute) * 60f / realSeconds, hg, ag);
            ResetPositionsToFormation();
            // Shift play toward the end that matters.
            float shift = _decisiveNeed == 0 ? -14f : 16f;
            foreach (var p in AllPlayers())
                if (p != null && p.gameObject.activeInHierarchy)
                    p.position = ClampPitch(p.position + new Vector3(shift, 0f, 0f));
            Vector3 ballSpot = _decisiveNeed == 0 ? new Vector3(-18f, 0.35f, 6f) : new Vector3(24f, 0.35f, -5f);
            PlaceBall(ballSpot);
            ObjectiveText = _decisiveNeed == 0
                ? Banner($"الدقيقة {minute}: متقدم {hg}-{ag} — حافظ على الفوز!", $"{minute}' leading {hg}-{ag} — hold the win!")
                : _decisiveNeed == 1
                ? Banner($"الدقيقة {minute}: متأخر {hg}-{ag} — سجّل التعادل!", $"{minute}' trailing {hg}-{ag} — score the equalizer!")
                : Banner($"الدقيقة {minute}: النتيجة {hg}-{ag} — اكسب المباراة!", $"{minute}' at {hg}-{ag} — win the match!");
            BeginRestart(RestartKind.FreeKick, _decisiveNeed != 0, ballSpot, 3.2f,
                Banner("لحظة حاسمة!", "DECISIVE MOMENT!") + "\n" + ObjectiveText);
        }

        public void ResetPositionsToFormation()
        {
            PlaceTeam(_home, _homeFormation, true);
            PlaceTeam(_away, _awayFormation, false);
            PlaceBall(new Vector3(0f, 0.35f, 0f));
        }

        private void PlaceTeam(List<Transform> team, Formation formation, bool home)
        {
            var anchors = PitchFormationAndAI.GetBaseFormationAnchors(formation);
            for (int i = 0; i < team.Count && i < anchors.Length; i++)
            {
                var p = team[i];
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                var a = anchors[i];
                float x = home ? a.X - HalfLength : HalfLength - a.X;
                float z = home ? a.Y - HalfWidth : HalfWidth - a.Y;
                p.position = new Vector3(x, 0f, z);
                p.rotation = Quaternion.Euler(0f, home ? 90f : -90f, 0f);
                _prevPos[p] = p.position;
            }
        }

        private IEnumerable<Transform> AllPlayers()
        {
            foreach (var p in _home) yield return p;
            foreach (var p in _away) yield return p;
        }

        private static Vector3 ClampPitch(Vector3 v) =>
            new Vector3(Mathf.Clamp(v.x, -51.5f, 51.5f), Mathf.Max(0f, v.y), Mathf.Clamp(v.z, -33f, 33f));

        private void PlaceBall(Vector3 spot)
        {
            if (_ball == null) EnsureRefs();
            if (_ball == null) return;
            _ball.ResetToSpot(spot);
            if (_ball.Body != null) _ball.Body.isKinematic = true;
        }

        private void ReleaseBall()
        {
            if (_ball != null && _ball.Body != null) _ball.Body.isKinematic = false;
        }

        // ============================================================
        // MAIN LOOP
        // ============================================================
        private void Update()
        {
            if (!_matchActive) return;
            EnsureRefs();
            if (_bootstrap != null)
                _bootstrap.ClockPaused = State != MatchPhaseState.InPlay;
            UpdateOverlay();
            TrackStaminaAndVelocity();

            switch (State)
            {
                case MatchPhaseState.Restart:
                case MatchPhaseState.Penalty:
                    if (_ball != null && !_penaltyKicked) HoldBallAtSpot();
                    _restartTimer -= Time.deltaTime;
                    if (_restartTimer <= 0f)
                    {
                        if (State == MatchPhaseState.Penalty && !_penaltyKicked) AutoPenaltyKick();
                        else if (State == MatchPhaseState.Restart) DeliverRestart("auto", 0.6f);
                    }
                    break;
                case MatchPhaseState.GoalCelebration:
                case MatchPhaseState.HalfTime:
                    _celebrationTimer -= Time.deltaTime;
                    if (_celebrationTimer <= 0f)
                    {
                        ResetPositionsToFormation();
                        BeginRestart(RestartKind.Kickoff, _concededHomeKickoff, Vector3.zero, 2.0f,
                            Banner("ركلة البداية", "KICK OFF"));
                    }
                    break;
                case MatchPhaseState.InPlay:
                    UpdateInPlay();
                    break;
            }
            if (_penaltyKicked && State == MatchPhaseState.Penalty)
            {
                // Rebound is live: laws apply again once ball is moving / saved.
                State = MatchPhaseState.InPlay;
                _penaltyKicked = false;
            }
        }

        private void HoldBallAtSpot()
        {
            if (_ball == null) return;
            _ball.transform.position = _restartSpot;
            if (_ball.Body != null && !_ball.Body.isKinematic) _ball.Body.isKinematic = true;
        }

        private void UpdateInPlay()
        {
            if (_ball == null) return;
            Vector3 bp = _ball.transform.position;
            Vector3 bv = _ball.Body != null ? _ball.Body.linearVelocity : Vector3.zero;

            UpdateTouchAndCarrier(bp, bv);
            if (_carrier != null) _possession[IsHome(_carrier) ? 0 : 1] += Time.deltaTime;
            CheckOffsideTouch();
            TryGoalkeeperSave(bp, bv);
            TryAutoHeaders(bp, bv);
            TrySteal();
            CheckOutOfBounds(bp);
            CheckDecisiveObjective();
            RefreshStatsThrottled();
        }

        private float _statsTimer;
        private void RefreshStatsThrottled()
        {
            _statsTimer -= Time.deltaTime;
            if (_statsTimer <= 0f) { _statsTimer = 0.5f; RefreshStats(); }
        }

        private void FixedUpdate()
        {
            if (!_matchActive || State != MatchPhaseState.InPlay || _ball == null || _ball.Body == null) return;
            // Dribbling touches: ball stays playable in front of the carrier.
            if (_carrier != null && _carrier.gameObject.activeInHierarchy)
            {
                Vector3 cp = _carrier.position;
                Vector3 vel = PlayerVelocity(_carrier);
                float speed = new Vector2(vel.x, vel.z).magnitude;
                Vector3 bp = _ball.transform.position;
                if (speed > 1.1f && bp.y < 1.0f)
                {
                    bool sprinting = _input != null && _input.ActiveControlledActor == _carrier && _input.IsSprinting;
                    float ahead = sprinting ? 1.35f : 0.72f; // v2.6 close control; sprint = bigger, riskier touches
                    Vector3 dir = new Vector3(vel.x, 0f, vel.z).normalized;
                    Vector3 target = cp + dir * ahead;
                    Vector3 to = target - bp; to.y = 0f;
                    if (to.magnitude > 0.28f)
                    {
                        Vector3 want = new Vector3(vel.x, 0f, vel.z) + to.normalized * Mathf.Clamp(to.magnitude * 4.5f, 0.8f, 4.2f);
                        var cur = _ball.Body.linearVelocity;
                        _ball.Body.linearVelocity = new Vector3(want.x, cur.y, want.z);
                    }
                }
            }
        }

        private Vector3 PlayerVelocity(Transform p)
        {
            if (p == null || !_prevPos.TryGetValue(p, out var prev)) return Vector3.zero;
            return (p.position - prev) / Mathf.Max(0.001f, Time.deltaTime);
        }

        private void TrackStaminaAndVelocity()
        {
            foreach (var p in AllPlayers())
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                float speed = PlayerVelocity(p).magnitude;
                float stam = _stamina.TryGetValue(p, out var s) ? s : 100f;
                if (State == MatchPhaseState.InPlay && speed > 6.2f) stam -= Time.deltaTime * 2.4f;
                else if (speed < 2f) stam += Time.deltaTime * 1.1f;
                _stamina[p] = Mathf.Clamp(stam, 18f, 100f);
                _prevPos[p] = p.position;
            }
        }

        public float GetSpeedFactor(Transform p)
        {
            if (p == null) return 1f;
            float f = 1f;
            if (_stamina.TryGetValue(p, out var s)) f *= 0.84f + 0.16f * (s / 100f);
            if (_slowUntil.TryGetValue(p, out var until) && Time.time < until) f *= 0.45f;
            return f;
        }

        // ============================================================
        // TOUCH / CARRIER / FIRST TOUCH
        // ============================================================
        private Transform NearestPlayer(Vector3 pos, bool? homeOnly, float maxDist, bool excludeGk = false)
        {
            Transform best = null; float bestD = maxDist;
            foreach (var p in AllPlayers())
            {
                if (p == null || !p.gameObject.activeInHierarchy) continue;
                if (homeOnly.HasValue && IsHome(p) != homeOnly.Value) continue;
                if (excludeGk && IsGoalkeeper(p)) continue;
                float d = Vector2.Distance(new Vector2(p.position.x, p.position.z), new Vector2(pos.x, pos.z));
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        private bool IsGoalkeeper(Transform p) =>
            (_home.Count > 0 && p == _home[0]) || (_away.Count > 0 && p == _away[0]);

        private void UpdateTouchAndCarrier(Vector3 bp, Vector3 bv)
        {
            if (bp.y > 2.3f) { _carrier = null; return; }
            var near = NearestPlayer(bp, null, 1.35f);
            if (near != null)
            {
                if (near != _lastTouch)
                {
                    // First-touch control: tame a firm pass, not a rocket shot.
                    float speed = bv.magnitude;
                    if (speed > 7.5f && speed < 16.5f && !IsGoalkeeper(near) &&
                        (!_touchCd.TryGetValue(near, out var cd) || Time.time > cd))
                    {
                        _touchCd[near] = Time.time + 0.9f;
                        if (_ball.Body != null)
                            _ball.Body.linearVelocity = new Vector3(bv.x * 0.32f, Mathf.Min(bv.y, 0.5f), bv.z * 0.32f);
                    }
                }
                _lastTouch = near;
                _lastTouchHome = IsHome(near);
                _carrier = (bp.y < 1.05f && bv.magnitude < 10.5f) ? near : null;
                if (_carrier != null && _input != null && _input.ActiveControlMode == MatchControlMode.FullTeam &&
                    IsHome(_carrier) && !IsGoalkeeper(_carrier) && _input.ActiveControlledActor != _carrier &&
                    bv.magnitude < 6f)
                {
                    // Auto-switch to the receiver so passing feels connected.
                    _input.SetControlledActor(_carrier);
                }
            }
            else if (bv.magnitude > 11f) _carrier = null;
        }

        public void RegisterKick(Transform kicker, Vector3 velocity)
        {
            if (!_matchActive || kicker == null) return;
            bool home = IsHome(kicker);
            _lastTouch = kicker;
            _lastTouchHome = home;
            _carrier = null;
            // Shot stat: firm kick toward the attacked goal from shooting range.
            float sign = AttackSign(home);
            if (velocity.x * sign > 9f && Mathf.Abs(kicker.position.x - sign * HalfLength) < 38f)
                _shots[home ? 0 : 1]++;
            SnapshotOffside(kicker, home);
        }

        // ============================================================
        // OFFSIDE
        // ============================================================
        private void SnapshotOffside(Transform kicker, bool home)
        {
            _offsideSet.Clear();
            if (State != MatchPhaseState.InPlay) return; // no offside from restarts (throw/corner/goal kick simplified)
            float sign = AttackSign(home);
            if (kicker.position.x * sign < 0f) return; // own half
            var opps = Team(!home).FindAll(p => p != null && p.gameObject.activeInHierarchy);
            if (opps.Count < 2) return;
            opps.Sort((a, b) => (b.position.x * sign).CompareTo(a.position.x * sign));
            float line = opps[1].position.x * sign; // second-last defender
            float ballLine = _ball != null ? _ball.transform.position.x * sign : 0f;
            line = Mathf.Max(line, ballLine);
            foreach (var mate in Team(home))
            {
                if (mate == null || mate == kicker || !mate.gameObject.activeInHierarchy) continue;
                if (mate.position.x * sign > line + 0.35f && mate.position.x * sign > 0f)
                    _offsideSet.Add(mate);
            }
            if (_offsideSet.Count > 0)
            {
                _offsideTeamHome = home;
                _offsideKicker = kicker;
                _offsideExpiry = Time.time + 4.5f;
            }
        }

        private void CheckOffsideTouch()
        {
            if (_offsideSet.Count == 0) return;
            if (Time.time > _offsideExpiry) { _offsideSet.Clear(); return; }
            if (_lastTouch == null || _lastTouch == _offsideKicker) return;
            if (IsHome(_lastTouch) != _offsideTeamHome) { _offsideSet.Clear(); return; } // defender touched: play on
            if (_offsideSet.Contains(_lastTouch))
            {
                _offsideSet.Clear();
                _offsides[_offsideTeamHome ? 0 : 1]++;
                Vector3 spot = ClampPitch(_ball.transform.position);
                BeginRestart(RestartKind.FreeKick, !_offsideTeamHome, spot, 2.4f,
                    Banner("تسلل!", "OFFSIDE!"));
            }
        }

        // ============================================================
        // LAWS: OUT OF BOUNDS
        // ============================================================
        // Pure decision helper (QA-tested): returns restart kind + forHome.
        public static void DecideGoalLine(bool lastTouchHome, bool atAwayGoal, out RestartKind kind, out bool forHome)
        {
            // Ball crossed away goal line (home attacks it): home last touch = goal kick away, else corner home.
            kind = (atAwayGoal == lastTouchHome) ? RestartKind.GoalKick : RestartKind.Corner;
            // Corner goes to the attacking team, goal kick to the defending team:
            // in both cases that is the team that did NOT touch it last.
            forHome = !lastTouchHome;
        }

        private void CheckOutOfBounds(Vector3 bp)
        {
            if (State != MatchPhaseState.InPlay) return;
            if (Mathf.Abs(bp.z) > HalfWidth + 0.25f)
            {
                bool forHome = !_lastTouchHome;
                Vector3 spot = new Vector3(Mathf.Clamp(bp.x, -50f, 50f), 0.35f, Mathf.Sign(bp.z) * 33.3f);
                BeginRestart(RestartKind.ThrowIn, forHome, spot, 2.2f,
                    Banner(forHome ? "رمية تماس لنا" : "رمية تماس للخصم", forHome ? "THROW-IN (US)" : "THROW-IN (THEM)"));
                return;
            }
            bool atAwayGoal = bp.x > HalfLength + 0.25f;
            bool atHomeGoal = bp.x < -HalfLength - 0.25f;
            if (!atAwayGoal && !atHomeGoal) return;
            bool inMouth = Mathf.Abs(bp.z) < GoalHalf && bp.y <= 2.44f;
            if (inMouth) return; // MatchBootstrap awards the goal
            DecideGoalLine(_lastTouchHome, atAwayGoal, out var kind, out bool restartHome);
            Vector3 restartSpot;
            string text;
            if (kind == RestartKind.Corner)
            {
                _corners[restartHome ? 0 : 1]++;
                float cx = restartHome ? 51.6f : -51.6f;
                restartSpot = new Vector3(cx, 0.35f, Mathf.Sign(bp.z == 0 ? 1 : bp.z) * 33.2f);
                text = Banner(restartHome ? "ركنية لنا!" : "ركنية للخصم", restartHome ? "CORNER (US)!" : "CORNER (THEM)");
            }
            else
            {
                restartSpot = new Vector3(restartHome ? -47.5f : 47.5f, 0.35f, 0f);
                text = Banner(restartHome ? "ركلة مرمى لنا" : "ركلة مرمى للخصم", restartHome ? "GOAL KICK (US)" : "GOAL KICK (THEM)");
            }
            BeginRestart(kind, restartHome, restartSpot, 2.6f, text);
        }

        // ============================================================
        // RESTARTS
        // ============================================================
        private void BeginRestart(RestartKind kind, bool forHome, Vector3 spot, float delay, string banner)
        {
            EnsureRefs();
            _restartKind = kind;
            _restartForHome = forHome;
            _restartSpot = new Vector3(spot.x, 0.35f, spot.z);
            _penaltyKicked = false;
            State = kind == RestartKind.PenaltyKick ? MatchPhaseState.Penalty : MatchPhaseState.Restart;
            _restartTimer = UserTakesRestart() ? Mathf.Max(delay, 7f) : delay;
            _offsideSet.Clear();
            _carrier = null;
            PlaceBall(_restartSpot);
            _taker = ChooseTaker(kind, forHome, _restartSpot);
            if (_taker != null)
            {
                Vector3 behind = _restartSpot - new Vector3(AttackSign(forHome), 0f, 0f) * 1.1f;
                if (kind == RestartKind.ThrowIn) behind = new Vector3(_restartSpot.x, 0f, Mathf.Sign(_restartSpot.z) * 34.6f);
                if (kind == RestartKind.Corner) behind = _restartSpot + new Vector3(-AttackSign(forHome) * 0.9f, 0f, -Mathf.Sign(_restartSpot.z) * 0.9f);
                if (kind == RestartKind.GoalKick) behind = _restartSpot - new Vector3(AttackSign(forHome) * 1.4f, 0f, 0f);
                _taker.position = ClampPitch(new Vector3(behind.x, 0f, behind.z));
                _taker.LookAt(new Vector3(_restartSpot.x + AttackSign(forHome) * 10f, 0f, _restartSpot.z));
                _prevPos[_taker] = _taker.position;
                if (forHome && _input != null && _input.ActiveControlMode == MatchControlMode.FullTeam && !IsGoalkeeper(_taker))
                    _input.SetControlledActor(_taker);
            }
            PushOpponentsAway(forHome, _restartSpot, kind == RestartKind.ThrowIn ? 2.2f : 9.15f);
            if (kind == RestartKind.Corner) SetupCornerBox(forHome, _restartSpot);
            if (kind == RestartKind.PenaltyKick) SetupPenalty(forHome);
            _audio?.PlayWhistle();
            ShowBanner(banner, 2.6f);
            if (UserTakesRestart())
                ShowPrompt(kind == RestartKind.Corner
                    ? Banner("اضغط عرضية أو تمرير لتنفيذ الركنية", "Press CROSS / PASS to take the corner")
                    : kind == RestartKind.PenaltyKick
                    ? Banner("وجّه بالعصا واضغط تسديد!", "Aim with joystick, press SHOOT!")
                    : Banner("اضغط تمرير أو تسديد للتنفيذ", "Press PASS / SHOOT to restart"), 6f);
            RefreshStats();
        }

        private bool UserTakesRestart()
        {
            if (!_restartForHome) return false;
            return _controlMode == MatchControlMode.FullTeam || _controlMode == MatchControlMode.LockToPlayer;
        }

        private Transform ChooseTaker(RestartKind kind, bool forHome, Vector3 spot)
        {
            var team = Team(forHome);
            if (kind == RestartKind.GoalKick) return team.Count > 0 ? team[0] : null;
            if (kind == RestartKind.PenaltyKick)
            {
                // Best attacker: slot 9/10 (strikers) if available.
                for (int i = team.Count - 1; i >= 1; i--)
                    if (team[i] != null && team[i].gameObject.activeInHierarchy) return team[i];
                return null;
            }
            if (kind == RestartKind.Kickoff)
            {
                for (int i = team.Count - 1; i >= 1; i--)
                    if (team[i] != null && team[i].gameObject.activeInHierarchy) return team[i];
                return null;
            }
            return NearestPlayer(spot, forHome, 999f, excludeGk: true);
        }

        private void PushOpponentsAway(bool forHome, Vector3 spot, float radius)
        {
            foreach (var p in Team(!forHome))
            {
                if (p == null || !p.gameObject.activeInHierarchy || IsGoalkeeper(p)) continue;
                Vector3 d = p.position - spot; d.y = 0f;
                if (d.magnitude < radius && d.magnitude > 0.01f)
                    p.position = ClampPitch(spot + d.normalized * radius);
            }
        }

        private void SetupCornerBox(bool forHome, Vector3 spot)
        {
            float sign = AttackSign(forHome);
            // Three attackers into the box, four defenders marking goal-side.
            var attackers = Team(forHome).FindAll(p => p != null && p != _taker && p.gameObject.activeInHierarchy && !IsGoalkeeper(p));
            attackers.Sort((a, b) => (b.position.x * sign).CompareTo(a.position.x * sign));
            Vector3[] spots = { new Vector3(sign * 46.5f, 0f, -3f), new Vector3(sign * 44f, 0f, 3.5f), new Vector3(sign * 48.5f, 0f, 0.5f) };
            for (int i = 0; i < Mathf.Min(3, attackers.Count); i++) attackers[i].position = spots[i];
            var defenders = Team(!forHome).FindAll(p => p != null && p.gameObject.activeInHierarchy && !IsGoalkeeper(p));
            defenders.Sort((a, b) => Vector3.Distance(a.position, spot).CompareTo(Vector3.Distance(b.position, spot)));
            for (int i = 0; i < Mathf.Min(4, defenders.Count); i++)
                defenders[i].position = spots[i % spots.Length] + new Vector3(sign * 1.1f, 0f, (i % 2 == 0 ? 1f : -1f));
        }

        private void SetupPenalty(bool forHome)
        {
            float sign = AttackSign(forHome);
            _restartSpot = new Vector3(sign * 41.5f, 0.35f, 0f);
            PlaceBall(_restartSpot);
            var gk = Team(!forHome).Count > 0 ? Team(!forHome)[0] : null;
            if (gk != null)
            {
                gk.position = new Vector3(sign * 51.6f, 0f, 0f);
                gk.LookAt(new Vector3(0f, 0f, 0f));
            }
            // Everyone else outside the box.
            foreach (var p in AllPlayers())
            {
                if (p == null || p == _taker || IsGoalkeeper(p) || !p.gameObject.activeInHierarchy) continue;
                if (Mathf.Abs(p.position.x) > 35f && Mathf.Abs(p.position.z) < 21f)
                    p.position = ClampPitch(new Vector3(sign * 34f, 0f, Mathf.Clamp(p.position.z, -24f, 24f)));
            }
            if (_taker != null)
            {
                _taker.position = new Vector3(sign * 39.8f, 0f, 0f);
                _taker.LookAt(new Vector3(sign * HalfLength, 0f, 0f));
                if (forHome && _input != null && _input.ActiveControlMode == MatchControlMode.FullTeam)
                    _input.SetControlledActor(_taker);
            }
        }

        public bool TryRestartDelivery(string action, float charge01)
        {
            if (!_matchActive || State != MatchPhaseState.Restart || !UserTakesRestart()) return false;
            DeliverRestart(action, charge01);
            return true;
        }

        public bool TryPenaltyShoot(float charge01, Vector2 aim)
        {
            if (!_matchActive || State != MatchPhaseState.Penalty || !_restartForHome || _penaltyKicked) return false;
            if (_controlMode == MatchControlMode.Spectate || _controlMode == MatchControlMode.LockToGoalkeeper) return false;
            float sign = 1f;
            Vector3 target = new Vector3(sign * HalfLength, 0.35f + charge01 * 1.7f, Mathf.Clamp(aim.y, -1f, 1f) * 3.1f);
            KickBallTo(target, Mathf.Lerp(19f, 26f, charge01), _taker);
            _penaltyKicked = true;
            ShowBanner(Banner("ركلة جزاء!", "PENALTY!"), 1.4f);
            return true;
        }

        private void AutoPenaltyKick()
        {
            if (_penaltyKicked) return;
            bool forHome = _restartForHome;
            float sign = AttackSign(forHome);
            float precision = DifficultyProfile.ForLevel(_difficulty).ShotPrecision;
            float corner = (_rng.NextDouble() < 0.5 ? -1f : 1f) * Mathf.Lerp(1.6f, 3.2f, precision);
            if (_rng.NextDouble() > precision + 0.18f) corner = Mathf.Sign(corner) * 4.6f; // dragged wide
            Vector3 target = new Vector3(sign * HalfLength, 0.5f + (float)_rng.NextDouble() * 1.4f, corner);
            // User GK: dive direction comes from buttons; AI GK guesses.
            var gk = Team(!forHome).Count > 0 ? Team(!forHome)[0] : null;
            if (gk != null && forHome)
            {
                float dive = (_rng.NextDouble() < precision ? Mathf.Sign(corner) : -Mathf.Sign(corner)) * 2.6f;
                gk.position = new Vector3(gk.position.x, 0f, dive * 0.55f);
                gk.GetComponent<PlayerAnimationController>()?.PlayDive();
            }
            KickBallTo(target, 23f, _taker);
            _penaltyKicked = true;
        }

        private void DeliverRestart(string action, float charge01)
        {
            if (_ball == null) return;
            bool forHome = _restartForHome;
            float sign = AttackSign(forHome);
            Vector3 spot = _restartSpot;
            State = MatchPhaseState.InPlay;
            ReleaseBall();
            _lastTouch = _taker;
            _lastTouchHome = forHome;
            _promptUntil = 0f;

            switch (_restartKind)
            {
                case RestartKind.Kickoff:
                {
                    var mate = NearestPlayer(spot - new Vector3(sign * 8f, 0f, 0f), forHome, 999f, excludeGk: true);
                    Vector3 target = mate != null && mate != _taker ? mate.position : spot - new Vector3(sign * 10f, 0f, 0f);
                    KickBallTo(target + Vector3.up * 0.2f, 10f, _taker);
                    break;
                }
                case RestartKind.ThrowIn:
                {
                    var mate = NearestPlayer(spot, forHome, 999f, excludeGk: true);
                    Vector3 target = mate != null && mate != _taker ? mate.position : spot + new Vector3(sign * 6f, 0f, -Mathf.Sign(spot.z) * 8f);
                    KickBallTo(target + Vector3.up * 1.1f, 9.5f, _taker); // thrown arc
                    break;
                }
                case RestartKind.Corner:
                {
                    Vector3 target = new Vector3(sign * 46.2f, 1.9f, (float)(_rng.NextDouble() * 6.0 - 3.0));
                    KickBallTo(target, 17.5f, _taker, spin: Vector3.up * -sign * Mathf.Sign(spot.z) * 7f);
                    ShowBanner(Banner("عرضية داخل المنطقة!", "CROSS INTO THE BOX!"), 1.6f);
                    break;
                }
                case RestartKind.GoalKick:
                {
                    Vector3 target = new Vector3(sign * 8f, 2.2f, (float)(_rng.NextDouble() * 24.0 - 12.0));
                    KickBallTo(target, 24f, _taker);
                    break;
                }
                case RestartKind.FreeKick:
                {
                    float distToGoal = Mathf.Abs(sign * HalfLength - spot.x);
                    bool shoot = action == "shoot" || (action == "auto" && distToGoal < 27f && Mathf.Abs(spot.z) < 16f);
                    if (shoot)
                    {
                        Vector3 target = new Vector3(sign * HalfLength, 1.5f, (_rng.NextDouble() < 0.5 ? -2.7f : 2.7f));
                        KickBallTo(target, Mathf.Lerp(19f, 25f, charge01), _taker, spin: Vector3.up * 5f);
                    }
                    else if (action == "cross" || distToGoal < 42f)
                    {
                        Vector3 target = new Vector3(sign * 45.5f, 1.9f, (float)(_rng.NextDouble() * 8.0 - 4.0));
                        KickBallTo(target, 17f, _taker);
                    }
                    else
                    {
                        var mate = NearestPlayer(spot + new Vector3(sign * 12f, 0f, 0f), forHome, 999f, excludeGk: true);
                        KickBallTo((mate != null ? mate.position : spot + new Vector3(sign * 14f, 0f, 0f)) + Vector3.up * 0.2f, 12f, _taker);
                    }
                    break;
                }
            }
        }

        private void KickBallTo(Vector3 target, float power, Transform kicker, Vector3 spin = default)
        {
            if (_ball == null) return;
            ReleaseBall();
            Vector3 dir = target - _ball.transform.position;
            // Solve a friendly arc: aim slightly above target by distance.
            dir.y += dir.magnitude * 0.10f;
            _ball.Kick(dir, power, spin, kicker, animateKicker: true, force: true);
        }

        // ============================================================
        // FOULS / TACKLES / CARDS
        // ============================================================
        public bool RegisterTackle(Transform tackler)
        {
            if (!_matchActive || State != MatchPhaseState.InPlay || tackler == null) return false;
            bool tacklerHome = IsHome(tackler);
            var carrier = _carrier;
            if (carrier == null || IsHome(carrier) == tacklerHome ||
                Vector3.Distance(tackler.position, carrier.position) > 2.9f)
                return false; // whiff: caller plays animation only
            ResolveTackle(tackler, carrier, tacklerHome);
            return true;
        }

        private void ResolveTackle(Transform tackler, Transform carrier, bool tacklerHome)
        {
            float dist = Vector3.Distance(tackler.position, carrier.position);
            float skill = tacklerHome ? 0.66f : 0.42f + DifficultyProfile.ForLevel(_difficulty).PressingAggression * 0.38f;
            skill += Mathf.Clamp01(1f - dist / 3f) * 0.18f;
            Vector3 toCarrier = (carrier.position - tackler.position).normalized;
            bool fromBehind = Vector3.Dot(carrier.forward, toCarrier) > 0.55f;
            if (fromBehind) skill -= 0.22f;
            double roll = _rng.NextDouble();
            if (roll < skill)
            {
                // Clean win: poke ball in front of tackler.
                _slowUntil[carrier] = Time.time + 0.9f;
                if (_ball != null)
                    _ball.Kick(tackler.forward + Vector3.up * 0.06f, 7.5f, Vector3.zero, tackler, animateKicker: false, force: true);
                _lastTouch = tackler; _lastTouchHome = tacklerHome;
                ShowBanner(Banner(tacklerHome ? "قطع نظيف!" : "الخصم قطع الكرة", tacklerHome ? "CLEAN TACKLE!" : "TACKLED"), 1.1f);
                return;
            }
            double foulChance = fromBehind ? 0.72 : 0.45;
            if (_rng.NextDouble() < foulChance && Time.time > _foulCd)
            {
                _foulCd = Time.time + 3f;
                AwardFoul(tackler, carrier, tacklerHome, fromBehind);
            }
            else
            {
                _slowUntil[tackler] = Time.time + 0.8f; // beaten, carrier rides it
            }
        }

        private void AwardFoul(Transform tackler, Transform carrier, bool tacklerHome, bool fromBehind)
        {
            _fouls[tacklerHome ? 0 : 1]++;
            bool fouledHome = !tacklerHome;
            Vector3 spot = ClampPitch(carrier.position);
            // Advantage: fouled team still has a loose ball running toward goal.
            var looseMate = NearestPlayer(_ball.transform.position, fouledHome, 3.2f, excludeGk: true);
            if (looseMate != null && looseMate != carrier && _ball.Body != null &&
                _ball.Body.linearVelocity.x * AttackSign(fouledHome) > 4f)
            {
                ShowBanner(Banner("أفضلية! اللعب مستمر", "ADVANTAGE — PLAY ON"), 1.6f);
                return;
            }
            string cardText = "";
            double cardRoll = _rng.NextDouble();
            if (fromBehind && cardRoll < 0.10) cardText = SendOff(tackler, straightRed: true);
            else if (cardRoll < 0.42) cardText = BookPlayer(tackler);
            float sign = AttackSign(fouledHome);
            bool inBox = spot.x * sign > HalfLength - 16.5f && Mathf.Abs(spot.z) < 20.2f;
            if (inBox)
            {
                BeginRestart(RestartKind.PenaltyKick, fouledHome, new Vector3(sign * 41.5f, 0.35f, 0f), 3.4f,
                    Banner(fouledHome ? "ركلة جزاء لنا!" : "ركلة جزاء للخصم!", fouledHome ? "PENALTY (US)!" : "PENALTY (THEM)!") + cardText);
            }
            else
            {
                BeginRestart(RestartKind.FreeKick, fouledHome, spot, 2.6f,
                    Banner(fouledHome ? "خطأ لنا — ركلة حرة" : "خطأ علينا — ركلة حرة",
                           fouledHome ? "FOUL — FREE KICK (US)" : "FOUL — FREE KICK (THEM)") + cardText);
            }
        }

        private string BookPlayer(Transform p)
        {
            int y = _yellows.TryGetValue(p, out var v) ? v + 1 : 1;
            _yellows[p] = y;
            if (y >= 2) return SendOff(p, straightRed: false);
            return "\n" + Banner("بطاقة صفراء", "YELLOW CARD");
        }

        private string SendOff(Transform p, bool straightRed)
        {
            p.gameObject.SetActive(false);
            if (_carrier == p) _carrier = null;
            if (_input != null && _input.ActiveControlledActor == p)
                _input.SetControlledActor(NearestPlayer(_ball.transform.position, true, 999f, excludeGk: true));
            return "\n" + Banner(straightRed ? "بطاقة حمراء! طرد" : "صفراء ثانية — طرد!",
                                 straightRed ? "RED CARD — SENT OFF" : "SECOND YELLOW — SENT OFF");
        }

        private void TrySteal()
        {
            if (_carrier == null || Time.time < _stealCd) return;
            bool carrierHome = IsHome(_carrier);
            var presser = NearestPlayer(_carrier.position, !carrierHome, 1.15f, excludeGk: true);
            if (presser == null) return;
            if (_input != null && presser == _input.ActiveControlledActor) return; // user tackles manually
            _stealCd = Time.time + 1.6f;
            double chance = carrierHome
                ? 0.10 + DifficultyProfile.ForLevel(_difficulty).PressingAggression * 0.30
                : 0.16; // home AI teammates help a bit
            if (_rng.NextDouble() < chance)
                ResolveTackle(presser, _carrier, !carrierHome);
        }

        // ============================================================
        // GOALKEEPER + HEADERS
        // ============================================================
        public void RegisterGkDive(Transform gk) { _gkDiver = gk; _gkDiveUntil = Time.time + 0.9f; }

        private void TryGoalkeeperSave(Vector3 bp, Vector3 bv)
        {
            if (Time.time < _gkSaveCd || _ball == null) return;
            bool towardAwayGoal = bv.x > 6f && bp.x > 34f;
            bool towardHomeGoal = bv.x < -6f && bp.x < -34f;
            if (!towardAwayGoal && !towardHomeGoal) return;
            if (bp.y > 2.5f) return;
            var gkTeam = towardAwayGoal ? _away : _home;
            if (gkTeam.Count == 0) return;
            var gk = gkTeam[0];
            if (gk == null || !gk.gameObject.activeInHierarchy) return;
            bool gkIsHome = towardHomeGoal;
            float reflex = gkIsHome ? 1f : DifficultyProfile.ForLevel(_difficulty).GoalkeeperReflexMultiplier;
            float reach = 1.55f * reflex + (_gkDiver == gk && Time.time < _gkDiveUntil ? 1.15f : 0f);
            float dist = Vector2.Distance(new Vector2(gk.position.x, gk.position.z), new Vector2(bp.x, bp.z));
            // Ball must be heading into the goal mouth area, not wide.
            float tToLine = Mathf.Abs((AttackSign(!gkIsHome) * HalfLength - bp.x) / Mathf.Max(1f, Mathf.Abs(bv.x)));
            float zAtLine = bp.z + bv.z * tToLine;
            if (Mathf.Abs(zAtLine) > GoalHalf + 1.2f) return;
            if (dist > reach) return;
            _gkSaveCd = Time.time + 1.6f;
            _lastTouch = gk; _lastTouchHome = gkIsHome;
            float speed = bv.magnitude;
            gk.GetComponent<PlayerAnimationController>()?.PlayDive();
            if (speed < 15.5f * reflex)
            {
                // Catch, hold, then distribute upfield.
                ShowBanner(Banner(gkIsHome ? "تصدى حارسنا!" : "الحارس أمسكها", gkIsHome ? "SAVED BY OUR GK!" : "GK CATCHES IT"), 1.6f);
                BeginRestart(RestartKind.GoalKick, gkIsHome, new Vector3(-AttackSign(gkIsHome) * 47.5f, 0.35f, 0f), 2.2f,
                    Banner(gkIsHome ? "تصدى! توزيع الحارس" : "الحارس يوزع الكرة", "GK DISTRIBUTION"));
            }
            else
            {
                // Parry wide/up — may go for a corner, laws handle it.
                Vector3 parry = new Vector3(-Mathf.Sign(bv.x) * 4f, 5.5f, Mathf.Sign(bp.z == 0 ? 1 : bp.z) * 11f);
                if (_ball.Body != null) _ball.Body.linearVelocity = parry;
                ShowBanner(Banner(gkIsHome ? "تصدى خرافي!" : "الحارس أبعدها!", gkIsHome ? "GREAT SAVE!" : "PARRIED BY THE GK!"), 1.6f);
            }
        }

        public bool TryHeader(Transform actor, bool shoot)
        {
            if (!_matchActive || State != MatchPhaseState.InPlay || actor == null || _ball == null) return false;
            Vector3 bp = _ball.transform.position;
            if (bp.y < 1.05f || bp.y > 2.75f) return false;
            float dist = Vector2.Distance(new Vector2(actor.position.x, actor.position.z), new Vector2(bp.x, bp.z));
            if (dist > 1.9f) return false;
            DoHeader(actor, shoot);
            return true;
        }

        private void DoHeader(Transform actor, bool shoot)
        {
            bool home = IsHome(actor);
            float sign = AttackSign(home);
            _headerCd[actor] = Time.time + 1.2f;
            _lastTouch = actor; _lastTouchHome = home;
            bool inAttackBox = actor.position.x * sign > HalfLength - 18f;
            bool inOwnBox = actor.position.x * sign < -(HalfLength - 18f);
            if (shoot || inAttackBox)
            {
                Vector3 target = new Vector3(sign * HalfLength, 1.1f, (_rng.NextDouble() < 0.5 ? -2.6f : 2.6f));
                KickBallTo(target, 15.5f, actor);
                _shots[home ? 0 : 1]++;
                ShowBanner(Banner(home ? "رأسية على المرمى!" : "رأسية خطيرة!", home ? "HEADER ON GOAL!" : "DANGEROUS HEADER!"), 1.4f);
            }
            else if (inOwnBox)
            {
                Vector3 target = actor.position + new Vector3(sign * 16f, 2.4f, Mathf.Sign(actor.position.z == 0 ? 1 : actor.position.z) * 10f);
                KickBallTo(target, 15f, actor);
                ShowBanner(Banner("إبعاد بالرأس", "HEADED CLEAR"), 1.1f);
            }
            else
            {
                Vector3 target = actor.position + new Vector3(sign * 9f, 1.2f, 0f);
                KickBallTo(target, 11f, actor);
            }
        }

        private void TryAutoHeaders(Vector3 bp, Vector3 bv)
        {
            if (bp.y < 1.1f || bp.y > 2.7f || bv.magnitude < 4f) return;
            var near = NearestPlayer(bp, null, 1.55f, excludeGk: true);
            if (near == null || near == _lastTouch) return;
            if (_headerCd.TryGetValue(near, out var cd) && Time.time < cd) return;
            bool isControlled = _input != null && _input.ActiveControlledActor == near;
            if (isControlled)
            {
                ShowPrompt(Banner("اضغط تسديد للرأسية!", "Press SHOOT to head it!"), 0.7f);
                return;
            }
            bool home = IsHome(near);
            float prob = home ? 0.55f : 0.30f + DifficultyProfile.ForLevel(_difficulty).InterceptionIQ * 0.45f;
            _headerCd[near] = Time.time + 0.8f; // one roll per opportunity window
            if (_rng.NextDouble() < prob) DoHeader(near, shoot: false);
        }

        // ============================================================
        // GOAL / HALF / FULL TIME / DECISIVE
        // ============================================================
        public void OnGoalScored(bool homeScored)
        {
            _concededHomeKickoff = !homeScored; // conceding team restarts at kickoff
            State = MatchPhaseState.GoalCelebration;
            _celebrationTimer = 3.2f;
            _offsideSet.Clear();
            ShowBanner(Banner(homeScored ? "جووول لنا!" : "هدف للخصم", homeScored ? "GOAL FOR US!" : "GOAL FOR THEM"), 3f);
            CheckDecisiveObjective(force: true);
        }

        public void OnHalfTime()
        {
            if (DecisiveMode) return;
            State = MatchPhaseState.HalfTime;
            _celebrationTimer = 3.6f;
            _concededHomeKickoff = false; // away kicks off second half
            foreach (var p in AllPlayers())
                if (p != null && _stamina.ContainsKey(p))
                    _stamina[p] = Mathf.Min(100f, _stamina[p] + 45f);
            // Auto-subs: two most tired outfielders per team get fresh legs.
            foreach (var team in new[] { _home, _away })
            {
                var tired = team.FindAll(p => p != null && p.gameObject.activeInHierarchy && !IsGoalkeeper(p));
                tired.Sort((a, b) => _stamina[a].CompareTo(_stamina[b]));
                for (int i = 0; i < Mathf.Min(2, tired.Count); i++) _stamina[tired[i]] = 100f;
            }
            _audio?.PlayWhistle();
            ShowBanner(Banner("نهاية الشوط الأول — تبديلات واستراحة", "HALF TIME — subs & rest"), 3.4f);
        }

        /// <returns>true if finish should be delayed (decisive result banner).</returns>
        public bool OnFullTime()
        {
            State = MatchPhaseState.FullTime;
            if (!DecisiveMode || _bootstrap == null) return false;
            int hg = _bootstrap.HomeGoals, ag = _bootstrap.AwayGoals;
            bool success = DecisiveSuccess(hg, ag);
            int stars = success ? (hg - ag >= 2 ? 3 : 2) : (hg == ag ? 1 : 0);
            ShowBanner((success
                    ? Banner($"نجحت في اللحظة الحاسمة! النتيجة {hg}-{ag}", $"DECISIVE MOMENT COMPLETE! {hg}-{ag}")
                    : Banner($"ضاعت اللحظة الحاسمة.. النتيجة {hg}-{ag}", $"DECISIVE MOMENT FAILED.. {hg}-{ag}"))
                + "\n" + new string('★', stars) + new string('☆', 3 - stars), 4.2f);
            Invoke(nameof(FinishDelayed), 4.2f);
            return true;
        }

        private void FinishDelayed()
        {
            _bootstrap?.FinishNow();
        }

        public bool DecisiveSuccess(int hg, int ag) =>
            _decisiveNeed == 0 ? hg > ag : _decisiveNeed == 1 ? hg >= ag : hg > ag;

        private void CheckDecisiveObjective(bool force = false)
        {
            if (!DecisiveMode || _bootstrap == null || _objectiveAnnounced) return;
            int hg = _bootstrap.HomeGoals, ag = _bootstrap.AwayGoals;
            bool met = _decisiveNeed == 1 ? hg >= ag && hg > _decisiveStartHome
                     : _decisiveNeed == 2 ? hg > ag
                     : false;
            if (met || force && DecisiveSuccess(hg, ag) && _decisiveNeed != 0)
            {
                _objectiveAnnounced = true;
                ShowBanner(Banner("تحقق الهدف! حافظ على النتيجة للنهاية", "OBJECTIVE MET — see it out!"), 2.6f);
            }
        }

        // ============================================================
        // OVERLAY UI (banner / prompt / stats / stamina)
        // ============================================================
        private void BuildOverlay()
        {
            if (_canvas != null) return;
            var go = new GameObject("Phase2Overlay");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 60;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var font = Resources.Load<Font>("ArabicFont") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _banner = MakeOverlayText(go.transform, font, 44, new Vector2(0.5f, 0.755f), new Vector2(1500f, 170f),
                new Color(0.95f, 0.72f, 0.08f));
            _prompt = MakeOverlayText(go.transform, font, 34, new Vector2(0.5f, 0.30f), new Vector2(1300f, 70f), Color.white);
            _stats = MakeOverlayText(go.transform, font, 23, new Vector2(0.5f, 0.888f), new Vector2(1600f, 76f),
                new Color(0.85f, 0.90f, 1f));
            // Controlled-player stamina bar, bottom-left above joystick.
            _stamBg = MakeOverlayImage(go.transform, new Vector2(0.115f, 0.335f), new Vector2(300f, 20f),
                new Color(0f, 0f, 0f, 0.45f));
            _stamFill = MakeOverlayImage(_stamBg.transform, new Vector2(0f, 0.5f), new Vector2(292f, 13f),
                new Color(0.15f, 0.85f, 0.40f));
            _stamFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            _stamFill.rectTransform.anchoredPosition = new Vector2(4f, 0f);
            _canvas.gameObject.SetActive(false);
        }

        private static Text MakeOverlayText(Transform parent, Font font, int size, Vector2 anchor, Vector2 dims, Color color)
        {
            var go = new GameObject("Txt", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = dims;
            var t = go.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.fontStyle = FontStyle.Bold;
            t.color = color; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        private static Image MakeOverlayImage(Transform parent, Vector2 anchor, Vector2 dims, Color color)
        {
            var go = new GameObject("Img", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = anchor;
            rt.sizeDelta = dims;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private string Banner(string ar, string en) => PlayerPrefs.GetString("fe_lang", "ar") == "en" ? en : ArabicShaper.Shape(ar);

        public void ShowBanner(string text, float seconds)
        {
            BuildOverlay();
            if (_canvas != null && _matchActive) _canvas.gameObject.SetActive(true);
            if (_banner != null) _banner.text = text;
            _bannerUntil = Time.unscaledTime + seconds;
        }

        public void ShowPrompt(string text, float seconds)
        {
            BuildOverlay();
            if (_prompt != null) _prompt.text = text;
            _promptUntil = Time.unscaledTime + seconds;
        }

        private void UpdateOverlay()
        {
            if (_banner != null && Time.unscaledTime > _bannerUntil && _banner.text.Length > 0) _banner.text = "";
            if (_prompt != null && Time.unscaledTime > _promptUntil && _prompt.text.Length > 0) _prompt.text = "";
            if (_stamFill != null && _input != null && _input.ActiveControlledActor != null &&
                _stamina.TryGetValue(_input.ActiveControlledActor, out var s))
            {
                _stamFill.rectTransform.sizeDelta = new Vector2(292f * (s / 100f), 13f);
                _stamFill.color = s > 55f ? new Color(0.15f, 0.85f, 0.40f)
                    : s > 32f ? new Color(0.95f, 0.72f, 0.08f) : new Color(0.90f, 0.25f, 0.22f);
            }
        }

        private void RefreshStats()
        {
            BuildOverlay();
            if (_stats == null) return;
            float total = _possession[0] + _possession[1];
            int poss = total > 1f ? Mathf.RoundToInt(_possession[0] / total * 100f) : 50;
            string line = Banner($"استحواذ {poss}%  •  تسديد {_shots[0]}-{_shots[1]}  •  أخطاء {_fouls[0]}-{_fouls[1]}  •  ركنيات {_corners[0]}-{_corners[1]}",
                                 $"POSS {poss}% • SHOTS {_shots[0]}-{_shots[1]} • FOULS {_fouls[0]}-{_fouls[1]} • CORNERS {_corners[0]}-{_corners[1]}");
            if (DecisiveMode && ObjectiveText.Length > 0 && Time.unscaledTime > _bannerUntil) line += "\n" + ObjectiveText;
            _stats.text = line;
        }

        // ============================================================
        // QA
        // ============================================================
        public static string QaSelfTest()
        {
            var fails = new List<string>();
            void Check(bool cond, string name) { if (!cond) fails.Add(name); }
            DecideGoalLine(true, true, out var k1, out var h1);
            Check(k1 == RestartKind.GoalKick && !h1, "home-last-touch-away-goal=goal-kick-away");
            DecideGoalLine(false, true, out var k2, out var h2);
            Check(k2 == RestartKind.Corner && h2, "away-last-touch-away-goal=corner-home");
            DecideGoalLine(false, false, out var k3, out var h3);
            Check(k3 == RestartKind.GoalKick && h3, "away-last-touch-home-goal=goal-kick-home");
            DecideGoalLine(true, false, out var k4, out var h4);
            Check(k4 == RestartKind.Corner && !h4, "home-last-touch-home-goal=corner-away");
            foreach (Formation f in Enum.GetValues(typeof(Formation)))
                Check(PitchFormationAndAI.GetBaseFormationAnchors(f).Length == 11, "formation-11-" + f);
            foreach (DifficultyLevel d in Enum.GetValues(typeof(DifficultyLevel)))
            {
                var p = DifficultyProfile.ForLevel(d);
                Check(p.PassAccuracy > 0f && p.ReactionTimeSeconds > 0f, "difficulty-" + d);
            }
            return fails.Count == 0 ? "QA_PHASE2_OK laws/formations/difficulty" : "QA_PHASE2_FAIL " + string.Join(",", fails);
        }

        public void QaShowDecisiveBanner()
        {
            _matchActive = true;
            BuildOverlay();
            if (_canvas != null)
            {
                _canvas.gameObject.SetActive(true);
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            }
            DecisiveMode = true;
            ObjectiveText = Banner("الدقيقة 78: متأخر 0-1 — سجّل التعادل!", "78' trailing 0-1 — score the equalizer!");
            ShowBanner(Banner("لحظة حاسمة!", "DECISIVE MOMENT!") + "\n" + ObjectiveText, 999f);
            ShowPrompt(Banner("اضغط عرضية أو تمرير لتنفيذ الركنية", "Press CROSS / PASS to take the corner"), 999f);
            _possession[0] = 58f; _possession[1] = 42f;
            _shots[0] = 7; _shots[1] = 4; _fouls[0] = 3; _fouls[1] = 5; _corners[0] = 4; _corners[1] = 2;
            RefreshStats();
        }

        public Canvas OverlayCanvas => _canvas;
    }
}
