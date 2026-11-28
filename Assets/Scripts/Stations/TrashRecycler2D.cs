using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Managers;
using SpaceKitchen.Physics;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Space kitchen waste recycler and incinerator hatch.
    /// Vaporizes unwanted floating items and safely returns them to ObjectPoolManager2D,
    /// preventing kitchen clutter and softlocks.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class TrashRecycler2D : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [SerializeField] private SquashAndStretch2D squashFeedback;
        [SerializeField] private SpriteRenderer recyclerRenderer;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color activeFlashColor = new Color(0.95f, 0.35f, 0.35f, 1f);

        private float highlightTimer;

        private void Awake()
        {
            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            if (recyclerRenderer == null)
            {
                recyclerRenderer = GetComponent<SpriteRenderer>();
            }

            if (recyclerRenderer != null)
            {
                recyclerRenderer.color = normalColor;
            }
        }

        private void Update()
        {
            if (highlightTimer > 0f)
            {
                highlightTimer -= Time.deltaTime;
                if (highlightTimer <= 0f && recyclerRenderer != null)
                {
                    recyclerRenderer.color = normalColor;
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleTrigger(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleTrigger(other);
        }

        private void HandleTrigger(Collider2D other)
        {
            if (other.TryGetComponent<IngredientItem2D>(out var item))
            {
                // Only recycle when player has deliberately dropped the item into the trash
                if (item.Draggable != null && item.Draggable.CanDockIntoStation)
                {
                    item.Draggable.ConsumeStationDock();
                    RecycleItem(item);
                }
            }
        }

        /// <summary>
        /// Recycles an ingredient back to the object pool.
        /// </summary>
        public void RecycleItem(IngredientItem2D item)
        {
            if (item == null) return;

            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(0.9f);
            }

            if (recyclerRenderer != null)
            {
                recyclerRenderer.color = activeFlashColor;
                highlightTimer = 0.35f;
            }

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayTrash();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayRecycleBurst(transform.position);
            }

            if (ObjectPoolManager2D.Instance != null)
            {
                ObjectPoolManager2D.Instance.Despawn(item);
            }
            else
            {
                Destroy(item.gameObject);
            }
        }
    }
}
