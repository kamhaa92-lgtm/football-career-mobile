using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FootballCareer.Unity;

public static class SceneAndBuild
{
    private const string ScenePath = "Assets/Scenes/MatchScene.unity";

    private static Material Mat(string name, Color color, Texture tex = null, float texScale = 21f)
    {
        Directory.CreateDirectory("Assets/Art/Materials");
        string path = "Assets/Art/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var m = new Material(Shader.Find("Standard")) { color = color };
        if (tex != null) { m.mainTexture = tex; m.mainTextureScale = new Vector2(texScale, texScale == 21f ? 14f : texScale); }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static GameObject Prim(PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        if (parent != null) go.transform.SetParent(parent, true);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    private static void SetField(Object target, string field, Object value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetList(Object target, string field, List<Transform> values)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(field);
        prop.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void BuildScene()
    {
        AssetIntegration.ConfigureImports();
        var playerAnimator = AssetIntegration.BuildPlayerAnimator();
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var grassTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Kenney/groundGrass_mown.png");
        var grass = Mat("PitchGrass", Color.white, grassTex);
        var grassPlain = Mat("PitchGrassPlain", new Color(0.06f, 0.30f, 0.11f));
        var white = Mat("LineWhite", Color.white);
        var red = Mat("HomeRed", new Color(0.8f, 0.1f, 0.1f));
        var blue = Mat("AwayBlue", new Color(0.1f, 0.2f, 0.85f));
        var gkHome = Mat("GkYellow", new Color(0.95f, 0.8f, 0.1f));
        var gkAway = Mat("GkGreen", new Color(0.1f, 0.7f, 0.3f));
        var skin = Mat("Skin", new Color(0.85f, 0.62f, 0.45f));
        var ballMat = Mat("BallWhite", Color.white);

        // Sketchfab stadium (CC BY, alplaleli) around the pitch; giant ground plane excluded.
        var stadium = AssetIntegration.PlaceModel(AssetIntegration.StadiumPath, "EuroArenaStadium",
            Vector3.zero, 300f, -0.05f, excludeRendererNames: new[] { "Plane.008" }, useOriginBaseY: true);
        if (stadium != null)
        {
            foreach (var t in stadium.GetComponentsInChildren<Transform>(true))
                t.gameObject.isStatic = true;
            foreach (var r in stadium.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }

        // Pitch 105 x 68, goals on X axis
        var pitch = Prim(PrimitiveType.Plane, "Pitch", new Vector3(0f, 0.02f, 0f), new Vector3(11.5f, 1f, 8f), grassPlain);
        pitch.GetComponent<Renderer>().sharedMaterial = grassPlain;
        var stripeMat = Mat("PitchStripe", new Color(0.09f, 0.37f, 0.14f));
        for (int i = 0; i < 10; i += 2)
            Prim(PrimitiveType.Plane, "MowingStripe" + i, new Vector3(-47.25f + i * 10.5f, 0.025f, 0f), new Vector3(1.05f, 1f, 6.8f), stripeMat, null, false);
        var lines = new GameObject("Lines");
        Prim(PrimitiveType.Cube, "HalfwayLine", new Vector3(0, 0.02f, 0), new Vector3(0.15f, 0.02f, 68f), white, lines.transform, false);
        Prim(PrimitiveType.Cube, "TouchlineTop", new Vector3(0, 0.02f, 34f), new Vector3(105f, 0.02f, 0.15f), white, lines.transform, false);
        Prim(PrimitiveType.Cube, "TouchlineBottom", new Vector3(0, 0.02f, -34f), new Vector3(105f, 0.02f, 0.15f), white, lines.transform, false);
        Prim(PrimitiveType.Cube, "GoalLineHome", new Vector3(-52.5f, 0.02f, 0), new Vector3(0.15f, 0.02f, 68f), white, lines.transform, false);
        Prim(PrimitiveType.Cube, "GoalLineAway", new Vector3(52.5f, 0.02f, 0), new Vector3(0.15f, 0.02f, 68f), white, lines.transform, false);
        // center circle from segments
        for (int i = 0; i < 36; i++)
        {
            float a = i * Mathf.PI * 2f / 36f;
            var seg = Prim(PrimitiveType.Cube, "CenterCircle" + i,
                new Vector3(Mathf.Cos(a) * 9.15f, 0.02f, Mathf.Sin(a) * 9.15f),
                new Vector3(1.65f, 0.02f, 0.15f), white, lines.transform, false);
            seg.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg - 90f, 0);
        }
        // penalty boxes
        foreach (float s in new[] { -1f, 1f })
        {
            Prim(PrimitiveType.Cube, "BoxFront", new Vector3(s * (52.5f - 16.5f), 0.02f, 0), new Vector3(0.15f, 0.02f, 40.3f), white, lines.transform, false);
            Prim(PrimitiveType.Cube, "BoxSideA", new Vector3(s * (52.5f - 8.25f), 0.02f, 20.15f), new Vector3(16.5f, 0.02f, 0.15f), white, lines.transform, false);
            Prim(PrimitiveType.Cube, "BoxSideB", new Vector3(s * (52.5f - 8.25f), 0.02f, -20.15f), new Vector3(16.5f, 0.02f, 0.15f), white, lines.transform, false);
        }

        // Goals (7.32 x 2.44)
        foreach (float s in new[] { -1f, 1f })
        {
            var goal = new GameObject(s < 0 ? "GoalHome" : "GoalAway");
            Prim(PrimitiveType.Cylinder, "PostL", new Vector3(s * 52.5f, 1.22f, -3.66f), new Vector3(0.12f, 1.22f, 0.12f), white, goal.transform);
            Prim(PrimitiveType.Cylinder, "PostR", new Vector3(s * 52.5f, 1.22f, 3.66f), new Vector3(0.12f, 1.22f, 0.12f), white, goal.transform);
            var bar = Prim(PrimitiveType.Cylinder, "Crossbar", new Vector3(s * 52.5f, 2.44f, 0), new Vector3(0.12f, 3.72f, 0.12f), white, goal.transform);
            bar.transform.rotation = Quaternion.Euler(90f, 0, 0);
            // Sketchfab goal model (CC BY, dg samples) as visual; primitive posts stay for physics/sound.
            var goalModel = AssetIntegration.PlaceModel(AssetIntegration.GoalPath,
                s < 0 ? "GoalModelHome" : "GoalModelAway",
                new Vector3(s * 53.9f, 0f, 0f), 7.32f, 0f,
                longestAxisToZ: true, extraRotationY: s < 0 ? 180f : 0f);
            if (goalModel != null) goalModel.transform.SetParent(goal.transform, true);
        }

        // Players 4-4-2 both teams; index 0 = GK
        float[,] formation = {
            { -50f, 0f },
            { -38f, -18f }, { -40f, -6f }, { -40f, 6f }, { -38f, 18f },
            { -24f, -20f }, { -26f, -7f }, { -26f, 7f }, { -24f, 20f },
            { -12f, -6f }, { -12f, 6f }
        };
        var home = new List<Transform>();
        var away = new List<Transform>();
        var playerAnimators = new List<PlayerAnimationController>();
        for (int team = 0; team < 2; team++)
        {
            float sign = team == 0 ? 1f : -1f;
            var parent = new GameObject(team == 0 ? "HomeTeam" : "AwayTeam");
            for (int i = 0; i < 11; i++)
            {
                var p = new GameObject((team == 0 ? "Home" : "Away") + (i == 0 ? "GK" : "P" + i));
                p.transform.position = new Vector3(formation[i, 0] * sign, 0f, formation[i, 1] * sign);
                p.transform.rotation = Quaternion.Euler(0, team == 0 ? 90f : -90f, 0);
                p.transform.SetParent(parent.transform, true);
                Material shirt = i == 0 ? (team == 0 ? gkHome : gkAway) : (team == 0 ? red : blue);
                // Mixamo character + animations (Running/Pass/PenaltyKick/Tackle/GK Dive/GK Catch)
                var animator = AssetIntegration.AttachCharacter(p.transform, shirt, playerAnimator);
                var pac = p.AddComponent<PlayerAnimationController>();
                SetField(pac, "animator", animator);
                var pacSo = new SerializedObject(pac);
                pacSo.FindProperty("isGoalkeeper").boolValue = i == 0;
                pacSo.ApplyModifiedPropertiesWithoutUndo();
                playerAnimators.Add(pac);
                var col = p.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0, 0.95f, 0); col.height = 1.9f; col.radius = 0.32f;
                var rb = p.AddComponent<Rigidbody>();
                rb.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionY;
                rb.mass = 75f;
                (team == 0 ? home : away).Add(p.transform);
            }
        }

        // Ball
        var ball = Prim(PrimitiveType.Sphere, "Ball", new Vector3(0, 0.35f, 0), Vector3.one * 0.44f, ballMat);
        var ballRb = ball.AddComponent<Rigidbody>();
        ballRb.mass = 0.43f;
        var phys = new PhysicsMaterial("BallPhys") { bounciness = 0.55f, dynamicFriction = 0.4f, staticFriction = 0.4f };
        AssetDatabase.CreateAsset(phys, "Assets/Art/Materials/BallPhys.physicMaterial");
        ball.GetComponent<Collider>().material = phys;
        var ballCtrl = ball.AddComponent<BallPhysicsController>();
        var audio = ball.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        SetField(ballCtrl, "kickAudio", audio);
        // Freesound CC0 kick + post-hit (Kenney CC0 fallback)
        var kick = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Freesound/soccer_kick.ogg")
                   ?? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Kenney/impactSoft_medium_000.ogg");
        var post = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Freesound/post_hit_metallic.ogg")
                   ?? AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Kenney/impactMetal_medium_000.ogg");
        if (kick != null) SetField(ballCtrl, "kickClip", kick);
        if (post != null) SetField(ballCtrl, "postClip", post);

        // Sketchfab ball model (CC BY, typhomnt) as visual over the physics sphere.
        var ballVisual = AssetIntegration.PlaceModel(AssetIntegration.BallPath, "BallVisual",
            ball.transform.position, 0.44f, ball.transform.position.y - 0.22f);
        if (ballVisual != null)
        {
            ball.GetComponent<Renderer>().enabled = false;
            var blackTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sketchfab/Ball/Ball_Black_s_BaseColor.png");
            var whiteTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Sketchfab/Ball/Ball_White_s_BaseColor.png");
            var blackMat = Mat("BallBlack", Color.white, blackTex, 1f);
            var whiteMat = Mat("BallWhiteTex", Color.white, whiteTex, 1f);
            foreach (var r in ballVisual.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] != null && mats[i].name.Contains("Black") ? blackMat : whiteMat;
                r.sharedMaterials = mats;
            }
            ballVisual.transform.SetParent(ball.transform, true);
        }
        foreach (var pac in playerAnimators) SetField(pac, "ball", ball.transform);

        // Camera + light
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 41f; // FC Mobile tele broadcast
        cam.nearClipPlane = 0.4f;
        cam.farClipPlane = 450f;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 16.5f, -34f);
        camGo.transform.LookAt(Vector3.zero);
        var rig = camGo.AddComponent<CameraRigController>();
        SetField(rig, "cameraTransform", camGo.transform);

        var sun = new GameObject("Directional Light");
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.1f;
        light.color = new Color(1f, 0.97f, 0.9f);
        light.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.62f);
        RenderSettings.skybox = null;
        cam.backgroundColor = new Color(0.11f, 0.22f, 0.39f);
        cam.clearFlags = CameraClearFlags.SolidColor;

        // Managers / controllers
        var managers = new GameObject("Managers");
        managers.AddComponent<MatchSceneDiagnosticAndRepair>();
        managers.AddComponent<GameManager>();
        // Freesound CC0 stadium audio: crowd loop, whistle, goal cheer
        var audioDirector = managers.AddComponent<MatchAudioDirector>();
        SetField(audioDirector, "crowdLoopClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Freesound/stadium_crowd_cheer.ogg"));
        SetField(audioDirector, "goalCheerClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Freesound/goal_crowd_cheer.ogg"));
        SetField(audioDirector, "whistleClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Freesound/referee_whistle.ogg"));
        var input = managers.AddComponent<PitchInputController>();
        var ai = managers.AddComponent<MatchAIController>();
        SetField(input, "ball", ballCtrl);
        SetField(input, "cameraRig", rig);
        SetList(input, "homeTeamPlayers", home);
        SetField(input, "homeGoalkeeper", home[0]);
        SetField(input, "heroPlayer", home[10]);
        SetField(ai, "inputController", input);
        SetField(ai, "ball", ballCtrl);
        SetList(ai, "homePlayers", home);
        SetList(ai, "awayPlayers", away);

        // UI
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasGo.AddComponent<GraphicRaycaster>();

        var hud = canvasGo.AddComponent<MatchHUDController>();
        SetField(hud, "pitchInput", input);
        var fc = canvasGo.AddComponent<FCMobileControlsController>();
        SetField(fc, "matchAI", ai);
        SetField(fc, "pitchInput", input);

        var score = MakeText(canvasGo.transform, "ScoreText", "HOME 0 - 0 AWAY", new Vector2(0, -40), 44);
        var clock = MakeText(canvasGo.transform, "ClockText", "00:00", new Vector2(0, -95), 36);
        MakeText(canvasGo.transform, "TitleText", "FOOTBALL EMPIRE", new Vector2(0, 40), 30, bottom: true);

        var passBtn = MakeButton(canvasGo.transform, "PassButton", "PASS", new Vector2(-430, 140));
        var shootBtn = MakeButton(canvasGo.transform, "ShootButton", "SHOOT", new Vector2(-260, 140));
        var tackleBtn = MakeButton(canvasGo.transform, "TackleButton", "TACKLE", new Vector2(-90, 140));
        var switchBtn = MakeButton(canvasGo.transform, "SwitchButton", "SWITCH", new Vector2(90, 140));
        UnityEditor.Events.UnityEventTools.AddPersistentListener(passBtn.onClick, fc.OnPressPass);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(tackleBtn.onClick, fc.OnPressTackle);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(switchBtn.onClick, fc.OnPressSwitchPlayer);

        // Credits screen (CC BY attributions)
        var creditsPanel = new GameObject("CreditsPanel");
        creditsPanel.transform.SetParent(canvasGo.transform, false);
        var panelImg = creditsPanel.AddComponent<Image>();
        panelImg.color = new Color(0.02f, 0.05f, 0.12f, 0.92f);
        var panelRt = creditsPanel.GetComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(1200, 640);
        var creditsTextGo = new GameObject("CreditsText");
        creditsTextGo.transform.SetParent(creditsPanel.transform, false);
        var creditsText = creditsTextGo.AddComponent<Text>();
        creditsText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        creditsText.fontSize = 30;
        creditsText.color = Color.white;
        creditsText.alignment = TextAnchor.UpperCenter;
        creditsText.text =
            "CREDITS\n\n" +
            "\"Euro Arena Soccer Stadium (Euro 2020)\" by alplaleli\nlicensed under CC BY 4.0 (Sketchfab)\n\n" +
            "\"Soccer Ball\" by typhomnt\nlicensed under CC BY 4.0 (Sketchfab)\n\n" +
            "\"Football Goal - Modern\" by dg samples\nlicensed under CC BY 4.0 (Sketchfab)\n\n" +
            "CC BY 4.0: https://creativecommons.org/licenses/by/4.0/\n\n" +
            "Character animations: Mixamo (Adobe)\n" +
            "Sounds: Freesound CC0 - neilraouf, FoolBoyMedia,\nmusita182, SpliceSound, Anthousai\n" +
            "UI/grass assets: Kenney (CC0)";
        var creditsRt = creditsTextGo.GetComponent<RectTransform>();
        creditsRt.anchorMin = Vector2.zero; creditsRt.anchorMax = Vector2.one;
        creditsRt.offsetMin = new Vector2(30, 30); creditsRt.offsetMax = new Vector2(-30, -30);
        creditsPanel.SetActive(false);
        var creditsController = canvasGo.AddComponent<CreditsPanelController>();
        SetField(creditsController, "panel", creditsPanel);
        var creditsBtn = MakeButton(canvasGo.transform, "CreditsButton", "CREDITS", new Vector2(90, -70));
        var creditsBtnRt = creditsBtn.GetComponent<RectTransform>();
        creditsBtnRt.anchorMin = creditsBtnRt.anchorMax = new Vector2(0f, 1f);
        creditsBtnRt.sizeDelta = new Vector2(170, 60);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(creditsBtn.onClick, creditsController.Toggle);

        var bootstrap = managers.AddComponent<MatchBootstrap>();
        SetField(bootstrap, "cameraRig", rig);
        SetField(bootstrap, "ball", ball.transform);
        SetField(bootstrap, "heroPlayer", home[10]);
        SetField(bootstrap, "scoreText", score);
        SetField(bootstrap, "clockText", clock);
        SetField(bootstrap, "controls", fc);
        SetField(bootstrap, "audioDirector", audioDirector);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(shootBtn.onClick, bootstrap.OnShootButton);

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        PlayerSettings.companyName = "Football Empire";
        PlayerSettings.productName = "Football Empire";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.footballempire.career");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel36; // v2.5 Antigravity launch P0
        PlayerSettings.bundleVersion = "2.6";
        PlayerSettings.Android.bundleVersionCode = 17;
        // IL2CPP + ARM64/ARMv7: Mono is 32-bit only and crashes / is
        // incompatible on modern 64-bit-only phones (Mohammed's Xiaomi).
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, Il2CppCompilerConfiguration.Debug);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        AssetDatabase.SaveAssets();
        Debug.Log("SCENE_BUILD_OK " + ScenePath);
    }

    private static Text MakeText(Transform parent, string name, string text, Vector2 pos, int size, bool bottom = false)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, bottom ? 0f : 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(700, 70);
        var shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.7f);
        return t;
    }

    private static Button MakeButton(Transform parent, string name, string label, Vector2 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.05f, 0.1f, 0.25f, 0.75f);
        var btn = go.AddComponent<Button>();
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(150, 90);
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        var t = labelGo.AddComponent<Text>();
        t.text = label;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 30;
        t.fontStyle = FontStyle.Bold;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        var lrt = labelGo.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        return btn;
    }

    public static void BuildAndroid()
    {
        BuildScene();
        string outPath = System.Environment.GetEnvironmentVariable("APK_OUT");
        if (string.IsNullOrEmpty(outPath)) outPath = "../build/FootballEmpire.apk";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });
        Debug.Log("BUILD_RESULT " + report.summary.result + " size=" + report.summary.totalSize + " errors=" + report.summary.totalErrors);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
