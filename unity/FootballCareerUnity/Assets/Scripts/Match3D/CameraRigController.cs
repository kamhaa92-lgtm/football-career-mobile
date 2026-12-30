using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Automatically switches between Broadcast, Pro Player, Goalkeeper Behind-Net, and Coach/Director cameras.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float smoothSpeed = 6f;

        private MatchControlMode _mode = MatchControlMode.FullTeam;
        private Transform _targetActor;
        private Transform _ball;

        public void ConfigureForMode(MatchControlMode mode, Transform targetActor, Transform ball)
        {
            _mode = mode;
            _targetActor = targetActor;
            _ball = ball;
        }

        private void LateUpdate()
        {
            if (cameraTransform == null || _ball == null) return;

            Vector3 desiredPos;
            Vector3 lookTarget = _ball.position;

            switch (_mode)
            {
                case MatchControlMode.LockToGoalkeeper:
                    Vector3 gkPos = _targetActor != null ? _targetActor.position : _ball.position;
                    desiredPos = gkPos + new Vector3(0f, 3.2f, -6.5f);
                    lookTarget = Vector3.Lerp(gkPos, _ball.position, 0.7f) + Vector3.up * 1.1f;
                    break;

                case MatchControlMode.LockToPlayer:
                    Vector3 pPos = _targetActor != null ? _targetActor.position : _ball.position;
                    desiredPos = pPos + new Vector3(0f, 4.5f, -9.0f);
                    lookTarget = Vector3.Lerp(pPos, _ball.position, 0.5f) + Vector3.up * 1.0f;
                    break;

                case MatchControlMode.Spectate:
                    // Elevated TV broadcast / Director's box camera
                    desiredPos = new Vector3(_ball.position.x * 0.65f, 19f, -29f);
                    break;

                case MatchControlMode.FullTeam:
                default:
                    // Classic realistic mobile side broadcast camera
                    desiredPos = new Vector3(_ball.position.x * 0.8f, 14f, _ball.position.z - 22f);
                    break;
            }

            cameraTransform.position = Vector3.Lerp(cameraTransform.position, desiredPos, Time.deltaTime * smoothSpeed);
            cameraTransform.LookAt(lookTarget);
        }
    }
}
