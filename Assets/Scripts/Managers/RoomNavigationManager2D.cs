using UnityEngine;
using UnityEngine.UI;
using SpaceKitchen.Localization;

namespace SpaceKitchen.Managers
{
    public enum RoomView
    {
        Kitchen = 0,
        ServiceArea = 1
    }

    /// <summary>
    /// Smoothly navigates the camera between the Kitchen area and the Customer Service / Dining area.
    /// </summary>
    [DisallowMultipleComponent]
    public class RoomNavigationManager2D : MonoBehaviour
    {
        public static RoomNavigationManager2D Instance { get; private set; }

        [Header("Camera & Waypoints")]
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Vector3 kitchenPosition = new Vector3(0f, 0f, -10f);
        [SerializeField] private Vector3 serviceAreaPosition = new Vector3(24f, 0f, -10f);
        [SerializeField] private float transitionDuration = 0.36f;
        [SerializeField] private float transitionZoomPunch = 0.55f;

        [Header("UI Control")]
        [SerializeField] private Button navigationButton;
        [SerializeField] private Text navigationButtonText;

        private RoomView currentRoom = RoomView.Kitchen;
        private Vector3 startPosition;
        private Vector3 targetPosition;
        private Vector3 currentBasePosition;
        private float transitionElapsed;
        private bool isTransitioning;
        private float transitionDirection = 1f;
        private float baseOrthoSize = 5f;
        private bool hasCapturedBaseOrthoSize;
        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        // Transition excitement FX overlay (non-blocking)
        private CanvasGroup fxOverlayGroup;
        private RectTransform fxSweepRect;
        private Image fxSweepImage;
        private Image fxFlashImage;
        private RectTransform[] fxSpeedLines;
        private static Sprite cachedDoorSprite;

        public event System.Action<RoomView> OnRoomChanged;

        public RoomView CurrentRoom => currentRoom;
        public bool IsTransitioning => isTransitioning;

        private void OnEnable()
        {
            LocalizationManager2D.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDisable()
        {
            LocalizationManager2D.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            UpdateNavigationButtonLabel();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            EnsureCamera();
            startPosition = kitchenPosition;
            targetPosition = kitchenPosition;
            currentBasePosition = kitchenPosition;
            if (targetCamera != null)
            {
                targetCamera.transform.position = kitchenPosition;
                if (targetCamera.orthographic)
                {
                    baseOrthoSize = targetCamera.orthographicSize;
                    hasCapturedBaseOrthoSize = true;
                }
            }

            if (navigationButton != null)
            {
                navigationButton.onClick.RemoveAllListeners();
                navigationButton.onClick.AddListener(ToggleRoom);
                EnsureDoorIconOnNavButton();
            }

            UpdateNavigationButtonLabel();
        }

        private void Start()
        {
            EnsureCamera();
            EnsureDoorIconOnNavButton();
            EnsureTransitionFxOverlay();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsureCamera()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null)
                {
                    targetCamera = FindAnyObjectByType<Camera>();
                }
            }
        }

        private void Update()
        {
            EnsureCamera();
            if (targetCamera == null) return;

            if (!hasCapturedBaseOrthoSize && targetCamera.orthographic)
            {
                baseOrthoSize = targetCamera.orthographicSize;
                hasCapturedBaseOrthoSize = true;
            }

            if (isTransitioning)
            {
                float duration = Mathf.Max(0.12f, transitionDuration);
                transitionElapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(transitionElapsed / duration);
                float easedT = EaseInOutCubic(rawT);

                currentBasePosition = Vector3.LerpUnclamped(startPosition, targetPosition, easedT);

                // Dynamic zoom punch during transit for crisp arcade feel
                if (targetCamera.orthographic && hasCapturedBaseOrthoSize)
                {
                    float bell = Mathf.Sin(rawT * Mathf.PI);
                    targetCamera.orthographicSize = baseOrthoSize + bell * transitionZoomPunch;
                }

                UpdateTransitionFx(rawT);

                if (rawT >= 1f)
                {
                    currentBasePosition = targetPosition;
                    isTransitioning = false;
                    if (targetCamera.orthographic && hasCapturedBaseOrthoSize)
                    {
                        targetCamera.orthographicSize = baseOrthoSize;
                    }
                    HideTransitionFx();
                    TriggerCameraShake(0.055f, 0.10f);
                }
            }
            else
            {
                currentBasePosition = targetPosition;
            }

            Vector3 shakeOffset = Vector3.zero;
            if (shakeTimer > 0f && !GameManager2D.IsGamePaused)
            {
                shakeTimer = Mathf.Max(0f, shakeTimer - Time.deltaTime);
                float progress = shakeDuration > 0f ? shakeTimer / shakeDuration : 0f;
                float damped = shakeIntensity * progress;
                float t = Time.time * 55f;
                float offsetX = (Mathf.Sin(t * 1.13f) + Random.Range(-0.45f, 0.45f)) * damped;
                float offsetY = (Mathf.Cos(t * 1.37f) + Random.Range(-0.45f, 0.45f)) * damped;
                shakeOffset = new Vector3(offsetX, offsetY, 0f);
            }

            targetCamera.transform.position = currentBasePosition + shakeOffset;
        }

        /// <summary>
        /// Triggers a damped 2D screen shake if stronger than the currently active shake.
        /// </summary>
        public void TriggerCameraShake(float intensity = 0.10f, float duration = 0.16f)
        {
            if (intensity <= 0f || duration <= 0f) return;

            float remainingStrength = (shakeTimer > 0f && shakeDuration > 0f)
                ? shakeIntensity * (shakeTimer / shakeDuration)
                : 0f;

            if (intensity >= remainingStrength)
            {
                shakeIntensity = intensity;
                shakeDuration = duration;
                shakeTimer = duration;
            }
        }

        public void ToggleRoom()
        {
            EnsureCamera();
            if (SoundManager2D.Instance != null)
            {
                SoundManager2D.Instance.PlayButtonClick();
            }

            SetRoom(currentRoom == RoomView.Kitchen ? RoomView.ServiceArea : RoomView.Kitchen);
        }

        public void SetRoom(RoomView newRoom)
        {
            RoomView previousRoom = currentRoom;
            currentRoom = newRoom;
            startPosition = currentBasePosition;
            targetPosition = (currentRoom == RoomView.Kitchen) ? kitchenPosition : serviceAreaPosition;
            transitionDirection = targetPosition.x >= startPosition.x ? 1f : -1f;
            transitionElapsed = 0f;
            isTransitioning = Vector3.Distance(startPosition, targetPosition) > 0.01f;
            UpdateNavigationButtonLabel();

            if (isTransitioning)
            {
                EnsureTransitionFxOverlay();
                if (fxSweepImage != null)
                {
                    fxSweepImage.color = (currentRoom == RoomView.ServiceArea)
                        ? new Color(1.0f, 0.84f, 0.32f, 0.42f)   // Warm golden dining glow
                        : new Color(0.32f, 0.90f, 1.0f, 0.42f);  // Crisp cyan kitchen glow
                }
                if (fxFlashImage != null)
                {
                    fxFlashImage.color = (currentRoom == RoomView.ServiceArea)
                        ? new Color(1.0f, 0.86f, 0.40f, 0.14f)
                        : new Color(0.35f, 0.88f, 1.0f, 0.14f);
                }
            }

            if (currentRoom == RoomView.ServiceArea)
            {
                if (ServiceOrderManager2D.Instance != null)
                {
                    ServiceOrderManager2D.Instance.EnsureDishesAvailableInDiningRoom();
                }
            }

            if (previousRoom != currentRoom || isTransitioning)
            {
                OnRoomChanged?.Invoke(currentRoom);
            }
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private void EnsureDoorIconOnNavButton()
        {
            if (navigationButton == null) return;

            Transform existing = navigationButton.transform.Find("Icon_RoomDoor");
            if (existing == null)
            {
                var iconGo = new GameObject("Icon_RoomDoor");
                iconGo.transform.SetParent(navigationButton.transform, false);

                var rt = iconGo.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(10f, 0f);
                rt.sizeDelta = new Vector2(38f, 42f);

                var img = iconGo.AddComponent<Image>();
                img.sprite = GetOrCreateDoorSprite();
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            if (navigationButtonText != null)
            {
                var txtRt = navigationButtonText.GetComponent<RectTransform>();
                if (txtRt != null)
                {
                    txtRt.anchorMin = Vector2.zero;
                    txtRt.anchorMax = Vector2.one;
                    txtRt.offsetMin = new Vector2(52f, 4f);
                    txtRt.offsetMax = new Vector2(-8f, -4f);
                }
            }
        }

        private static Sprite GetOrCreateDoorSprite()
        {
            if (cachedDoorSprite != null) return cachedDoorSprite;

            const int w = 32;
            const int h = 36;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color frame = new Color(0.98f, 0.86f, 0.42f, 1f);     // Bright golden door frame
            Color woodMain = new Color(0.62f, 0.34f, 0.16f, 1f);  // Warm wooden door panel
            Color woodLight = new Color(0.76f, 0.46f, 0.24f, 1f); // Highlight panel
            Color knob = new Color(1.0f, 0.94f, 0.55f, 1f);       // Shiny doorknob

            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (int y = 2; y < h - 2; y++)
            {
                for (int x = 5; x < w - 5; x++)
                {
                    bool isBorder = (x <= 7 || x >= w - 8 || y >= h - 5 || y <= 3);
                    if (isBorder)
                    {
                        pixels[y * w + x] = frame;
                    }
                    else
                    {
                        bool isInnerPanel = (x >= 10 && x <= w - 11 && ((y >= 6 && y <= 15) || (y >= 19 && y <= h - 8)));
                        pixels[y * w + x] = isInnerPanel ? woodLight : woodMain;
                    }
                }
            }

            // Doorknob on the right side
            for (int y = 15; y <= 19; y++)
            {
                for (int x = w - 12; x <= w - 9; x++)
                {
                    pixels[y * w + x] = knob;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            cachedDoorSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f);
            return cachedDoorSprite;
        }

        private void EnsureTransitionFxOverlay()
        {
            if (fxOverlayGroup != null) return;

            var fxRoot = new GameObject("RoomTransitionFX_Canvas");
            fxRoot.transform.SetParent(transform, false);

            var canvas = fxRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;

            fxOverlayGroup = fxRoot.AddComponent<CanvasGroup>();
            fxOverlayGroup.alpha = 0f;
            fxOverlayGroup.blocksRaycasts = false;
            fxOverlayGroup.interactable = false;

            // Subtle tinted flash across screen
            var flashGo = new GameObject("FlashTint");
            flashGo.transform.SetParent(fxRoot.transform, false);
            var flashRt = flashGo.AddComponent<RectTransform>();
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            fxFlashImage = flashGo.AddComponent<Image>();
            fxFlashImage.color = new Color(1f, 0.86f, 0.4f, 0.14f);
            fxFlashImage.raycastTarget = false;

            // Fast directional neon sweep bar
            var sweepGo = new GameObject("WarpSweep");
            sweepGo.transform.SetParent(fxRoot.transform, false);
            fxSweepRect = sweepGo.AddComponent<RectTransform>();
            fxSweepRect.anchorMin = new Vector2(0f, 0f);
            fxSweepRect.anchorMax = new Vector2(0.18f, 1f);
            fxSweepRect.offsetMin = Vector2.zero;
            fxSweepRect.offsetMax = Vector2.zero;
            fxSweepImage = sweepGo.AddComponent<Image>();
            fxSweepImage.color = new Color(1f, 0.84f, 0.32f, 0.42f);
            fxSweepImage.raycastTarget = false;

            // 5 horizontal anime/arcade speed lines
            const int lineCount = 5;
            fxSpeedLines = new RectTransform[lineCount];
            float[] yAnchors = { 0.18f, 0.34f, 0.50f, 0.68f, 0.84f };
            for (int i = 0; i < lineCount; i++)
            {
                var lineGo = new GameObject("SpeedLine_" + i);
                lineGo.transform.SetParent(fxRoot.transform, false);
                var lrt = lineGo.AddComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0f, yAnchors[i] - 0.004f);
                lrt.anchorMax = new Vector2(0.32f, yAnchors[i] + 0.004f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                var limg = lineGo.AddComponent<Image>();
                limg.color = new Color(1f, 1f, 1f, 0.55f);
                limg.raycastTarget = false;
                fxSpeedLines[i] = lrt;
            }
        }

        private void UpdateTransitionFx(float rawT)
        {
            if (fxOverlayGroup == null) return;

            float bell = Mathf.Sin(rawT * Mathf.PI);
            fxOverlayGroup.alpha = bell;

            // Move sweep opposite to camera travel direction so motion feels fast
            float sweepX = transitionDirection > 0f
                ? Mathf.Lerp(1.05f, -0.25f, rawT)
                : Mathf.Lerp(-0.25f, 1.05f, rawT);

            if (fxSweepRect != null)
            {
                fxSweepRect.anchorMin = new Vector2(sweepX, 0f);
                fxSweepRect.anchorMax = new Vector2(sweepX + 0.18f, 1f);
            }

            if (fxSpeedLines != null)
            {
                for (int i = 0; i < fxSpeedLines.Length; i++)
                {
                    if (fxSpeedLines[i] == null) continue;
                    float stagger = (i % 2 == 0 ? 0.12f : -0.10f);
                    float lineStart = Mathf.Clamp01(rawT + stagger);
                    float lx = transitionDirection > 0f
                        ? Mathf.Lerp(1.1f, -0.4f, lineStart)
                        : Mathf.Lerp(-0.4f, 1.1f, lineStart);
                    fxSpeedLines[i].anchorMin = new Vector2(lx, fxSpeedLines[i].anchorMin.y);
                    fxSpeedLines[i].anchorMax = new Vector2(lx + 0.34f, fxSpeedLines[i].anchorMax.y);
                }
            }
        }

        private void HideTransitionFx()
        {
            if (fxOverlayGroup != null)
            {
                fxOverlayGroup.alpha = 0f;
            }
        }

        private void UpdateNavigationButtonLabel()
        {
            if (navigationButtonText != null)
            {
                navigationButtonText.text = (currentRoom == RoomView.Kitchen) 
                    ? LocalizationManager2D.Get("hud.room_to_service") 
                    : LocalizationManager2D.Get("hud.room_to_kitchen");
            }
        }
    }
}
