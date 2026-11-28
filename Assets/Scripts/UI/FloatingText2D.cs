using System.Collections.Generic;
using UnityEngine;
using TMPro;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Pooled world-space floating text popup for gold rewards, tips, and station feedback.
    /// Automatically displays a starred Gold Coin sprite icon next to gold gains/losses/prices
    /// (replacing legacy "CR" text with a visual gold coin).
    /// </summary>
    [DisallowMultipleComponent]
    public class FloatingText2D : MonoBehaviour
    {
        private static readonly Queue<FloatingText2D> pool = new Queue<FloatingText2D>();
        private static Sprite cachedCoinSprite;

        [SerializeField] private TextMeshPro textMesh;
        [SerializeField] private SpriteRenderer coinRenderer;
        [SerializeField] private float floatSpeed = 1.35f;
        [SerializeField] private float lifetime = 1.25f;

        private float timer;
        private Color baseColor;
        private Vector3 targetScale = Vector3.one;
        private bool isCoinVisible;

        public static FloatingText2D Spawn(Vector3 worldPosition, string content, Color color, float fontSize = 3.2f, bool forceGoldCoin = false)
        {
            FloatingText2D instance = null;

            while (pool.Count > 0 && instance == null)
            {
                instance = pool.Dequeue();
            }

            if (instance == null)
            {
                var go = new GameObject("FloatingTextPopup");
                instance = go.AddComponent<FloatingText2D>();
                instance.CreateVisuals();
            }

            bool showCoin = forceGoldCoin || ShouldAutoShowCoin(content);
            instance.Activate(worldPosition, content, color, fontSize, showCoin);
            return instance;
        }

        private static bool ShouldAutoShowCoin(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            // Exclude progress strings like "+1/4" or "+1 HAMBURGER READY!"
            if (text.Contains("/") || text.Contains("READY") || text.Contains("HAZIR")) return false;

            if (text.StartsWith("+") || text.StartsWith("-") || text.StartsWith("2X! +"))
                return true;
            if (text.Contains("(-") || text.Contains("NEED ") || text.Contains("GEREKLİ"))
                return true;

            return false;
        }

        private void CreateVisuals()
        {
            textMesh = gameObject.AddComponent<TextMeshPro>();
            textMesh.alignment = TextAlignmentOptions.Center;
            textMesh.fontStyle = FontStyles.Bold;
            textMesh.textWrappingMode = TextWrappingModes.NoWrap;

            var mr = GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 50;
            }

            GameObject coinGo = new GameObject("CoinIcon");
            coinGo.transform.SetParent(transform, false);
            coinRenderer = coinGo.AddComponent<SpriteRenderer>();
            coinRenderer.sprite = GetOrCreateStarGoldCoinSprite();
            coinRenderer.sortingOrder = 51;
            coinGo.SetActive(false);
        }

        public static Sprite GetOrCreateStarGoldCoinSprite()
        {
            if (cachedCoinSprite != null) return cachedCoinSprite;

            int sz = 64;
            Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(sz * 0.5f, sz * 0.5f);
            float outerR = sz * 0.45f;
            float innerR = sz * 0.33f;

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist > outerR + 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float aa = Mathf.Clamp01(outerR - dist + 0.8f);
                    float spec = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(x, y), new Vector2(sz * 0.34f, sz * 0.68f)) / (sz * 0.56f));
                    Color rimCol = Color.Lerp(new Color(0.84f, 0.48f, 0.06f, 1f), new Color(1f, 0.96f, 0.52f, 1f), spec);
                    Color faceCol = Color.Lerp(new Color(0.96f, 0.68f, 0.10f, 1f), new Color(1f, 0.92f, 0.36f, 1f), spec);
                    Color col = dist > innerR ? rimCol : faceCol;
                    if (Mathf.Abs(dist - innerR) < 1.3f) col = new Color(0.75f, 0.42f, 0.05f, 1f);

                    // 5-pointed star in center
                    if (IsInsideFivePointStar(new Vector2(x - center.x, y - center.y), innerR * 0.68f))
                    {
                        col = new Color(1f, 0.98f, 0.82f, 1f);
                    }

                    col.a = aa;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            cachedCoinSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            return cachedCoinSprite;
        }

        private static bool IsInsideFivePointStar(Vector2 p, float radius)
        {
            float r = p.magnitude;
            if (r > radius) return false;

            float angle = Mathf.Atan2(p.y, p.x) - Mathf.PI * 0.5f;
            float sector = Mathf.PI * 2f / 5f;
            float halfSector = sector * 0.5f;
            float a = Mathf.Repeat(angle + halfSector, sector) - halfSector;
            float absA = Mathf.Abs(a);

            // Straight line in Cartesian coordinates from tip (0, radius) to valley (innerR * sin(36°), innerR * cos(36°))
            float px = r * Mathf.Sin(absA);
            float py = r * Mathf.Cos(absA);
            float innerR = radius * 0.40f;
            Vector2 tip = new Vector2(0f, radius);
            Vector2 valley = new Vector2(innerR * Mathf.Sin(halfSector), innerR * Mathf.Cos(halfSector));
            // Cross product to check if (px, py) is inside the straight edge from tip to valley
            Vector2 edge = valley - tip;
            Vector2 toP = new Vector2(px, py) - tip;
            return (edge.x * toP.y - edge.y * toP.x) <= 0f;
        }

        public void Activate(Vector3 worldPosition, string content, Color color, float fontSize, bool showCoin = false)
        {
            if (textMesh == null)
            {
                CreateVisuals();
            }

            // Strip any accidental " CR" suffix
            if (!string.IsNullOrEmpty(content) && content.Contains(" CR"))
            {
                content = content.Replace(" CR", "");
            }

            transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);
            transform.localScale = Vector3.one * 1.35f;
            targetScale = Vector3.one;

            baseColor = color;
            textMesh.text = content;
            textMesh.fontSize = fontSize;
            textMesh.color = baseColor;
            textMesh.ForceMeshUpdate();

            isCoinVisible = showCoin;
            if (coinRenderer != null)
            {
                coinRenderer.gameObject.SetActive(isCoinVisible);
                if (isCoinVisible)
                {
                    if (coinRenderer.sprite == null)
                    {
                        coinRenderer.sprite = GetOrCreateStarGoldCoinSprite();
                    }
                    coinRenderer.color = Color.white;
                    float textHalfWidth = textMesh.preferredWidth * 0.5f;
                    float iconScale = Mathf.Clamp(fontSize * 0.14f, 0.34f, 0.52f);
                    coinRenderer.transform.localScale = new Vector3(iconScale, iconScale, 1f);
                    coinRenderer.transform.localPosition = new Vector3(-textHalfWidth - iconScale * 0.62f, 0.02f, 0f);
                }
            }

            timer = 0f;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            timer += Time.deltaTime;
            float normalizedTime = Mathf.Clamp01(timer / lifetime);

            // Float upward gently
            transform.position += Vector3.up * (floatSpeed * Time.deltaTime);

            // Smoothly settle scale from initial punch
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.deltaTime * 10f);

            // Fade out during the second half of lifetime
            float alpha = normalizedTime < 0.5f ? 1f : Mathf.Lerp(1f, 0f, (normalizedTime - 0.5f) * 2f);
            if (textMesh != null)
            {
                textMesh.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            }
            if (isCoinVisible && coinRenderer != null)
            {
                coinRenderer.color = new Color(1f, 1f, 1f, alpha);
            }

            if (timer >= lifetime)
            {
                ReturnToPool();
            }
        }

        private void ReturnToPool()
        {
            gameObject.SetActive(false);
            pool.Enqueue(this);
        }
    }
}
