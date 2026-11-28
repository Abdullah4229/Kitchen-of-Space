using UnityEngine;
using SpaceKitchen.Physics;

namespace SpaceKitchen.Interaction
{
    /// <summary>
    /// Attached to any 2D object that can be grabbed and dragged by the player.
    /// Uses Kinematic body state while held so other floating items never knock it out of the finger's grip,
    /// and performs magnetic station docking immediately upon finger release.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class DraggableItem2D : MonoBehaviour
    {
        [Header("Drag Feel")]
        [Tooltip("Higher values make the item follow the finger more tightly.")]
        [SerializeField] private float followSpeed = 55f;

        [Tooltip("Scale multiplier while picked up for tactile visual feedback.")]
        [SerializeField] private float pickupScaleMultiplier = 1.18f;

        [Tooltip("Offset applied along Y axis so thumb doesn't obscure the item on mobile.")]
        [SerializeField] private float touchVerticalOffset = 0.15f;

        [Header("Visual Feedback")]
        [Tooltip("Sorting order increase while held so item renders on top.")]
        [SerializeField] private int dragSortingOrderBoost = 12;

        [Tooltip("Subtle tilt angle based on horizontal drag movement.")]
        [SerializeField] private float maxTiltAngle = 15f;

        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private ZeroGravityFloating2D floatingController;
        private SquashAndStretch2D squashController;

        private Vector3 initialScale;
        private int originalSortingOrder;
        private bool isBeingDragged;
        private bool wasReleasedByPlayer;
        private float lastReleaseTime = -999f;
        private Vector2 lastTargetPos;
        private Vector2 currentDragTarget;

        public bool IsBeingDragged => isBeingDragged;
        public bool CanDockIntoStation => !isBeingDragged && wasReleasedByPlayer && (Time.time - lastReleaseTime <= 0.85f);
        public Rigidbody2D Rigidbody => rb;

        public void ConsumeStationDock()
        {
            wasReleasedByPlayer = false;
            lastReleaseTime = -999f;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
            }
            spriteRenderer = GetComponent<SpriteRenderer>();
            floatingController = GetComponent<ZeroGravityFloating2D>();
            squashController = GetComponent<SquashAndStretch2D>();
            initialScale = transform.localScale;

            if (spriteRenderer != null)
            {
                originalSortingOrder = spriteRenderer.sortingOrder;
            }
        }

        private void OnDisable()
        {
            isBeingDragged = false;
        }

        /// <summary>
        /// Called when the player touches/clicks this item.
        /// </summary>
        public void OnGrabStarted()
        {
            isBeingDragged = true;
            wasReleasedByPlayer = false;
            currentDragTarget = transform.position;
            lastTargetPos = currentDragTarget;

            if (floatingController != null)
            {
                floatingController.SetFloatingActive(false);
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = originalSortingOrder + dragSortingOrderBoost;
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }

            Vector3 targetScale = initialScale * pickupScaleMultiplier;
            transform.localScale = targetScale;
            if (squashController != null)
            {
                squashController.SetBaseScale(targetScale);
                squashController.TriggerSquash(0.5f);
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayGrab();
            }
        }

        /// <summary>
        /// Smoothly drives the item towards the target pointer world position.
        /// </summary>
        public void UpdateDragPosition(Vector2 targetWorldPosition)
        {
            Vector2 offsetTarget = new Vector2(targetWorldPosition.x, targetWorldPosition.y + touchVerticalOffset);

            // Keep dragged items inside the playable area and out of the top HUD button strip & bottom Banner Ad strip
            if (transform.position.x < 12f)
            {
                offsetTarget.x = Mathf.Clamp(offsetTarget.x, -3.85f, 3.85f);
                offsetTarget.y = Mathf.Clamp(offsetTarget.y, -6.45f, 4.65f);
            }
            else
            {
                offsetTarget.x = Mathf.Clamp(offsetTarget.x, 20.15f, 27.85f);
                offsetTarget.y = Mathf.Clamp(offsetTarget.y, -6.45f, 4.65f);
            }

            Vector2 currentPosition = transform.position;
            Vector2 newPosition = Vector2.Lerp(currentPosition, offsetTarget, Mathf.Clamp01(Time.deltaTime * followSpeed));

            currentDragTarget = newPosition;
            transform.position = new Vector3(newPosition.x, newPosition.y, transform.position.z);
            if (rb != null)
            {
                rb.position = newPosition;
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }

            float horizontalDelta = targetWorldPosition.x - lastTargetPos.x;
            float targetTilt = Mathf.Clamp(-horizontalDelta * 100f, -maxTiltAngle, maxTiltAngle);
            transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, targetTilt), Time.deltaTime * 14f);

            lastTargetPos = targetWorldPosition;
        }

        /// <summary>
        /// Called when the player releases the item. Passes the throw velocity.
        /// </summary>
        public void OnGrabEnded(Vector2 throwVelocity)
        {
            isBeingDragged = false;
            wasReleasedByPlayer = true;
            lastReleaseTime = Time.time;
            transform.localScale = initialScale;
            transform.rotation = Quaternion.identity;

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = originalSortingOrder;
            }

            if (squashController != null)
            {
                squashController.SetBaseScale(initialScale);
            }

            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.WakeUp();
            }

            if (floatingController != null)
            {
                floatingController.SetFloatingActive(true);
            }

            // First try magnetic instant docking into any station or customer under the finger
            if (TryDockIntoOverlappingStationImmediately())
            {
                return;
            }

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = throwVelocity;
            }

            if (Managers.SoundManager2D.Instance != null)
            {
                Managers.SoundManager2D.Instance.PlayRelease();
            }
        }

        private bool TryDockIntoOverlappingStationImmediately()
        {
            if (!gameObject.activeInHierarchy || !CanDockIntoStation) return false;

            var myCol = GetComponent<Collider2D>();
            if (myCol == null) return false;

            // Generous magnetic snap radius for mobile touch comfort
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 1.15f);
            Collider2D bestStationCollider = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < hits.Length; i++)
            {
                var hit = hits[i];
                if (hit == null || hit.gameObject == gameObject) continue;

                bool isStation =
                    hit.GetComponent<Stations.StationBase2D>() != null ||
                    hit.GetComponent<Stations.CookingPotStation2D>() != null ||
                    hit.GetComponent<Stations.BurgerAssemblyStation2D>() != null ||
                    hit.GetComponent<Stations.ServicePassBox2D>() != null ||
                    hit.GetComponent<Stations.TrashRecycler2D>() != null ||
                    hit.GetComponent<Entities.Customer2D>() != null ||
                    hit.GetComponentInChildren<Entities.Customer2D>() != null;

                if (isStation)
                {
                    float d = Vector2.Distance(transform.position, hit.transform.position);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestStationCollider = hit;
                    }
                }
            }

            if (bestStationCollider != null)
            {
                if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
                {
                    rb.linearVelocity = Vector2.zero;
                }

                bestStationCollider.gameObject.SendMessage("OnTriggerEnter2D", myCol, SendMessageOptions.DontRequireReceiver);
                if (!CanDockIntoStation || !gameObject.activeInHierarchy)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
