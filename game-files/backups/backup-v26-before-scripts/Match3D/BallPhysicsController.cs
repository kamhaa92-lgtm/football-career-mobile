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
            Body.linearDamping = 0.06f;
            Body.angularDamping = 0.35f;
            var col = GetComponent<Collider>();
            if (col != null)
            {
                var mat = new PhysicsMaterial("BallPhase2")
                {
                    bounciness = 0.58f, dynamicFriction = 0.62f, staticFriction = 0.7f,
                    bounceCombine = PhysicsMaterialCombine.Average,
                    frictionCombine = PhysicsMaterialCombine.Average
                };
                col.material = mat;
            }
        }

        private void FixedUpdate()
        {
            var pos = transform.position;
            if (float.IsNaN(pos.x) || float.IsNaN(pos.y) || float.IsNaN(pos.z) ||
                Mathf.Abs(pos.x) > 72f || Mathf.Abs(pos.z) > 56f || pos.y < -2f || pos.y > 35f)
            {
                ResetToSpot(new Vector3(0f, 0.5f, 0f));
                return;
            }
            // Phase 2 ball flight: quadratic air drag + Magnus curve/dip + rolling friction.
            Vector3 vel = Body.linearVelocity;
            float speed = vel.magnitude;
            if (speed > 0.1f)
            {
                float drag = 0.010f * speed + 0.045f; // per-second decay, stronger when struck hard
                vel *= Mathf.Max(0f, 1f - drag * Time.fixedDeltaTime);
                if (pos.y < 0.38f) // rolling on grass
                {
                    float roll = Mathf.Max(0f, 1f - 0.85f * Time.fixedDeltaTime);
                    vel.x *= roll; vel.z *= roll;
                    if (Mathf.Abs(vel.y) < 0.6f) vel.y = 0f;
                }
                Body.linearVelocity = vel;
            }
            if (vel.sqrMagnitude > 4f && Body.angularVelocity.sqrMagnitude > 0.1f)
            {
                Vector3 magnusForce = Vector3.Cross(Body.angularVelocity, vel) * magnusFactor * 0.022f;
                Body.AddForce(magnusForce, ForceMode.Force);
            }

            if (Body.linearVelocity.magnitude > maxBallSpeed)
            {
                Body.linearVelocity = Body.linearVelocity.normalized * maxBallSpeed;
            }
        }

        public void Kick(Vector3 direction, float power, Vector3 spin, Transform kicker, bool animateKicker = true, bool force = false)
        {
            if (!force && Time.time - _lastKickTime < 0.4f) return;
            if (direction.sqrMagnitude < 0.0001f || float.IsNaN(direction.x)) return;
            _lastKickTime = Time.time;
            LastKicker = kicker;
            Body.isKinematic = false;
            Body.linearVelocity = direction.normalized * Mathf.Clamp(power, 4f, maxBallSpeed);
            MatchPhase2Controller.Instance?.RegisterKick(kicker, Body.linearVelocity);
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
