using UnityEngine;
using SpaceKitchen.Entities;
using SpaceKitchen.Managers;
using SpaceKitchen.Physics;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Stations
{
    /// <summary>
    /// Service Transfer Box located at the top of the kitchen.
    /// Players drag finished dishes (e.g. SpaceMenemen) here to send them to the Dining Room service pass.
    /// Increments Ready count and signals the dining room.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public class ServicePassBox2D : MonoBehaviour
    {
        public static event System.Action<ServicePassBox2D, IngredientType> OnAnyDishTransferred;

        [Header("Acceptance")]
        [SerializeField] private IngredientType acceptedDish = IngredientType.SpaceMenemen;

        [Header("Visual Feedback")]
        [SerializeField] private SquashAndStretch2D squashFeedback;
        [SerializeField] private SpriteRenderer boxRenderer;
        [SerializeField] private TMPro.TextMeshPro labelText;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color activeFlashColor = new Color(0.4f, 0.95f, 1f, 1f);

        private float flashTimer;
        private string defaultLabel = "SERVICE BOX";

        private void Awake()
        {
            if (squashFeedback == null)
            {
                squashFeedback = GetComponent<SquashAndStretch2D>();
            }

            if (boxRenderer == null)
            {
                boxRenderer = GetComponent<SpriteRenderer>();
            }

            if (labelText == null)
            {
                labelText = GetComponentInChildren<TMPro.TextMeshPro>();
            }

            if (labelText != null && !string.IsNullOrEmpty(labelText.text))
            {
                defaultLabel = labelText.text;
            }

            if (boxRenderer != null)
            {
                boxRenderer.color = normalColor;
            }
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    if (boxRenderer != null)
                    {
                        boxRenderer.color = normalColor;
                    }
                    if (labelText != null)
                    {
                        labelText.text = LocalizationManager2D.Get("station.service_box");
                    }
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

        private bool IsAcceptedDish(IngredientType type)
        {
            return type == acceptedDish ||
                   type == IngredientType.SpaceMenemen ||
                   type == IngredientType.SpaceBurger ||
                   type == IngredientType.CosmicStew ||
                   type == IngredientType.CosmicWaffle ||
                   type == IngredientType.GalacticSouffle ||
                   type == IngredientType.StarSundae;
        }

        private void HandleTrigger(Collider2D other)
        {
            if (other.TryGetComponent<IngredientItem2D>(out var item))
            {
                // Only accept when the player has deliberately dragged and released the dish into the box (like TrashRecycler)
                if (IsAcceptedDish(item.Type) && item.Draggable != null && item.Draggable.CanDockIntoStation)
                {
                    item.Draggable.ConsumeStationDock();
                    TransferDishToService(item);
                }
            }
        }

        private void TransferDishToService(IngredientItem2D dish)
        {
            if (squashFeedback != null)
            {
                squashFeedback.TriggerSquash(1.1f);
            }

            if (boxRenderer != null)
            {
                boxRenderer.color = activeFlashColor;
                flashTimer = 0.8f;
            }

            if (labelText != null)
            {
                labelText.text = LocalizationManager2D.Get("station.order_ready");
                flashTimer = 0.8f;
            }

            // Register ready dish in ServiceOrderManager
            if (ServiceOrderManager2D.Instance != null)
            {
                ServiceOrderManager2D.Instance.AddReadyDish(dish.Type);
            }

            OnAnyDishTransferred?.Invoke(this, dish.Type);

            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayServiceBox();
            }

            if (VFXManager2D.Instance != null)
            {
                VFXManager2D.Instance.PlayDeliveryBurst(transform.position);
            }

            string dishLabel = LocalizationManager2D.GetDishShortName(dish.Type);

            UI.FloatingText2D.Spawn(
                transform.position + new Vector3(0f, 0.75f, 0f),
                LocalizationManager2D.Format("fx.plus_one_ready", dishLabel),
                new Color(0.4f, 0.95f, 1f, 1f),
                3.0f
            );

            // Despawn to pool
            if (ObjectPoolManager2D.Instance != null)
            {
                ObjectPoolManager2D.Instance.Despawn(dish);
            }
            else
            {
                Destroy(dish.gameObject);
            }
        }
    }
}
