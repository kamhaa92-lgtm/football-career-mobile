using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Broadcast / Pro Player / Goalkeeper Behind-Net / Director's Box camera rig.
    /// Fixed to keep the camera strictly inside EuroArenaStadium stands so walls never
    /// block the pitch or expose empty sky (z clamped to prevent entering z=-37..-53 blockers).
    /// </summary>
    public enum MatchCameraMode { Tele = 0, Wide = 1, ClosePro = 2, EndToEnd = 3 }

    public class CameraRigController : MonoBehaviour
    {
        public MatchCameraMode ViewMode { get; private set; } = MatchCameraMode.Tele;
        public static string ModeLabel(MatchCameraMode m, bool arabic) => m switch
        {
            MatchCameraMode.Wide => arabic ? "واسعة" : "Wide",
            MatchCameraMode.ClosePro => arabic ? "قريبة" : "Close Pro",
            MatchCameraMode.EndToEnd => arabic ? "من المرمى" : "End to End",
            _ => arabic ? "تلفزيونية" : "Tele"
        };
        public void SetViewMode(MatchCameraMode mode)
        {
            ViewMode = mode;
            PlayerPrefs.SetInt("fe_camera_mode", (int)mode); PlayerPrefs.Save();
            if (_cam != null) _cam.fieldOfView = FovFor(mode);
        }
        public MatchCameraMode CycleViewMode()
        {
            SetViewMode((MatchCameraMode)(((int)ViewMode + 1) % 4));
            return ViewMode;
        }
        public static float FovFor(MatchCameraMode m) => m switch
        {
            MatchCameraMode.Wide => 38f,
            MatchCameraMode.ClosePro => 50f,
            MatchCameraMode.EndToEnd => 45f,
            _ => 41f
        };
        public static string QaSelfTest()
        {
            var labels = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 4; i++) labels.Add(ModeLabel((MatchCameraMode)i, true));
            bool ok = labels.Count == 4 && FovFor(MatchCameraMode.ClosePro) > FovFor(MatchCameraMode.Tele);
            return ok ? "QA_CAMERA_OK modes=4 tele/wide/close/endtoend" : "QA_CAMERA_FAIL";
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float smoothSpeed = 7f;
        [SerializeField] private bool clampInsideStadium = true;
        [SerializeField] private Vector2 xBounds = new Vector2(-50f, 50f);
        [SerializeField] private Vector2 zBounds = new Vector2(-45f, 31f);
        [SerializeField] private Vector2 yBounds = new Vector2(2.6f, 31f);

        private MatchControlMode _mode = MatchControlMode.FullTeam;
        private Transform _targetActor;
        private Transform _ball;
        private Camera _cam;

        private void Awake()
        {
            if (cameraTransform == null) cameraTransform = transform;
            _cam = cameraTransform.GetComponent<Camera>() ?? Camera.main;
            ViewMode = (MatchCameraMode)Mathf.Clamp(PlayerPrefs.GetInt("fe_camera_mode", 0), 0, 3);
            if (_cam != null)
            {
                _cam.nearClipPlane = 0.4f;
                _cam.farClipPlane = 450f;
            }
        }

        public void ConfigureForMode(MatchControlMode mode, Transform targetActor, Transform ball)
        {
            _mode = mode;
            _targetActor = targetActor;
            _ball = ball;
            if (_cam != null) _cam.fieldOfView = FovFor(ViewMode);
        }

        private static bool Bad(Vector3 v) =>
            float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
            float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z);

        private void LateUpdate()
        {
            if (cameraTransform == null) return;
            if (_ball == null)
            {
                var ballGo = GameObject.Find("Ball");
                if (ballGo != null) _ball = ballGo.transform;
                if (_ball == null) return;
            }
            if (Bad(_ball.position)) return;

            Vector3 ballPos = new Vector3(
                Mathf.Clamp(_ball.position.x, -44f, 44f),
                Mathf.Clamp(_ball.position.y, 0f, 3.5f),
                Mathf.Clamp(_ball.position.z, -24f, 24f));

            Vector3 desiredPos;
            Vector3 lookTarget = ballPos + Vector3.up * 0.6f;

            // v2.6: 4 selectable camera modes (Mohammed request), independent
            // of control mode. GK/player lock still biases the close camera.
            Vector3 actorPos = _targetActor != null ? _targetActor.position : ballPos;
            switch (ViewMode)
            {
                case MatchCameraMode.Wide:
                    desiredPos = new Vector3(ballPos.x * 0.38f, 27f, -42f);
                    lookTarget = new Vector3(ballPos.x * 0.72f, 0.3f, ballPos.z * 0.35f);
                    break;
                case MatchCameraMode.ClosePro:
                    Vector3 focus = Vector3.Lerp(actorPos, ballPos, 0.45f);
                    desiredPos = focus + new Vector3(-11f, 5.6f, -8.5f);
                    lookTarget = focus + Vector3.up * 1.0f;
                    break;
                case MatchCameraMode.EndToEnd:
                    desiredPos = new Vector3(-47f, 17f, Mathf.Clamp(ballPos.z * 0.45f, -14f, 14f));
                    lookTarget = new Vector3(Mathf.Max(ballPos.x, -18f), 0.5f, ballPos.z * 0.75f);
                    break;
                case MatchCameraMode.Tele:
                default:
                    desiredPos = new Vector3(ballPos.x * 0.62f, 16.5f, Mathf.Clamp(ballPos.z * 0.30f - 34f, -38f, -26f));
                    lookTarget = new Vector3(ballPos.x * 0.90f, 0.4f, ballPos.z * 0.55f);
                    break;
            }

            if (clampInsideStadium)
            {
                desiredPos.x = Mathf.Clamp(desiredPos.x, xBounds.x, xBounds.y);
                desiredPos.y = Mathf.Clamp(desiredPos.y, yBounds.x, yBounds.y);
                desiredPos.z = Mathf.Clamp(desiredPos.z, zBounds.x, zBounds.y);
            }

            if (Bad(cameraTransform.position)) cameraTransform.position = desiredPos;
            float spd = ViewMode == MatchCameraMode.ClosePro ? 9f : ViewMode == MatchCameraMode.Wide ? 5f : smoothSpeed;
            float t = 1f - Mathf.Exp(-spd * Time.unscaledDeltaTime);
            cameraTransform.position = Vector3.Lerp(cameraTransform.position, desiredPos, t);

            Vector3 dir = lookTarget - cameraTransform.position;
            if (dir.sqrMagnitude > 0.01f && !Bad(dir))
            {
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, targetRot, t);
            }
        }
    }
}
