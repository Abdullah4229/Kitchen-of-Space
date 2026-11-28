using UnityEngine;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Automatically adjusts a full-screen RectTransform to match Screen.safeArea
    /// so notches, punch-holes, and rounded mobile corners never clip HUD elements.
    /// Zero GC allocation during runtime.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class SafeAreaHelper2D : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = Rect.zero;
        private Vector2Int lastScreenSize = Vector2Int.zero;
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private const string WARMUP_CHARACTERS = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,!?:;-_+*#/'\"%&()[]{}<>=|@$€£✓✗◄►şŞıİğĞçÇöÖüÜ ";
        private bool isRebuildQueued = false;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
            PrewarmAllFonts();
        }

        private void OnEnable()
        {
            Font.textureRebuilt += HandleFontTextureRebuilt;
        }

        private void OnDisable()
        {
            Font.textureRebuilt -= HandleFontTextureRebuilt;
        }

        private void Start()
        {
            ApplySafeArea();
            StartCoroutine(CoInitialFontRefresh());
        }

        private void PrewarmAllFonts()
        {
            var texts = GetComponentsInChildren<UnityEngine.UI.Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t != null && t.font != null && t.font.dynamic)
                {
                    int size = t.fontSize > 0 ? t.fontSize : 24;
                    t.font.RequestCharactersInTexture(WARMUP_CHARACTERS, size, FontStyle.Normal);
                    t.font.RequestCharactersInTexture(WARMUP_CHARACTERS, size, FontStyle.Bold);
                }
            }
        }

        private System.Collections.IEnumerator CoInitialFontRefresh()
        {
            // Wait for CanvasScaler and device resolution pass
            yield return new WaitForEndOfFrame();
            PrewarmAllFonts();
            RefreshAllCanvasTexts();

            // Settle pass for any late-instantiated UI
            yield return null;
            yield return new WaitForEndOfFrame();
            RefreshAllCanvasTexts();
        }

        private void HandleFontTextureRebuilt(Font font)
        {
            if (!isRebuildQueued && gameObject.activeInHierarchy)
            {
                isRebuildQueued = true;
                StartCoroutine(CoDeferredRebuild(font));
            }
        }

        private System.Collections.IEnumerator CoDeferredRebuild(Font specificFont)
        {
            yield return new WaitForEndOfFrame();
            isRebuildQueued = false;
            RefreshAllCanvasTexts(specificFont);
        }

        public void RefreshAllCanvasTexts(Font specificFont = null)
        {
            var texts = GetComponentsInChildren<UnityEngine.UI.Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t != null && (specificFont == null || t.font == specificFont))
                {
                    t.FontTextureChanged();
                    t.enabled = false;
                    t.enabled = true;
                }
            }
            Canvas.ForceUpdateCanvases();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.width != lastScreenSize.x ||
                Screen.height != lastScreenSize.y ||
                Screen.orientation != lastOrientation)
            {
                ApplySafeArea();
            }
        }

        public void ApplySafeArea()
        {
            if (rectTransform == null)
            {
                rectTransform = GetComponent<RectTransform>();
            }

            Rect safeArea = Screen.safeArea;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            if (anchorMin.x >= 0f && anchorMin.y >= 0f && anchorMax.x <= 1f && anchorMax.y <= 1f)
            {
                rectTransform.anchorMin = anchorMin;
                rectTransform.anchorMax = anchorMax;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
            }
        }
    }
}
