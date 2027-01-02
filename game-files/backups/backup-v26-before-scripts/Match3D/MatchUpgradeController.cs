using System.Collections.Generic;
using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Antigravity upgrade pass (v1.8): real-looking kits/faces/hair/numbers on the
    /// Mixamo players, single goal per end (primitive posts hidden, Sketchfab net
    /// goal kept), richer pitch + ad boards + crowd banks + floodlights, and
    /// broadcast-grade graphics settings. Runs at runtime so the baked scene
    /// stays untouched; ApplyAll() is also callable from editor QA.
    /// </summary>
    public class MatchUpgradeController : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Spawn()
        {
            if (FindFirstObjectByType<MatchUpgradeController>() == null)
                new GameObject("MatchUpgrade").AddComponent<MatchUpgradeController>();
        }

        private readonly List<BoneFollower> _followers = new List<BoneFollower>();
        private bool _applied;

        private void Start() => ApplyAll();

        private void LateUpdate()
        {
            foreach (var f in _followers) if (f != null) f.Snap();
        }

        public void SnapAll()
        {
            foreach (var f in _followers) if (f != null) f.Snap();
        }

        public void ApplyAll()
        {
            if (_applied) { SnapAll(); return; }
            _applied = true;
            ApplyGraphics();
            FixDuplicateGoals();
            DressPlayers();
            UpgradePitch();
            AddBoardsCrowdFloodlights();
            SnapAll();
            Debug.Log("[FE Upgrade] kits/goals/pitch/crowd applied, followers=" + _followers.Count);
        }

        // ---------------- Graphics ----------------
        private static void ApplyGraphics()
        {
            QualitySettings.antiAliasing = 2;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.shadowDistance = 140f;
            QualitySettings.shadowResolution = ShadowResolution.High;
            RenderSettings.ambientLight = new Color(0.42f, 0.47f, 0.55f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.10f, 0.18f, 0.34f);
            RenderSettings.fogStartDistance = 160f;
            RenderSettings.fogEndDistance = 420f;
            var sun = FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.intensity = 1.12f;
                sun.color = new Color(1f, 0.98f, 0.92f);
                sun.shadows = LightShadows.Soft;
            }
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = new Color(0.05f, 0.10f, 0.24f);
        }

        // ---------------- Duplicate goals ----------------
        private static void FixDuplicateGoals()
        {
            // Primitive posts/crossbar overlapped the Sketchfab net goal (double
            // goal in Mohammed's screenshots). Keep colliders, hide visuals.
            foreach (var name in new[] { "GoalHome", "GoalAway" })
            {
                var goal = GameObject.Find(name);
                if (goal == null) continue;
                foreach (var r in goal.GetComponentsInChildren<Renderer>(true))
                {
                    string n = r.gameObject.name;
                    if (n == "PostL" || n == "PostR" || n == "Crossbar")
                        r.enabled = false;
                }
            }
        }

        // ---------------- Player kits / faces / hair / numbers ----------------
        private static readonly int[] ShirtNumbers = { 1, 2, 3, 4, 5, 6, 7, 8, 11, 9, 10 };
        private static readonly Color[] SkinTones =
        {
            new Color(0.96f, 0.76f, 0.60f), new Color(0.85f, 0.62f, 0.45f),
            new Color(0.72f, 0.50f, 0.36f), new Color(0.55f, 0.38f, 0.27f),
            new Color(0.40f, 0.27f, 0.19f)
        };
        private static readonly Color[] HairColors =
        {
            new Color(0.05f, 0.04f, 0.04f), new Color(0.16f, 0.10f, 0.06f),
            new Color(0.35f, 0.22f, 0.10f), new Color(0.75f, 0.60f, 0.35f)
        };

        private void DressPlayers()
        {
            var rng = new System.Random(20261231);
            DressTeam("HomeTeam", new Color(0.78f, 0.08f, 0.12f), Color.white,
                      new Color(0.95f, 0.75f, 0.10f), rng);
            DressTeam("AwayTeam", new Color(0.08f, 0.28f, 0.85f), new Color(0.05f, 0.05f, 0.08f),
                      new Color(0.10f, 0.75f, 0.35f), rng);
        }

        private void DressTeam(string teamName, Color shirt, Color shorts, Color gkShirt, System.Random rng)
        {
            var team = GameObject.Find(teamName);
            if (team == null) return;
            var shirtMat = Mat(shirt);
            var shortsMat = Mat(shorts);
            var gkMat = Mat(gkShirt);
            var whiteMat = Mat(Color.white);
            var blackMat = Mat(new Color(0.04f, 0.04f, 0.05f));
            var goldMat = Mat(new Color(0.95f, 0.72f, 0.08f));

            for (int i = 0; i < team.transform.childCount && i < 11; i++)
            {
                var root = team.transform.GetChild(i);
                bool gk = i == 0;
                var kit = gk ? gkMat : shirtMat;
                var skin = Mat(SkinTones[rng.Next(SkinTones.Length)]);
                var hair = Mat(HairColors[rng.Next(HairColors.Length)]);

                var spine = FindBone(root, "mixamorig:Spine1") ?? root;
                var hips = FindBone(root, "mixamorig:Hips") ?? root;
                var head = FindBone(root, "mixamorig:Head") ?? root;
                var lLeg = FindBone(root, "mixamorig:LeftLeg");
                var rLeg = FindBone(root, "mixamorig:RightLeg");
                var lHand = FindBone(root, "mixamorig:LeftHand");
                var rHand = FindBone(root, "mixamorig:RightHand");
                var lFoot = FindBone(root, "mixamorig:LeftFoot");
                var rFoot = FindBone(root, "mixamorig:RightFoot");

                // Jersey torso + chest stripe + back number
                AddPiece(root, spine, PrimitiveType.Capsule, kit,
                    new Vector3(0f, 0.23f, 0f), new Vector3(0.43f, 0.22f, 0.29f));
                AddPiece(root, spine, PrimitiveType.Cube, goldMat,
                    new Vector3(0f, 0.32f, 0.145f), new Vector3(0.40f, 0.06f, 0.03f));
                AddNumber(root, spine, ShirtNumbers[i]);
                // Shorts
                AddPiece(root, hips, PrimitiveType.Cube, gk ? blackMat : shortsMat,
                    new Vector3(0f, 0.01f, 0f), new Vector3(0.38f, 0.24f, 0.29f));
                // Socks
                if (lLeg != null) AddPiece(root, lLeg, PrimitiveType.Cylinder, kit,
                    new Vector3(0f, -0.24f, 0f), new Vector3(0.135f, 0.22f, 0.135f));
                if (rLeg != null) AddPiece(root, rLeg, PrimitiveType.Cylinder, kit,
                    new Vector3(0f, -0.24f, 0f), new Vector3(0.135f, 0.22f, 0.135f));
                // Face + hair + eyes
                AddPiece(root, head, PrimitiveType.Sphere, skin,
                    new Vector3(0f, 0.10f, 0.01f), new Vector3(0.30f, 0.35f, 0.31f));
                if (rng.Next(5) != 0) // some bald
                    AddPiece(root, head, PrimitiveType.Sphere, hair,
                        new Vector3(0f, 0.19f, -0.03f), new Vector3(0.315f, 0.21f, 0.325f));
                AddPiece(root, head, PrimitiveType.Sphere, blackMat,
                    new Vector3(-0.058f, 0.11f, 0.145f), Vector3.one * 0.032f);
                AddPiece(root, head, PrimitiveType.Sphere, blackMat,
                    new Vector3(0.058f, 0.11f, 0.145f), Vector3.one * 0.032f);
                // Hands + boots
                if (lHand != null) AddPiece(root, lHand, PrimitiveType.Sphere, skin,
                    Vector3.zero, Vector3.one * 0.13f);
                if (rHand != null) AddPiece(root, rHand, PrimitiveType.Sphere, skin,
                    Vector3.zero, Vector3.one * 0.13f);
                if (lFoot != null) AddPiece(root, lFoot, PrimitiveType.Cube, blackMat,
                    new Vector3(0f, -0.04f, 0.06f), new Vector3(0.11f, 0.07f, 0.25f));
                if (rFoot != null) AddPiece(root, rFoot, PrimitiveType.Cube, blackMat,
                    new Vector3(0f, -0.04f, 0.06f), new Vector3(0.11f, 0.07f, 0.25f));
                _ = whiteMat;
            }
        }

        private void AddNumber(Transform root, Transform bone, int number)
        {
            var go = new GameObject("ShirtNumber" + number);
            var tm = go.AddComponent<TextMesh>();
            tm.text = number.ToString();
            tm.fontSize = 100;
            tm.characterSize = 0.034f;
            tm.fontStyle = FontStyle.Bold;
            tm.color = Color.white;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            var f = go.AddComponent<BoneFollower>();
            f.Init(root, bone, new Vector3(-0.05f, 0.26f, -0.165f), 0f);
            _followers.Add(f);
        }

        private void AddPiece(Transform root, Transform bone, PrimitiveType type, Material mat,
                              Vector3 offset, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "KitPiece";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var f = go.AddComponent<BoneFollower>();
            f.Init(root, bone, offset, 0f);
            _followers.Add(f);
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == boneName) return t;
            return null;
        }

        // ---------------- Pitch / boards / crowd / floodlights ----------------
        private static void UpgradePitch()
        {
            var pitch = GameObject.Find("Pitch");
            if (pitch != null)
            {
                var r = pitch.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = Mat(new Color(0.03f, 0.24f, 0.08f));
            }
            var stripeMat = Mat(new Color(0.05f, 0.34f, 0.11f));
            for (int i = 0; i < 10; i++)
            {
                var s = GameObject.Find("MowingStripe" + i);
                if (s != null) s.GetComponent<Renderer>().sharedMaterial = stripeMat;
            }
            // Penalty + center spots
            var white = Mat(Color.white);
            foreach (var pos in new[] { Vector3.zero, new Vector3(-41.5f, 0f, 0f), new Vector3(41.5f, 0f, 0f) })
            {
                var spot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                spot.name = "PitchSpot";
                Destroy(spot.GetComponent<Collider>());
                spot.transform.position = pos + Vector3.up * 0.03f;
                spot.transform.localScale = new Vector3(0.45f, 0.012f, 0.45f);
                spot.GetComponent<Renderer>().sharedMaterial = white;
            }
        }

        private static void AddBoardsCrowdFloodlights()
        {
            if (GameObject.Find("AdBoards") != null) return;
            var boards = new GameObject("AdBoards");
            var navy = Mat(new Color(0.03f, 0.07f, 0.20f));
            var gold = Mat(new Color(0.95f, 0.72f, 0.08f));
            var emerald = Mat(new Color(0.05f, 0.45f, 0.28f));
            var mats = new[] { navy, gold, emerald, navy };
            string[] texts = { "FOOTBALL EMPIRE", "PLAY • COMPETE • WIN", "FOOTBALL EMPIRE", "CAREER MODE" };

            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 8; i++)
                {
                    float x = -49f + i * 14f;
                    var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    board.name = "AdBoard";
                    Destroy(board.GetComponent<Collider>());
                    board.transform.SetParent(boards.transform, false);
                    board.transform.position = new Vector3(x, 0.55f, side * 38.5f);
                    board.transform.localScale = new Vector3(13.6f, 1.1f, 0.25f);
                    board.GetComponent<Renderer>().sharedMaterial = mats[i % mats.Length];

                    var label = new GameObject("AdText");
                    label.transform.SetParent(boards.transform, false);
                    label.transform.position = new Vector3(x, 0.55f, side * 38.5f - side * 0.16f);
                    label.transform.rotation = Quaternion.Euler(0f, side > 0 ? 0f : 180f, 0f);
                    var tm = label.AddComponent<TextMesh>();
                    tm.text = texts[i % texts.Length];
                    tm.fontSize = 90;
                    tm.characterSize = 0.072f;
                    tm.fontStyle = FontStyle.Bold;
                    tm.color = i % mats.Length == 1 ? new Color(0.03f, 0.07f, 0.20f) : Color.white;
                    tm.anchor = TextAnchor.MiddleCenter;
                }
            }

            // Crowd banks: procedural dot texture on tilted planes over the stands.
            var crowdTex = MakeCrowdTexture();
            var crowdMat = new Material(Shader.Find("Standard")) { mainTexture = crowdTex, mainTextureScale = new Vector2(7f, 2f) };
            crowdMat.SetFloat("_Glossiness", 0f);
            crowdMat.SetFloat("_Cull", 0f); // double-sided
            AddCrowdBank(boards.transform, crowdMat, new Vector3(0f, 13f, 40f),
                         Quaternion.Euler(-25f, 180f, 0f), new Vector3(175f, 26f, 1f));
            AddCrowdBank(boards.transform, crowdMat, new Vector3(-58f, 12f, 0f),
                         Quaternion.Euler(-18f, 90f, 0f), new Vector3(115f, 24f, 1f));
            AddCrowdBank(boards.transform, crowdMat, new Vector3(58f, 12f, 0f),
                         Quaternion.Euler(-18f, -90f, 0f), new Vector3(115f, 24f, 1f));

            // Floodlight glow quads at the four corners
            var glowMat = new Material(Shader.Find("Sprites/Default"))
            {
                color = new Color(1f, 0.98f, 0.88f, 0.85f),
                mainTexture = MakeGlowTexture()
            };
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
                glow.name = "FloodlightGlow";
                Destroy(glow.GetComponent<Collider>());
                glow.transform.SetParent(boards.transform, false);
                glow.transform.position = new Vector3(sx * 72f, 34f, sz * 58f);
                glow.transform.localScale = new Vector3(16f, 10f, 1f);
                glow.GetComponent<Renderer>().sharedMaterial = glowMat;
                glow.AddComponent<FaceCamera>();
            }
        }

        private static void AddCrowdBank(Transform parent, Material mat, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            var bank = GameObject.CreatePrimitive(PrimitiveType.Quad);
            bank.name = "CrowdBank";
            Destroy(bank.GetComponent<Collider>());
            bank.transform.SetParent(parent, false);
            bank.transform.position = pos;
            bank.transform.rotation = rot;
            bank.transform.localScale = scale;
            var r = bank.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Texture2D MakeCrowdTexture()
        {
            const int w = 512, h = 128;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, true);
            var rng = new System.Random(777);
            var palette = new[]
            {
                new Color(0.85f, 0.75f, 0.65f), new Color(0.80f, 0.15f, 0.15f),
                new Color(0.15f, 0.30f, 0.85f), new Color(0.95f, 0.85f, 0.20f),
                new Color(0.90f, 0.90f, 0.92f), new Color(0.15f, 0.60f, 0.35f),
                new Color(0.25f, 0.20f, 0.35f), new Color(0.95f, 0.55f, 0.20f)
            };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, new Color(0.08f, 0.12f, 0.28f));
            for (int i = 0; i < 9000; i++)
            {
                int x = rng.Next(w), y = rng.Next(h);
                var c = palette[rng.Next(palette.Length)];
                tex.SetPixel(x, y, c);
                if (x + 1 < w) tex.SetPixel(x + 1, y, c);
                if (y + 1 < h) tex.SetPixel(x, y + 1, c);
            }
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        private static Texture2D MakeGlowTexture()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.ARGB32, false);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(s / 2f, s / 2f)) / (s / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
            tex.Apply();
            return tex;
        }

        private static Material Mat(Color color)
        {
            var m = new Material(Shader.Find("Standard")) { color = color };
            m.SetFloat("_Glossiness", 0.25f);
            return m;
        }
    }

    /// <summary>Keeps a kit piece glued to a Mixamo bone (world-space, root-yaw aligned).</summary>
    public class BoneFollower : MonoBehaviour
    {
        private Transform _root;
        private Transform _bone;
        private Vector3 _offset;
        private float _extraYaw;

        public void Init(Transform root, Transform bone, Vector3 offset, float extraYaw)
        {
            _root = root; _bone = bone; _offset = offset; _extraYaw = extraYaw;
            Snap();
        }

        public void Snap()
        {
            if (_root == null || _bone == null) return;
            float yaw = _root.eulerAngles.y;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            transform.position = _bone.position + rot * _offset;
            transform.rotation = Quaternion.Euler(0f, yaw + _extraYaw, 0f);
        }
    }

    public class FaceCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;
        }
    }
}
