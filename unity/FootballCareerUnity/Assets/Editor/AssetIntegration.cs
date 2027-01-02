using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Imports and places the downloaded free assets:
/// Sketchfab stadium/ball/goal (CC BY), Mixamo animations, Freesound sounds (CC0).
/// </summary>
public static class AssetIntegration
{
    public const string StadiumPath = "Assets/Art/Sketchfab/Stadium/EuroArena.fbx";
    public const string GoalPath = "Assets/Art/Sketchfab/Goal/FootballGoalModern.fbx";
    public const string BallPath = "Assets/Art/Sketchfab/Ball/Ball.obj";
    public const string MixamoDir = "Assets/Art/Mixamo";
    public const string FreesoundDir = "Assets/Audio/Freesound";

    public static void ConfigureImports()
    {
        AssetDatabase.Refresh();

        // Mixamo: generic rig, import animations; Running loops.
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { MixamoDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) continue;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var clips = importer.defaultClipAnimations;
            for (int i = 0; i < clips.Length; i++)
            {
                clips[i].loopTime = path.Contains("Running");
                clips[i].loopPose = path.Contains("Running");
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        // Sketchfab models: no animation/cameras/lights, standard materials.
        foreach (var path in new[] { StadiumPath, GoalPath, BallPath })
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) { Debug.LogWarning("INTEGRATE_MISSING_MODEL " + path); continue; }
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
        }

        // Textures: cap size for mobile.
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Sketchfab", MixamoDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            importer.maxTextureSize = path.Contains("/Ball/") ? 512 : 1024;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
        Debug.Log("INTEGRATE_IMPORTS_OK");
    }

    public static Bounds ComputeBounds(GameObject go)
    {
        var renderers = go.GetComponentsInChildren<Renderer>(true);
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        bool first = true;
        foreach (var r in renderers)
        {
            if (first) { b = r.bounds; first = false; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    /// <summary>Instantiate a model, uniformly scale so its longest horizontal axis = targetLength,
    /// align that axis to world X (rotateY90 if it was Z), center XZ at targetCenter, base at baseY.</summary>
    public static GameObject PlaceModel(string path, string name, Vector3 targetCenter, float targetLength, float baseY,
        bool longestAxisToZ = false, string[] excludeRendererNames = null, bool useOriginBaseY = false, float extraRotationY = 0f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { Debug.LogWarning("INTEGRATE_MISSING " + path); return null; }
        var go = Object.Instantiate(prefab);
        go.name = name;
        go.transform.position = Vector3.zero;
        go.transform.rotation = Quaternion.identity;
        if (excludeRendererNames != null)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (System.Array.IndexOf(excludeRendererNames, r.name) >= 0)
                    Object.DestroyImmediate(r.gameObject);
        }

        var b = ComputeBounds(go);
        bool longestIsZ = b.size.z > b.size.x;
        float longest = Mathf.Max(b.size.x, b.size.z);
        if (longest <= 0.0001f) return go;
        float scale = targetLength / longest;
        go.transform.localScale = Vector3.one * scale;

        bool needRotate = longestAxisToZ ? !longestIsZ : longestIsZ;
        go.transform.rotation = Quaternion.Euler(0f, (needRotate ? 90f : 0f) + extraRotationY, 0f);

        b = ComputeBounds(go);
        float yOffset = useOriginBaseY ? baseY - go.transform.position.y : baseY - b.min.y;
        Vector3 offset = new Vector3(targetCenter.x - b.center.x, yOffset, targetCenter.z - b.center.z);
        go.transform.position += offset;

        foreach (var col in go.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);
        b = ComputeBounds(go);
        Debug.Log($"INTEGRATE_PLACED {name} size={b.size} center={b.center} scale={scale:0.0000}");
        return go;
    }

    public static AnimationClip FindClip(string fbxPath)
    {
        AnimationClip best = null;
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
        {
            var clip = obj as AnimationClip;
            if (clip == null || clip.name.StartsWith("__preview__")) continue;
            if (best == null || clip.length > best.length) best = clip;
        }
        return best;
    }

    /// <summary>AnimatorController: Running default + trigger states for pass/shoot/tackle/dive/catch.</summary>
    public static AnimatorController BuildPlayerAnimator()
    {
        Directory.CreateDirectory("Assets/Art/Mixamo");
        string path = "Assets/Art/Mixamo/PlayerAnimator.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            AssetDatabase.DeleteAsset(path);
        var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
        foreach (var t in new[] { "Pass", "Shoot", "Tackle", "Dive", "Catch" })
            controller.AddParameter(t, AnimatorControllerParameterType.Trigger);

        var sm = controller.layers[0].stateMachine;
        var runState = sm.AddState("Running");
        runState.motion = FindClip(MixamoDir + "/Running.fbx");
        sm.defaultState = runState;

        var map = new Dictionary<string, string>
        {
            { "Pass", "Soccer_Pass.fbx" },
            { "Shoot", "Soccer_Penalty_Kick.fbx" },
            { "Tackle", "Soccer_Tackle.fbx" },
            { "Dive", "Goalkeeper_Diving_Save.fbx" },
            { "Catch", "Goalkeeper_Catch.fbx" },
        };
        foreach (var kv in map)
        {
            var state = sm.AddState(kv.Key);
            state.motion = FindClip(MixamoDir + "/" + kv.Value);
            var toState = sm.AddAnyStateTransition(state);
            toState.AddCondition(AnimatorConditionMode.If, 0f, kv.Key);
            toState.hasExitTime = false;
            toState.duration = 0.08f;
            toState.canTransitionToSelf = false;
            var back = state.AddTransition(runState);
            back.hasExitTime = true;
            back.exitTime = 0.92f;
            back.duration = 0.15f;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("INTEGRATE_ANIMATOR_OK run=" + (runState.motion != null));
        return controller;
    }

    /// <summary>Instantiate Mixamo character (Running.fbx mesh) as child, tint kit color, attach animator.</summary>
    public static Animator AttachCharacter(Transform playerRoot, Material kitMaterial, AnimatorController controller)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MixamoDir + "/Running.fbx");
        if (prefab == null) { Debug.LogWarning("INTEGRATE_MISSING_CHARACTER"); return null; }
        var character = Object.Instantiate(prefab, playerRoot, false);
        character.name = "MixamoCharacter";
        character.transform.localPosition = Vector3.zero;
        character.transform.localRotation = Quaternion.identity;
        character.transform.localScale = Vector3.one;

        // Normalize height to ~1.8m regardless of FBX units.
        var b = ComputeBounds(character);
        if (b.size.y > 0.01f)
        {
            float s = 1.92f / b.size.y;
            character.transform.localScale = Vector3.one * s;
            b = ComputeBounds(character);
            character.transform.position += new Vector3(
                playerRoot.position.x - b.center.x,
                playerRoot.position.y - b.min.y,
                playerRoot.position.z - b.center.z);
        }

        foreach (var r in character.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                // Keep skin/hair/shoes/eyes so the player looks like a real footballer, kit color elsewhere.
                if (mn.Contains("skin") || mn.Contains("hair") || mn.Contains("shoe") || mn.Contains("eye") || mn.Contains("face") || mn.Contains("head"))
                    continue;
                mats[i] = kitMaterial;
            }
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        foreach (var col in character.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(col);

        var animator = character.GetComponent<Animator>();
        if (animator == null) animator = character.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return animator;
    }
}
