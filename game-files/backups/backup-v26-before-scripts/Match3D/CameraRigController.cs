using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Broadcast / Pro Player / Goalkeeper Behind-Net / Director's Box camera rig.
    /// Fixed to keep the camera strictly inside EuroArenaStadium stands so walls never
    /// block the pitch or expose empty sky (z clamped to prevent entering z=-37..-53 blockers).
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float smoothSpeed = 7f;
        [SerializeField] private bool clampInsideStadium = true;
        [SerializeField] private Vector2 xBounds = new Vector2(-36f, 36f);
        [SerializeField] private Vector2 zBounds = new Vector2(-44f, 31f); // Tele broadcast position
        [SerializeField] private Vector2 yBounds = new Vector2(2.6f, 30f);

        private MatchControlMode _mode = MatchControlMode.FullTeam;
        private Transform _targetActor;
        private Transform _ball;
        private Camera _cam;

        private void Awake()
        {
            if (cameraTransform == null) cameraTransform = transform;
            _cam = cameraTransform.GetComponent<Camera>() ?? Camera.main;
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
            if (_cam != null)
            {
                _cam.fieldOfView = mode switch
                {
                    MatchControlMode.LockToGoalkeeper => 56f,
                    MatchControlMode.LockToPlayer => 52f,
                    MatchControlMode.Spectate => 34f,
                    _ => 41f // FC Mobile tele broadcast
                };
            }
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

            switch (_mode)
            {
                case MatchControlMode.LockToGoalkeeper:
                    Vector3 gkPos = _targetActor != null ? _targetActor.position : new Vector3(-48f, 0f, 0f);
                    desiredPos = gkPos + new Vector3(-6.0f, 3.4f, 0f);
                    lookTarget = Vector3.Lerp(gkPos, ballPos, 0.72f) + Vector3.up * 1.1f;
                    break;

                case MatchControlMode.LockToPlayer:
                    Vector3 pPos = _targetActor != null ? _targetActor.position : ballPos;
                    desiredPos = pPos + new Vector3(-8.5f, 4.8f, -6.5f);
                    lookTarget = Vector3.Lerp(pPos, ballPos, 0.52f) + Vector3.up * 1.0f;
                    break;

                case MatchControlMode.Spectate:
                    desiredPos = new Vector3(ballPos.x * 0.52f, 24f, -42f);
                    lookTarget = new Vector3(ballPos.x * 0.85f, 0.5f, ballPos.z * 0.45f);
                    break;

                case MatchControlMode.FullTeam:
                default:
                    // Side broadcast kept strictly inside EuroArena stands (no wall clipping into sky)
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
            float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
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
