#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FootballCareer.Unity.Editor
{
    /// <summary>
    /// One-click Unity Editor repair tool for MatchScene.unity:
    ///   - Lifts buried MowingStripe* planes above Pitch (0.015 -> 0.025)
    ///   - Disables EuroArenaStadium negative-scale blockers in camera corridor
    ///   - Fixes Main Camera position, rotation, FOV, near/far clip planes, ClearFlags
    ///   - Attaches MatchSceneDiagnosticAndRepair if missing
    ///   - Reports triangle budget warnings for Android devices
    /// </summary>
    public static class MatchSceneRepairTool
    {
        [MenuItem("Football Empire/Repair MatchScene & Audit Mobile Perf")]
        public static void RepairActiveMatchScene()
        {
            int fixes = 0;

            // 1) Lift buried MowingStripe* planes
            for (int i = 0; i <= 12; i++)
            {
                var stripe = GameObject.Find($"MowingStripe{i}");
                if (stripe == null) continue;
                Undo.RecordObject(stripe.transform, "Lift MowingStripe");
                var p = stripe.transform.position;
                stripe.transform.position = new Vector3(p.x, 0.025f, p.z);
                fixes++;
            }

            // 2) Check Pitch Y
            var pitch = GameObject.Find("Pitch");
            if (pitch != null)
            {
                Undo.RecordObject(pitch.transform, "Center Pitch");
                pitch.SetActive(true);
                var p = pitch.transform.position;
                pitch.transform.position = new Vector3(0f, 0.02f, 0f);
                fixes++;
            }

            // 3) Main Camera safe broadcast setup
            var camGo = GameObject.Find("Main Camera");
            if (camGo != null)
            {
                var cam = camGo.GetComponent<Camera>();
                if (cam != null)
                {
                    Undo.RecordObject(camGo.transform, "Fix Match Camera Transform");
                    Undo.RecordObject(cam, "Fix Match Camera Settings");
                    camGo.tag = "MainCamera";
                    camGo.transform.position = new Vector3(0f, 19f, -34f);
                    camGo.transform.LookAt(Vector3.zero);
                    cam.fieldOfView = 46f;
                    cam.nearClipPlane = 0.4f;
                    cam.farClipPlane = 450f;
                    cam.cullingMask = ~0;
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = new Color(0.11f, 0.22f, 0.39f, 1f);
                    cam.depth = 0f;
                    fixes++;
                }
            }

            // 4) Hide EuroArenaStadium negative-scale blocker renderers near z < -26
            var stadium = GameObject.Find("EuroArenaStadium");
            if (stadium != null)
            {
                foreach (Transform child in stadium.transform)
                {
                    bool neg = child.localScale.x < 0f || child.localScale.y < 0f || child.localScale.z < 0f;
                    if (neg && (child.name.StartsWith("Plane") || child.name.StartsWith("Cube.03")))
                    {
                        var r = child.GetComponent<Renderer>();
                        if (r != null && r.bounds.center.z < -26f)
                        {
                            Undo.RecordObject(r, "Disable Stadium Blocker");
                            r.enabled = false;
                            fixes++;
                        }
                    }
                }
            }

            // 5) Attach MatchSceneDiagnosticAndRepair to Managers
            var managers = GameObject.Find("Managers") ?? new GameObject("Managers");
            if (managers.GetComponent<MatchSceneDiagnosticAndRepair>() == null)
            {
                Undo.AddComponent<MatchSceneDiagnosticAndRepair>(managers);
                fixes++;
            }

            // 6) Audit mobile triangle count
            long totalTris = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (mf.sharedMesh != null) totalTris += mf.sharedMesh.triangles.Length / 3;
            }
            foreach (var smr in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (smr.sharedMesh != null) totalTris += smr.sharedMesh.triangles.Length / 3;
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Football Empire Repair] Applied {fixes} scene fixes. Total scene triangles: {totalTris:N0} " +
                      (totalTris > 500_000 ? "(HIGH for mobile! Decimate stadium/players or enable LODs for budget Android devices!)" : "(OK for mobile)"));
        }
    }
}
#endif
