using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using FootballCareer.Unity;

public static class FinalQa
{
    private static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../../qa-final"));

    public static void Run()
    {
        Directory.CreateDirectory(OutDir);
        QualitySettings.shadows = ShadowQuality.Disable; // headless shadow job segfaults in this VM
        SceneAndBuild.BuildScene();

        // --- Match view from main camera (with v1.8 upgrade applied) ---
        var cam = Camera.main;
        var upgrade = new GameObject("QAUpgrade").AddComponent<MatchUpgradeController>();
        upgrade.ApplyAll();
        // Headless dynamic-batch job segfaults with many small human parts:
        // clone materials in QA only so nothing dynamic-batches.
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial != null) r.sharedMaterial = new Material(r.sharedMaterial);
        cam.transform.position = new Vector3(0f, 16.5f, -34f);
        cam.fieldOfView = 41f;
        cam.transform.LookAt(new Vector3(0f, 0.4f, 0f));
        RenderCam(cam, "qa-match.png", 1280, 720);
        // Player closeup (kits/face/hair/number)
        cam.transform.position = new Vector3(-9f, 1.7f, -4f);
        cam.fieldOfView = 42f;
        cam.transform.LookAt(new Vector3(-12f, 1.1f, 6f));
        RenderCam(cam, "qa-player.png", 1280, 720);
        cam.transform.position = new Vector3(-15f, 1.8f, 9f);
        cam.transform.LookAt(new Vector3(-12f, 1.1f, 6f));
        RenderCam(cam, "qa-player-back.png", 1280, 720);
        Debug.Log($"QA_MATCH_RENDERERS={UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}");

        // --- Menu pages via CareerMenuController + camera-space canvas ---
        var go = new GameObject("QAMenus");
        var ctrl = go.AddComponent<CareerMenuController>();
        Invoke(ctrl, "Awake");
        var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
        // Find menu canvas specifically
        foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.gameObject.name == "FootballEmpire_Canvas") canvas = c;

        var qaCamGo = new GameObject("QACam");
        var qaCam = qaCamGo.AddComponent<Camera>();
        qaCam.clearFlags = CameraClearFlags.SolidColor;
        qaCam.backgroundColor = new Color(0.03f, 0.06f, 0.14f);
        qaCam.orthographic = true;
        qaCam.orthographicSize = 5.4f;
        qaCam.nearClipPlane = 0.1f; qaCam.farClipPlane = 50f;
        qaCamGo.transform.position = new Vector3(0, 0, -10);
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = qaCam;
        canvas.planeDistance = 5f;

        var pageType = typeof(CareerMenuController).GetNestedType("Page", BindingFlags.NonPublic);
        foreach (var name in new[] { "Intro", "Main", "Career", "Hub", "Table", "Transfers", "Training", "Squad", "Finances", "Profile", "Events", "National", "Legacy", "Saves", "Settings", "Match" })
        {
            try
            {
                var page = Enum.Parse(pageType, name);
                typeof(CareerMenuController).GetMethod("ShowPage", BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(ctrl, new[] { page });
                Canvas.ForceUpdateCanvases();
                RenderCam(qaCam, $"qa-menu-{name.ToLower()}.png", 1280, 720);
                Debug.Log($"QA_PAGE_OK {name}");
            }
            catch (Exception ex) { Debug.LogError($"QA_PAGE_FAIL {name}: {ex.InnerException?.Message ?? ex.Message}"); }
        }
        // --- Phase 2: laws self-test + decisive-moments overlay screenshot ---
        Debug.Log(MatchPhase2Controller.QaSelfTest());
        Debug.Log(CareerMenuController.QaPhase3SelfTest());
        Debug.Log(MatchPhase4Controller.QaSelfTest());
        Debug.Log(MatchP0SuperController.QaSelfTest());
        Debug.Log(AndroidAutoQualityManager.QaSelfTest());
        Debug.Log(MatchAudioDirector.QaSelfTest());
        Debug.Log(CameraRigController.QaSelfTest());
        Debug.Log(CareerMenuController.QaCareerIconsSelfTest());
        try
        {
            var p2 = new GameObject("QAPhase2").AddComponent<MatchPhase2Controller>();
            p2.QaShowDecisiveBanner();
            var overlay = p2.OverlayCanvas;
            if (overlay != null)
            {
                overlay.worldCamera = qaCam;
                overlay.planeDistance = 4f;
            }
            Canvas.ForceUpdateCanvases();
            RenderCam(qaCam, "qa-phase2-decisive.png", 1280, 720);
            Debug.Log("QA_PAGE_OK Phase2Decisive");
        }
        catch (Exception ex) { Debug.LogError($"QA_PAGE_FAIL Phase2Decisive: {ex.InnerException?.Message ?? ex.Message}"); }
        // --- Phase 4: night lighting + confetti/crowd, banner, ghost replay ---
        try
        {
            var p4 = new GameObject("QAPhase4").AddComponent<MatchPhase4Controller>();
            p4.QaShowCelebration();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r.sharedMaterial != null) r.sharedMaterial = new Material(r.sharedMaterial);
            cam.transform.position = new Vector3(18f, 16.5f, -34f);
            cam.fieldOfView = 41f;
            cam.transform.LookAt(new Vector3(24f, 0.4f, 0f));
            RenderCam(cam, "qa-phase4-night-goal.png", 1280, 720);
            var p4Overlay = p4.OverlayCanvas;
            if (p4Overlay != null)
            {
                p4Overlay.worldCamera = qaCam;
                p4Overlay.planeDistance = 4f;
            }
            Canvas.ForceUpdateCanvases();
            RenderCam(qaCam, "qa-phase4-banner.png", 1280, 720);
            p4.QaShowGhostReplay();
            cam.transform.position = new Vector3(0f, 16.5f, -34f);
            cam.transform.LookAt(new Vector3(0f, 0.4f, 0f));
            RenderCam(cam, "qa-phase4-replay.png", 1280, 720);
            Debug.Log("QA_PAGE_OK Phase4");
        }
        catch (Exception ex) { Debug.LogError($"QA_PAGE_FAIL Phase4: {ex.InnerException?.Message ?? ex.Message}"); }
        Debug.Log("QA_DONE");
    }

    private static void Invoke(object o, string m) =>
        o.GetType().GetMethod(m, BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(o, null);

    private static void RenderCam(Camera cam, string file, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(Path.Combine(OutDir, file), tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
