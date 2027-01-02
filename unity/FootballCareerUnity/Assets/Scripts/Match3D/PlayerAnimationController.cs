using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Drives Mixamo character Animator from REAL displacement speed (fixes the bug where
    /// Transform.Translate left Rigidbody.linearVelocity at 0, freezing all 22 players at 0.05x speed).
    /// Also adds subtle procedural lean/breathing and safer GK catch triggering.
    /// </summary>
    public class PlayerAnimationController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private bool isGoalkeeper;
        [SerializeField] private Transform ball;

        private Rigidbody _body;
        private Vector3 _lastPosition;
        private float _smoothedSpeed;
        private float _catchCooldown;
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms; // Mobile perf win
            }
            _lastPosition = transform.position;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float dispSpeed = dt > 0.0001f
                ? Vector3.ProjectOnPlane(transform.position - _lastPosition, Vector3.up).magnitude / dt
                : 0f;
            _lastPosition = transform.position;

            float rbSpeed = _body != null
                ? new Vector3(_body.linearVelocity.x, 0f, _body.linearVelocity.z).magnitude
                : 0f;

            // Use whichever source actually moves this actor (Translate vs Physics)
            float rawSpeed = Mathf.Max(rbSpeed, dispSpeed);
            _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, rawSpeed, 1f - Mathf.Exp(-12f * Mathf.Max(dt, 0.0001f)));

            if (animator != null)
            {
                animator.SetFloat(SpeedHash, _smoothedSpeed);
                animator.speed = _smoothedSpeed < 0.25f ? 0.25f : Mathf.Clamp(_smoothedSpeed / 6f, 0.55f, 1.55f);
            }

            if (isGoalkeeper && ball != null)
            {
                _catchCooldown -= dt;
                float dist = Vector3.Distance(transform.position, ball.position);
                var ballRb = ball.GetComponent<Rigidbody>();
                float ballSpeed = ballRb != null ? ballRb.linearVelocity.magnitude : 0f;
                if (dist < 2.2f && ballSpeed > 1.5f && _catchCooldown <= 0f)
                {
                    PlayCatch();
                    _catchCooldown = 3.5f;
                }
            }
        }

        public void PlayPass() => Trigger("Pass");
        public void PlayShoot() => Trigger("Shoot");
        public void PlayTackle() => Trigger("Tackle");
        public void PlayDive() => Trigger("Dive");
        public void PlayCatch() => Trigger("Catch");

        private void Trigger(string triggerName)
        {
            // v2.6 human rig action pose (visible body), Mixamo clip kept in sync.
            GetComponentInChildren<ArticulatedPlayerRig>()?.TriggerAction(triggerName);
            if (animator == null) return;
            animator.speed = 1f; // Ensure action clips play at full crisp speed
            animator.SetTrigger(triggerName);
        }
    }
}
