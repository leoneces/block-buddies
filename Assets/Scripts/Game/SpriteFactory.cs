using System;
using System.Collections.Generic;
using BlockBuddies.Core;
using UnityEngine;

namespace BlockBuddies.Game
{
    /// <summary>Block expressions. All of them are happy: pieces are never sad (owner's rule).</summary>
    public enum Face { None, Smile, Blink, LookLeft, LookRight, Happy }

    /// <summary>
    /// Makes every sprite in the game in code: candy blocks with little faces,
    /// rounded panels, circles, the background gradient and button icons.
    /// </summary>
    public static class SpriteFactory
    {
        public static readonly Color[] PieceColors =
        {
            // Deliberately NOT the classic falling-block colors (cyan I, yellow O, purple T,
            // green S, red Z, blue J, orange L): Block Buddies has its own look.
            new Color32(0xFF, 0x5C, 0x7A, 0xFF), // I  strawberry
            new Color32(0x3F, 0xD4, 0xFF, 0xFF), // O  sky blue
            new Color32(0xFF, 0x9F, 0x3B, 0xFF), // T  orange
            new Color32(0xB8, 0x6B, 0xFF, 0xFF), // S  grape
            new Color32(0x6B, 0xE0, 0x6B, 0xFF), // Z  lime
            new Color32(0xFF, 0xD8, 0x3B, 0xFF), // J  sunny yellow
            new Color32(0x4A, 0x82, 0xFF, 0xFF), // L  blueberry
            new Color32(0xE0, 0xB8, 0xFF, 0xFF), // Mini    lilac
            new Color32(0xFF, 0x7E, 0xD0, 0xFF), // Corner  bubblegum
            new Color32(0xD9, 0xA0, 0x66, 0xFF), // Cup     caramel
            new Color32(0x2E, 0xE6, 0xC0, 0xFF), // Star    mint (stands out on the purple app icon)
        };

        public static Color PieceColor(PieceType t) => PieceColors[(int)t];

        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        static Sprite Cached(string key, Func<Sprite> make)
        {
            if (!Cache.TryGetValue(key, out var s) || s == null)
            {
                s = make();
                Cache[key] = s;
            }
            return s;
        }

        // ---------- helpers ----------

        static float Saturate(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Signed distance to a rounded box centered at origin (negative inside).</summary>
        static float RoundedBox(float px, float py, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(px) - hx + r;
            float qy = Mathf.Abs(py) - hy + r;
            float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }

        static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            return tex;
        }

        static Sprite ToSprite(Texture2D tex, Vector4 border = default, bool readable = false)
        {
            tex.Apply(false, !readable);
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, border);
        }

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1 - src.a);
            if (a <= 0.0001f) return Color.clear;
            Color c = (src * src.a + dst * dst.a * (1 - src.a)) / a;
            c.a = a;
            return c;
        }

        // ---------- blocks ----------

        /// <summary>
        /// One cell of a candy buddy, in the color of the piece. <paramref name="join"/> holds
        /// Board.Up/Right/Down/Left bits: on those sides the block runs to the cell edge with no rim,
        /// so the cells of one piece melt into a single body. Only the piece's face cell gets a face.
        /// </summary>
        public static Sprite Block(PieceType t, Face face = Face.Smile, int join = 0) =>
            Cached("block" + (int)t + "_" + (int)face + "_" + join, () => MakeBlockTexture(PieceColor(t), face, 64, false, join));

        /// <summary>The title screen's row of "buddies" (same faces as the game pieces).</summary>
        public static Sprite Buddy(PieceType t, Face face = Face.Smile) => Block(t, face);

        public static Sprite PlainBlock(Color c) => Cached("plain" + ColorUtility.ToHtmlStringRGBA(c), () => MakeBlockTexture(c, Face.None));

        /// <summary>Readable block texture for the app icon and store graphics (join: Board.Up/Right/Down/Left bits).</summary>
        public static Texture2D BlockTexture(PieceType t, int size, Face face, int join) =>
            MakeBlockTexture(PieceColor(t), face, size, true, join).texture;

        public static Texture2D BlockTexture(PieceType t, int size = 64, bool face = true, int join = 0)
        {
            var s = MakeBlockTexture(PieceColor(t), face ? Face.Smile : Face.None, size, true, join);
            return s.texture;
        }

        static readonly Color FaceInk = new Color(0.13f, 0.1f, 0.2f);
        static readonly Color Tongue = new Color(1f, 0.45f, 0.55f);

        /// <summary>
        /// Draws one face expression onto a block pixel. Owner's rule: pieces are NEVER sad, so every
        /// expression has an upturned mouth; there is deliberately no frown or sad variant.
        /// cx, cy: pixel offset from the block center (y up). k: scale (block size / 64).
        /// </summary>
        static Color DrawFace(Color c, float cx, float cy, float k, Face face)
        {
            if (face == Face.None) return c;
            float look = face == Face.LookLeft ? -6.5f * k : face == Face.LookRight ? 6.5f * k : 0f;

            foreach (float ex in new[] { -9f * k, 9f * k })
            {
                float ecx = cx - ex, ecy = cy + 2f * k;
                if (face == Face.Blink)
                {
                    // Closed eyes: soft horizontal line.
                    float lx = Mathf.Max(0, Mathf.Abs(ecx) - 3.2f * k);
                    float ld = Mathf.Sqrt(lx * lx + ecy * ecy);
                    c = Color.Lerp(c, FaceInk, Saturate((1.3f * k - ld) / (0.8f * k)));
                }
                else if (face == Face.Happy)
                {
                    // Happy "^ ^" eyes: upper half of a ring.
                    float hy = ecy + 1.5f * k;
                    float r = Mathf.Sqrt(ecx * ecx + hy * hy);
                    float ring = Saturate((1.25f * k - Mathf.Abs(r - 3.6f * k)) / (0.8f * k)) * (hy > -0.5f * k ? 1 : 0);
                    c = Color.Lerp(c, FaceInk, ring);
                }
                else
                {
                    // Open eyes (shifted when looking around) with a shiny highlight.
                    float dx = (ecx - look) / (4.2f * k);
                    float dy = ecy / (5.6f * k);
                    float eye = Saturate((1 - Mathf.Sqrt(dx * dx + dy * dy)) * 4f * k);
                    c = Color.Lerp(c, FaceInk, eye);
                    float hx = ecx - look - 1.4f * k, hy = cy + 0.2f * k;
                    float hl = Saturate((1.7f * k - Mathf.Sqrt(hx * hx + hy * hy)) / (0.8f * k));
                    c = Color.Lerp(c, Color.white, hl * eye);
                }
            }

            float mx = cx - look * 0.8f, my = cy + 9f * k;
            if (face == Face.Happy)
            {
                // Big open grin: lower half-disc with a little tongue.
                float r = Mathf.Sqrt(mx * mx + my * my);
                float inside = Saturate((6f * k - r) / (0.8f * k)) * Saturate((1.5f * k - my) / (0.8f * k));
                bool tongue = my < -2.6f * k;
                c = Color.Lerp(c, tongue ? Tongue : FaceInk, inside * 0.95f);
            }
            else
            {
                // Smile (always curving up).
                float sr = Mathf.Sqrt(mx * mx + my * my);
                float ring = Saturate(1.2f * k - Mathf.Abs(sr - 5f * k)) * (my < -1f * k ? 1 : 0);
                c = Color.Lerp(c, FaceInk, ring * 0.85f);
            }
            return c;
        }

        static Sprite MakeBlockTexture(Color baseColor, Face face, int size = 64, bool readable = false, int join = 0)
        {
            bool jU = (join & Board.Up) != 0, jR = (join & Board.Right) != 0;
            bool jD = (join & Board.Down) != 0, jL = (join & Board.Left) != 0;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            float k = size / 64f;
            float half = size / 2f - 1.5f * k;
            float radius = 12f * k;
            // Joined sides push the box edge well past the cell edge, so no rim or rounding shows there.
            float far = size / 2f + radius + 8f * k;
            float x0 = jL ? -far : -half, x1 = jR ? far : half;
            float y0 = jD ? -far : -half, y1 = jU ? far : half;
            float bcx = (x0 + x1) / 2, bcy = (y0 + y1) / 2, bhx = (x1 - x0) / 2, bhy = (y1 - y0) / 2;
            Color light = Color.Lerp(baseColor, Color.white, 0.35f);
            Color dark = Color.Lerp(baseColor, Color.black, 0.28f);

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f;
                float cy = y + 0.5f - size / 2f;
                float d = RoundedBox(cx - bcx, cy - bcy, bhx, bhy, radius);
                float alpha = Saturate(0.5f - d);
                if (alpha <= 0) { px[y * size + x] = Color.clear; continue; }

                // Gentle top-lit shading; joined stacks get a flat body so no stripes show between cells.
                float v = (cy / half + 1) * 0.5f; // 0 bottom, 1 top
                Color c = Color.Lerp(baseColor, light, (jU || jD) ? 0.3f : v * 0.8f);

                // darker rim
                float rim = Saturate((d + 5f * k) / (5f * k));
                c = Color.Lerp(c, dark, rim * 0.75f);

                // glossy highlight band near the top
                float gx = cx / (half * 0.75f);
                float gy = (cy - half * 0.45f) / (half * 0.3f);
                float gloss = jU ? 0 : Saturate(1 - (gx * gx + gy * gy)) * 0.55f; // only on top edges
                c = Color.Lerp(c, Color.white, gloss);

                // little shine dot
                float sx = cx + half * 0.55f, sy = cy - half * 0.55f;
                float shine = (jU || jL) ? 0 : Saturate((3.2f * k - Mathf.Sqrt(sx * sx + sy * sy)) / (1.2f * k));
                c = Color.Lerp(c, Color.white, shine * 0.9f);

                c = DrawFace(c, cx, cy, k, face);

                c.a = alpha;
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            return ToSprite(tex, default, readable);
        }

        /// <summary>Outline block used for the ghost piece (tint with the piece color).</summary>
        public static Sprite GhostBlock() => Cached("ghost", () =>
        {
            const int size = 64;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f, cy = y + 0.5f - size / 2f;
                float d = RoundedBox(cx, cy, 30.5f, 30.5f, 12f);
                float alpha = Saturate(0.5f - d);
                float border = Saturate(0.5f - Mathf.Abs(d + 3f) + 2.5f);
                px[y * size + x] = new Color(1, 1, 1, alpha * Mathf.Max(0.22f, border));
            }
            tex.SetPixels(px);
            return ToSprite(tex);
        });

        /// <summary>Soft rounded square for empty playfield cells.</summary>
        public static Sprite EmptyCell() => Cached("empty", () =>
        {
            const int size = 32;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f, cy = y + 0.5f - size / 2f;
                float d = RoundedBox(cx, cy, 14.5f, 14.5f, 5f);
                px[y * size + x] = new Color(1, 1, 1, Saturate(0.5f - d));
            }
            tex.SetPixels(px);
            return ToSprite(tex);
        });

        // ---------- UI shapes ----------

        /// <summary>White rounded rectangle, 9-sliced (corner radius 32 px).</summary>
        public static Sprite RoundedRect() => Cached("rrect", () =>
        {
            const int size = 96;
            const float r = 32f;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f, cy = y + 0.5f - size / 2f;
                float d = RoundedBox(cx, cy, size / 2f, size / 2f, r);
                px[y * size + x] = new Color(1, 1, 1, Saturate(0.5f - d));
            }
            tex.SetPixels(px);
            return ToSprite(tex, new Vector4(r + 2, r + 2, r + 2, r + 2));
        });

        public static Sprite Circle() => Cached("circle", () =>
        {
            const int size = 128;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f, cy = y + 0.5f - size / 2f;
                float d = Mathf.Sqrt(cx * cx + cy * cy) - (size / 2f - 1);
                px[y * size + x] = new Color(1, 1, 1, Saturate(0.5f - d));
            }
            tex.SetPixels(px);
            return ToSprite(tex);
        });

        /// <summary>Glossy circle used as the face of round buttons (tint with the button color).</summary>
        public static Sprite GlossyCircle() => Cached("gcircle", () =>
        {
            const int size = 128;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = x + 0.5f - size / 2f, cy = y + 0.5f - size / 2f;
                float r = Mathf.Sqrt(cx * cx + cy * cy);
                float a = Saturate(0.5f - (r - (size / 2f - 1)));
                float v = (cy / (size / 2f) + 1) * 0.5f;
                float shade = Mathf.Lerp(0.82f, 1f, v);
                float gx = cx / 38f, gy = (cy - 28f) / 20f;
                float gloss = Saturate(1 - (gx * gx + gy * gy)) * 0.4f;
                Color c = new Color(shade, shade, shade, a);
                c = Color.Lerp(c, new Color(1, 1, 1, a), gloss);
                c.a = a;
                px[y * size + x] = c;
            }
            tex.SetPixels(px);
            return ToSprite(tex);
        });

        public static Sprite VerticalGradient(Color top, Color bottom) =>
            Cached("grad" + ColorUtility.ToHtmlStringRGB(top) + ColorUtility.ToHtmlStringRGB(bottom), () =>
            {
                const int h = 256;
                var tex = NewTexture(4, h);
                var px = new Color[4 * h];
                for (int y = 0; y < h; y++)
                {
                    var c = Color.Lerp(bottom, top, y / (h - 1f));
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = c;
                }
                tex.SetPixels(px);
                return ToSprite(tex);
            });

        // ---------- icons (white, tint with Image.color) ----------

        delegate bool Shape(float x, float y); // x, y in 0..1, y up

        static Sprite Icon(string key, Shape shape) => Cached(key, () =>
        {
            const int size = 128;
            const int ss = 4;
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = (x + (sx + 0.5f) / ss) / size;
                    float v = (y + (sy + 0.5f) / ss) / size;
                    if (shape(u, v)) hits++;
                }
                px[y * size + x] = new Color(1, 1, 1, hits / (float)(ss * ss));
            }
            tex.SetPixels(px);
            return ToSprite(tex);
        });

        static float Cross(float ax, float ay, float bx, float by, float px, float py) =>
            (bx - ax) * (py - ay) - (by - ay) * (px - ax);

        static bool InTriangle(float px, float py, float ax, float ay, float bx, float by, float cx, float cy)
        {
            float d1 = Cross(ax, ay, bx, by, px, py);
            float d2 = Cross(bx, by, cx, cy, px, py);
            float d3 = Cross(cx, cy, ax, ay, px, py);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0;
            bool pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        static bool InRect(float x, float y, float x0, float y0, float x1, float y1) =>
            x >= x0 && x <= x1 && y >= y0 && y <= y1;

        static bool ArrowRight(float x, float y) =>
            InRect(x, y, 0.16f, 0.39f, 0.56f, 0.61f) || InTriangle(x, y, 0.48f, 0.16f, 0.48f, 0.84f, 0.86f, 0.5f);

        public static Sprite IconRight() => Icon("i_right", ArrowRight);
        public static Sprite IconLeft() => Icon("i_left", (x, y) => ArrowRight(1 - x, y));
        public static Sprite IconDown() => Icon("i_down", (x, y) => ArrowRight(1 - y, x));

        static bool Chevron(float x, float y, float top)
        {
            bool big = InTriangle(x, y, 0.16f, top, 0.84f, top, 0.5f, top - 0.32f);
            bool cut = InTriangle(x, y, 0.16f, top + 0.17f, 0.84f, top + 0.17f, 0.5f, top - 0.15f);
            return big && !cut;
        }

        public static Sprite IconHardDrop() => Icon("i_hard", (x, y) =>
            Chevron(x, y, 0.88f) || Chevron(x, y, 0.62f) || InRect(x, y, 0.18f, 0.12f, 0.82f, 0.22f));

        static bool RotateCW(float x, float y)
        {
            const float cx = 0.5f, cy = 0.47f, rOut = 0.36f, rIn = 0.23f;
            float dx = x - cx, dy = y - cy;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (ang < 0) ang += 360;
            bool inGap = ang > 85 && ang < 165;
            bool arc = r >= rIn && r <= rOut && !inGap;

            float a = 165f * Mathf.Deg2Rad;
            float rm = (rIn + rOut) / 2;
            float pX = cx + rm * Mathf.Cos(a), pY = cy + rm * Mathf.Sin(a);
            float dX = Mathf.Sin(a), dY = -Mathf.Cos(a);       // clockwise tangent
            float nX = Mathf.Cos(a), nY = Mathf.Sin(a);        // outward normal
            bool head = InTriangle(x, y,
                pX + dX * 0.2f, pY + dY * 0.2f,
                pX - dX * 0.03f + nX * 0.17f, pY - dY * 0.03f + nY * 0.17f,
                pX - dX * 0.03f - nX * 0.17f, pY - dY * 0.03f - nY * 0.17f);
            return arc || head;
        }

        public static Sprite IconRotateCW() => Icon("i_cw", RotateCW);
        public static Sprite IconRotateCCW() => Icon("i_ccw", (x, y) => RotateCW(1 - x, y));

        public static Sprite IconPause() => Icon("i_pause", (x, y) =>
            InRect(x, y, 0.26f, 0.2f, 0.42f, 0.8f) || InRect(x, y, 0.58f, 0.2f, 0.74f, 0.8f));

        static bool Star(float x, float y)
        {
            const int points = 5;
            float cx = 0.5f, cy = 0.48f;
            for (int i = 0; i < points; i++)
            {
                float a0 = Mathf.PI / 2 + i * 2 * Mathf.PI / points;
                float a1 = a0 + Mathf.PI / points;
                float a2 = a0 - Mathf.PI / points;
                float ox = cx + 0.48f * Mathf.Cos(a0), oy = cy + 0.48f * Mathf.Sin(a0);
                float i1x = cx + 0.2f * Mathf.Cos(a1), i1y = cy + 0.2f * Mathf.Sin(a1);
                float i2x = cx + 0.2f * Mathf.Cos(a2), i2y = cy + 0.2f * Mathf.Sin(a2);
                if (InTriangle(x, y, ox, oy, i1x, i1y, cx, cy) || InTriangle(x, y, ox, oy, i2x, i2y, cx, cy))
                    return true;
            }
            return false;
        }

        public static Sprite IconStar() => Icon("i_star", Star);
    }
}
