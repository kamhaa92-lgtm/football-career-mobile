using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class AssetProbe2
{
    public static void ProbeStadium()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Sketchfab/Stadium/EuroArena.fbx");
        var go = Object.Instantiate(prefab);
        var rows = new List<string>();
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>();
            long tris = mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
            rows.Add($"{tris}|{r.name}|size={r.bounds.size}|center={r.bounds.center}|mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "null")}");
        }
        rows.Sort((a, b) => long.Parse(b.Split('|')[0]).CompareTo(long.Parse(a.Split('|')[0])));
        foreach (var row in rows) Debug.Log("STADIUM_PART " + row);
        Debug.Log("STADIUM_PROBE_DONE parts=" + rows.Count);
        Object.DestroyImmediate(go);
    }
}
