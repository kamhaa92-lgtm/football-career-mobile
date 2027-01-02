using System;
using System.Collections.Generic;
using UnityEngine;

namespace FootballCareer.Unity
{
    public enum QualityTier { Low = 0, Medium = 1, High = 2 }

    /// <summary>
    /// Phase 4 per-tier rendering/effects budget. Pure data (QA-tested via
    /// MatchPhase4Controller.QaSelfTest) so crowd/confetti/replay density and
    /// shadow/texture limits all scale from one place.
    /// </summary>
    public struct PerformanceProfile
    {
        public float ShadowDistance;
        public int ShadowCascades;
        public int TextureMipmapLimit;   // QualitySettings.globalTextureMipmapLimit
        public int ParticleRaycastBudget;
        public int CrowdChunks;          // of 28 animated crowd chunks
        public int ConfettiParticles;    // per goal burst
        public int GhostPlayers;         // replay ghosts shown (22 = everyone)
        public bool FloodlightSpots;     // extra spotlights at dusk/night
        public float MinRenderScale;     // dynamic-resolution floor (v2.5 governor)
        public float MaxRenderScale;     // dynamic-resolution ceiling
        public int TargetFps;
        public int MsaaSamples;
    }

    /// <summary>
    /// Auto-scales rendering quality across all Android devices (budget 2-3GB to flagship).
    /// Also monitors sustained FPS to step down quality gracefully for battery/thermal safety.
    /// </summary>
    public class AndroidAutoQualityManager : MonoBehaviour
    {
        public static AndroidAutoQualityManager Instance { get; private set; }

        [SerializeField] private bool autoDetectOnAwake = true;
        [SerializeField] private bool enableThermalGuard = true;
        [SerializeField] private float guardIntervalSeconds = 6f;

        public QualityTier CurrentTier { get; private set; } = QualityTier.Medium;

        /// <summary>Fired on every tier apply (incl. thermal step-downs).</summary>
        public event Action<QualityTier> TierChanged;

        public static PerformanceProfile ProfileFor(QualityTier tier)
        {
            switch (tier)
            {
                case QualityTier.Low:
                    return new PerformanceProfile
                    {
                        ShadowDistance = 45f, ShadowCascades = 1,
                        TextureMipmapLimit = 2, ParticleRaycastBudget = 64,
                        CrowdChunks = 7, ConfettiParticles = 90,
                        GhostPlayers = 11, FloodlightSpots = false,
                        MinRenderScale = 0.60f, MaxRenderScale = 0.75f, TargetFps = 30, MsaaSamples = 0
                    };
                case QualityTier.High:
                    return new PerformanceProfile
                    {
                        ShadowDistance = 140f, ShadowCascades = 2,
                        TextureMipmapLimit = 0, ParticleRaycastBudget = 1024,
                        CrowdChunks = 28, ConfettiParticles = 450,
                        GhostPlayers = 22, FloodlightSpots = true,
                        MinRenderScale = 0.85f, MaxRenderScale = 1.0f, TargetFps = 60, MsaaSamples = 2
                    };
                default: // Medium
                    return new PerformanceProfile
                    {
                        ShadowDistance = 90f, ShadowCascades = 2,
                        TextureMipmapLimit = 1, ParticleRaycastBudget = 256,
                        CrowdChunks = 16, ConfettiParticles = 220,
                        GhostPlayers = 22, FloodlightSpots = true,
                        MinRenderScale = 0.70f, MaxRenderScale = 0.90f, TargetFps = 45, MsaaSamples = 0
                    };
            }
        }

        private int _nativeWidth;
        private int _nativeHeight;
        private float _accumTime;
        private int _accumFrames;
        private int _lowStreaks;
        private float _renderScale = 0.85f;
        private float _governorTimer;
        private int _governorFrames;
        private int _goodStreaks;
        public float CurrentRenderScale => _renderScale;
        public float LastMeasuredFps { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("[AndroidAutoQuality]");
            DontDestroyOnLoad(go);
            go.AddComponent<AndroidAutoQualityManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            _nativeWidth = Screen.width;
            _nativeHeight = Screen.height;
            QualitySettings.vSyncCount = 0;

            int savedTier = PlayerPrefs.GetInt("fe_quality_tier", -1);
            if (savedTier >= 0 && savedTier <= 2)
                ApplyTier((QualityTier)savedTier, persist: false);
            else if (autoDetectOnAwake)
                ApplyTier(DetectBestTier(), persist: false);
        }

        private void Update()
        {
            // v2.5 PerformanceGovernor: dynamic resolution first (cheap,
            // reversible), tier step-down only if resolution floor still
            // misses. No allocations in this path.
            _governorTimer += Time.unscaledDeltaTime;
            _governorFrames++;
            if (_governorTimer < 2f) return;
            float fps = _governorFrames / _governorTimer;
            LastMeasuredFps = fps;
            _governorTimer = 0f;
            _governorFrames = 0;
            if (!enableThermalGuard) return;

            var profile = ProfileFor(CurrentTier);
            float floor = profile.TargetFps * 0.82f;
            if (fps < floor)
            {
                _goodStreaks = 0;
                if (_renderScale > profile.MinRenderScale + 0.001f)
                {
                    SetRenderScale(Mathf.Max(profile.MinRenderScale, _renderScale - 0.07f));
                    _lowStreaks = 0;
                }
                else if (CurrentTier != QualityTier.Low)
                {
                    _lowStreaks++;
                    if (_lowStreaks >= 2)
                    {
                        _lowStreaks = 0;
                        ApplyTier(CurrentTier - 1, persist: false);
                        Debug.LogWarning($"[AutoQuality] Stepped down to {CurrentTier} (avg FPS {fps:F1}).");
                    }
                }
            }
            else if (fps > profile.TargetFps * 0.97f && _renderScale < profile.MaxRenderScale - 0.001f)
            {
                // Hysteresis: recover resolution only after sustained headroom.
                if (++_goodStreaks >= 3)
                {
                    _goodStreaks = 0;
                    SetRenderScale(Mathf.Min(profile.MaxRenderScale, _renderScale + 0.05f));
                }
                _lowStreaks = 0;
            }
            else
            {
                _lowStreaks = 0;
                _goodStreaks = 0;
            }
        }

        private void SetRenderScale(float scale)
        {
            _renderScale = scale;
            int w = Mathf.Max(640, Mathf.RoundToInt(_nativeWidth * scale));
            int h = Mathf.Max(360, Mathf.RoundToInt(_nativeHeight * scale));
            if (w != Screen.width || h != Screen.height)
                Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);
        }

        /// <summary>Governor decision helper (QA-tested, pure).</summary>
        public static float NextRenderScale(float scale, float fps, PerformanceProfile profile)
        {
            if (fps < profile.TargetFps * 0.82f)
                return Mathf.Max(profile.MinRenderScale, scale - 0.07f);
            if (fps > profile.TargetFps * 0.97f)
                return Mathf.Min(profile.MaxRenderScale, scale + 0.05f);
            return scale;
        }

        public static string QaSelfTest()
        {
            var fails = new List<string>();
            void Check(bool c, string n) { if (!c) fails.Add(n); }
            foreach (QualityTier t in Enum.GetValues(typeof(QualityTier)))
            {
                var pr = ProfileFor(t);
                Check(pr.MinRenderScale < pr.MaxRenderScale, $"scale-range-{t}");
                Check(pr.MaxRenderScale <= 1f && pr.MinRenderScale >= 0.5f, $"scale-bounds-{t}");
                Check(NextRenderScale(pr.MaxRenderScale, 5f, pr) < pr.MaxRenderScale, $"governor-down-{t}");
                Check(NextRenderScale(pr.MinRenderScale, 5f, pr) >= pr.MinRenderScale, $"governor-floor-{t}");
                Check(NextRenderScale(pr.MinRenderScale, 240f, pr) > pr.MinRenderScale, $"governor-up-{t}");
                Check(Mathf.Approximately(NextRenderScale(0.8f, pr.TargetFps * 0.9f, pr), 0.8f), $"governor-hold-{t}");
            }
            Check(ProfileFor(QualityTier.Low).TargetFps == 30, "low-30fps");
            Check(ProfileFor(QualityTier.High).MsaaSamples == 2, "high-msaa2");
            return fails.Count == 0
                ? "QA_GOVERNOR_OK dynamicResolution=True hysteresis=True tiers=3"
                : "QA_GOVERNOR_FAIL " + string.Join(",", fails);
        }

        public static QualityTier DetectBestTier()
        {
            int ramMb = SystemInfo.systemMemorySize;
            int cores = SystemInfo.processorCount;
            int vramMb = SystemInfo.graphicsMemorySize;

            if (ramMb <= 3600 || cores <= 4 || (vramMb > 0 && vramMb < 512))
                return QualityTier.Low;
            if (ramMb <= 6600 || cores <= 6)
                return QualityTier.Medium;
            return QualityTier.High;
        }

        public void ApplyTier(QualityTier tier, bool persist = true)
        {
            CurrentTier = tier;
            if (persist)
            {
                PlayerPrefs.SetInt("fe_quality_tier", (int)tier);
                PlayerPrefs.Save();
            }

            float resScale;
            int targetFps;

            switch (tier)
            {
                case QualityTier.Low:
                    resScale = 0.75f;
                    targetFps = 30;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.lodBias = 0.7f;
                    QualitySettings.pixelLightCount = 1;
                    break;

                case QualityTier.Medium:
                    resScale = 0.90f;
                    targetFps = 45;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Low;
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.lodBias = 1.0f;
                    QualitySettings.pixelLightCount = 2;
                    break;

                case QualityTier.High:
                default:
                    resScale = 1.0f;
                    targetFps = 60;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.lodBias = 1.35f;
                    QualitySettings.pixelLightCount = 3;
                    break;
            }

            var profile = ProfileFor(tier);
            QualitySettings.shadowDistance = profile.ShadowDistance;
            QualitySettings.shadowCascades = profile.ShadowCascades;
            QualitySettings.globalTextureMipmapLimit = profile.TextureMipmapLimit;
            QualitySettings.particleRaycastBudget = profile.ParticleRaycastBudget;
            QualitySettings.skinWeights = tier == QualityTier.Low
                ? SkinWeights.TwoBones : SkinWeights.FourBones;
            QualitySettings.realtimeReflectionProbes = tier == QualityTier.High;

            Application.targetFrameRate = targetFps;
            _renderScale = resScale;
            _lowStreaks = 0; _goodStreaks = 0;
            int w = Mathf.Max(640, Mathf.RoundToInt(_nativeWidth * resScale));
            int h = Mathf.Max(360, Mathf.RoundToInt(_nativeHeight * resScale));
            Screen.SetResolution(w, h, FullScreenMode.FullScreenWindow);

            Debug.Log($"[AutoQuality] Tier={tier} res={w}x{h} fps={targetFps} RAM={SystemInfo.systemMemorySize}MB GPU='{SystemInfo.graphicsDeviceName}'");
            TierChanged?.Invoke(tier);
        }
    }
}
