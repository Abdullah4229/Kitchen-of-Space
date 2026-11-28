using UnityEngine;

namespace SpaceKitchen.Physics
{
    /// <summary>
    /// Implements perpetual zero-gravity 2D floating physics for kitchen ingredients.
    /// Manages drift velocity clamping, subtle rotation, and out-of-bounds safety recovery.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public class ZeroGravityFloating2D : MonoBehaviour
    {
        [Header("Floating Speed Limits")]
        [Tooltip("Minimum speed to ensure the ingredient never freezes completely.")]
        [SerializeField] private float minFloatSpeed = 0.5f;

        [Tooltip("Maximum allowed speed in zero gravity.")]
        [SerializeField] private float maxFloatSpeed = 4.0f;

        [Header("Initial Launch Properties")]
        [Tooltip("Enable applying a random initial force on spawn.")]
        [SerializeField] private bool applyInitialForceOnStart = true;

        [Tooltip("Magnitude of the initial launch impulse.")]
        [SerializeField] private float initialImpulseMin = 1.0f;
        [SerializeField] private float initialImpulseMax = 2.5f;

        [Tooltip("Max initial rotational angular velocity (degrees/sec).")]
        [SerializeField] private float maxInitialAngularVelocity = 45f;

        [Header("Drag Settings")]
        [Tooltip("Linear drag to simulate cabin atmosphere.")]
        [SerializeField] private float linearDrag = 0.15f;

        [Tooltip("Angular drag to prevent endless rapid spinning.")]
        [SerializeField] private float angularDrag = 0.2f;



        private Rigidbody2D rb;
        private bool isFloatingActive = true;

        public Rigidbody2D Rigidbody => rb;
        public bool IsFloatingActive => isFloatingActive;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            ConfigureRigidbody();
        }

        private void Start()
        {
            if (applyInitialForceOnStart)
            {
                ApplyRandomImpulse();
            }
        }

        private void FixedUpdate()
        {
            if (!isFloatingActive || rb.bodyType != RigidbodyType2D.Dynamic)
            {
                return;
            }

            MaintainPerpetualMotion();
            EnforceSafetyBounds();
        }

        private void ConfigureRigidbody()
        {
            rb.gravityScale = 0f;
            rb.linearDamping = linearDrag;
            rb.angularDamping = angularDrag;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        /// <summary>
        /// Applies a random 2D impulse and gentle angular velocity.
        /// </summary>
        public void ApplyRandomImpulse()
        {
            Vector2 randomDirection = Random.insideUnitCircle.normalized;
            if (randomDirection.sqrMagnitude < 0.01f)
            {
                randomDirection = Vector2.right;
            }

            float speed = Random.Range(initialImpulseMin, initialImpulseMax);
            rb.linearVelocity = randomDirection * speed;
            rb.angularVelocity = Random.Range(-maxInitialAngularVelocity, maxInitialAngularVelocity);
        }

        /// <summary>
        /// Launches the object in a specific direction with given magnitude.
        /// </summary>
        public void Launch(Vector2 impulse)
        {
            rb.linearVelocity = impulse;
            rb.angularVelocity = Random.Range(-maxInitialAngularVelocity, maxInitialAngularVelocity);
        }

        /// <summary>
        /// Prevents zero-gravity objects from halting completely or exceeding safe speeds.
        /// When speed drops, nudges the object inward towards room center to avoid getting pinned to walls.
        /// </summary>
        private void MaintainPerpetualMotion()
        {
            Vector2 currentVelocity = rb.linearVelocity;
            float currentSpeed = currentVelocity.magnitude;

            if (currentSpeed < minFloatSpeed)
            {
                bool isKitchen = rb.position.x < 12f;
                Vector2 roomCenter = isKitchen ? new Vector2(0f, -1.4f) : new Vector2(24f, -1.4f);
                Vector2 toCenter = (roomCenter - rb.position).normalized;

                // Combine direction towards center with random jitter
                Vector2 randomJitter = Random.insideUnitCircle.normalized * 0.4f;
                Vector2 nudgeDirection = (toCenter + randomJitter).normalized;

                rb.linearVelocity = nudgeDirection * minFloatSpeed;
            }
            else if (currentSpeed > maxFloatSpeed)
            {
                rb.linearVelocity = currentVelocity.normalized * maxFloatSpeed;
            }
        }

        /// <summary>
        /// Failsafe mechanism: keeps ingredients strictly inside the playable room boundaries.
        /// Clamps all 4 walls and reflects velocity inward if any edge is breached.
        /// </summary>
        private void EnforceSafetyBounds()
        {
            bool isKitchen = rb.position.x < 12f;
            float minX = isKitchen ? -3.85f : 20.15f;
            float maxX = isKitchen ?  3.85f : 27.85f;
            float minY = -6.45f; // Above bottom AdMob Banner safe zone
            float maxY = 4.65f;

            Vector2 pos = rb.position;
            Vector2 vel = rb.linearVelocity;
            bool corrected = false;

            if (pos.x < minX)
            {
                pos.x = minX;
                vel.x = Mathf.Max(minFloatSpeed * 1.2f, Mathf.Abs(vel.x));
                corrected = true;
            }
            else if (pos.x > maxX)
            {
                pos.x = maxX;
                vel.x = -Mathf.Max(minFloatSpeed * 1.2f, Mathf.Abs(vel.x));
                corrected = true;
            }

            if (pos.y < minY)
            {
                pos.y = minY;
                vel.y = Mathf.Max(minFloatSpeed * 1.2f, Mathf.Abs(vel.y));
                corrected = true;
            }
            else if (pos.y > maxY)
            {
                pos.y = maxY;
                vel.y = -Mathf.Max(minFloatSpeed * 1.2f, Mathf.Abs(vel.y));
                corrected = true;
            }

            if (corrected)
            {
                rb.position = pos;
                rb.linearVelocity = vel;
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!isFloatingActive || rb == null || rb.bodyType != RigidbodyType2D.Dynamic) return;

            // Failsafe: if wedged or stuck against any collider, gently push away along the contact normal and towards room center
            bool isKitchen = rb.position.x < 12f;
            Vector2 roomCenter = isKitchen ? new Vector2(0f, -1.4f) : new Vector2(24f, -1.4f);
            Vector2 toCenter = (roomCenter - rb.position).normalized;

            Vector2 normal = Vector2.zero;
            if (collision.contactCount > 0)
            {
                normal = collision.GetContact(0).normal;
            }

            Vector2 pushDir = (toCenter + normal * 1.5f).normalized;
            if (pushDir.sqrMagnitude < 0.01f) pushDir = Vector2.up;

            rb.linearVelocity = pushDir * Mathf.Max(minFloatSpeed * 1.5f, 1.4f);
        }

        /// <summary>
        /// Enables or pauses the zero-gravity floating logic (used when item is being dragged or processed).
        /// </summary>
        public void SetFloatingActive(bool active)
        {
            isFloatingActive = active;
        }
    }
}
