using System.Collections.Generic;
using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Mobile-optimized articulated footballer builder (athletic body, head, hair, face features,
    /// collar/sleeves jersey, shorts, socks, cleats with studs, GK gloves) + procedural animation rig.
    /// Designed as a crisp ~1.8m humanoid fallback/upgrade (~2.5k tris vs 49k Mixamo FBX)
    /// so all 22 players stay lightweight and smooth on budget Android phones.
    /// </summary>
    public class ArticulatedPlayerRig : MonoBehaviour
    {
        public Transform hips;
        public Transform torso;
        public Transform head;
        public Transform leftArm, rightArm;
        public Transform leftLeg, rightLeg;
        public Transform leftShin, rightShin;

        private Vector3 _lastPos;
        private float _cycle;
        private float _actionTimer;
        private string _action = "";
        private float _baseHipsY = 0.94f;

        private void Start()
        {
            _lastPos = transform.position;
            if (hips != null) _baseHipsY = hips.localPosition.y;
        }

        public void TriggerAction(string actionName, float duration = 0.45f)
        {
            _action = actionName;
            _actionTimer = duration;
        }

        private void LateUpdate()
        {
            if (hips == null || leftLeg == null || rightLeg == null) return;

            float dt = Time.deltaTime;
            float speed = dt > 0.0001f
                ? Vector3.ProjectOnPlane(transform.position - _lastPos, Vector3.up).magnitude / dt
                : 0f;
            _lastPos = transform.position;

            if (_actionTimer > 0f)
            {
                _actionTimer -= dt;
                float p = 1f - Mathf.Clamp01(_actionTimer / 0.45f);
                ApplyActionPose(p);
                return;
            }

            if (speed < 0.2f)
            {
                // Natural athletic idle breathing
                float breathe = Mathf.Sin(Time.time * 2.4f);
                hips.localPosition = new Vector3(0f, _baseHipsY + breathe * 0.012f, 0f);
                hips.localRotation = Quaternion.identity;
                if (torso != null) torso.localRotation = Quaternion.Euler(4f + breathe * 1.5f, 0f, 0f);
                leftLeg.localRotation = Quaternion.Euler(-4f, 0f, -3f);
                rightLeg.localRotation = Quaternion.Euler(4f, 0f, 3f);
                if (leftShin != null) leftShin.localRotation = Quaternion.Euler(8f, 0f, 0f);
                if (rightShin != null) rightShin.localRotation = Quaternion.Euler(8f, 0f, 0f);
                if (leftArm != null) leftArm.localRotation = Quaternion.Euler(10f, 0f, -12f);
                if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-6f, 0f, 12f);
                return;
            }

            float freq = Mathf.Lerp(5.5f, 11.5f, Mathf.Clamp01(speed / 8f));
            _cycle += dt * freq;
            float swing = Mathf.Sin(_cycle);
            float amp = Mathf.Lerp(18f, 44f, Mathf.Clamp01(speed / 8f));

            hips.localPosition = new Vector3(0f, _baseHipsY + Mathf.Abs(Mathf.Cos(_cycle)) * 0.055f, 0f);
            hips.localRotation = Quaternion.Euler(0f, swing * 4f, swing * 2f);
            if (torso != null) torso.localRotation = Quaternion.Euler(Mathf.Lerp(6f, 16f, speed / 8f), -swing * 6f, 0f);

            leftLeg.localRotation = Quaternion.Euler(swing * amp, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-swing * amp, 0f, 0f);
            if (leftShin != null) leftShin.localRotation = Quaternion.Euler(Mathf.Max(0f, -swing) * 48f + 6f, 0f, 0f);
            if (rightShin != null) rightShin.localRotation = Quaternion.Euler(Mathf.Max(0f, swing) * 48f + 6f, 0f, 0f);

            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-swing * amp * 0.72f, 0f, -14f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(swing * amp * 0.72f, 0f, 14f);
        }

        private void ApplyActionPose(float p)
        {
            float arc = Mathf.Sin(p * Mathf.PI);
            switch (_action)
            {
                case "Shoot":
                    if (torso != null) torso.localRotation = Quaternion.Euler(-8f * arc, -14f * arc, 0f);
                    rightLeg.localRotation = Quaternion.Euler(Mathf.Lerp(-35f, 62f, p) * arc, 0f, 0f);
                    if (rightShin != null) rightShin.localRotation = Quaternion.Euler(Mathf.Lerp(55f, 6f, p), 0f, 0f);
                    leftLeg.localRotation = Quaternion.Euler(12f * arc, 0f, -6f);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-38f * arc, 0f, -35f * arc);
                    if (rightArm != null) rightArm.localRotation = Quaternion.Euler(28f * arc, 0f, 22f * arc);
                    break;
                case "Pass":
                    rightLeg.localRotation = Quaternion.Euler(38f * arc, -12f * arc, 0f);
                    if (rightShin != null) rightShin.localRotation = Quaternion.Euler(12f * arc, 0f, 0f);
                    if (torso != null) torso.localRotation = Quaternion.Euler(6f * arc, 8f * arc, 0f);
                    break;
                case "Tackle":
                    hips.localPosition = new Vector3(0f, Mathf.Lerp(_baseHipsY, 0.34f, arc), 0f);
                    hips.localRotation = Quaternion.Euler(-48f * arc, 0f, 0f);
                    rightLeg.localRotation = Quaternion.Euler(68f * arc, 0f, 0f);
                    leftLeg.localRotation = Quaternion.Euler(-20f * arc, 0f, -15f);
                    break;
                case "Dive":
                    hips.localPosition = new Vector3(0f, Mathf.Lerp(_baseHipsY, 1.15f, arc), 0f);
                    hips.localRotation = Quaternion.Euler(0f, 0f, -78f * arc);
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-150f * arc, 0f, -20f);
                    if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-150f * arc, 0f, 20f);
                    break;
                case "Catch":
                    if (leftArm != null) leftArm.localRotation = Quaternion.Euler(-105f * arc, 12f * arc, -10f);
                    if (rightArm != null) rightArm.localRotation = Quaternion.Euler(-105f * arc, -12f * arc, 10f);
                    break;
            }
        }
    }

    public static class RealisticPlayerBuilder
    {
        private static Shader _cachedShader;
        private static readonly List<Material> Cache = new List<Material>();

        public static GameObject BuildPlayerModel(
            string name,
            Color jerseyColor,
            Color shortsColor,
            Color socksColor,
            Color skinColor,
            Color hairColor,
            Color bootColor,
            bool isGoalkeeper,
            Transform parent = null,
            int hairStyle = 0, bool beard = false,
            float heightScale = 1f, float buildScale = 1f)
        {
            var root = new GameObject(name);
            if (parent != null) root.transform.SetParent(parent, false);
            root.transform.localScale = new Vector3(buildScale, heightScale, buildScale);

            var rig = root.AddComponent<ArticulatedPlayerRig>();

            Material mJersey = MakeMat(jerseyColor, 0.25f);
            Material mShorts = MakeMat(shortsColor, 0.2f);
            Material mSocks = MakeMat(socksColor, 0.15f);
            Material mSkin = MakeMat(skinColor, 0.18f);
            Material mHair = MakeMat(hairColor, 0.12f);
            Material mBoot = MakeMat(bootColor, 0.45f);
            Material mWhite = MakeMat(new Color(0.95f, 0.96f, 0.98f), 0.25f);
            Material mEye = MakeMat(new Color(0.08f, 0.08f, 0.10f), 0.6f);
            Material mGlove = MakeMat(new Color(0.98f, 0.98f, 0.98f), 0.2f);

            // Hips / Pelvis + Shorts waist
            var hips = new GameObject("Hips").transform;
            hips.SetParent(root.transform, false);
            hips.localPosition = new Vector3(0f, 0.94f, 0f);
            rig.hips = hips;
            Part(PrimitiveType.Capsule, "Pelvis", hips, new Vector3(0f, 0f, 0f), new Vector3(0.34f, 0.10f, 0.24f), mShorts);

            // Athletic Torso + Collar + Number Badge
            var torso = new GameObject("Torso").transform;
            torso.SetParent(hips, false);
            torso.localPosition = new Vector3(0f, 0.09f, 0f);
            rig.torso = torso;

            Part(PrimitiveType.Capsule, "Chest", torso, new Vector3(0f, 0.27f, 0f), new Vector3(0.40f, 0.24f, 0.26f), mJersey);
            Part(PrimitiveType.Capsule, "Waist", torso, new Vector3(0f, 0.07f, 0f), new Vector3(0.32f, 0.11f, 0.22f), mJersey);
            Part(PrimitiveType.Sphere, "ShoulderL", torso, new Vector3(-0.21f, 0.43f, 0f), new Vector3(0.15f, 0.14f, 0.15f), mJersey);
            Part(PrimitiveType.Sphere, "ShoulderR", torso, new Vector3(0.21f, 0.43f, 0f), new Vector3(0.15f, 0.14f, 0.15f), mJersey);
            Part(PrimitiveType.Cube, "ChestStripe", torso, new Vector3(0f, 0.34f, 0.125f), new Vector3(0.34f, 0.055f, 0.02f), mWhite);
            Part(PrimitiveType.Cube, "Crest", torso, new Vector3(-0.10f, 0.42f, 0.128f), new Vector3(0.055f, 0.07f, 0.015f), mWhite);
            Part(PrimitiveType.Cylinder, "Collar", torso, new Vector3(0f, 0.49f, 0f), new Vector3(0.18f, 0.03f, 0.17f), mWhite);
            Part(PrimitiveType.Cube, "ShoulderTrimL", torso, new Vector3(-0.20f, 0.44f, 0f), new Vector3(0.06f, 0.08f, 0.22f), mWhite);
            Part(PrimitiveType.Cube, "ShoulderTrimR", torso, new Vector3(0.20f, 0.44f, 0f), new Vector3(0.06f, 0.08f, 0.22f), mWhite);
            Part(PrimitiveType.Cube, "BackBadge", torso, new Vector3(0f, 0.28f, -0.118f), new Vector3(0.18f, 0.22f, 0.01f), mWhite);

            // Neck + Head + Hair + Face Features (eyes, nose, eyebrows, ears)
            Part(PrimitiveType.Cylinder, "Neck", torso, new Vector3(0f, 0.54f, 0f), new Vector3(0.11f, 0.06f, 0.11f), mSkin);
            var head = new GameObject("Head").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0f, 0.69f, 0f);
            rig.head = head;

            Part(PrimitiveType.Sphere, "Cranium", head, Vector3.zero, new Vector3(0.205f, 0.245f, 0.22f), mSkin);
            Part(PrimitiveType.Sphere, "Jaw", head, new Vector3(0f, -0.075f, 0.025f), new Vector3(0.155f, 0.13f, 0.17f), mSkin);
            if (hairStyle == 1) // mohawk / fade top
            {
                Part(PrimitiveType.Cube, "HairMohawk", head, new Vector3(0f, 0.13f, -0.01f), new Vector3(0.07f, 0.09f, 0.20f), mHair);
                Part(PrimitiveType.Sphere, "HairSides", head, new Vector3(0f, 0.06f, -0.03f), new Vector3(0.215f, 0.14f, 0.225f), mHair);
            }
            else if (hairStyle == 2) // curly
            {
                for (int hi = 0; hi < 7; hi++)
                {
                    float a = hi * 0.9f;
                    Part(PrimitiveType.Sphere, "HairCurl" + hi, head,
                        new Vector3(Mathf.Sin(a) * 0.075f, 0.105f + Mathf.Cos(a * 2f) * 0.018f, Mathf.Cos(a) * 0.07f - 0.02f),
                        Vector3.one * 0.085f, mHair);
                }
            }
            else if (hairStyle != 3) // 3 = bald
            {
                Part(PrimitiveType.Sphere, "HairCap", head, new Vector3(0f, 0.06f, -0.025f), new Vector3(0.22f, 0.17f, 0.23f), mHair);
                Part(PrimitiveType.Cube, "HairFront", head, new Vector3(0f, 0.10f, 0.055f), new Vector3(0.17f, 0.055f, 0.10f), mHair);
            }
            if (beard)
                Part(PrimitiveType.Sphere, "Beard", head, new Vector3(0f, -0.085f, 0.055f), new Vector3(0.16f, 0.12f, 0.15f), mHair);
            Part(PrimitiveType.Sphere, "EarL", head, new Vector3(-0.105f, 0f, -0.01f), new Vector3(0.03f, 0.06f, 0.04f), mSkin);
            Part(PrimitiveType.Sphere, "EarR", head, new Vector3(0.105f, 0f, -0.01f), new Vector3(0.03f, 0.06f, 0.04f), mSkin);
            Part(PrimitiveType.Sphere, "EyeWhiteL", head, new Vector3(-0.042f, 0.018f, 0.098f), new Vector3(0.034f, 0.024f, 0.018f), mWhite);
            Part(PrimitiveType.Sphere, "EyeWhiteR", head, new Vector3(0.042f, 0.018f, 0.098f), new Vector3(0.034f, 0.024f, 0.018f), mWhite);
            Part(PrimitiveType.Sphere, "EyeL", head, new Vector3(-0.042f, 0.018f, 0.108f), new Vector3(0.018f, 0.018f, 0.012f), mEye);
            Part(PrimitiveType.Sphere, "EyeR", head, new Vector3(0.042f, 0.018f, 0.108f), new Vector3(0.018f, 0.018f, 0.012f), mEye);
            Part(PrimitiveType.Cube, "Mouth", head, new Vector3(0f, -0.062f, 0.102f), new Vector3(0.045f, 0.010f, 0.012f), mEye);
            Part(PrimitiveType.Cube, "BrowL", head, new Vector3(-0.042f, 0.042f, 0.098f), new Vector3(0.04f, 0.012f, 0.014f), mHair);
            Part(PrimitiveType.Cube, "BrowR", head, new Vector3(0.042f, 0.042f, 0.098f), new Vector3(0.04f, 0.012f, 0.014f), mHair);
            Part(PrimitiveType.Cube, "Nose", head, new Vector3(0f, -0.012f, 0.106f), new Vector3(0.028f, 0.045f, 0.032f), mSkin);

            // Arms (Sleeves + Forearms + Hands / GK Gloves)
            rig.leftArm = BuildArm("LeftArm", torso, -0.24f, mJersey, mSkin, isGoalkeeper ? mGlove : mSkin, isGoalkeeper);
            rig.rightArm = BuildArm("RightArm", torso, 0.24f, mJersey, mSkin, isGoalkeeper ? mGlove : mSkin, isGoalkeeper);

            // Legs (Shorts thigh + Knee + Socks shin + Cleats + Studs)
            var (lThigh, lShin) = BuildLeg("LeftLeg", hips, -0.105f, mShorts, mSkin, mSocks, mBoot, mWhite);
            var (rThigh, rShin) = BuildLeg("RightLeg", hips, 0.105f, mShorts, mSkin, mSocks, mBoot, mWhite);
            rig.leftLeg = lThigh; rig.leftShin = lShin;
            rig.rightLeg = rThigh; rig.rightShin = rShin;

            return root;
        }

        private static Transform BuildArm(string label, Transform torso, float xOffset, Material sleeve, Material skin, Material handMat, bool hasGlove)
        {
            var arm = new GameObject(label).transform;
            arm.SetParent(torso, false);
            arm.localPosition = new Vector3(xOffset, 0.42f, 0f);
            Part(PrimitiveType.Capsule, "Sleeve", arm, new Vector3(0f, -0.10f, 0f), new Vector3(0.125f, 0.11f, 0.125f), sleeve);
            Part(PrimitiveType.Capsule, "UpperArm", arm, new Vector3(0f, -0.24f, 0.005f), new Vector3(0.095f, 0.11f, 0.095f), skin);
            Part(PrimitiveType.Sphere, "Elbow", arm, new Vector3(0f, -0.335f, 0f), Vector3.one * 0.075f, skin);
            Part(PrimitiveType.Capsule, "Forearm", arm, new Vector3(0f, -0.43f, 0.01f), new Vector3(0.080f, 0.11f, 0.080f), skin);
            Part(PrimitiveType.Sphere, "Hand", arm, new Vector3(0f, -0.56f, 0.015f),
                hasGlove ? new Vector3(0.115f, 0.15f, 0.075f) : new Vector3(0.075f, 0.105f, 0.045f), handMat);
            return arm;
        }

        private static (Transform thigh, Transform shin) BuildLeg(
            string label, Transform hips, float xOffset,
            Material shorts, Material skin, Material socks, Material boot, Material trim)
        {
            var thigh = new GameObject(label).transform;
            thigh.SetParent(hips, false);
            thigh.localPosition = new Vector3(xOffset, -0.05f, 0f);

            Part(PrimitiveType.Capsule, "ShortsLeg", thigh, new Vector3(0f, -0.16f, 0f), new Vector3(0.155f, 0.18f, 0.155f), shorts);
            Part(PrimitiveType.Capsule, "ThighSkin", thigh, new Vector3(0f, -0.34f, 0f), new Vector3(0.12f, 0.10f, 0.12f), skin);

            var shin = new GameObject(label + "_Shin").transform;
            shin.SetParent(thigh, false);
            shin.localPosition = new Vector3(0f, -0.42f, 0f);

            Part(PrimitiveType.Sphere, "Knee", shin, new Vector3(0f, -0.01f, 0.03f), Vector3.one * 0.105f, skin);
            Part(PrimitiveType.Capsule, "Calf", shin, new Vector3(0f, -0.16f, -0.015f), new Vector3(0.115f, 0.13f, 0.115f), socks);
            Part(PrimitiveType.Capsule, "Sock", shin, new Vector3(0f, -0.30f, 0f), new Vector3(0.095f, 0.13f, 0.095f), socks);
            Part(PrimitiveType.Cylinder, "SockStripe", shin, new Vector3(0f, -0.05f, 0f), new Vector3(0.112f, 0.025f, 0.112f), trim);

            // Football cleat (boot body + toe cap + heel + studs)
            Part(PrimitiveType.Cube, "BootBody", shin, new Vector3(0f, -0.44f, 0.045f), new Vector3(0.105f, 0.085f, 0.22f), boot);
            Part(PrimitiveType.Sphere, "BootToe", shin, new Vector3(0f, -0.455f, 0.15f), new Vector3(0.10f, 0.07f, 0.10f), boot);
            Part(PrimitiveType.Cube, "BootSole", shin, new Vector3(0f, -0.485f, 0.055f), new Vector3(0.108f, 0.02f, 0.245f), trim);
            return (thigh, shin);
        }

        private static void Part(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // 22 humans x ~40 parts: casting is too heavy / crashes headless shadow jobs
            }
        }

        private static Material MakeMat(Color color, float smoothness)
        {
            if (_cachedShader == null)
            {
                // Built-in pipeline project: URP Lit renders magenta here.
                _cachedShader =
                    Shader.Find("Standard") ??
                    Shader.Find("Sprites/Default");
            }
            var mat = new Material(_cachedShader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            Cache.Add(mat);
            return mat;
        }
    }
}
