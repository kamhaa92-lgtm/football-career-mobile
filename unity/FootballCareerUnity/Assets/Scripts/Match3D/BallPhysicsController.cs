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
        [SerializeField] private float maxBallSpeed = 38f;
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

        public void Kick(Vector3 direction, float power, Vector3 spin, Transform kicker)
        {
            LastKicker = kicker;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            Body.AddForce(direction.normalized * power, ForceMode.Impulse);
            Body.AddTorque(spin, ForceMode.Impulse);

            if (kickAudio != null && kickClip != null)
            {
                kickAudio.PlayOneShot(kickClip, Mathf.Clamp01(power / 25f));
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
            if (collision.collider.CompareTag("GoalPost") && kickAudio != null && postClip != null)
            {
                kickAudio.PlayOneShot(postClip, 0.9f);
            }
        }
    }
}
