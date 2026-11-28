using System.Collections.Generic;
using UnityEngine;
using SpaceKitchen.Entities;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Generates and caches crisp, anti-aliased 2D sprites for all Planet 2 (Sweet Planet)
    /// ingredients (128x128 @ PPU 104) and space desserts (140x140 @ PPU 105),
    /// matching the exact pixel-per-unit dimensions of Planet 1 items so world localScales stay untouched.
    /// </summary>
    public static class SweetPlanetSprites2D
    {
        private static readonly Dictionary<IngredientType, Sprite> s_cache = new Dictionary<IngredientType, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticCache()
        {
            s_cache.Clear();
        }

        public static bool IsSweetPlanetIngredientOrDish(IngredientType type)
        {
            return (int)type >= 30 && (int)type <= 49;
        }

        public static bool IsSweetPlanetDish(IngredientType type)
        {
            return type == IngredientType.CosmicWaffle ||
                   type == IngredientType.GalacticSouffle ||
                   type == IngredientType.StarSundae;
        }

        public static Sprite GetOrCreateSprite(IngredientType type)
        {
            if (s_cache.TryGetValue(type, out var cached) && cached != null)
            {
                return cached;
            }

            Sprite created = BuildSprite(type);
            if (created != null)
            {
                s_cache[type] = created;
            }
            return created;
        }

        private static Sprite BuildSprite(IngredientType type)
        {
            bool isDish = IsSweetPlanetDish(type);
            int size = isDish ? 140 : 128;
            float ppu = isDish ? 105f : 104f;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Tex_" + type;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            var pixels = new Color[size * size];
            switch (type)
            {
                case IngredientType.RawStrawberry:
                    DrawRawStrawberry(pixels, size);
                    break;
                case IngredientType.SlicedStrawberry:
                    DrawSlicedStrawberry(pixels, size);
                    break;
                case IngredientType.RawBanana:
                    DrawRawBanana(pixels, size);
                    break;
                case IngredientType.SlicedBanana:
                    DrawSlicedBanana(pixels, size);
                    break;
                case IngredientType.RawCocoa:
                    DrawRawCocoa(pixels, size);
                    break;
                case IngredientType.CrushedCocoa:
                    DrawCrushedCocoa(pixels, size);
                    break;
                case IngredientType.WaffleBatter:
                    DrawWaffleBatter(pixels, size);
                    break;
                case IngredientType.StarCream:
                    DrawStarCream(pixels, size);
                    break;
                case IngredientType.CosmicWaffle:
                    DrawCosmicWaffle(pixels, size);
                    break;
                case IngredientType.GalacticSouffle:
                    DrawGalacticSouffle(pixels, size);
                    break;
                case IngredientType.StarSundae:
                    DrawStarSundae(pixels, size);
                    break;
                default:
                    tex.DestroyIfTemp();
                    return null;
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
            sprite.name = "Sprite_" + type;
            return sprite;
        }

        private static void DestroyIfTemp(this Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }

        private static void BlendPixel(Color[] buf, int size, int x, int y, Color src)
        {
            if (x < 0 || x >= size || y < 0 || y >= size || src.a <= 0.001f) return;
            int idx = y * size + x;
            Color dst = buf[idx];
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color rgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            rgb.a = outA;
            buf[idx] = rgb;
        }

        private static void FillCircle(Color[] buf, int size, Vector2 c, float r, Color fill, Color outline, float outlineWidth = 3.2f)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - r - outlineWidth - 2f));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(c.x + r + outlineWidth + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - r - outlineWidth - 2f));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(c.y + r + outlineWidth + 2f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    if (outlineWidth > 0f)
                    {
                        float oa = Mathf.Clamp01((r + outlineWidth) - d);
                        if (oa > 0f)
                        {
                            Color oc = outline;
                            oc.a *= oa;
                            BlendPixel(buf, size, x, y, oc);
                        }
                    }
                    float fa = Mathf.Clamp01(r - d + 0.5f);
                    if (fa > 0f)
                    {
                        Color fc = fill;
                        fc.a *= fa;
                        BlendPixel(buf, size, x, y, fc);
                    }
                }
            }
        }

        private static void FillEllipse(Color[] buf, int size, Vector2 c, Vector2 radii, float angleDeg, Color fill, Color outline, float outlineWidth = 3.0f)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(-rad);
            float sin = Mathf.Sin(-rad);
            float maxR = Mathf.Max(radii.x, radii.y) + outlineWidth + 3f;

            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - maxR));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(c.x + maxR));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - maxR));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(c.y + maxR));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                    Vector2 rp = new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);

                    if (outlineWidth > 0f)
                    {
                        Vector2 orad = radii + new Vector2(outlineWidth, outlineWidth);
                        float od = Mathf.Sqrt((rp.x * rp.x) / (orad.x * orad.x) + (rp.y * rp.y) / (orad.y * orad.y));
                        float oa = Mathf.Clamp01((1f - od) * Mathf.Min(orad.x, orad.y));
                        if (oa > 0f)
                        {
                            Color oc = outline;
                            oc.a *= oa;
                            BlendPixel(buf, size, x, y, oc);
                        }
                    }

                    float fd = Mathf.Sqrt((rp.x * rp.x) / (radii.x * radii.x) + (rp.y * rp.y) / (radii.y * radii.y));
                    float fa = Mathf.Clamp01((1f - fd) * Mathf.Min(radii.x, radii.y));
                    if (fa > 0f)
                    {
                        Color fc = fill;
                        fc.a *= fa;
                        BlendPixel(buf, size, x, y, fc);
                    }
                }
            }
        }

        private static void FillRoundedBox(Color[] buf, int size, Vector2 c, Vector2 halfExtents, float cornerR, float angleDeg, Color fill, Color outline, float outlineWidth = 3.0f)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(-rad);
            float sin = Mathf.Sin(-rad);
            float bound = halfExtents.magnitude + cornerR + outlineWidth + 4f;

            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - bound));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(c.x + bound));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - bound));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(c.y + bound));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                    Vector2 rp = new Vector2(Mathf.Abs(p.x * cos - p.y * sin), Mathf.Abs(p.x * sin + p.y * cos));
                    Vector2 q = rp - (halfExtents - new Vector2(cornerR, cornerR));
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cornerR;

                    if (outlineWidth > 0f)
                    {
                        float oa = Mathf.Clamp01(outlineWidth - dist + 0.5f);
                        if (oa > 0f)
                        {
                            Color oc = outline;
                            oc.a *= oa;
                            BlendPixel(buf, size, x, y, oc);
                        }
                    }

                    float fa = Mathf.Clamp01(0.5f - dist);
                    if (fa > 0f)
                    {
                        Color fc = fill;
                        fc.a *= fa;
                        BlendPixel(buf, size, x, y, fc);
                    }
                }
            }
        }

        private static void DrawSparkleStar(Color[] buf, int size, Vector2 c, float radius, Color color)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - radius - 2f));
            int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(c.x + radius + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - radius - 2f));
            int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(c.y + radius + 2f));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - c.x) / radius;
                    float dy = Mathf.Abs(y + 0.5f - c.y) / radius;
                    float star = Mathf.Pow(dx, 0.55f) + Mathf.Pow(dy, 0.55f);
                    float a = Mathf.Clamp01((1f - star) * 3.5f);
                    if (a > 0f)
                    {
                        Color col = color;
                        col.a *= a;
                        BlendPixel(buf, size, x, y, col);
                    }
                }
            }
        }

        // 1. RawStrawberry: Plump cosmic red berry with leafy crown & golden seeds
        private static void DrawRawStrawberry(Color[] buf, int s)
        {
            Color outline = new Color(0.24f, 0.05f, 0.12f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.46f);

            for (int y = 14; y < s - 16; y++)
            {
                for (int x = 18; x < s - 18; x++)
                {
                    float nx = (x + 0.5f - c.x) / 34f;
                    float ny = (y + 0.5f - c.y) / 38f;
                    float taper = Mathf.Lerp(0.52f, 1.15f, Mathf.Clamp01((ny + 1f) * 0.5f));
                    float d = Mathf.Sqrt((nx / taper) * (nx / taper) + ny * ny);

                    float oa = Mathf.Clamp01((1.09f - d) * 14f);
                    if (oa > 0f)
                    {
                        Color oc = outline;
                        oc.a *= oa;
                        BlendPixel(buf, s, x, y, oc);
                    }

                    float fa = Mathf.Clamp01((1.0f - d) * 14f);
                    if (fa > 0f)
                    {
                        Color body = Color.Lerp(new Color(0.86f, 0.10f, 0.28f, 1f), new Color(1.0f, 0.28f, 0.44f, 1f), Mathf.Clamp01((ny + 0.8f) * 0.65f));
                        body.a = fa;
                        BlendPixel(buf, s, x, y, body);
                    }
                }
            }

            // Gloss highlight
            FillEllipse(buf, s, c + new Vector2(-11f, 9f), new Vector2(7f, 13f), -22f, new Color(1f, 0.72f, 0.80f, 0.65f), Color.clear, 0f);

            // Golden seeds
            Vector2[] seeds =
            {
                new Vector2(-12, 4), new Vector2(0, 6), new Vector2(12, 4),
                new Vector2(-7, -8), new Vector2(7, -8), new Vector2(0, -19)
            };
            Color seedCol = new Color(1f, 0.90f, 0.42f, 0.95f);
            for (int i = 0; i < seeds.Length; i++)
            {
                FillEllipse(buf, s, c + seeds[i], new Vector2(2.4f, 3.6f), 0f, seedCol, Color.clear, 0f);
            }

            // Leafy green crown
            Color leafCol = new Color(0.22f, 0.84f, 0.42f, 1f);
            Color leafOut = new Color(0.07f, 0.28f, 0.14f, 1f);
            FillEllipse(buf, s, c + new Vector2(-15f, 33f), new Vector2(14f, 6.5f), -24f, leafCol, leafOut, 2.5f);
            FillEllipse(buf, s, c + new Vector2(15f, 33f), new Vector2(14f, 6.5f), 24f, leafCol, leafOut, 2.5f);
            FillEllipse(buf, s, c + new Vector2(0f, 36f), new Vector2(10f, 7.5f), 0f, new Color(0.32f, 0.94f, 0.50f, 1f), leafOut, 2.5f);
        }

        // 2. SlicedStrawberry: Two juicy strawberry halves showing bright pink-white core
        private static void DrawSlicedStrawberry(Color[] buf, int s)
        {
            Color outline = new Color(0.28f, 0.05f, 0.14f, 1f);
            Color outerRed = new Color(0.96f, 0.18f, 0.36f, 1f);
            Color innerPink = new Color(1.0f, 0.76f, 0.84f, 1f);
            Color coreWhite = new Color(1.0f, 0.95f, 0.97f, 1f);

            Vector2[] centers = { new Vector2(s * 0.39f, s * 0.54f), new Vector2(s * 0.63f, s * 0.44f) };
            float[] angles = { 18f, -16f };
            for (int i = 0; i < 2; i++)
            {
                FillEllipse(buf, s, centers[i], new Vector2(23f, 27f), angles[i], outerRed, outline, 3.0f);
                FillEllipse(buf, s, centers[i], new Vector2(15f, 19f), angles[i], innerPink, Color.clear, 0f);
                FillEllipse(buf, s, centers[i], new Vector2(7f, 11f), angles[i], coreWhite, Color.clear, 0f);
            }
            DrawSparkleStar(buf, s, new Vector2(s * 0.76f, s * 0.74f), 8f, new Color(1f, 0.95f, 0.65f, 0.9f));
        }

        // 3. RawBanana: Curved golden-yellow crescent moon banana
        private static void DrawRawBanana(Color[] buf, int s)
        {
            Color outline = new Color(0.32f, 0.20f, 0.04f, 1f);
            Vector2 arcCenter = new Vector2(s * 0.36f, s * 0.64f);
            float arcR = 34f;
            float tubeR = 12.5f;

            for (int y = 10; y < s - 10; y++)
            {
                for (int x = 10; x < s - 10; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - arcCenter;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    // Crescent span from -85 deg to +22 deg
                    float clampedAng = Mathf.Clamp(ang, -85f, 22f) * Mathf.Deg2Rad;
                    Vector2 closest = new Vector2(Mathf.Cos(clampedAng), Mathf.Sin(clampedAng)) * arcR;
                    float tNorm = Mathf.InverseLerp(-85f, 22f, ang);
                    float endTaper = Mathf.Sin(Mathf.Clamp01(tNorm) * Mathf.PI);
                    float localR = Mathf.Lerp(4.5f, tubeR, Mathf.Pow(endTaper, 0.55f));

                    float d = Vector2.Distance(p, closest);
                    float oa = Mathf.Clamp01((localR + 3.2f) - d);
                    if (oa > 0f)
                    {
                        Color oc = outline;
                        oc.a *= oa;
                        BlendPixel(buf, s, x, y, oc);
                    }

                    float fa = Mathf.Clamp01(localR - d + 0.5f);
                    if (fa > 0f)
                    {
                        Color yel = Color.Lerp(new Color(0.95f, 0.76f, 0.14f, 1f), new Color(1.0f, 0.94f, 0.38f, 1f), Mathf.Clamp01((y - 30f) / 60f));
                        yel.a = fa;
                        BlendPixel(buf, s, x, y, yel);
                    }
                }
            }

            // Brown stem tip
            FillCircle(buf, s, arcCenter + new Vector2(Mathf.Cos(22f * Mathf.Deg2Rad), Mathf.Sin(22f * Mathf.Deg2Rad)) * arcR, 4.8f, new Color(0.45f, 0.28f, 0.10f, 1f), outline, 2f);
        }

        // 4. SlicedBanana: 3 creamy banana coin slices
        private static void DrawSlicedBanana(Color[] buf, int s)
        {
            Color outline = new Color(0.35f, 0.24f, 0.06f, 1f);
            Color rim = new Color(1.0f, 0.88f, 0.28f, 1f);
            Color flesh = new Color(1.0f, 0.97f, 0.78f, 1f);
            Color centerSeed = new Color(0.82f, 0.66f, 0.26f, 0.85f);

            Vector2[] coins =
            {
                new Vector2(s * 0.36f, s * 0.58f),
                new Vector2(s * 0.64f, s * 0.56f),
                new Vector2(s * 0.50f, s * 0.37f)
            };

            for (int i = 0; i < coins.Length; i++)
            {
                FillCircle(buf, s, coins[i], 20f, rim, outline, 3.0f);
                FillCircle(buf, s, coins[i], 15.5f, flesh, Color.clear, 0f);
                FillCircle(buf, s, coins[i], 4.2f, centerSeed, Color.clear, 0f);
            }
        }

        // 5. RawCocoa: Rich cosmic cocoa pod with ridges
        private static void DrawRawCocoa(Color[] buf, int s)
        {
            Color outline = new Color(0.18f, 0.08f, 0.04f, 1f);
            Color darkChoc = new Color(0.46f, 0.22f, 0.11f, 1f);
            Color warmChoc = new Color(0.64f, 0.34f, 0.18f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);

            FillEllipse(buf, s, c, new Vector2(26f, 38f), -24f, darkChoc, outline, 3.2f);
            FillEllipse(buf, s, c + new Vector2(-4f, 4f), new Vector2(15f, 29f), -24f, warmChoc, Color.clear, 0f);
            FillEllipse(buf, s, c + new Vector2(6f, -3f), new Vector2(8f, 26f), -24f, new Color(0.36f, 0.16f, 0.08f, 0.85f), Color.clear, 0f);
            FillEllipse(buf, s, c + new Vector2(-8f, 10f), new Vector2(5f, 14f), -24f, new Color(0.85f, 0.56f, 0.36f, 0.55f), Color.clear, 0f);
        }

        // 6. CrushedCocoa: Chocolate chunks & cocoa nibs
        private static void DrawCrushedCocoa(Color[] buf, int s)
        {
            Color outline = new Color(0.16f, 0.07f, 0.03f, 1f);
            Color chocA = new Color(0.48f, 0.24f, 0.12f, 1f);
            Color chocB = new Color(0.62f, 0.33f, 0.18f, 1f);

            FillRoundedBox(buf, s, new Vector2(s * 0.38f, s * 0.54f), new Vector2(16f, 14f), 4f, 18f, chocA, outline, 3.0f);
            FillRoundedBox(buf, s, new Vector2(s * 0.63f, s * 0.48f), new Vector2(15f, 13f), 4f, -22f, chocB, outline, 3.0f);
            FillRoundedBox(buf, s, new Vector2(s * 0.48f, s * 0.33f), new Vector2(13f, 11f), 3.5f, 8f, chocA, outline, 2.8f);
            FillCircle(buf, s, new Vector2(s * 0.30f, s * 0.34f), 5.5f, chocB, outline, 2.2f);
            FillCircle(buf, s, new Vector2(s * 0.68f, s * 0.68f), 5.0f, chocA, outline, 2.2f);
        }

        // 7. WaffleBatter: Bowl/pitcher of golden sweet waffle batter
        private static void DrawWaffleBatter(Color[] buf, int s)
        {
            Color outline = new Color(0.24f, 0.16f, 0.30f, 1f);
            Color bowlCol = new Color(0.45f, 0.78f, 0.98f, 1f);
            Color batterCol = new Color(1.0f, 0.86f, 0.46f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.44f);

            // Mixing bowl base
            FillEllipse(buf, s, c, new Vector2(34f, 24f), 0f, bowlCol, outline, 3.2f);
            // Golden sweet batter top rim
            FillEllipse(buf, s, c + new Vector2(0f, 12f), new Vector2(32f, 13f), 0f, batterCol, outline, 3.0f);
            FillEllipse(buf, s, c + new Vector2(-5f, 13f), new Vector2(18f, 6.5f), 0f, new Color(1f, 0.95f, 0.72f, 0.85f), Color.clear, 0f);
            // Whisk handle peeking up
            FillRoundedBox(buf, s, c + new Vector2(16f, 26f), new Vector2(4.5f, 14f), 3f, -28f, new Color(0.88f, 0.92f, 0.98f, 1f), outline, 2.5f);
        }

        // 8. StarCream: Fluffy cosmic whipped star cream swirl with golden star
        private static void DrawStarCream(Color[] buf, int s)
        {
            Color outline = new Color(0.22f, 0.18f, 0.36f, 1f);
            Color creamBase = new Color(0.94f, 0.96f, 1.0f, 1f);
            Color creamTop = new Color(1.0f, 0.99f, 1.0f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.48f);

            FillEllipse(buf, s, c + new Vector2(0f, -12f), new Vector2(31f, 15f), 0f, creamBase, outline, 3.2f);
            FillEllipse(buf, s, c + new Vector2(0f, 2f), new Vector2(24f, 13f), 0f, creamTop, outline, 3.0f);
            FillEllipse(buf, s, c + new Vector2(2f, 15f), new Vector2(15f, 11f), -10f, creamTop, outline, 2.8f);
            DrawSparkleStar(buf, s, c + new Vector2(0f, 24f), 11f, new Color(1.0f, 0.88f, 0.26f, 1f));
        }

        // 9. CosmicWaffle (Finished Dish 1): Golden waffle on cosmic plate + strawberries + whipped StarCream
        private static void DrawCosmicWaffle(Color[] buf, int s)
        {
            Color outline = new Color(0.22f, 0.10f, 0.24f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);

            // Pastel cosmic plate
            FillCircle(buf, s, c, 54f, new Color(0.92f, 0.95f, 1.0f, 1f), outline, 3.5f);
            FillCircle(buf, s, c, 44f, new Color(0.82f, 0.88f, 0.98f, 1f), Color.clear, 0f);

            // Golden waffle square
            Color waffleGold = new Color(0.95f, 0.66f, 0.20f, 1f);
            Color pocketDark = new Color(0.74f, 0.44f, 0.10f, 0.95f);
            FillRoundedBox(buf, s, c, new Vector2(34f, 34f), 10f, 8f, waffleGold, outline, 3.2f);

            // Waffle grid pockets
            for (int gx = -1; gx <= 1; gx++)
            {
                for (int gy = -1; gy <= 1; gy++)
                {
                    FillRoundedBox(buf, s, c + new Vector2(gx * 16f, gy * 16f), new Vector2(5.2f, 5.2f), 2f, 8f, pocketDark, Color.clear, 0f);
                }
            }

            // Strawberry slices & whipped StarCream dollop
            Color berry = new Color(0.98f, 0.18f, 0.36f, 1f);
            FillCircle(buf, s, c + new Vector2(-14f, -10f), 10f, berry, outline, 2.2f);
            FillCircle(buf, s, c + new Vector2(15f, -8f), 10f, berry, outline, 2.2f);
            FillCircle(buf, s, c + new Vector2(0f, 6f), 15f, new Color(1f, 0.99f, 1f, 1f), outline, 2.6f);
            DrawSparkleStar(buf, s, c + new Vector2(0f, 8f), 9f, new Color(1f, 0.86f, 0.24f, 1f));
        }

        // 10. GalacticSouffle (Finished Dish 2): Ramekin with risen dark chocolate soufflé, banana & cream
        private static void DrawGalacticSouffle(Color[] buf, int s)
        {
            Color outline = new Color(0.18f, 0.08f, 0.22f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.48f);

            // Saucer
            FillEllipse(buf, s, c + new Vector2(0f, -24f), new Vector2(48f, 15f), 0f, new Color(0.96f, 0.88f, 0.98f, 1f), outline, 3.2f);

            // Puffed chocolate soufflé top
            FillEllipse(buf, s, c + new Vector2(0f, 16f), new Vector2(34f, 22f), 0f, new Color(0.42f, 0.20f, 0.12f, 1f), outline, 3.2f);
            // Powdered sugar / star glaze
            FillEllipse(buf, s, c + new Vector2(0f, 24f), new Vector2(24f, 10f), 0f, new Color(0.98f, 0.94f, 0.96f, 0.88f), Color.clear, 0f);

            // White porcelain ramekin cup
            FillRoundedBox(buf, s, c + new Vector2(0f, -8f), new Vector2(33f, 20f), 7f, 0f, new Color(0.96f, 0.94f, 1.0f, 1f), outline, 3.2f);

            // Banana coin + StarCream crown
            FillCircle(buf, s, c + new Vector2(-14f, 26f), 9.5f, new Color(1.0f, 0.90f, 0.34f, 1f), outline, 2.2f);
            FillCircle(buf, s, c + new Vector2(8f, 28f), 11f, new Color(1f, 0.99f, 1f, 1f), outline, 2.4f);
            DrawSparkleStar(buf, s, c + new Vector2(8f, 30f), 8f, new Color(1f, 0.86f, 0.25f, 1f));
        }

        // 11. StarSundae (Finished Dish 3): Tall cosmic parfait glass with pink strawberry, banana & chocolate scoops + star topper
        private static void DrawStarSundae(Color[] buf, int s)
        {
            Color outline = new Color(0.20f, 0.10f, 0.32f, 1f);
            Vector2 c = new Vector2(s * 0.5f, s * 0.5f);

            // Pedestal foot & stem
            FillEllipse(buf, s, c + new Vector2(0f, -44f), new Vector2(24f, 8f), 0f, new Color(0.78f, 0.92f, 1.0f, 1f), outline, 3.0f);
            FillRoundedBox(buf, s, c + new Vector2(0f, -28f), new Vector2(7f, 16f), 3f, 0f, new Color(0.84f, 0.95f, 1.0f, 1f), outline, 2.8f);

            // Parfait glass goblet
            FillEllipse(buf, s, c + new Vector2(0f, -4f), new Vector2(32f, 24f), 0f, new Color(0.85f, 0.95f, 1.0f, 0.95f), outline, 3.2f);
            FillEllipse(buf, s, c + new Vector2(0f, -6f), new Vector2(26f, 18f), 0f, new Color(0.98f, 0.45f, 0.72f, 1f), Color.clear, 0f);

            // 3 ice cream scoops (Strawberry pink, Banana gold, Chocolate)
            FillCircle(buf, s, c + new Vector2(-15f, 14f), 16f, new Color(1.0f, 0.46f, 0.70f, 1f), outline, 2.8f);
            FillCircle(buf, s, c + new Vector2(15f, 14f), 16f, new Color(1.0f, 0.90f, 0.38f, 1f), outline, 2.8f);
            FillCircle(buf, s, c + new Vector2(0f, 26f), 17f, new Color(0.50f, 0.25f, 0.14f, 1f), outline, 2.8f);

            // Whipped cream & golden star topper
            FillCircle(buf, s, c + new Vector2(0f, 40f), 10.5f, Color.white, outline, 2.4f);
            DrawSparkleStar(buf, s, c + new Vector2(0f, 44f), 10f, new Color(1.0f, 0.88f, 0.22f, 1f));
        }
    }
}
