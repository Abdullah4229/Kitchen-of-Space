using UnityEngine;

namespace SpaceKitchen.Physics
{
    /// <summary>
    /// Dynamically constructs 2D boundary colliders around the orthographic camera view
    /// to keep floating zero-gravity objects contained within the screen bounds.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class PlayAreaBoundary2D : MonoBehaviour
    {
        [Header("Camera Reference")]
        [SerializeField] private Camera targetCamera;

        [Header("Boundary Positioning")]
        [Tooltip("If true, boundaries follow camera motion. If false, boundaries stay stationary around fixedCenter.")]
        [SerializeField] private bool followCamera = false;
        [SerializeField] private Vector2 fixedCenter = Vector2.zero;

        [Header("Portrait Play Area Settings")]
        [Tooltip("Target horizontal width of the playable room in world units.")]
        [SerializeField] private float targetRoomWidth = 9.0f;

        [Tooltip("Target vertical height of the playable room in world units.")]
        [SerializeField] private float targetRoomHeight = 16.0f;

        [Tooltip("Thickness of each boundary collider in world units.")]
        [SerializeField] private float wallThickness = 2f;

        [Tooltip("Padding offset from screen edges (positive expands outward, negative contracts inward).")]
        [SerializeField] private float padding = 0f;

        [Tooltip("Top inset in world units reserved for top UI buttons and Recipe Notebook so floating items stay inside the kitchen.")]
        [SerializeField] private float topInset = 2.85f;

        [Tooltip("Bottom inset in world units reserved for the bottom AdMob Banner strip so floating items never enter the banner zone.")]
        [SerializeField] private float bottomInset = 1.35f;

        [Header("Physics Properties")]
        [Tooltip("Optional bouncy PhysicsMaterial2D applied to all 4 boundaries.")]
        [SerializeField] private PhysicsMaterial2D boundaryMaterial;

        [Header("Gizmo Settings")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.8f, 1f, 0.4f);

        private BoxCollider2D topWall;
        private BoxCollider2D bottomWall;
        private BoxCollider2D leftWall;
        private BoxCollider2D rightWall;

        private int lastScreenWidth;
        private int lastScreenHeight;
        private float lastOrthoSize;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            SetupColliders();
            UpdateBoundaryPositions();
        }

        private void Start()
        {
            UpdateBoundaryPositions();
        }

        private void Update()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            if (Screen.width != lastScreenWidth || 
                Screen.height != lastScreenHeight || 
                !Mathf.Approximately(targetCamera.orthographicSize, lastOrthoSize))
            {
                UpdateBoundaryPositions();
            }
        }

        /// <summary>
        /// Ensures all 4 boundary child objects and their BoxCollider2D components exist.
        /// </summary>
        private void SetupColliders()
        {
            topWall = GetOrCreateWall("Boundary_Top");
            bottomWall = GetOrCreateWall("Boundary_Bottom");
            leftWall = GetOrCreateWall("Boundary_Left");
            rightWall = GetOrCreateWall("Boundary_Right");
        }

        private BoxCollider2D GetOrCreateWall(string wallName)
        {
            Transform existingChild = transform.Find(wallName);
            GameObject wallObject;

            if (existingChild != null)
            {
                wallObject = existingChild.gameObject;
            }
            else
            {
                wallObject = new GameObject(wallName);
                wallObject.transform.SetParent(transform, false);
            }

            if (!wallObject.TryGetComponent<BoxCollider2D>(out var collider))
            {
                collider = wallObject.AddComponent<BoxCollider2D>();
            }

            if (boundaryMaterial != null)
            {
                collider.sharedMaterial = boundaryMaterial;
            }

            return collider;
        }

        /// <summary>
        /// Recalculates wall dimensions and positions based on orthographic camera view.
        /// </summary>
        [ContextMenu("Update Boundaries")]
        public void UpdateBoundaryPositions()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            SetupColliders();

            // Adapt orthographic size for Portrait mobile screens
            if (targetCamera.aspect > 0.05f)
            {
                // In Portrait (aspect < 1.0), ensure target width (9.0 units) is fully visible
                // and vertical height is at least targetRoomHeight (16.0 units).
                float requiredOrthoForWidth = targetRoomWidth / (2f * targetCamera.aspect);
                float requiredOrthoForHeight = targetRoomHeight * 0.5f;
                targetCamera.orthographicSize = Mathf.Max(requiredOrthoForWidth, requiredOrthoForHeight);
            }

            float verticalSize = targetCamera.orthographicSize * 2f;
            float horizontalSize = verticalSize * targetCamera.aspect;

            Vector3 centerPosition = followCamera && targetCamera != null 
                ? targetCamera.transform.position 
                : new Vector3(fixedCenter.x, fixedCenter.y, 0f);

            float halfWidth = (horizontalSize * 0.5f) + padding;
            float halfHeight = (verticalSize * 0.5f) + padding;
            float halfThickness = wallThickness * 0.5f;

            // Top boundary (inset downward by topInset so items cannot enter the top HUD button zone)
            float effectiveTopY = centerPosition.y + halfHeight - Mathf.Max(0f, topInset);
            topWall.size = new Vector2(horizontalSize + (wallThickness * 2f), wallThickness);
            topWall.transform.position = new Vector3(centerPosition.x, effectiveTopY + halfThickness, 0f);

            // Bottom boundary (inset upward by bottomInset so floating items never drift over the bottom banner ad)
            float effectiveBottomY = centerPosition.y - halfHeight + Mathf.Max(0f, bottomInset);
            bottomWall.size = new Vector2(horizontalSize + (wallThickness * 2f), wallThickness);
            bottomWall.transform.position = new Vector3(centerPosition.x, effectiveBottomY - halfThickness, 0f);

            // Left boundary
            leftWall.size = new Vector2(wallThickness, verticalSize + (wallThickness * 2f));
            leftWall.transform.position = new Vector3(centerPosition.x - halfWidth - halfThickness, centerPosition.y, 0f);

            // Right boundary
            rightWall.size = new Vector2(wallThickness, verticalSize + (wallThickness * 2f));
            rightWall.transform.position = new Vector3(centerPosition.x + halfWidth + halfThickness, centerPosition.y, 0f);

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastOrthoSize = targetCamera.orthographicSize;
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || targetCamera == null) return;

            Gizmos.color = gizmoColor;
            float verticalSize = targetCamera.orthographicSize * 2f;
            float horizontalSize = verticalSize * targetCamera.aspect;
            Vector3 center = followCamera && targetCamera != null 
                ? targetCamera.transform.position 
                : new Vector3(fixedCenter.x, fixedCenter.y, 0f);
            center.z = 0f;

            Gizmos.DrawWireCube(center, new Vector3(horizontalSize + (padding * 2f), verticalSize + (padding * 2f), 0.1f));
        }
    }
}
