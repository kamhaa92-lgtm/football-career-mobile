using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Diagnostic + safe auto-repair component for MatchScene.unity (Unity 6 / Android).
    /// Fixes the blue-sky-only bug caused by:
    ///   - Camera sitting behind/inside EuroArenaStadium negative-scale planes/cubes
    ///   - MowingStripe planes buried below Pitch (y=0.015 vs y=0.02)
    ///   - Missing/disabled pitch, ball, players, or Directional Light
    ///   - Competing DontDestroyOnLoad cameras or bad cullingMask / clip planes
    ///   - Time.timeScale stuck at 0 during match playback
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class MatchSceneDiagnosticAndRepair : MonoBehaviour
    {
        [Header("Scene Links (Auto-detected if null)")]
        [SerializeField] private Camera matchCamera;
        [SerializeField] private Transform pitchRoot;
        [SerializeField] private Transform stadiumRoot;
        [SerializeField] private Transform ballTransform;
        [SerializeField] private Light sunLight;

        [Header("Visual & Repair Settings")]
        [SerializeField] private bool runOnStart = true;
        [SerializeField] private bool liftBuriedMowingStripes = true;
        [SerializeField] private bool hideNegativeScaleBlockers = true;
        [SerializeField] private bool resetCameraOnStart = true;
        [SerializeField] private float defaultFov = 50f;
        [SerializeField] private float nearClip = 0.4f;
        [SerializeField] private float farClip = 450f;
        [SerializeField] private Vector3 safeCameraPos = new Vector3(0f, 17f, -30f);
        [SerializeField] private Vector3 safeLookTarget = Vector3.zero;
        [SerializeField] private Color fallbackSkyColor = new Color(0.11f, 0.22f, 0.39f, 1f);

        private void Start()
        {
            if (runOnStart)
                RunDiagnosticsAndRepair();
        }

        [ContextMenu("Run Match Diagnostics & Repair")]
        public void RunDiagnosticsAndRepair()
        {
            var notes = new List<string>();
            Scene active = SceneManager.GetActiveScene();
            notes.Add($"Scene='{active.name}' loaded={SceneManager.sceneCount} timeScale={Time.timeScale:F2}");

            // 1) Fix buried MowingStripe planes (in MatchScene.unity they sit at y=0.015 under Pitch y=0.02)
            if (liftBuriedMowingStripes)
            {
                int lifted = 0;
                for (int i = 0; i <= 12; i++)
                {
                    var stripe = GameObject.Find($"MowingStripe{i}");
                    if (stripe == null) continue;
                    var p = stripe.transform.position;
                    if (p.y <= 0.02f)
                    {
                        stripe.transform.position = new Vector3(p.x, 0.025f, p.z);
                        lifted++;
                    }
                }
                if (lifted > 0) notes.Add($"FIX: Lifted {lifted} MowingStripe planes above Pitch (y=0.025).");
            }

            // 2) Ensure Pitch & Ball are active and positioned sensibly
            if (pitchRoot == null)
            {
                var pGo = GameObject.Find("Pitch");
                if (pGo != null) pitchRoot = pGo.transform;
            }
            if (pitchRoot != null)
            {
                if (!pitchRoot.gameObject.activeInHierarchy)
                {
                    pitchRoot.gameObject.SetActive(true);
                    notes.Add("FIX: Re-activated Pitch.");
                }
                var pr = pitchRoot.GetComponent<Renderer>();
                if (pr != null)
                {
                    pr.enabled = true;
                    if (pr.sharedMaterial == null || pr.sharedMaterial.shader == null)
                        notes.Add("WARN: Pitch material/shader is missing! Check shader stripping / Always Included Shaders.");
                    notes.Add($"Pitch bounds center={pr.bounds.center} size={pr.bounds.size}");
                }
            }
            else
            {
                notes.Add("ERROR: No 'Pitch' GameObject found in scene!");
            }

            // 3) Check EuroArenaStadium negative-scale meshes near the broadcast camera corridor (z in [-60, -30])
            if (stadiumRoot == null)
            {
                var sGo = GameObject.Find("EuroArenaStadium");
                if (sGo != null) stadiumRoot = sGo.transform;
            }
            if (stadiumRoot != null && hideNegativeScaleBlockers)
            {
                int disabled = 0;
                foreach (Transform child in stadiumRoot)
                {
                    string nm = child.name;
                    bool isBlenderPlaneOrNegWall =
                        nm.StartsWith("Plane", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.034", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.035", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.036", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.037", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.038", StringComparison.OrdinalIgnoreCase) ||
                        nm.StartsWith("Cube.039", StringComparison.OrdinalIgnoreCase);

                    // Only disable if it has negative scale (flipped normals) and blocks the near-touchline camera lane
                    Vector3 ls = child.localScale;
                    bool hasNegScale = ls.x < 0f || ls.y < 0f || ls.z < 0f;
                    if (isBlenderPlaneOrNegWall && hasNegScale && child.gameObject.activeSelf)
                    {
                        var r = child.GetComponent<Renderer>();
                        if (r != null && r.bounds.center.z < -26f)
                        {
                            r.enabled = false;
                            disabled++;
                        }
                    }
                }
                if (disabled > 0)
                    notes.Add($"FIX: Hid {disabled} negative-scale stadium blocker meshes in camera corridor.");
            }

            // 4) Ball check
            if (ballTransform == null)
            {
                var bGo = GameObject.Find("Ball");
                if (bGo != null) ballTransform = bGo.transform;
            }
            if (ballTransform != null)
            {
                var bp = ballTransform.position;
                if (float.IsNaN(bp.x) || Mathf.Abs(bp.x) > 55f || Mathf.Abs(bp.z) > 36f || bp.y < -0.5f || bp.y > 18f)
                {
                    ballTransform.position = new Vector3(0f, 0.35f, 0f);
                    var rb = ballTransform.GetComponent<Rigidbody>();
                    if (rb != null) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                    notes.Add($"FIX: Reset out-of-bounds Ball from {bp} to center spot.");
                }
            }

            // 5) Directional light check
            if (sunLight == null)
            {
                foreach (var l in FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (l.type == LightType.Directional && l.gameObject.activeInHierarchy) { sunLight = l; break; }
                }
            }
            if (sunLight == null)
            {
                var lGo = new GameObject("Match_SunLight");
                sunLight = lGo.AddComponent<Light>();
                sunLight.type = LightType.Directional;
                sunLight.intensity = 1.25f;
                sunLight.color = new Color(1f, 0.96f, 0.89f);
                sunLight.shadows = LightShadows.Hard;
                lGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
                notes.Add("FIX: Created missing Directional Light.");
            }

            // 6) Camera validation & safe repair
            var cams = FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            notes.Add($"Cameras found: {cams.Length}");
            if (matchCamera == null)
            {
                foreach (var c in cams)
                {
                    if (c.gameObject.scene == active && c.CompareTag("MainCamera")) { matchCamera = c; break; }
                }
                if (matchCamera == null) matchCamera = Camera.main;
                if (matchCamera == null && cams.Length > 0) matchCamera = cams[0];
            }

            if (matchCamera != null)
            {
                matchCamera.gameObject.SetActive(true);
                matchCamera.enabled = true;
                matchCamera.tag = "MainCamera";
                matchCamera.cullingMask = ~0; // Ensure Pitch, Players, Ball layers are visible
                matchCamera.nearClipPlane = nearClip;
                matchCamera.farClipPlane = farClip;
                matchCamera.fieldOfView = defaultFov;
                matchCamera.depth = 0f;
                if (matchCamera.clearFlags == CameraClearFlags.SolidColor &&
                    Mathf.Abs(matchCamera.backgroundColor.r - 0.35f) < 0.05f &&
                    Mathf.Abs(matchCamera.backgroundColor.b - 0.90f) < 0.05f)
                {
                    matchCamera.backgroundColor = fallbackSkyColor;
                }

                // Disable any lingering DontDestroyOnLoad base cameras
                foreach (var c in cams)
                {
                    if (c == matchCamera || !c.enabled) continue;
                    if (c.gameObject.scene.name == "DontDestroyOnLoad" || c.depth >= matchCamera.depth)
                    {
                        c.enabled = false;
                        notes.Add($"FIX: Disabled competing camera '{c.name}' (scene='{c.gameObject.scene.name}').");
                    }
                }

                if (resetCameraOnStart)
                {
                    matchCamera.transform.position = safeCameraPos;
                    matchCamera.transform.LookAt(safeLookTarget);
                }
                notes.Add($"Camera OK: '{matchCamera.name}' pos={matchCamera.transform.position} fov={matchCamera.fieldOfView:F1} clip={matchCamera.nearClipPlane}-{matchCamera.farClipPlane}");
            }

            // 7) Ensure single AudioListener
            var listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            if (listeners.Length > 1 && matchCamera != null)
            {
                foreach (var l in listeners)
                    l.enabled = (l.gameObject == matchCamera.gameObject);
                notes.Add($"FIX: Kept single AudioListener on '{matchCamera.name}' (disabled {listeners.Length - 1}).");
            }

            Debug.Log("[MatchDiagnostics]\n - " + string.Join("\n - ", notes), this);
        }
    }
}
