using UnityEngine;

namespace SpaceKitchen.UI
{
    /// <summary>
    /// Procedural high-craft 2D art generator for Planet 2 (Sweet Planet) stations and environments:
    /// - Waffle Maker (128x128 @ PPU 59)
    /// - Soufflé Oven Pot (170x140 @ PPU 81)
    /// - Star Sundae Chiller (128x128 @ PPU 63)
    /// - Pastry Prep Board (180x120 @ PPU 86)
    /// - Sweet Greenhouse Dome (150x160 @ PPU 100)
    /// - Sweet Café Table (200x90 @ PPU 100)
    /// - Sweet Kitchen & Sweet Service Room Backgrounds (572x1024 @ PPU 100)
    /// All dimensions and PPUs match Planet 1 assets 1:1 so world localScales never change.
    /// </summary>
    public static class SweetPlanetEnvironmentSprites2D
    {
        public static Texture2D GenerateWaffleStationTexture()
        {
            int w = 128, h = 128;
            var buf = new Color[w * h];
            Color outline = new Color(0.22f, 0.08f, 0.24f, 1f);

            // Base metallic-rose counter body
            FillRoundedRect(buf, w, h, new Vector2(64, 54), new Vector2(54, 42), 14f, new Color(0.76f, 0.34f, 0.58f, 1f), outline, 3.5f);
            FillRoundedRect(buf, w, h, new Vector2(64, 64), new Vector2(48, 32), 11f, new Color(0.95f, 0.52f, 0.74f, 1f), Color.clear, 0f);

            // Golden waffle iron plate on top
            FillRoundedRect(buf, w, h, new Vector2(64, 70), new Vector2(40, 26), 9f, new Color(0.96f, 0.72f, 0.24f, 1f), outline, 3.0f);
            for (int gx = -2; gx <= 2; gx++)
            {
                for (int gy = -1; gy <= 1; gy++)
                {
                    FillRoundedRect(buf, w, h, new Vector2(64 + gx * 13f, 70 + gy * 12f), new Vector2(4.2f, 4.2f), 1.5f, new Color(0.70f, 0.42f, 0.10f, 0.9f), Color.clear, 0f);
                }
            }

            // Neon mint control knobs & handle
            FillCircle(buf, w, h, new Vector2(34, 28), 6.5f, new Color(0.35f, 0.96f, 0.80f, 1f), outline, 2.2f);
            FillCircle(buf, w, h, new Vector2(94, 28), 6.5f, new Color(1.0f, 0.88f, 0.32f, 1f), outline, 2.2f);
            FillRoundedRect(buf, w, h, new Vector2(64, 28), new Vector2(16, 5), 3f, new Color(1f, 0.95f, 0.98f, 1f), outline, 2f);

            return ToTexture(buf, w, h, "Tex_SweetWaffleStation");
        }

        public static Texture2D GenerateSouffleOvenTexture()
        {
            int w = 170, h = 140;
            var buf = new Color[w * h];
            Color outline = new Color(0.20f, 0.08f, 0.16f, 1f);

            // Side handles
            FillRoundedRect(buf, w, h, new Vector2(22, 68), new Vector2(14, 9), 4f, new Color(0.95f, 0.74f, 0.32f, 1f), outline, 3f);
            FillRoundedRect(buf, w, h, new Vector2(148, 68), new Vector2(14, 9), 4f, new Color(0.95f, 0.74f, 0.32f, 1f), outline, 3f);

            // Copper-plum soufflé oven cauldron
            FillEllipse(buf, w, h, new Vector2(85, 58), new Vector2(58, 42), new Color(0.56f, 0.24f, 0.44f, 1f), outline, 3.6f);
            FillEllipse(buf, w, h, new Vector2(85, 76), new Vector2(54, 19), new Color(0.84f, 0.46f, 0.66f, 1f), outline, 3.0f);

            // Rich chocolate-caramel glow inside
            FillEllipse(buf, w, h, new Vector2(85, 76), new Vector2(44, 13), new Color(0.44f, 0.20f, 0.12f, 1f), Color.clear, 0f);
            FillEllipse(buf, w, h, new Vector2(75, 78), new Vector2(18, 5.5f), new Color(0.96f, 0.72f, 0.36f, 0.78f), Color.clear, 0f);

            // Golden oven window/badge on front
            FillCircle(buf, w, h, new Vector2(85, 42), 14f, new Color(1.0f, 0.78f, 0.32f, 1f), outline, 2.5f);
            FillCircle(buf, w, h, new Vector2(85, 42), 9f, new Color(1.0f, 0.42f, 0.22f, 0.9f), Color.clear, 0f);

            return ToTexture(buf, w, h, "Tex_SweetSouffleOven");
        }

        public static Texture2D GenerateSundaeMakerTexture()
        {
            int w = 128, h = 128;
            var buf = new Color[w * h];
            Color outline = new Color(0.14f, 0.14f, 0.32f, 1f);

            // Frosty cyan-lavender ice cream chiller base
            FillRoundedRect(buf, w, h, new Vector2(64, 48), new Vector2(46, 38), 14f, new Color(0.32f, 0.78f, 0.96f, 1f), outline, 3.5f);
            FillRoundedRect(buf, w, h, new Vector2(64, 54), new Vector2(36, 26), 10f, new Color(0.74f, 0.94f, 1.0f, 1f), Color.clear, 0f);

            // Glass dome top with pink & mint ice cream swirl
            FillEllipse(buf, w, h, new Vector2(64, 88), new Vector2(38, 24), new Color(0.86f, 0.97f, 1.0f, 0.95f), outline, 3.2f);
            FillCircle(buf, w, h, new Vector2(52, 86), 13f, new Color(1.0f, 0.48f, 0.74f, 1f), outline, 2f);
            FillCircle(buf, w, h, new Vector2(76, 86), 13f, new Color(0.98f, 0.88f, 0.36f, 1f), outline, 2f);
            FillCircle(buf, w, h, new Vector2(64, 97), 13f, new Color(0.56f, 0.98f, 0.82f, 1f), outline, 2f);

            // Dispenser nozzle & star badge
            FillRoundedRect(buf, w, h, new Vector2(64, 34), new Vector2(14, 14), 5f, new Color(0.48f, 0.32f, 0.76f, 1f), outline, 2.5f);

            return ToTexture(buf, w, h, "Tex_SweetSundaeMaker");
        }

        public static Texture2D GenerateSweetCuttingBoardTexture()
        {
            int w = 180, h = 120;
            var buf = new Color[w * h];
            Color outline = new Color(0.24f, 0.10f, 0.28f, 1f);

            // Pastel rose-quartz marble pastry board
            FillRoundedRect(buf, w, h, new Vector2(90, 58), new Vector2(78, 44), 16f, new Color(0.98f, 0.72f, 0.84f, 1f), outline, 3.6f);
            FillRoundedRect(buf, w, h, new Vector2(90, 62), new Vector2(68, 34), 12f, new Color(1.0f, 0.92f, 0.96f, 1f), Color.clear, 0f);

            // Mint pastry mat inlay in the center
            FillRoundedRect(buf, w, h, new Vector2(90, 62), new Vector2(52, 22), 8f, new Color(0.68f, 0.95f, 0.88f, 1f), new Color(0.32f, 0.72f, 0.65f, 0.8f), 2f);

            // Handle hole on the left
            FillCircle(buf, w, h, new Vector2(26, 60), 7.5f, new Color(0.22f, 0.12f, 0.30f, 1f), outline, 2f);

            // Cute pastry knife resting at top-right
            FillRoundedRect(buf, w, h, new Vector2(138, 86), new Vector2(22, 4.5f), 2f, new Color(0.86f, 0.92f, 0.98f, 1f), outline, 2f);
            FillRoundedRect(buf, w, h, new Vector2(158, 86), new Vector2(9, 5.5f), 2f, new Color(0.96f, 0.36f, 0.58f, 1f), outline, 2f);

            return ToTexture(buf, w, h, "Tex_SweetCuttingBoard");
        }

        public static Texture2D GenerateSweetGreenhouseTexture()
        {
            int w = 150, h = 160;
            var buf = new Color[w * h];
            Color outline = new Color(0.22f, 0.08f, 0.30f, 1f);

            // Lavender-rose launcher body
            FillRoundedRect(buf, w, h, new Vector2(75, 78), new Vector2(54, 62), 20f, new Color(0.46f, 0.24f, 0.62f, 1f), outline, 3.6f);
            FillEllipse(buf, w, h, new Vector2(75, 92), new Vector2(40, 38), new Color(0.98f, 0.56f, 0.82f, 0.90f), outline, 3.0f);
            FillEllipse(buf, w, h, new Vector2(65, 102), new Vector2(16, 18), new Color(1.0f, 0.88f, 0.96f, 0.65f), Color.clear, 0f);

            // Right ejection nozzle
            FillRoundedRect(buf, w, h, new Vector2(126, 78), new Vector2(16, 20), 6f, new Color(0.95f, 0.72f, 0.28f, 1f), outline, 3.0f);

            return ToTexture(buf, w, h, "Tex_SweetGreenhouse");
        }

        public static Texture2D GenerateSweetTableTexture()
        {
            int w = 200, h = 90;
            var buf = new Color[w * h];
            Color outline = new Color(0.22f, 0.08f, 0.28f, 1f);

            // Pedestal shadow & stem
            FillRoundedRect(buf, w, h, new Vector2(100, 22), new Vector2(22, 16), 5f, new Color(0.42f, 0.24f, 0.58f, 1f), outline, 3.0f);
            // Pastel berry-lavender table top with glowing cream rim
            FillEllipse(buf, w, h, new Vector2(100, 52), new Vector2(88, 28), new Color(0.86f, 0.42f, 0.72f, 1f), outline, 3.4f);
            FillEllipse(buf, w, h, new Vector2(100, 55), new Vector2(76, 20), new Color(0.98f, 0.86f, 0.96f, 1f), Color.clear, 0f);

            return ToTexture(buf, w, h, "Tex_SweetTable");
        }

        public static Texture2D GenerateSweetBackgroundTexture(bool isServiceRoom)
        {
            int w = 572, h = 1024;
            var buf = new Color[w * h];

            // 1. Deep cosmic berry-plum space backdrop + soft nebula gradient
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                Color topCol = isServiceRoom
                    ? new Color(0.14f, 0.06f, 0.24f, 1f)
                    : new Color(0.12f, 0.07f, 0.26f, 1f);
                Color midCol = isServiceRoom
                    ? new Color(0.28f, 0.12f, 0.34f, 1f)
                    : new Color(0.24f, 0.11f, 0.36f, 1f);
                Color botCol = new Color(0.16f, 0.08f, 0.22f, 1f);

                Color rowCol = ny > 0.45f
                    ? Color.Lerp(midCol, topCol, (ny - 0.45f) / 0.55f)
                    : Color.Lerp(botCol, midCol, ny / 0.45f);

                for (int x = 0; x < w; x++)
                {
                    buf[y * w + x] = rowCol;
                }
            }

            // 2. Soft glowing nebula clouds in the upper space viewport
            DrawSoftGlow(buf, w, h, new Vector2(150, 820), 210f, new Color(0.96f, 0.36f, 0.74f, 0.26f));
            DrawSoftGlow(buf, w, h, new Vector2(430, 760), 230f, new Color(0.45f, 0.82f, 1.0f, 0.22f));

            // 3. Distant Sweet Planet (ringed pastel donut-planet!) visible through the top window
            Vector2 planetPos = isServiceRoom ? new Vector2(410, 845) : new Vector2(165, 845);
            DrawSoftGlow(buf, w, h, planetPos, 115f, new Color(1.0f, 0.58f, 0.85f, 0.32f));
            FillCircle(buf, w, h, planetPos, 58f, new Color(0.98f, 0.54f, 0.78f, 1f), new Color(0.32f, 0.12f, 0.36f, 0.8f), 2.5f);
            FillEllipse(buf, w, h, planetPos + new Vector2(0, 12), new Vector2(46, 20), new Color(1.0f, 0.82f, 0.92f, 0.65f), Color.clear, 0f);
            // Candy ring
            DrawRingBand(buf, w, h, planetPos, 92f, 14f, -18f, new Color(1.0f, 0.88f, 0.46f, 0.85f));

            // 4. Twinkling stars in upper viewport
            var rng = new System.Random(isServiceRoom ? 7711 : 3344);
            for (int i = 0; i < 65; i++)
            {
                float sx = rng.Next(18, w - 18);
                float sy = rng.Next(630, h - 24);
                float sr = (float)(rng.NextDouble() * 2.2 + 1.1);
                FillCircle(buf, w, h, new Vector2(sx, sy), sr, new Color(1f, 0.96f, 0.88f, 0.85f), Color.clear, 0f);
            }

            // 5. Sci-fi Dessert Café Wall Panels & Neon Trim (y = 320..620)
            Color wallCol = isServiceRoom ? new Color(0.26f, 0.14f, 0.36f, 0.96f) : new Color(0.22f, 0.13f, 0.34f, 0.96f);
            FillRect(buf, w, h, 0, 320, w, 620, wallCol);
            // Neon berry-cyan divider strip at window sill (y=614..624)
            FillRect(buf, w, h, 0, 614, w, 624, new Color(0.98f, 0.44f, 0.78f, 0.92f));
            FillRect(buf, w, h, 0, 608, w, 614, new Color(0.42f, 0.92f, 1.0f, 0.72f));

            // Decorative wall arches / pastry shop panels
            for (int px = 48; px < w - 40; px += 128)
            {
                FillRoundedRect(buf, w, h, new Vector2(px + 42, 470), new Vector2(44, 105), 14f, new Color(0.30f, 0.16f, 0.42f, 0.9f), new Color(0.55f, 0.32f, 0.72f, 0.7f), 2f);
            }

            // 6. Checkered Pastel Cosmic Tile Floor (y = 0..320)
            int tile = 48;
            for (int y = 0; y < 320; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool alt = ((x / tile) + (y / tile)) % 2 == 0;
                    Color tileCol = alt
                        ? new Color(0.20f, 0.12f, 0.30f, 1f)
                        : new Color(0.25f, 0.15f, 0.36f, 1f);
                    buf[y * w + x] = tileCol;
                }
            }
            // Floor-wall glowing trim
            FillRect(buf, w, h, 0, 316, w, 324, new Color(1.0f, 0.78f, 0.36f, 0.85f));

            return ToTexture(buf, w, h, isServiceRoom ? "Tex_SweetServiceBg" : "Tex_SweetKitchenBg");
        }

        private static Texture2D ToTexture(Color[] pixels, int w, int h, string texName)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = texName;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private static void BlendPixel(Color[] buf, int w, int h, int x, int y, Color src)
        {
            if (x < 0 || x >= w || y < 0 || y >= h || src.a <= 0.001f) return;
            int idx = y * w + x;
            Color dst = buf[idx];
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return;
            Color rgb = (src * src.a + dst * dst.a * (1f - src.a)) / outA;
            rgb.a = outA;
            buf[idx] = rgb;
        }

        private static void FillRect(Color[] buf, int w, int h, int x0, int y0, int x1, int y1, Color col)
        {
            int minX = Mathf.Max(0, x0);
            int maxX = Mathf.Min(w, x1);
            int minY = Mathf.Max(0, y0);
            int maxY = Mathf.Min(h, y1);
            for (int y = minY; y < maxY; y++)
            {
                for (int x = minX; x < maxX; x++)
                {
                    BlendPixel(buf, w, h, x, y, col);
                }
            }
        }

        private static void DrawSoftGlow(Color[] buf, int w, int h, Vector2 c, float radius, Color col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - radius));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - radius));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + radius));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) / radius;
                    if (d >= 1f) continue;
                    float falloff = (1f - d) * (1f - d);
                    Color gc = col;
                    gc.a *= falloff;
                    BlendPixel(buf, w, h, x, y, gc);
                }
            }
        }

        private static void DrawRingBand(Color[] buf, int w, int h, Vector2 c, float rx, float ry, float angleDeg, Color col)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(-rad);
            float sin = Mathf.Sin(-rad);
            float bound = rx + 10f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - bound));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + bound));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - bound));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + bound));

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                    Vector2 rp = new Vector2(p.x * cos - p.y * sin, p.x * sin + p.y * cos);
                    // Front half of ring (rp.y <= 4)
                    if (rp.y > 4f) continue;
                    float d = Mathf.Sqrt((rp.x * rp.x) / (rx * rx) + (rp.y * rp.y) / (ry * ry));
                    float band = 1f - Mathf.Abs(d - 1f) * 6.5f;
                    if (band > 0f)
                    {
                        Color rc = col;
                        rc.a *= Mathf.Clamp01(band);
                        BlendPixel(buf, w, h, x, y, rc);
                    }
                }
            }
        }

        private static void FillCircle(Color[] buf, int w, int h, Vector2 c, float r, Color fill, Color outline, float outlineWidth)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - r - outlineWidth - 2f));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + r + outlineWidth + 2f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - r - outlineWidth - 2f));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + r + outlineWidth + 2f));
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
                            Color oc = outline; oc.a *= oa;
                            BlendPixel(buf, w, h, x, y, oc);
                        }
                    }
                    float fa = Mathf.Clamp01(r - d + 0.5f);
                    if (fa > 0f)
                    {
                        Color fc = fill; fc.a *= fa;
                        BlendPixel(buf, w, h, x, y, fc);
                    }
                }
            }
        }

        private static void FillEllipse(Color[] buf, int w, int h, Vector2 c, Vector2 radii, Color fill, Color outline, float outlineWidth)
        {
            float maxR = Mathf.Max(radii.x, radii.y) + outlineWidth + 3f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - maxR));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + maxR));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - maxR));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + maxR));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 rp = new Vector2(x + 0.5f - c.x, y + 0.5f - c.y);
                    if (outlineWidth > 0f)
                    {
                        Vector2 orad = radii + new Vector2(outlineWidth, outlineWidth);
                        float od = Mathf.Sqrt((rp.x * rp.x) / (orad.x * orad.x) + (rp.y * rp.y) / (orad.y * orad.y));
                        float oa = Mathf.Clamp01((1f - od) * Mathf.Min(orad.x, orad.y));
                        if (oa > 0f)
                        {
                            Color oc = outline; oc.a *= oa;
                            BlendPixel(buf, w, h, x, y, oc);
                        }
                    }
                    float fd = Mathf.Sqrt((rp.x * rp.x) / (radii.x * radii.x) + (rp.y * rp.y) / (radii.y * radii.y));
                    float fa = Mathf.Clamp01((1f - fd) * Mathf.Min(radii.x, radii.y));
                    if (fa > 0f)
                    {
                        Color fc = fill; fc.a *= fa;
                        BlendPixel(buf, w, h, x, y, fc);
                    }
                }
            }
        }

        private static void FillRoundedRect(Color[] buf, int w, int h, Vector2 c, Vector2 halfExtents, float cornerR, Color fill, Color outline, float outlineWidth)
        {
            float bound = halfExtents.magnitude + cornerR + outlineWidth + 4f;
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - bound));
            int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(c.x + bound));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - bound));
            int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(c.y + bound));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 rp = new Vector2(Mathf.Abs(x + 0.5f - c.x), Mathf.Abs(y + 0.5f - c.y));
                    Vector2 q = rp - (halfExtents - new Vector2(cornerR, cornerR));
                    float dist = Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - cornerR;
                    if (outlineWidth > 0f)
                    {
                        float oa = Mathf.Clamp01(outlineWidth - dist + 0.5f);
                        if (oa > 0f)
                        {
                            Color oc = outline; oc.a *= oa;
                            BlendPixel(buf, w, h, x, y, oc);
                        }
                    }
                    float fa = Mathf.Clamp01(0.5f - dist);
                    if (fa > 0f)
                    {
                        Color fc = fill; fc.a *= fa;
                        BlendPixel(buf, w, h, x, y, fc);
                    }
                }
            }
        }
    }
}
