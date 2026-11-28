using UnityEngine;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Procedurally renders and caches 7 crisp, distinct anti-aliased 96x96 Chef Rank emblem sprites
    /// tailored to each rank's theme:
    ///   Rank 1 (Space Trainee):        Mint Medallion + Classic White Puffy Chef Toque Hat
    ///   Rank 2 (Orbital Cook):         Cyan Medallion + Golden Planet & Tilted Orbit Ring
    ///   Rank 3 (Nebula Chef):          Violet-Magenta Medallion + Twin Spiral Nebula & Stars
    ///   Rank 4 (Galactic Head Chef):   Royal Sapphire Shield + Golden Chef Hat & Star
    ///   Rank 5 (Star Master):          Solar Amber Medallion + Radiant 5-Pointed Supernova Star
    ///   Rank 6 (Cosmic Grandmaster):   Ruby-Amethyst Medallion + Winged Cyan Cosmic Diamond
    ///   Rank 7 (Celestial Legend):     Sunburst Gold Medallion + Royal Imperial Crown with Gems
    /// Cached statically so textures are generated at most once per session with zero runtime GC.
    /// </summary>
    public static class ChefRankBadgeSprites2D
    {
        private const int Size = 96;
        private static readonly Sprite[] CachedBadges = new Sprite[8]; // 1..7

        public static Sprite GetBadgeSprite(int rank)
        {
            int clamped = Mathf.Clamp(rank, 1, 7);
            if (CachedBadges[clamped] != null)
            {
                return CachedBadges[clamped];
            }

            Sprite created = BuildRankSprite(clamped);
            CachedBadges[clamped] = created;
            return created;
        }

        private static Sprite BuildRankSprite(int rank)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "Sprite_ChefRankBadge_" + rank,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            GetRankPalette(rank, out Color bgInner, out Color bgOuter, out Color rimMain, out Color rimHighlight);

            float half = (Size - 1) * 0.5f;
            float outerRadius = half - 2.5f;
            float innerRadius = outerRadius - 5.5f;

            var pixels = new Color[Size * Size];

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - half) / half; // -1..1
                    float dy = (y - half) / half; // -1..1
                    float distPx = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));

                    // Outer medallion silhouette (Rank 4 & 6 use a subtle octagonal/crest contour, Rank 7 sunburst scallops)
                    float effectiveOuter = outerRadius;
                    if (rank == 4 || rank == 6)
                    {
                        float angle = Mathf.Atan2(dy, dx);
                        effectiveOuter += Mathf.Cos(angle * 6f) * 1.4f;
                    }
                    else if (rank == 7)
                    {
                        float angle = Mathf.Atan2(dy, dx);
                        effectiveOuter += Mathf.Cos(angle * 12f) * 1.8f;
                    }

                    float outerAlpha = Mathf.Clamp01((effectiveOuter - distPx) * 1.15f);
                    if (outerAlpha <= 0.001f)
                    {
                        pixels[y * Size + x] = Color.clear;
                        continue;
                    }

                    // Base medallion & metallic rim
                    float innerMask = Mathf.Clamp01((innerRadius - distPx) * 1.15f);
                    float gradT = Mathf.Clamp01(distPx / Mathf.Max(1f, innerRadius));
                    Color bodyCol = Color.Lerp(bgInner, bgOuter, gradT * gradT);

                    // Subtle top-left glossy sheen inside medallion
                    float sheen = Mathf.Clamp01((-dx * 0.45f + dy * 0.65f) - 0.10f) * 0.22f;
                    bodyCol = Color.Lerp(bodyCol, Color.white, sheen);

                    float rimLight = Mathf.Clamp01((-dx * 0.4f + dy * 0.7f + 0.3f));
                    Color rimCol = Color.Lerp(rimMain, rimHighlight, rimLight * 0.65f);

                    Color col = Color.Lerp(rimCol, bodyCol, innerMask);

                    // Draw rank-specific emblem icon in normalized coordinates (dx, dy in -1..1)
                    ApplyRankSymbol(rank, dx, dy, ref col);

                    col.a = outerAlpha;
                    pixels[y * Size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, false);

            return Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void GetRankPalette(int rank, out Color bgInner, out Color bgOuter, out Color rimMain, out Color rimHighlight)
        {
            switch (rank)
            {
                case 1: // Mint Trainee
                    bgInner = new Color(0.18f, 0.58f, 0.52f, 1f);
                    bgOuter = new Color(0.08f, 0.28f, 0.30f, 1f);
                    rimMain = new Color(0.52f, 0.86f, 0.78f, 1f);
                    rimHighlight = new Color(0.90f, 1.0f, 0.96f, 1f);
                    break;
                case 2: // Orbital Cyan
                    bgInner = new Color(0.16f, 0.48f, 0.86f, 1f);
                    bgOuter = new Color(0.07f, 0.18f, 0.44f, 1f);
                    rimMain = new Color(0.38f, 0.84f, 1.0f, 1f);
                    rimHighlight = new Color(0.90f, 0.98f, 1.0f, 1f);
                    break;
                case 3: // Nebula Violet
                    bgInner = new Color(0.56f, 0.22f, 0.82f, 1f);
                    bgOuter = new Color(0.22f, 0.08f, 0.42f, 1f);
                    rimMain = new Color(0.88f, 0.52f, 1.0f, 1f);
                    rimHighlight = new Color(1.0f, 0.90f, 1.0f, 1f);
                    break;
                case 4: // Galactic Sapphire + Gold Rim
                    bgInner = new Color(0.18f, 0.36f, 0.78f, 1f);
                    bgOuter = new Color(0.08f, 0.14f, 0.38f, 1f);
                    rimMain = new Color(0.94f, 0.72f, 0.18f, 1f);
                    rimHighlight = new Color(1.0f, 0.95f, 0.65f, 1f);
                    break;
                case 5: // Star Master Amber
                    bgInner = new Color(0.86f, 0.38f, 0.10f, 1f);
                    bgOuter = new Color(0.38f, 0.10f, 0.06f, 1f);
                    rimMain = new Color(1.0f, 0.80f, 0.22f, 1f);
                    rimHighlight = new Color(1.0f, 0.98f, 0.78f, 1f);
                    break;
                case 6: // Cosmic Grandmaster Ruby-Amethyst
                    bgInner = new Color(0.76f, 0.14f, 0.42f, 1f);
                    bgOuter = new Color(0.28f, 0.05f, 0.22f, 1f);
                    rimMain = new Color(0.58f, 0.92f, 1.0f, 1f);
                    rimHighlight = new Color(0.96f, 1.0f, 1.0f, 1f);
                    break;
                default: // Rank 7 Celestial Legend Gold
                    bgInner = new Color(0.78f, 0.48f, 0.08f, 1f);
                    bgOuter = new Color(0.36f, 0.16f, 0.04f, 1f);
                    rimMain = new Color(1.0f, 0.84f, 0.20f, 1f);
                    rimHighlight = new Color(1.0f, 0.99f, 0.82f, 1f);
                    break;
            }
        }

        private static void ApplyRankSymbol(int rank, float dx, float dy, ref Color col)
        {
            switch (rank)
            {
                case 1: // Puffy White Chef Toque Hat
                    DrawChefHat(dx, dy, new Color(0.98f, 0.99f, 1.0f, 1f), new Color(0.80f, 0.88f, 0.94f, 1f), false, ref col);
                    break;

                case 2: // Planet + Tilted Orbit Ring
                    DrawOrbitalPlanet(dx, dy, ref col);
                    break;

                case 3: // Swirling Nebula + Twin Stars
                    DrawNebulaSwirl(dx, dy, ref col);
                    break;

                case 4: // Golden Chef Hat + Center Sapphire Star
                    DrawChefHat(dx, dy, new Color(1.0f, 0.88f, 0.30f, 1f), new Color(0.88f, 0.62f, 0.12f, 1f), true, ref col);
                    break;

                case 5: // Radiant 5-Pointed Supernova Star
                    DrawFivePointStar(dx, dy, 0f, 0.02f, 0.56f, 0.24f, new Color(1.0f, 0.95f, 0.42f, 1f), new Color(1.0f, 0.72f, 0.14f, 1f), ref col);
                    break;

                case 6: // Winged Cosmic Diamond
                    DrawWingedDiamond(dx, dy, ref col);
                    break;

                default: // Rank 7 Royal Imperial Crown with Gems
                    DrawImperialCrown(dx, dy, ref col);
                    break;
            }
        }

        private static void DrawChefHat(float dx, float dy, Color topCol, Color bandCol, bool addCenterStar, ref Color col)
        {
            // Three puffy clouds on top + headband below
            float cLeft = CircleMask(dx, dy, -0.22f, 0.12f, 0.21f);
            float cMid = CircleMask(dx, dy, 0f, 0.22f, 0.25f);
            float cRight = CircleMask(dx, dy, 0.22f, 0.12f, 0.21f);
            float stem = BoxMask(dx, dy, 0f, -0.14f, 0.30f, 0.20f, 0.05f);
            float band = BoxMask(dx, dy, 0f, -0.30f, 0.31f, 0.08f, 0.03f);

            float hatMask = Mathf.Max(Mathf.Max(cLeft, cMid), Mathf.Max(cRight, stem));
            if (hatMask > 0.01f)
            {
                Color shaded = Color.Lerp(bandCol, topCol, Mathf.Clamp01(dy + 0.45f));
                col = Color.Lerp(col, shaded, hatMask);
            }
            if (band > 0.01f)
            {
                col = Color.Lerp(col, bandCol, band);
            }
            if (addCenterStar)
            {
                DrawFourSparkle(dx, dy, 0f, 0.08f, 0.20f, new Color(1f, 1f, 1f, 1f), ref col);
            }
        }

        private static void DrawOrbitalPlanet(float dx, float dy, ref Color col)
        {
            // Tilted ellipse ring (back half + planet + front half)
            float rx = dx * 0.90f + dy * 0.42f;
            float ry = (-dx * 0.42f + dy * 0.90f) * 2.4f;
            float rDist = Mathf.Sqrt(rx * rx + ry * ry);
            float ringAlpha = Mathf.Clamp01(1f - Mathf.Abs(rDist - 0.56f) / 0.09f);

            float planet = CircleMask(dx, dy, 0f, 0f, 0.31f);
            Color ringCol = new Color(0.55f, 0.96f, 1.0f, 1f);

            if (ry > 0f && ringAlpha > 0.01f)
            {
                col = Color.Lerp(col, ringCol, ringAlpha * 0.85f);
            }

            if (planet > 0.01f)
            {
                float light = Mathf.Clamp01((-dx * 0.5f + dy * 0.6f) + 0.55f);
                Color pCol = Color.Lerp(new Color(0.90f, 0.48f, 0.12f, 1f), new Color(1.0f, 0.88f, 0.38f, 1f), light);
                col = Color.Lerp(col, pCol, planet);
            }

            if (ry <= 0f && ringAlpha > 0.01f)
            {
                col = Color.Lerp(col, Color.white, ringAlpha * 0.92f);
            }

            DrawFourSparkle(dx, dy, -0.36f, 0.36f, 0.14f, Color.white, ref col);
        }

        private static void DrawNebulaSwirl(float dx, float dy, ref Color col)
        {
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            if (r < 0.62f)
            {
                float angle = Mathf.Atan2(dy, dx);
                float spiral = Mathf.Sin(angle * 2f - r * 9.5f);
                float arm = Mathf.Clamp01(spiral) * Mathf.Clamp01((0.58f - r) * 2.5f);
                Color swirlCol = Color.Lerp(new Color(1.0f, 0.48f, 0.92f, 1f), new Color(0.52f, 0.96f, 1.0f, 1f), r / 0.6f);
                col = Color.Lerp(col, swirlCol, arm * 0.85f);
            }

            float core = CircleMask(dx, dy, 0f, 0f, 0.16f);
            if (core > 0.01f)
            {
                col = Color.Lerp(col, new Color(1.0f, 0.96f, 0.78f, 1f), core);
            }

            DrawFourSparkle(dx, dy, 0.28f, 0.26f, 0.16f, Color.white, ref col);
            DrawFourSparkle(dx, dy, -0.28f, -0.24f, 0.14f, new Color(1f, 0.90f, 0.45f, 1f), ref col);
        }

        private static void DrawFivePointStar(float dx, float dy, float cx, float cy, float outerR, float innerR, Color brightCol, Color deepCol, ref Color col)
        {
            float x = dx - cx;
            float y = dy - cy;
            float angle = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
            float sector = Mathf.Repeat(angle, Mathf.PI * 2f / 5f) - (Mathf.PI / 5f);
            float dist = Mathf.Sqrt(x * x + y * y);

            // Smooth 5-pointed star radial envelope
            float t = Mathf.Abs(sector) / (Mathf.PI / 5f);
            float starR = Mathf.Lerp(outerR, innerR, t);
            float mask = Mathf.Clamp01((starR - dist) * 26f);
            if (mask > 0.01f)
            {
                float bevel = Mathf.Clamp01((sector > 0f ? 0.75f : 0.35f) + y * 0.4f);
                Color starCol = Color.Lerp(deepCol, brightCol, bevel);
                col = Color.Lerp(col, starCol, mask);
            }
        }

        private static void DrawWingedDiamond(float dx, float dy, ref Color col)
        {
            // Left & right silver-cyan wings
            float ax = Mathf.Abs(dx);
            if (ax > 0.18f && ax < 0.64f)
            {
                float wingCenterY = (ax - 0.18f) * 0.45f - 0.05f;
                float wingHalfH = 0.18f * (1f - (ax - 0.18f) / 0.50f);
                float wingMask = Mathf.Clamp01((wingHalfH - Mathf.Abs(dy - wingCenterY)) * 24f);
                if (wingMask > 0.01f)
                {
                    col = Color.Lerp(col, new Color(0.92f, 0.97f, 1.0f, 1f), wingMask * 0.92f);
                }
            }

            // Faceted center diamond
            float diamondDist = Mathf.Abs(dx) * 1.25f + Mathf.Abs(dy) * 0.95f;
            float dMask = Mathf.Clamp01((0.44f - diamondDist) * 24f);
            if (dMask > 0.01f)
            {
                bool upperLeft = (-dx + dy) > 0f;
                Color gemCol = upperLeft
                    ? new Color(0.58f, 0.98f, 1.0f, 1f)
                    : new Color(0.18f, 0.72f, 0.96f, 1f);
                if (diamondDist < 0.18f)
                {
                    gemCol = Color.Lerp(gemCol, Color.white, 0.55f);
                }
                col = Color.Lerp(col, gemCol, dMask);
            }
        }

        private static void DrawImperialCrown(float dx, float dy, ref Color col)
        {
            // Golden crown body from y = -0.30 to +0.30, x = -0.44 to +0.44
            float ax = Mathf.Abs(dx);
            if (ax <= 0.45f && dy >= -0.32f && dy <= 0.36f)
            {
                // Three-peak crown top curve: peaks at x = 0 and x = +-0.38, valleys at x = +-0.19
                float topY;
                if (ax < 0.19f)
                {
                    topY = Mathf.Lerp(0.32f, 0.02f, ax / 0.19f);
                }
                else
                {
                    topY = Mathf.Lerp(0.02f, 0.26f, Mathf.Clamp01((ax - 0.19f) / 0.23f));
                }

                float sideLimit = Mathf.Lerp(0.36f, 0.45f, Mathf.Clamp01((dy + 0.32f) / 0.60f));
                float maskX = Mathf.Clamp01((sideLimit - ax) * 28f);
                float maskTop = Mathf.Clamp01((topY - dy) * 28f);
                float maskBot = Mathf.Clamp01((dy + 0.30f) * 28f);
                float crownMask = Mathf.Min(maskX, Mathf.Min(maskTop, maskBot));

                if (crownMask > 0.01f)
                {
                    Color goldBright = new Color(1.0f, 0.94f, 0.38f, 1f);
                    Color goldDeep = new Color(0.90f, 0.62f, 0.08f, 1f);
                    Color cCol = Color.Lerp(goldDeep, goldBright, Mathf.Clamp01(0.65f - ax + dy * 0.5f));
                    if (dy < -0.18f)
                    {
                        cCol = new Color(0.82f, 0.52f, 0.06f, 1f); // Crown base band
                    }
                    col = Color.Lerp(col, cCol, crownMask);
                }
            }

            // Crown tip pearls + center ruby gem
            float tipMid = CircleMask(dx, dy, 0f, 0.34f, 0.075f);
            float tipSide = CircleMask(ax, dy, 0.41f, 0.28f, 0.065f);
            float pearlMask = Mathf.Max(tipMid, tipSide);
            if (pearlMask > 0.01f)
            {
                col = Color.Lerp(col, new Color(1.0f, 0.99f, 0.86f, 1f), pearlMask);
            }

            float centerRuby = CircleMask(dx, dy, 0f, -0.08f, 0.095f);
            if (centerRuby > 0.01f)
            {
                col = Color.Lerp(col, new Color(1.0f, 0.20f, 0.32f, 1f), centerRuby);
            }

            float sideEmeralds = CircleMask(ax, dy, 0.24f, -0.10f, 0.065f);
            if (sideEmeralds > 0.01f)
            {
                col = Color.Lerp(col, new Color(0.22f, 0.96f, 0.62f, 1f), sideEmeralds);
            }
        }

        private static void DrawFourSparkle(float dx, float dy, float cx, float cy, float size, Color starCol, ref Color col)
        {
            float x = Mathf.Abs(dx - cx);
            float y = Mathf.Abs(dy - cy);
            float d = x + y * 0.32f;
            float d2 = y + x * 0.32f;
            float m = Mathf.Max(Mathf.Clamp01((size - d) * 26f), Mathf.Clamp01((size - d2) * 26f));
            if (m > 0.01f)
            {
                col = Color.Lerp(col, starCol, m);
            }
        }

        private static float CircleMask(float x, float y, float cx, float cy, float r)
        {
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return Mathf.Clamp01((r - d) * 28f);
        }

        private static float BoxMask(float x, float y, float cx, float cy, float halfW, float halfH, float corner)
        {
            float qx = Mathf.Abs(x - cx) - (halfW - corner);
            float qy = Mathf.Abs(y - cy) - (halfH - corner);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            float sdf = outside + inside - corner;
            return Mathf.Clamp01(-sdf * 28f);
        }
    }
}
