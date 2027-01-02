using UnityEditor;
using UnityEngine;

public static class AssetProbe
{
    public static void Probe()
    {
        AssetDatabase.Refresh();
        string[] paths =
        {
            "Assets/Art/Sketchfab/Stadium/EuroArena.fbx",
            "Assets/Art/Sketchfab/Goal/FootballGoalModern.fbx",
            "Assets/Art/Sketchfab/Ball/Ball.obj",
            "Assets/Art/Mixamo/Running.fbx",
            "Assets/Art/Mixamo/Soccer_Pass.fbx",
        };
        foreach (var path in paths)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { Debug.Log("PROBE_MISSING " + path); continue; }
            var go = Object.Instantiate(prefab);
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            long tris = 0;
            foreach (var r in renderers)
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                var smr = r as SkinnedMeshRenderer;
                var mf = r.GetComponent<MeshFilter>();
                var mesh = smr != null ? smr.sharedMesh : (mf != null ? mf.sharedMesh : null);
                if (mesh != null) tris += mesh.triangles.Length / 3;
            }
            Debug.Log($"PROBE {path} renderers={renderers.Length} tris={tris} center={b.center} size={b.size} min={b.min} max={b.max} rootScale={go.transform.localScale} rootRot={go.transform.rotation.eulerAngles}");
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (obj is AnimationClip clip)
                    Debug.Log($"PROBE_CLIP {path} name={clip.name} len={clip.length:0.00}");
            }
            Object.DestroyImmediate(go);
        }
        Debug.Log("PROBE_DONE");
    }
}
