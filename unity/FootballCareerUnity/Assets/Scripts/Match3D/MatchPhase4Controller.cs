using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace FootballCareer.Unity
{
    public enum StadiumLightingPreset { Day = 0, Dusk = 1, Night = 2 }

    /// <summary>
    /// PHASE 4 LOOK / SOUND / PERFORMANCE (v2.3): runtime-spawned like Phase 2/3
    /// so the baked scene is never edited. Adds on top of the existing match:
    ///  - Day / Dusk / Night stadium lighting presets (sun, ambient, fog, sky,
    ///    floodlight glow + spotlights, crowd tint) with smooth transitions.
    ///    Auto mode rotates per match (Day -> Dusk -> Night -> Dusk ...);
    ///    NotifyMatchStarted(week, season) rotates by career week instead, and
    ///    PlayerPrefs "fe_lighting_preset" (-1 auto, 0/1/2 fixed) overrides.
    ///  - Visible animated crowd: ~3,000 vertex-coloured spectator quads in
    ///    28 chunks over the north/end stands (the Upgrade crowd texture stays
    ///    underneath), bobbing in a travelling wave whose amplitude follows
    ///    crowd excitement. Visible chunk count scales with quality tier.
    ///  - Goal celebration: confetti bursts over the scoring goal + centre
    ///    circle (particle count by tier) and a camera-safe lower-third banner
    ///    (safe-area aware, raycast-off, never covers the controls).
    ///  - Dynamic crowd excitement: ball position/speed + late close-game
    ///    tension drive MatchAudioDirector.SetCrowdExcitement (crowd loop
    ///    volume/pitch) and the crowd wave amplitude.
    ///  - Performance guard: re-asserts the AndroidAutoQualityManager tier
    ///    profile (shadow distance/cascades, texture mipmap limit, particle
    ///    budget, AA) after the Upgrade pass, reacts to tier step-downs, and
    ///    halves crowd/confetti if FPS stays low even on the Low tier.
    ///    Optional FPS overlay (PlayerPrefs "fe_fps_overlay", default off).
    ///  - Ghost replay: ring buffer of ball + 22 player positions (10 Hz, 9 s);
    ///    after a goal the last ~4.5 s replay as translucent ghosts with a
    ///    REPLAY chip, finishing before kickoff play resumes.
    ///    PlayerPrefs "fe_replay_on" (default on), "fe_crowd_on" (default on).
    /// No paid content, no ads. Hooks are public so menus/settings can wire
    /// buttons later without touching this file.
    /// </summary>
    public class MatchPhase4Controller : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<MatchPhase4Controller>() == null)
                new GameObject("MatchPhase4").AddComponent<MatchPhase4Controller>();
        }

        public static MatchPhase4Controller Instance { get; private set; }
        public StadiumLightingPreset CurrentPreset { get; private set; } = StadiumLightingPreset.Day;
        public bool IsReplaying => _replayActive;
        public float Excitement => _excitementSmooth;
        public Canvas OverlayCanvas => _canvas;

        public const string PrefLighting = "fe_lighting_preset"; // -1 auto, 0 Day, 1 Dusk, 2 Night
        public const string PrefMatchCounter = "fe_match_counter";
        public const string PrefFpsOverlay = "fe_fps_overlay";
        public const string PrefReplayOn = "fe_replay_on";
        public const string PrefCrowdOn = "fe_crowd_on";

        private const float RecordInterval = 0.1f;
        private const int RecordCapacity = 90; // 9 seconds at 10 Hz
        private const int MaxPlayers = 22;

        // ---------------- pure helpers (QA-tested) ----------------
        /// <summary>Auto rotation: Day, Dusk, Night, Dusk, Day, ...</summary>
        public static StadiumLightingPreset PresetForMatchIndex(int index)
        {
            int i = ((index % 4) + 4) % 4;
            return i == 0 ? StadiumLightingPreset.Day
                 : i == 2 ? StadiumLightingPreset.Night
                 : StadiumLightingPreset.Dusk;
        }

        /// <summary>Career rotation: 14-week seasons, same Day/Dusk/Night/Dusk pattern.</summary>
        public static StadiumLightingPreset PresetForWeek(int week, int season)
        {
            int index = Mathf.Max(0, season - 1) * 14 + Mathf.Max(0, week - 1);
            return PresetForMatchIndex(index);
        }

        /// <summary>Crowd excitement 0..1 from ball danger + speed + late tension.</summary>
        public static float ExcitementForBall(float ballX, float ballSpeed, bool lateCloseGame)
        {
            float attack = Mathf.Clamp01((Mathf.Abs(ballX) - 16f) / 36.5f);
            float speed = Mathf.Clamp01(ballSpeed / 20f);
            return Mathf.Clamp01(0.16f + 0.58f * attack + 0.22f * speed + (lateCloseGame ? 0.14f : 0f));
        }

        public static int ReplayFrameCount(float seconds) =>
            Mathf.Clamp(Mathf.CeilToInt(seconds / RecordInterval) + 1, 2, RecordCapacity);

        private struct LightingValues
        {
            public Color SunColor; public float SunIntensity; public Vector3 SunEuler;
            public Color Ambient; public Color Fog; public float FogStart; public float FogEnd;
            public Color Sky; public float FloodGlowAlpha; public float SpotIntensity;
            public Color CrowdTint;
        }

        private static LightingValues ValuesFor(StadiumLightingPreset preset)
        {
            switch (preset)
            {
                case StadiumLightingPreset.Dusk:
                    return new LightingValues
                    {
                        SunColor = new Color(1f, 0.62f, 0.38f), SunIntensity = 0.85f,
                        SunEuler = new Vector3(18f, -55f, 0f),
                        Ambient = new Color(0.38f, 0.30f, 0.38f),
                        Fog = new Color(0.30f, 0.20f, 0.34f), FogStart = 150f, FogEnd = 420f,
                        Sky = new Color(0.32f, 0.20f, 0.38f),
                        FloodGlowAlpha = 0.55f, SpotIntensity = 1.1f,
                        CrowdTint = new Color(1f, 0.88f, 0.80f)
                    };
                case StadiumLightingPreset.Night:
                    return new LightingValues
                    {
                        SunColor = new Color(0.55f, 0.65f, 0.95f), SunIntensity = 0.28f,
                        SunEuler = new Vector3(42f, 35f, 0f),
                        Ambient = new Color(0.30f, 0.36f, 0.50f),
                        Fog = new Color(0.04f, 0.07f, 0.16f), FogStart = 140f, FogEnd = 400f,
                        Sky = new Color(0.02f, 0.04f, 0.10f),
                        FloodGlowAlpha = 0.92f, SpotIntensity = 2.0f,
                        CrowdTint = new Color(0.78f, 0.84f, 1f)
                    };
                default: // Day
                    return new LightingValues
                    {
                        SunColor = new Color(1f, 0.98f, 0.92f), SunIntensity = 1.15f,
                        SunEuler = new Vector3(52f, -32f, 0f),
                        Ambient = new Color(0.46f, 0.52f, 0.60f),
                        Fog = new Color(0.55f, 0.68f, 0.85f), FogStart = 180f, FogEnd = 480f,
                        Sky = new Color(0.36f, 0.58f, 0.88f),
                        FloodGlowAlpha = 0.10f, SpotIntensity = 0f,
                        CrowdTint = Color.white
                    };
            }
        }

        private static LightingValues LerpValues(LightingValues a, LightingValues b, float t)
        {
            return new LightingValues
            {
                SunColor = Color.Lerp(a.SunColor, b.SunColor, t),
                SunIntensity = Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                SunEuler = Quaternion.Slerp(Quaternion.Euler(a.SunEuler), Quaternion.Euler(b.SunEuler), t).eulerAngles,
                Ambient = Color.Lerp(a.Ambient, b.Ambient, t),
                Fog = Color.Lerp(a.Fog, b.Fog, t),
                FogStart = Mathf.Lerp(a.FogStart, b.FogStart, t),
                FogEnd = Mathf.Lerp(a.FogEnd, b.FogEnd, t),
                Sky = Color.Lerp(a.Sky, b.Sky, t),
                FloodGlowAlpha = Mathf.Lerp(a.FloodGlowAlpha, b.FloodGlowAlpha, t),
                SpotIntensity = Mathf.Lerp(a.SpotIntensity, b.SpotIntensity, t),
                CrowdTint = Color.Lerp(a.CrowdTint, b.CrowdTint, t)
            };
        }

        // ---------------- state ----------------
        private bool _built;
        private MatchBootstrap _bootstrap;
        private MatchAudioDirector _audio;
        private Transform _ball;
        private Rigidbody _ballBody;
        private readonly List<Transform> _players = new List<Transform>();

        private Light _sun;
        private readonly List<Light> _spots = new List<Light>();
        private Material _glowMat;
        private Material _crowdMat;
        private LightingValues _currentValues;
        private Coroutine _lightingRoutine;
        private bool _explicitStartPending;

        private class CrowdChunk { public Transform T; public float Phase; }
        private readonly List<CrowdChunk> _crowdChunks = new List<CrowdChunk>();
        private float _crowdJump;

        private readonly List<ParticleSystem> _confetti = new List<ParticleSystem>();

        // overlay UI
        private Canvas _canvas;
        private RectTransform _bannerRoot;
        private CanvasGroup _bannerGroup;
        private Text _bannerTitle, _bannerSub, _replayChipText, _fpsText;
        private GameObject _replayChip;
        private float _bannerUntil, _bannerShownAt;

        // match polling / excitement
        private MatchPhaseState _prevState = MatchPhaseState.PreMatch;
        private int _lastHomeGoals, _lastAwayGoals;
        private bool _goalsSynced;
        private float _pollTimer, _excitementTimer, _excitementSmooth = 0.15f;

        // performance guard
        private QualityTier _appliedTier = QualityTier.Medium;
        private bool _tierApplied;
        private bool _perfDegraded;
        private float _fpsAccumTime; private int _fpsAccumFrames; private float _fpsShown;

        // ghost replay
        private class Frame
        {
            public Vector3 Ball;
            public readonly Vector3[] Players = new Vector3[MaxPlayers];
            public readonly float[] Yaw = new float[MaxPlayers];
            public int PlayerCount;
        }
        private readonly Frame[] _ring = new Frame[RecordCapacity];
        private readonly Frame[] _replay = new Frame[RecordCapacity];
        private int _ringHead, _ringCount;
        private float _recordTimer;
        private bool _replayActive;
        private int _replayCount;
        private float _replayTime, _replaySpeed = 1.5f, _replayDelay;
        private readonly List<GameObject> _ghosts = new List<GameObject>();
        private GameObject _ballGhost;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsureBuilt();
        }

        private void Start()
        {
            EnsureRefs();
            ApplyPerformanceProfile(CurrentTier());
            if (AndroidAutoQualityManager.Instance != null)
                AndroidAutoQualityManager.Instance.TierChanged += OnTierChanged;
            // MatchUpgradeController.Start may run after ours and overwrite
            // lighting/quality; re-assert once everything has settled.
            StartCoroutine(ReassertAfterUpgrade());
        }

        private void OnDestroy()
        {
            if (AndroidAutoQualityManager.Instance != null)
                AndroidAutoQualityManager.Instance.TierChanged -= OnTierChanged;
            if (Instance == this) Instance = null;
        }

        private IEnumerator ReassertAfterUpgrade()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            EnsureRefs();
            ApplyLighting(CurrentPreset, instant: true);
            ApplyPerformanceProfile(CurrentTier());
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;
            for (int i = 0; i < RecordCapacity; i++) { _ring[i] = new Frame(); _replay[i] = new Frame(); }
            BuildOverlay();
            BuildCrowd();
            BuildConfetti();
            BuildFloodlightSpots();
            int pref = PlayerPrefs.GetInt(PrefLighting, -1);
            CurrentPreset = pref >= 0 && pref <= 2
                ? (StadiumLightingPreset)pref
                : PresetForMatchIndex(PlayerPrefs.GetInt(PrefMatchCounter, 0));
            _currentValues = ValuesFor(CurrentPreset);
            ApplyLighting(CurrentPreset, instant: true);
            ApplyCrowdDensity(CurrentTier());
            SetFpsOverlay(PlayerPrefs.GetInt(PrefFpsOverlay, 0) == 1, persist: false);
        }

        private void EnsureRefs()
        {
            if (_bootstrap == null) _bootstrap = FindFirstObjectByType<MatchBootstrap>();
            if (_audio == null) _audio = FindFirstObjectByType<MatchAudioDirector>();
            if (_ball == null)
            {
                var b = GameObject.Find("Ball");
                if (b != null) { _ball = b.transform; _ballBody = b.GetComponent<Rigidbody>(); }
            }
            if (_players.Count < MaxPlayers)
            {
                _players.Clear();
                CollectTeam("HomeTeam");
                CollectTeam("AwayTeam");
            }
            if (_sun == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional) { _sun = l; break; }
            }
        }

        private void CollectTeam(string name)
        {
            var team = GameObject.Find(name);
            if (team == null) return;
            for (int i = 0; i < team.transform.childCount && _players.Count < MaxPlayers; i++)
                _players.Add(team.transform.GetChild(i));
        }

        private static QualityTier CurrentTier() =>
            AndroidAutoQualityManager.Instance != null
                ? AndroidAutoQualityManager.Instance.CurrentTier
                : QualityTier.Medium;

        // ============================================================
        // PUBLIC HOOKS (menus / settings / future wiring)
        // ============================================================
        /// <summary>Call when a career match starts so lighting rotates by week.</summary>
        public void NotifyMatchStarted(int week, int season)
        {
            EnsureBuilt();
            _explicitStartPending = true;
            PlayerPrefs.SetInt(PrefMatchCounter, Mathf.Max(0, season - 1) * 14 + Mathf.Max(0, week));
            PlayerPrefs.Save();
            if (PlayerPrefs.GetInt(PrefLighting, -1) < 0)
                ApplyLighting(PresetForWeek(week, season), instant: false);
            OnMatchStartedCommon();
        }

        /// <summary>Fix a preset (settings override). Persists until SetLightingAuto.</summary>
        public void SetLightingPreset(StadiumLightingPreset preset)
        {
            EnsureBuilt();
            PlayerPrefs.SetInt(PrefLighting, (int)preset);
            PlayerPrefs.Save();
            ApplyLighting(preset, instant: false);
        }

        public void SetLightingAuto()
        {
            EnsureBuilt();
            PlayerPrefs.SetInt(PrefLighting, -1);
            PlayerPrefs.Save();
            ApplyLighting(PresetForMatchIndex(PlayerPrefs.GetInt(PrefMatchCounter, 0)), instant: false);
        }

        public StadiumLightingPreset CycleLightingPreset()
        {
            var next = (StadiumLightingPreset)(((int)CurrentPreset + 1) % 3);
            SetLightingPreset(next);
            return next;
        }

        public void SetFpsOverlay(bool on, bool persist = true)
        {
            EnsureBuilt();
            if (persist) { PlayerPrefs.SetInt(PrefFpsOverlay, on ? 1 : 0); PlayerPrefs.Save(); }
            if (_fpsText != null) _fpsText.gameObject.SetActive(on);
        }

        public bool FpsOverlayOn => _fpsText != null && _fpsText.gameObject.activeSelf;

        /// <summary>Full goal celebration: confetti + banner + crowd jump + ghost replay.</summary>
        public void OnGoalCelebration(bool homeScored)
        {
            EnsureBuilt();
            EnsureRefs();
            _crowdJump = 1f;
            _excitementSmooth = 1f;
            if (_audio != null) _audio.AddExcitement(1f);
            BurstConfetti(homeScored ? 52.5f : -52.5f);
            int hg = _bootstrap != null ? _bootstrap.HomeGoals : 0;
            int ag = _bootstrap != null ? _bootstrap.AwayGoals : 0;
            string team = _bootstrap != null
                ? (homeScored ? _bootstrap.HomeLabel : _bootstrap.AwayLabel)
                : (homeScored ? "HOME" : "AWAY");
            ShowCelebrationBanner(homeScored, team, hg, ag);
            if (PlayerPrefs.GetInt(PrefReplayOn, 1) == 1)
                PlayGhostReplay(seconds: 4.5f, speed: 1.5f, delay: 0.5f);
        }

        public void ShowCelebrationBanner(bool homeScored, string teamLabel, int homeGoals, int awayGoals)
        {
            string ar = homeScored ? "جووول!" : "هدف للخصم";
            string en = homeScored ? "GOAL!" : "GOAL CONCEDED";
            ShowBanner(ar, en, $"{teamLabel}   {homeGoals} - {awayGoals}", 3.0f);
        }

        /// <summary>Camera-safe lower-third banner (never blocks input).</summary>
        public void ShowBanner(string arabic, string english, string subtitle, float seconds)
        {
            EnsureBuilt();
            if (_bannerTitle != null)
                _bannerTitle.text = ArabicShaper.Shape(arabic) + "  •  " + english;
            if (_bannerSub != null) _bannerSub.text = subtitle ?? "";
            _bannerShownAt = Time.unscaledTime;
            _bannerUntil = Time.unscaledTime + Mathf.Max(0.5f, seconds);
            if (_bannerRoot != null) _bannerRoot.gameObject.SetActive(true);
        }

        // ============================================================
        // LIGHTING
        // ============================================================
        public void ApplyLighting(StadiumLightingPreset preset, bool instant)
        {
            EnsureBuilt();
            EnsureRefs();
            CurrentPreset = preset;
            var target = ValuesFor(preset);
            if (_lightingRoutine != null) { StopCoroutine(_lightingRoutine); _lightingRoutine = null; }
            if (instant || !Application.isPlaying)
            {
                _currentValues = target;
                ApplyValues(target);
                return;
            }
            _lightingRoutine = StartCoroutine(TransitionLighting(target, 1.2f));
        }

        private IEnumerator TransitionLighting(LightingValues target, float seconds)
        {
            var from = _currentValues;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / Mathf.Max(0.1f, seconds);
                _currentValues = LerpValues(from, target, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t)));
                ApplyValues(_currentValues);
                yield return null;
            }
            _currentValues = target;
            ApplyValues(target);
            _lightingRoutine = null;
        }

        private void ApplyValues(LightingValues v)
        {
            EnsureRefs();
            if (_sun != null)
            {
                _sun.color = v.SunColor;
                _sun.intensity = v.SunIntensity;
                _sun.transform.rotation = Quaternion.Euler(v.SunEuler);
                _sun.shadows = CurrentTier() == QualityTier.Low ? LightShadows.None : LightShadows.Soft;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = v.Ambient;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = v.Fog;
            RenderSettings.fogStartDistance = v.FogStart;
            RenderSettings.fogEndDistance = v.FogEnd;
            var cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = v.Sky;
            }
            // Floodlight glow quads created by MatchUpgradeController.
            if (_glowMat == null)
            {
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r.gameObject.name != "FloodlightGlow") continue;
                    if (_glowMat == null) _glowMat = new Material(r.sharedMaterial);
                    r.sharedMaterial = _glowMat;
                }
            }
            if (_glowMat != null)
                _glowMat.color = new Color(1f, 0.98f, 0.88f, v.FloodGlowAlpha);
            bool spotsOn = AndroidAutoQualityManager.ProfileFor(CurrentTier()).FloodlightSpots
                           && v.SpotIntensity > 0.01f;
            foreach (var s in _spots)
            {
                if (s == null) continue;
                s.enabled = spotsOn;
                s.intensity = v.SpotIntensity;
            }
            if (_crowdMat != null) _crowdMat.color = v.CrowdTint;
        }

        private void BuildFloodlightSpots()
        {
            // Two cross-aimed spots (not four) keep Medium-tier pixel-light cost sane.
            foreach (float sx in new[] { -1f, 1f })
            {
                var go = new GameObject("Phase4FloodSpot");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(sx * 62f, 32f, -44f);
                go.transform.LookAt(new Vector3(-sx * 16f, 0f, 4f));
                var spot = go.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.97f, 0.90f);
                spot.range = 190f;
                spot.spotAngle = 58f;
                spot.shadows = LightShadows.None;
                spot.intensity = 0f;
                spot.enabled = false;
                _spots.Add(spot);
            }
        }

        // ============================================================
        // ANIMATED CROWD (chunked spectator quads, wave by excitement)
        // ============================================================
        private void BuildCrowd()
        {
            var root = new GameObject("Phase4Crowd");
            root.transform.SetParent(transform, false);
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _crowdMat = new Material(shader) { color = Color.white };
            var rng = new System.Random(424242);
            // v2.6 muted crowd clothing (was confetti-bright rectangles).
            var palette = new[]
            {
                new Color(0.55f, 0.48f, 0.42f), new Color(0.45f, 0.16f, 0.16f),
                new Color(0.16f, 0.22f, 0.45f), new Color(0.55f, 0.50f, 0.30f),
                new Color(0.62f, 0.62f, 0.65f), new Color(0.18f, 0.35f, 0.26f),
                new Color(0.20f, 0.18f, 0.28f), new Color(0.50f, 0.32f, 0.20f),
                new Color(0.45f, 0.38f, 0.22f), new Color(0.35f, 0.22f, 0.32f)
            };

            // North stand (behind the far touchline, facing the broadcast camera).
            for (int c = 0; c < 16; c++)
            {
                float centerX = -75f + c * 10f;
                var people = new List<(Vector3 pos, float yaw)>();
                for (int row = 0; row < 9; row++)
                for (int col = 0; col < 10; col++)
                    people.Add((new Vector3(centerX - 4.5f + col * 1.0f,
                                            6.5f + row * 1.55f,
                                            36.5f + row * 1.2f), 180f));
                AddCrowdChunk(root.transform, people, palette, rng, centerX * 0.08f);
            }
            // End stands behind both goals.
            foreach (float side in new[] { -1f, 1f })
            for (int c = 0; c < 6; c++)
            {
                float centerZ = -46.7f + c * 18.7f;
                var people = new List<(Vector3 pos, float yaw)>();
                for (int row = 0; row < 8; row++)
                for (int col = 0; col < 16; col++)
                    people.Add((new Vector3(side * (52f + row * 1.2f),
                                            6f + row * 1.55f,
                                            centerZ - 7.9f + col * 1.05f),
                                side < 0f ? 90f : -90f));
                AddCrowdChunk(root.transform, people, palette, rng, centerZ * 0.08f + side);
            }

            // Interleave order so showing only the first N chunks (Low/Medium)
            // still spreads spectators across every stand.
            var ordered = new List<CrowdChunk>(_crowdChunks.Count);
            int n = _crowdChunks.Count;
            for (int i = 0; i < n; i++) ordered.Add(_crowdChunks[(i * 11) % n]);
            _crowdChunks.Clear();
            _crowdChunks.AddRange(ordered);
        }

        private void AddCrowdChunk(Transform parent, List<(Vector3 pos, float yaw)> people,
                                   Color[] palette, System.Random rng, float phase)
        {
            int count = people.Count;
            var verts = new Vector3[count * 4];
            var colors = new Color[count * 4];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                var (pos, yaw) = people[i];
                float w = 0.21f; // half width
                float h = 0.95f + (float)rng.NextDouble() * 0.22f;
                var right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                int v = i * 4;
                verts[v]     = pos - right * w;
                verts[v + 1] = pos + right * w;
                verts[v + 2] = pos - right * w + Vector3.up * h;
                verts[v + 3] = pos + right * w + Vector3.up * h;
                var body = palette[rng.Next(palette.Length)];
                var head = new Color(0.92f, 0.76f, 0.62f);
                colors[v] = body; colors[v + 1] = body;
                colors[v + 2] = Color.Lerp(body, head, 0.55f);
                colors[v + 3] = Color.Lerp(body, head, 0.55f);
                int t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1;
                tris[t + 3] = v + 1; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
            }
            var mesh = new Mesh { name = "CrowdChunk" };
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            var b = mesh.bounds;
            b.Expand(2f); // bobbing headroom so chunks never frustum-pop
            mesh.bounds = b;

            var go = new GameObject("CrowdChunk");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = _crowdMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            _crowdChunks.Add(new CrowdChunk { T = go.transform, Phase = phase });
        }

        public void ApplyCrowdDensity(QualityTier tier)
        {
            int visible = AndroidAutoQualityManager.ProfileFor(tier).CrowdChunks;
            if (_perfDegraded) visible = Mathf.Max(2, visible / 2);
            if (PlayerPrefs.GetInt(PrefCrowdOn, 1) != 1) visible = 0;
            for (int i = 0; i < _crowdChunks.Count; i++)
                if (_crowdChunks[i].T != null)
                    _crowdChunks[i].T.gameObject.SetActive(i < visible);
        }

        private void UpdateCrowdWave()
        {
            _crowdJump = Mathf.MoveTowards(_crowdJump, 0f, Time.unscaledDeltaTime * 0.35f);
            float amp = 0.05f + 0.26f * _excitementSmooth + 0.50f * _crowdJump;
            float speed = 2.0f + 3.2f * _excitementSmooth + 3f * _crowdJump;
            float t = Time.unscaledTime;
            foreach (var chunk in _crowdChunks)
            {
                if (chunk.T == null || !chunk.T.gameObject.activeSelf) continue;
                float y = Mathf.Abs(Mathf.Sin(t * speed + chunk.Phase)) * amp;
                chunk.T.localPosition = new Vector3(0f, y, 0f);
            }
        }

        // ============================================================
        // CONFETTI
        // ============================================================
        private void BuildConfetti()
        {
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            foreach (float x in new[] { -52.5f, 0f, 52.5f })
            {
                var go = new GameObject("Phase4Confetti");
                go.transform.SetParent(transform, false);
                go.transform.position = new Vector3(x, x == 0f ? 7f : 5f, 0f);
                go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // cone axis up
                var ps = go.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.loop = true;               // rate 0; bursts via Emit()
                main.playOnAwake = false;
                main.duration = 1f;
                main.maxParticles = 600;
                main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.283f);
                main.gravityModifier = 0.45f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission;
                emission.rateOverTime = 0f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 30f;
                shape.radius = x == 0f ? 9f : 5f;
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-5f, 5f);
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
                col.color = new ParticleSystem.MinMaxGradient(grad);
                var rend = ps.GetComponent<ParticleSystemRenderer>();
                rend.material = mat;
                rend.renderMode = ParticleSystemRenderMode.Billboard;
                rend.shadowCastingMode = ShadowCastingMode.Off;
                rend.receiveShadows = false;
                _confetti.Add(ps);
            }
        }

        public void BurstConfetti(float goalX)
        {
            EnsureBuilt();
            int budget = AndroidAutoQualityManager.ProfileFor(CurrentTier()).ConfettiParticles;
            if (_perfDegraded) budget /= 2;
            var colors = new[]
            {
                new Color(0.95f, 0.72f, 0.08f), new Color(0.85f, 0.12f, 0.16f),
                new Color(0.15f, 0.35f, 0.90f), Color.white, new Color(0.12f, 0.70f, 0.35f)
            };
            foreach (var ps in _confetti)
            {
                if (ps == null) continue;
                bool isGoalEmitter = Mathf.Abs(ps.transform.position.x - goalX) < 1f;
                bool isCentre = Mathf.Abs(ps.transform.position.x) < 1f;
                if (!isGoalEmitter && !isCentre) continue;
                int count = isGoalEmitter ? budget : budget / 2;
                ps.Play();
                for (int i = 0; i < colors.Length; i++)
                {
                    var ep = new ParticleSystem.EmitParams { startColor = colors[i] };
                    ps.Emit(ep, Mathf.Max(1, count / colors.Length));
                }
            }
        }

        // ============================================================
        // PERFORMANCE GUARD
        // ============================================================
        private void OnTierChanged(QualityTier tier) => ApplyPerformanceProfile(tier);

        /// <summary>Re-assert tier rendering limits + Phase 4 density for a tier.</summary>
        public void ApplyPerformanceProfile(QualityTier tier)
        {
            EnsureBuilt();
            _appliedTier = tier;
            _tierApplied = true;
            var p = AndroidAutoQualityManager.ProfileFor(tier);
            QualitySettings.shadowDistance = p.ShadowDistance;
            QualitySettings.shadowCascades = p.ShadowCascades;
            QualitySettings.globalTextureMipmapLimit = p.TextureMipmapLimit;
            QualitySettings.particleRaycastBudget = p.ParticleRaycastBudget;
            QualitySettings.antiAliasing = tier == QualityTier.High ? 2 : 0;
            QualitySettings.anisotropicFiltering = tier == QualityTier.Low
                ? AnisotropicFiltering.Disable
                : tier == QualityTier.Medium ? AnisotropicFiltering.Enable
                : AnisotropicFiltering.ForceEnable;
            foreach (var ps in _confetti)
                if (ps != null)
                {
                    var main = ps.main;
                    main.maxParticles = Mathf.Max(120, p.ConfettiParticles);
                }
            ApplyCrowdDensity(tier);
            ApplyValues(_currentValues); // spotlights/shadows follow the tier
        }

        private void UpdatePerformanceGuard()
        {
            if (!Application.isPlaying) return;
            _fpsAccumTime += Time.unscaledDeltaTime;
            _fpsAccumFrames++;
            if (_fpsAccumTime < 2f) return;
            float fps = _fpsAccumFrames / _fpsAccumTime;
            _fpsShown = fps;
            _fpsAccumTime = 0f;
            _fpsAccumFrames = 0;
            // Thermal guard already steps the tier down; this is the last
            // resort when even Low cannot hold ~24 FPS (old/hot devices).
            if (!_perfDegraded && fps < 23f)
            {
                _perfDegraded = true;
                ApplyCrowdDensity(_appliedTier);
                Debug.LogWarning($"[FE Phase4] perf guard: crowd/confetti halved (avg FPS {fps:F1}).");
            }
            else if (_perfDegraded && fps > 40f)
            {
                _perfDegraded = false;
                ApplyCrowdDensity(_appliedTier);
                Debug.Log($"[FE Phase4] perf guard released (avg FPS {fps:F1}).");
            }
            if (_fpsText != null && _fpsText.gameObject.activeSelf)
                _fpsText.text = $"{_fpsShown:0} FPS • {_appliedTier} • {CurrentPreset}" +
                                (_perfDegraded ? " • ECO" : "");
        }

        // ============================================================
        // GHOST REPLAY
        // ============================================================
        private void RecordFrame()
        {
            EnsureRefs();
            if (_ball == null || _players.Count == 0) return;
            var f = _ring[_ringHead];
            f.Ball = _ball.position;
            f.PlayerCount = Mathf.Min(MaxPlayers, _players.Count);
            for (int i = 0; i < f.PlayerCount; i++)
            {
                var p = _players[i];
                f.Players[i] = p != null ? p.position : Vector3.zero;
                f.Yaw[i] = p != null ? p.eulerAngles.y : 0f;
            }
            _ringHead = (_ringHead + 1) % RecordCapacity;
            _ringCount = Mathf.Min(RecordCapacity, _ringCount + 1);
        }

        /// <summary>Replay the last seconds as translucent ghosts (ball + players).</summary>
        public void PlayGhostReplay(float seconds = 4.5f, float speed = 1.5f, float delay = 0f)
        {
            EnsureBuilt();
            int want = Mathf.Min(ReplayFrameCount(seconds), _ringCount);
            if (want < 2) return;
            int start = (_ringHead - want + RecordCapacity * 2) % RecordCapacity;
            for (int i = 0; i < want; i++)
            {
                var src = _ring[(start + i) % RecordCapacity];
                var dst = _replay[i];
                dst.Ball = src.Ball;
                dst.PlayerCount = src.PlayerCount;
                Array.Copy(src.Players, dst.Players, MaxPlayers);
                Array.Copy(src.Yaw, dst.Yaw, MaxPlayers);
            }
            _replayCount = want;
            _replaySpeed = Mathf.Max(0.1f, speed);
            _replayTime = 0f;
            _replayDelay = Mathf.Max(0f, delay);
            _replayActive = true;
            EnsureGhosts();
            SetGhostsVisible(true);
            if (_replayChip != null) _replayChip.SetActive(true);
        }

        public void StopGhostReplay()
        {
            _replayActive = false;
            SetGhostsVisible(false);
            if (_replayChip != null) _replayChip.SetActive(false);
        }

        private void EnsureGhosts()
        {
            if (_ghosts.Count == MaxPlayers && _ballGhost != null) return;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            var homeMat = new Material(shader) { color = new Color(1f, 0.28f, 0.28f, 0.38f) };
            var awayMat = new Material(shader) { color = new Color(0.30f, 0.52f, 1f, 0.38f) };
            var ballMat = new Material(shader) { color = new Color(1f, 0.80f, 0.15f, 0.85f) };
            var root = new GameObject("Phase4Ghosts");
            root.transform.SetParent(transform, false);
            for (int i = 0; i < MaxPlayers; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                g.name = "Ghost" + i;
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root.transform, false);
                g.transform.localScale = new Vector3(0.55f, 0.9f, 0.55f);
                var r = g.GetComponent<Renderer>();
                r.sharedMaterial = i < 11 ? homeMat : awayMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                g.SetActive(false);
                _ghosts.Add(g);
            }
            _ballGhost = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _ballGhost.name = "GhostBall";
            Destroy(_ballGhost.GetComponent<Collider>());
            _ballGhost.transform.SetParent(root.transform, false);
            _ballGhost.transform.localScale = Vector3.one * 0.45f;
            var br = _ballGhost.GetComponent<Renderer>();
            br.sharedMaterial = ballMat;
            br.shadowCastingMode = ShadowCastingMode.Off;
            br.receiveShadows = false;
            _ballGhost.SetActive(false);
        }

        private void SetGhostsVisible(bool visible)
        {
            int ghostBudget = AndroidAutoQualityManager.ProfileFor(CurrentTier()).GhostPlayers;
            for (int i = 0; i < _ghosts.Count; i++)
                if (_ghosts[i] != null)
                    _ghosts[i].SetActive(visible && (ghostBudget >= MaxPlayers || i % 2 == 0));
            if (_ballGhost != null) _ballGhost.SetActive(visible);
        }

        private void UpdateGhostReplay()
        {
            if (!_replayActive) return;
            if (_replayDelay > 0f)
            {
                _replayDelay -= Time.unscaledDeltaTime;
                SetGhostsVisible(false);
                if (_replayChip != null) _replayChip.SetActive(false);
                return;
            }
            SetGhostsVisible(true);
            if (_replayChip != null) _replayChip.SetActive(true);
            _replayTime += Time.unscaledDeltaTime;
            float framePos = _replayTime * _replaySpeed / RecordInterval;
            if (framePos >= _replayCount - 1) { StopGhostReplay(); return; }
            int idx = Mathf.FloorToInt(framePos);
            float frac = framePos - idx;
            var a = _replay[idx];
            var b = _replay[idx + 1];
            if (_ballGhost != null)
                _ballGhost.transform.position = Vector3.Lerp(a.Ball, b.Ball, frac);
            int count = Mathf.Min(a.PlayerCount, _ghosts.Count);
            for (int i = 0; i < count; i++)
            {
                if (_ghosts[i] == null || !_ghosts[i].activeSelf) continue;
                var pos = Vector3.Lerp(a.Players[i], b.Players[i], frac);
                _ghosts[i].transform.position = pos + Vector3.up * 0.9f;
                _ghosts[i].transform.rotation =
                    Quaternion.Euler(0f, Mathf.LerpAngle(a.Yaw[i], b.Yaw[i], frac), 0f);
            }
        }

        // ============================================================
        // OVERLAY UI (banner / replay chip / FPS) — camera-safe
        // ============================================================
        private void BuildOverlay()
        {
            if (_canvas != null) return;
            var go = new GameObject("Phase4Overlay");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 70; // above Phase 2 overlay (60)
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var font = Resources.Load<Font>("ArabicFont")
                       ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Lower-third celebration ribbon: centre-bottom, clear of the
            // joystick/buttons in the corners and of the Phase 2 banner.
            var ribbon = new GameObject("CelebrationRibbon", typeof(RectTransform));
            ribbon.transform.SetParent(go.transform, false);
            _bannerRoot = ribbon.GetComponent<RectTransform>();
            _bannerRoot.anchorMin = _bannerRoot.anchorMax = new Vector2(0.5f, 0.145f);
            _bannerRoot.sizeDelta = new Vector2(980f, 118f);
            _bannerGroup = ribbon.AddComponent<CanvasGroup>();
            _bannerGroup.blocksRaycasts = false;
            _bannerGroup.interactable = false;
            var bg = ribbon.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.05f, 0.14f, 0.85f);
            bg.raycastTarget = false;
            var stripe = MakeImage(ribbon.transform, new Vector2(0.5f, 1f),
                new Vector2(980f, 6f), new Color(0.95f, 0.72f, 0.08f));
            stripe.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            _bannerTitle = MakeText(ribbon.transform, font, 48, new Vector2(0.5f, 0.62f),
                new Vector2(940f, 62f), new Color(0.95f, 0.72f, 0.08f));
            _bannerSub = MakeText(ribbon.transform, font, 32, new Vector2(0.5f, 0.24f),
                new Vector2(940f, 44f), Color.white);
            ribbon.SetActive(false);

            // Replay chip, top-centre.
            _replayChip = new GameObject("ReplayChip", typeof(RectTransform));
            _replayChip.transform.SetParent(go.transform, false);
            var chipRt = _replayChip.GetComponent<RectTransform>();
            chipRt.anchorMin = chipRt.anchorMax = new Vector2(0.5f, 0.955f);
            chipRt.sizeDelta = new Vector2(360f, 52f);
            var chipBg = _replayChip.AddComponent<Image>();
            chipBg.color = new Color(0.02f, 0.05f, 0.14f, 0.80f);
            chipBg.raycastTarget = false;
            _replayChipText = MakeText(_replayChip.transform, font, 30, new Vector2(0.5f, 0.5f),
                new Vector2(340f, 46f), new Color(0.95f, 0.72f, 0.08f));
            _replayChipText.text = ArabicShaper.Shape("إعادة") + "  •  REPLAY";
            _replayChip.SetActive(false);

            // FPS overlay, top-left inside the safe area, off by default.
            _fpsText = MakeText(go.transform, font, 26, new Vector2(0f, 1f),
                new Vector2(460f, 40f), new Color(0.55f, 1f, 0.65f));
            _fpsText.alignment = TextAnchor.UpperLeft;
            var fpsRt = _fpsText.rectTransform;
            fpsRt.pivot = new Vector2(0f, 1f);
            float insetX = Screen.width > 0 ? Screen.safeArea.xMin / Screen.width * 1920f : 0f;
            float insetY = Screen.height > 0
                ? (Screen.height - Screen.safeArea.yMax) / Screen.height * 1080f : 0f;
            fpsRt.anchoredPosition = new Vector2(18f + insetX, -14f - insetY);
            _fpsText.gameObject.SetActive(false);
        }

        private static Text MakeText(Transform parent, Font font, int size, Vector2 anchor,
                                     Vector2 dims, Color color)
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

        private static Image MakeImage(Transform parent, Vector2 anchor, Vector2 dims, Color color)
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

        private void UpdateBanner()
        {
            if (_bannerRoot == null || !_bannerRoot.gameObject.activeSelf) return;
            float now = Time.unscaledTime;
            if (now > _bannerUntil) { _bannerRoot.gameObject.SetActive(false); return; }
            float age = now - _bannerShownAt;
            float pop = age < 0.28f ? Mathf.SmoothStep(0.7f, 1f, age / 0.28f) : 1f;
            _bannerRoot.localScale = Vector3.one * pop;
            float remain = _bannerUntil - now;
            if (_bannerGroup != null)
                _bannerGroup.alpha = remain < 0.4f ? Mathf.Clamp01(remain / 0.4f) : 1f;
        }

        // ============================================================
        // UPDATE: polling, excitement, recording
        // ============================================================
        private void Update()
        {
            if (!_built) return;
            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer <= 0f)
            {
                _pollTimer = 0.4f;
                EnsureRefs();
                PollMatchState();
                var tier = CurrentTier();
                if (!_tierApplied || tier != _appliedTier) ApplyPerformanceProfile(tier);
            }

            _excitementTimer -= Time.unscaledDeltaTime;
            if (_excitementTimer <= 0f)
            {
                _excitementTimer = 0.15f;
                UpdateExcitement();
            }

            _recordTimer -= Time.deltaTime;
            if (_recordTimer <= 0f)
            {
                _recordTimer = RecordInterval;
                if (MatchActive()) RecordFrame();
            }

            UpdateCrowdWave();
            UpdateBanner();
            UpdateGhostReplay();
            UpdatePerformanceGuard();
        }

        private static bool MatchActive()
        {
            var p2 = MatchPhase2Controller.Instance;
            return p2 != null && p2.State != MatchPhaseState.PreMatch
                              && p2.State != MatchPhaseState.FullTime;
        }

        private void PollMatchState()
        {
            var p2 = MatchPhase2Controller.Instance;
            var state = p2 != null ? p2.State : MatchPhaseState.PreMatch;
            if (_prevState == MatchPhaseState.PreMatch && state != MatchPhaseState.PreMatch)
            {
                if (_explicitStartPending)
                {
                    _explicitStartPending = false;
                }
                else if (PlayerPrefs.GetInt(PrefLighting, -1) < 0)
                {
                    int counter = PlayerPrefs.GetInt(PrefMatchCounter, 0);
                    ApplyLighting(PresetForMatchIndex(counter), instant: false);
                    PlayerPrefs.SetInt(PrefMatchCounter, counter + 1);
                    PlayerPrefs.Save();
                }
                OnMatchStartedCommon();
            }
            _prevState = state;

            if (_bootstrap == null) return;
            int hg = _bootstrap.HomeGoals, ag = _bootstrap.AwayGoals;
            if (!_goalsSynced || hg < _lastHomeGoals || ag < _lastAwayGoals)
            {
                _lastHomeGoals = hg; _lastAwayGoals = ag; _goalsSynced = true;
                return;
            }
            if (hg > _lastHomeGoals) { _lastHomeGoals = hg; OnGoalCelebration(true); }
            else if (ag > _lastAwayGoals) { _lastAwayGoals = ag; OnGoalCelebration(false); }
        }

        private void OnMatchStartedCommon()
        {
            EnsureRefs();
            _goalsSynced = false;
            _ringCount = 0; _ringHead = 0;
            StopGhostReplay();
            if (_audio != null) _audio.EnsureCrowdPlaying();
            ApplyPerformanceProfile(CurrentTier());
        }

        private void UpdateExcitement()
        {
            float target;
            if (!MatchActive() || _ball == null)
            {
                target = 0.12f; // menu / pre-match murmur
            }
            else
            {
                float speed = _ballBody != null ? _ballBody.linearVelocity.magnitude : 0f;
                bool lateClose = _bootstrap != null
                                 && _bootstrap.MatchSeconds >= 75f * 60f
                                 && Mathf.Abs(_bootstrap.HomeGoals - _bootstrap.AwayGoals) <= 1;
                target = ExcitementForBall(_ball.position.x, speed, lateClose);
            }
            float rate = target > _excitementSmooth ? 2.5f : 0.7f;
            _excitementSmooth = Mathf.MoveTowards(_excitementSmooth, target,
                                                  rate * 0.15f);
            if (_audio != null) _audio.SetCrowdExcitement(_excitementSmooth);
        }

        // ============================================================
        // QA
        // ============================================================
        public static string QaSelfTest()
        {
            var fails = new List<string>();
            void Check(bool cond, string name) { if (!cond) fails.Add(name); }

            Check(PresetForMatchIndex(0) == StadiumLightingPreset.Day, "rotate-0-day");
            Check(PresetForMatchIndex(1) == StadiumLightingPreset.Dusk, "rotate-1-dusk");
            Check(PresetForMatchIndex(2) == StadiumLightingPreset.Night, "rotate-2-night");
            Check(PresetForMatchIndex(3) == StadiumLightingPreset.Dusk, "rotate-3-dusk");
            Check(PresetForMatchIndex(4) == StadiumLightingPreset.Day, "rotate-4-day");
            Check(PresetForWeek(1, 1) == StadiumLightingPreset.Day, "week1-day");
            Check(PresetForWeek(3, 1) == StadiumLightingPreset.Night, "week3-night");
            Check(PresetForWeek(1, 2) == PresetForMatchIndex(14), "season2-week1-index14");

            var day = ValuesFor(StadiumLightingPreset.Day);
            var dusk = ValuesFor(StadiumLightingPreset.Dusk);
            var night = ValuesFor(StadiumLightingPreset.Night);
            Check(day.SunIntensity > dusk.SunIntensity && dusk.SunIntensity > night.SunIntensity,
                  "sun-day>dusk>night");
            Check(night.FloodGlowAlpha > dusk.FloodGlowAlpha
                  && dusk.FloodGlowAlpha > day.FloodGlowAlpha, "floodglow-night>dusk>day");
            Check(night.SpotIntensity > dusk.SpotIntensity && dusk.SpotIntensity > day.SpotIntensity,
                  "spots-night>dusk>day");
            Check(day.Sky.g > night.Sky.g && day.FogEnd > night.FogEnd, "sky/fog-day-brighter");

            var low = AndroidAutoQualityManager.ProfileFor(QualityTier.Low);
            var med = AndroidAutoQualityManager.ProfileFor(QualityTier.Medium);
            var high = AndroidAutoQualityManager.ProfileFor(QualityTier.High);
            Check(low.CrowdChunks < med.CrowdChunks && med.CrowdChunks <= high.CrowdChunks,
                  "crowd-density-by-tier");
            Check(low.ConfettiParticles < med.ConfettiParticles
                  && med.ConfettiParticles < high.ConfettiParticles, "confetti-by-tier");
            Check(low.ShadowDistance < med.ShadowDistance
                  && med.ShadowDistance < high.ShadowDistance, "shadow-distance-by-tier");
            Check(low.TextureMipmapLimit > med.TextureMipmapLimit
                  && med.TextureMipmapLimit > high.TextureMipmapLimit, "mipmap-limit-by-tier");
            Check(!low.FloodlightSpots && med.FloodlightSpots && high.FloodlightSpots,
                  "spots-off-on-low");
            Check(low.GhostPlayers <= med.GhostPlayers && med.GhostPlayers == MaxPlayers,
                  "ghost-players-by-tier");

            Check(ExcitementForBall(0f, 0f, false) < ExcitementForBall(48f, 18f, false),
                  "excitement-danger>centre");
            Check(ExcitementForBall(30f, 8f, true) > ExcitementForBall(30f, 8f, false),
                  "excitement-late-tension");
            Check(ExcitementForBall(52f, 40f, true) <= 1f
                  && ExcitementForBall(0f, 0f, false) >= 0f, "excitement-clamped");
            Check(MatchAudioDirector.CrowdVolumeFor(0.35f, 1f)
                  > MatchAudioDirector.CrowdVolumeFor(0.35f, 0f), "crowd-volume-excitement");
            Check(MatchAudioDirector.CrowdPitchFor(1f) > MatchAudioDirector.CrowdPitchFor(0f),
                  "crowd-pitch-excitement");
            Check(MatchAudioDirector.CrowdVolumeFor(0.9f, 1f) <= 1f, "crowd-volume-clamped");

            Check(ReplayFrameCount(4.5f) == 46, "replay-frames-4.5s");
            Check(ReplayFrameCount(60f) == RecordCapacity, "replay-frames-capped");
            Check(ReplayFrameCount(0f) >= 2, "replay-frames-min");

            return fails.Count == 0
                ? "QA_PHASE4_OK lighting/crowd/confetti/perf/excitement/replay"
                : "QA_PHASE4_FAIL " + string.Join(",", fails);
        }

        /// <summary>Editor QA: night preset + celebration banner + confetti + full crowd.</summary>
        public void QaShowCelebration()
        {
            EnsureBuilt();
            EnsureRefs();
            ApplyCrowdDensity(QualityTier.High);
            ApplyLighting(StadiumLightingPreset.Night, instant: true);
            _excitementSmooth = 1f;
            _crowdJump = 1f;
            UpdateCrowdWave();
            ShowCelebrationBanner(true, "HOME", 2, 1);
            _bannerUntil = Time.unscaledTime + 999f;
            if (_canvas != null) _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            BurstConfetti(52.5f);
            foreach (var ps in _confetti)
                if (ps != null) ps.Simulate(0.7f, true, false);
        }

        /// <summary>Editor QA: ghost replay figures + chip over the pitch.</summary>
        public void QaShowGhostReplay()
        {
            EnsureBuilt();
            EnsureGhosts();
            SetGhostsVisible(true);
            for (int i = 0; i < _ghosts.Count; i++)
            {
                bool home = i < 11;
                int k = home ? i : i - 11;
                float x = (home ? -1f : 1f) * (6f + (k % 4) * 7f);
                float z = -18f + (k / 4) * 14f + (k % 2) * 4f;
                _ghosts[i].transform.position = new Vector3(x, 0.9f, z);
            }
            if (_ballGhost != null) _ballGhost.transform.position = new Vector3(20f, 0.4f, 2f);
            if (_replayChip != null) _replayChip.SetActive(true);
            if (_canvas != null) _canvas.renderMode = RenderMode.ScreenSpaceCamera;
        }
    }
}
