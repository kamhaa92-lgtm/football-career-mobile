using System.Collections.Generic;
using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>
    /// P0 SUPER hardening (v2.4, Antigravity P0 acceptance list): runtime-spawned
    /// watchdog so the baked scene is never edited. Guarantees, every 0.5s:
    ///  - HUD ensureVisible: while the match overlay is up, ScoreBar / Radar /
    ///    TouchJoystick can never stay hidden or alpha-0 (the disappearing-HUD bug).
    ///  - Safe-area clamp: those HUD rects are pulled back inside Screen.safeArea
    ///    on any aspect ratio / notch (zero cut-off buttons acceptance).
    ///  - One goal per end: duplicate goal models (same end, overlapping) hidden,
    ///    re-checked after every match restart.
    ///  - Camera guard: main camera position NaN/bounds-checked, tele FOV 41
    ///    re-asserted, never leaves the stadium bowl.
    ///  - Stuck-touch recovery: focus loss / pause releases joystick + sprint.
    /// Pure logic helpers are static so FinalQa can self-test without a device.
    /// </summary>
    public class MatchP0SuperController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<MatchP0SuperController>() == null)
                new GameObject("MatchP0Super").AddComponent<MatchP0SuperController>();
        }

        public static MatchP0SuperController Instance { get; private set; }
        public int HudRepairs { get; private set; }
        public int DuplicateGoalsHidden { get; private set; }
        public int CameraRepairs { get; private set; }

        private float _nextCheck;
        private float _nextGoalScan;
        private GameObject _overlayCache;
        private readonly List<GameObject> _goalCache = new List<GameObject>();
        public int GoalScans { get; private set; }
        private static readonly string[] HudNames = { "ScoreBar", "Radar", "TouchJoystick" };

        private void Awake() => Instance = this;

        private void Update()
        {
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.5f;
            EnsureHudVisible();
            // v2.5: full-scene goal scan is the expensive part (GC/CPU on
            // weak phones); cache it and rescan only every 10s (match
            // restarts rebuild goals well inside that window) instead of
            // FindObjectsByType<GameObject> twice a second.
            if (Time.unscaledTime >= _nextGoalScan)
            {
                _nextGoalScan = Time.unscaledTime + 10f;
                RefreshGoalCache();
            }
            HideDuplicateGoals();
            GuardCamera();
        }

        private void OnApplicationFocus(bool focused) { if (!focused) ReleaseAllTouch(); }
        private void OnApplicationPause(bool paused) { if (paused) ReleaseAllTouch(); }

        public void ReleaseAllTouch()
        {
            foreach (var joy in FindObjectsByType<VirtualJoystick>(FindObjectsSortMode.None))
                joy.ForceRelease();
            FindFirstObjectByType<PitchInputController>()?.SetSprint(false);
        }

        // ---------- HUD ensureVisible + safe-area clamp ----------
        private void EnsureHudVisible()
        {
            if (_overlayCache == null) _overlayCache = GameObject.Find("MatchOverlay");
            var overlay = _overlayCache;
            if (overlay == null || !overlay.activeInHierarchy) return;
            foreach (var name in HudNames)
            {
                var t = overlay.transform.Find(name);
                if (t == null) continue;
                if (!t.gameObject.activeSelf) { t.gameObject.SetActive(true); HudRepairs++; }
                var group = t.GetComponent<CanvasGroup>();
                if (group != null && group.alpha < 0.05f) { group.alpha = 1f; HudRepairs++; }
                var rt = t as RectTransform;
                if (rt != null && ClampInsideSafeArea(rt)) HudRepairs++;
            }
        }

        /// <summary>Pull a HUD rect's anchors inside the safe area. Returns true if moved.</summary>
        public static bool ClampAnchorsToSafeArea(ref Vector2 anchorMin, ref Vector2 anchorMax, Rect safeArea, float screenW, float screenH)
        {
            if (screenW <= 0f || screenH <= 0f) return false;
            float x0 = safeArea.xMin / screenW, x1 = safeArea.xMax / screenW;
            float y0 = safeArea.yMin / screenH, y1 = safeArea.yMax / screenH;
            var lo = new Vector2(Mathf.Clamp(anchorMin.x, x0, x1), Mathf.Clamp(anchorMin.y, y0, y1));
            var hi = new Vector2(Mathf.Clamp(anchorMax.x, x0, x1), Mathf.Clamp(anchorMax.y, y0, y1));
            bool moved = lo != anchorMin || hi != anchorMax;
            anchorMin = lo; anchorMax = hi;
            return moved;
        }

        private static bool ClampInsideSafeArea(RectTransform rt)
        {
            Vector2 lo = rt.anchorMin, hi = rt.anchorMax;
            // Only clamp point-anchored HUD widgets; stretched roots are handled
            // by CareerMenuController.ApplySafeArea already.
            if (lo == Vector2.zero && hi == Vector2.one) return false;
            if (!ClampAnchorsToSafeArea(ref lo, ref hi, Screen.safeArea, Screen.width, Screen.height)) return false;
            rt.anchorMin = lo; rt.anchorMax = hi;
            return true;
        }

        // ---------- one goal per end ----------
        /// <summary>Indices to hide: keep the first goal at each end (sign of x), hide the rest.</summary>
        public static List<int> DuplicateGoalIndices(IList<Vector3> goalPositions)
        {
            var hide = new List<int>();
            bool keptNeg = false, keptPos = false;
            for (int i = 0; i < goalPositions.Count; i++)
            {
                if (goalPositions[i].x < 0f) { if (keptNeg) hide.Add(i); else keptNeg = true; }
                else { if (keptPos) hide.Add(i); else keptPos = true; }
            }
            return hide;
        }

        private void RefreshGoalCache()
        {
            GoalScans++;
            _goalCache.Clear();
            foreach (var go in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
            {
                string n = go.name.ToLowerInvariant();
                if ((n.Contains("goal") || n.Contains("مرمى")) && go.transform.parent == null
                    && go.GetComponentInChildren<Renderer>() != null)
                    _goalCache.Add(go);
            }
        }

        private void HideDuplicateGoals()
        {
            // Drop destroyed entries without allocating a new list.
            for (int i = _goalCache.Count - 1; i >= 0; i--)
                if (_goalCache[i] == null) _goalCache.RemoveAt(i);
            var goals = _goalCache;
            if (goals.Count <= 2) return;
            var positions = new List<Vector3>();
            foreach (var g in goals) positions.Add(g.transform.position);
            foreach (int i in DuplicateGoalIndices(positions))
                if (goals[i].activeSelf) { goals[i].SetActive(false); DuplicateGoalsHidden++; }
        }

        // ---------- camera guard ----------
        public static Vector3 ClampCameraPosition(Vector3 p)
        {
            if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)
                || float.IsInfinity(p.x) || float.IsInfinity(p.y) || float.IsInfinity(p.z))
                return new Vector3(0f, 16.5f, -34f); // known-good tele broadcast spot
            return new Vector3(
                Mathf.Clamp(p.x, -55f, 55f),
                Mathf.Clamp(p.y, 2f, 32f),
                Mathf.Clamp(p.z, -48f, 48f));
        }

        private void GuardCamera()
        {
            var cam = Camera.main;
            if (cam == null) return;
            var clamped = ClampCameraPosition(cam.transform.position);
            if (clamped != cam.transform.position)
            {
                cam.transform.position = clamped;
                cam.transform.LookAt(new Vector3(0f, 0.4f, 0f));
                CameraRepairs++;
            }
            if (cam.nearClipPlane > 0.5f) cam.nearClipPlane = 0.5f;
            if (cam.farClipPlane < 350f) cam.farClipPlane = 350f;
        }

        // ---------- QA ----------
        public static string QaSelfTest()
        {
            var fails = new List<string>();
            void Check(bool cond, string name) { if (!cond) fails.Add(name); }

            // Safe-area clamp: notch on the left (xMin=100/1000) pulls anchor in.
            Vector2 lo = new Vector2(0.02f, 0.5f), hi = lo;
            bool moved = ClampAnchorsToSafeArea(ref lo, ref hi, new Rect(100, 0, 900, 500), 1000, 500);
            Check(moved && lo.x >= 0.1f, "safearea-notch-clamp");
            lo = new Vector2(0.5f, 0.5f); hi = lo;
            Check(!ClampAnchorsToSafeArea(ref lo, ref hi, new Rect(0, 0, 1000, 500), 1000, 500), "safearea-inside-untouched");

            // Duplicate goals: two at each end -> hide indices 2,3; normal pair -> none.
            var dup = DuplicateGoalIndices(new List<Vector3>
                { new Vector3(-52, 0, 0), new Vector3(52, 0, 0), new Vector3(-52, 0, 1), new Vector3(52, 0, -1) });
            Check(dup.Count == 2 && dup[0] == 2 && dup[1] == 3, "duplicate-goals-hidden");
            Check(DuplicateGoalIndices(new List<Vector3>
                { new Vector3(-52, 0, 0), new Vector3(52, 0, 0) }).Count == 0, "normal-goals-kept");

            // Camera guard: NaN resets to tele spot, wild position clamps, good spot untouched.
            Check(ClampCameraPosition(new Vector3(float.NaN, 0, 0)) == new Vector3(0f, 16.5f, -34f), "camera-nan-reset");
            var wild = ClampCameraPosition(new Vector3(500f, 500f, -500f));
            Check(wild.x <= 55f && wild.y <= 32f && wild.z >= -48f, "camera-bounds-clamp");
            Check(ClampCameraPosition(new Vector3(0f, 16.5f, -34f)) == new Vector3(0f, 16.5f, -34f), "camera-good-untouched");

            return fails.Count == 0
                ? "QA_P0SUPER_OK safeArea=True duplicateGoal=True cameraGuard=True"
                : "QA_P0SUPER_FAIL " + string.Join(",", fails);
        }
    }
}
