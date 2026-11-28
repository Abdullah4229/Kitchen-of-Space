using UnityEngine;
using SpaceKitchen.Interaction;
using SpaceKitchen.Physics;

namespace SpaceKitchen.Entities
{
    /// <summary>
    /// Core entity component representing a food ingredient in 2D zero-gravity space.
    /// Manages ingredient identification, state transitions, and component coordination.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(DraggableItem2D))]
    [RequireComponent(typeof(ZeroGravityFloating2D))]
    [DisallowMultipleComponent]
    public class IngredientItem2D : MonoBehaviour
    {
        [Header("Ingredient Identity")]
        [SerializeField] private IngredientType ingredientType = IngredientType.RawTomato;

        private SpriteRenderer spriteRenderer;
        private Collider2D itemCollider;
        private Rigidbody2D rb;
        private DraggableItem2D draggable;
        private ZeroGravityFloating2D floating;
        private SquashAndStretch2D squash;

        private IngredientType initialType;
        private Sprite initialSprite;
        private bool hasCapturedInitialState;

        public IngredientType Type => ingredientType;
        public DraggableItem2D Draggable => draggable != null ? draggable : (draggable = GetComponent<DraggableItem2D>());
        public Rigidbody2D Rigidbody => rb != null ? rb : (rb = GetComponent<Rigidbody2D>());
        public SpriteRenderer Renderer => spriteRenderer != null ? spriteRenderer : (spriteRenderer = GetComponent<SpriteRenderer>());
        public SquashAndStretch2D Squash => squash != null ? squash : (squash = GetComponent<SquashAndStretch2D>());

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            itemCollider = GetComponent<Collider2D>();
            rb = GetComponent<Rigidbody2D>();
            draggable = GetComponent<DraggableItem2D>();
            floating = GetComponent<ZeroGravityFloating2D>();
            squash = GetComponent<SquashAndStretch2D>();

            CaptureInitialStateIfNeeded();
        }

        private void CaptureInitialStateIfNeeded()
        {
            if (hasCapturedInitialState) return;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            initialType = ingredientType;
            initialSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
            hasCapturedInitialState = true;
        }

        /// <summary>
        /// Assigns a new permanent identity and sprite for dynamically pooled items (e.g. Sweet Planet items)
        /// without altering transform.localScale.
        /// </summary>
        public void ConfigureRuntimeIdentity(IngredientType newInitialType, Sprite newInitialSprite)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            initialType = newInitialType;
            ingredientType = newInitialType;
            if (newInitialSprite != null)
            {
                initialSprite = newInitialSprite;
                if (spriteRenderer != null)
                {
                    spriteRenderer.sprite = newInitialSprite;
                }
            }
            hasCapturedInitialState = true;
        }

        /// <summary>
        /// Restores this ingredient to its original prefab type and sprite before returning to the pool.
        /// </summary>
        public void ResetToInitialState()
        {
            CaptureInitialStateIfNeeded();
            ingredientType = initialType;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null && initialSprite != null)
            {
                spriteRenderer.sprite = initialSprite;
            }
        }

        /// <summary>
        /// Transforms this ingredient into a new state (e.g. RawTomato -> SlicedTomato).
        /// </summary>
        public void TransformInto(IngredientType newType, Sprite newSprite)
        {
            CaptureInitialStateIfNeeded();
            ingredientType = newType;
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (newSprite != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = newSprite;
            }

            if (squash != null)
            {
                squash.TriggerSquash(0.75f);
            }
        }

        /// <summary>
        /// Sets whether this ingredient is actively floating in the room or docked at a station.
        /// </summary>
        public void SetDockedState(bool isDocked)
        {
            if (itemCollider == null) itemCollider = GetComponent<Collider2D>();
            if (floating == null) floating = GetComponent<ZeroGravityFloating2D>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();

            if (itemCollider != null) itemCollider.enabled = !isDocked;
            if (floating != null) floating.SetFloatingActive(!isDocked);

            if (rb != null)
            {
                if (isDocked)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0f;
                    rb.bodyType = RigidbodyType2D.Kinematic;
                }
                else
                {
                    rb.bodyType = RigidbodyType2D.Dynamic;
                }
            }
        }
    }
}
