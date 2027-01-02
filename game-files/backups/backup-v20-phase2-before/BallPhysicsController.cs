using UnityEngine;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Realistic 3D football physics controller (drag, bounce, curve/Magnus spin, goal events).
    /// Attach to the football Sphere prefab with a Rigidbody and PhysicMaterial.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class BallPhysicsController : MonoBehaviour
    {
        [Header("Curve & Realism")]
        [SerializeField] private float magnusFactor = 0.35f;
        [SerializeField] private float maxBallSpeed = 30f;
        private float _lastKickTime = -10f;
        [SerializeField] private AudioSource kickAudio;
        [SerializeField] private AudioClip kickClip;
        [SerializeField] private AudioClip postClip;

        public Rigidbody Body { get; private set; }
        public Transform LastKicker { get; private set; }

        private void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = 0.43f; // Official Size 5 ball mass (kg)
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        private void FixedUpdate()
        {
            var pos = transform.position;
            if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z) ||
                Mathf.Abs(pos.x) > 60f || Mathf.Abs(pos.z) > 44f || pos.y < -2f || pos.y > 35f)
            {
                ResetToSpot(new Vector3(0f, 0.5f, 0f));
                return;
            }
            // Apply Magnus effect for curved shots and crosses
            if (Body.linearVelocity.sqrMagnitude > 4f && Body.angularVelocity.sqrMagnitude > 0.1f)
            {
                Vector3 magnusForce = Vector3.Cross(Body.angularVelocity, Body.linearVelocity) * magnusFactor * 0.01f;
                Body.AddForce(magnusForce, ForceMode.Force);
            }

            if (Body.linearVelocity.magnitude > maxBallSpeed)
            {
                Body.linearVelocity = Body.linearVelocity.normalized * maxBallSpeed;
            }
        }

        public void Kick(Vector3 direction, float power, Vector3 spin, Transform kicker, bool animateKicker = true)
        {
            if (Time.time - _lastKickTime < 0.4f) return;
            if (direction.sqrMagnitude < 0.0001f || float.IsNaN(direction.x)) return;
            _lastKickTime = Time.time;
            LastKicker = kicker;
            Body.linearVelocity = direction.normalized * Mathf.Clamp(power, 4f, maxBallSpeed);
            Body.angularVelocity = Vector3.zero;
            Body.AddTorque(spin, ForceMode.Impulse);

            if (kickAudio != null && kickClip != null)
            {
                kickAudio.PlayOneShot(kickClip, Mathf.Clamp01(power / 25f));
            }

            // Mixamo kick animation on the kicker (strong kick = penalty-kick clip, soft = pass clip)
            if (animateKicker && kicker != null)
            {
                var anim = kicker.GetComponent<PlayerAnimationController>();
                if (anim != null)
                {
                    if (power >= 17f) anim.PlayShoot(); else anim.PlayPass();
                }
            }
        }

        public void ResetToSpot(Vector3 position)
        {
            transform.position = position;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            LastKicker = null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            string hitName = collision.collider.name;
            if ((hitName == "PostL" || hitName == "PostR" || hitName == "Crossbar") && kickAudio != null && postClip != null)
            {
                kickAudio.PlayOneShot(postClip, 0.9f);
            }
        }
    }
}
