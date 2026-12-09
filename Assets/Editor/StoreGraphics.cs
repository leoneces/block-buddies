using System.Collections.Generic;
using System.IO;
using BlockBuddies.Core;
using BlockBuddies.Game;
using UnityEditor;
using UnityEngine;
using CoreCell = BlockBuddies.Core.Cell;

/// <summary>
/// Draws the Google Play store graphics in code, from the game's own art (no image files to license):
///   StoreListing/icon-512.png             Play Store icon: 512x512, 32-bit PNG, full-bleed square (Play rounds it)
///   StoreListing/feature-graphic.png      Feature graphic: 1024x500, 24-bit PNG (no alpha), as Play requires
/// The folder is outside Assets/, so Unity never imports these into the game.
///
/// The feature graphic matches the title screen: "Block Buddies" in the game's bold font with each letter in a
/// piece color (UiFactory.Rainbow order) and a dark purple outline, over the sky gradient, next to a little stack
/// of buddies with a mint Star buddy falling in. Faces are only ever happy ones.
///
/// Menu: Block Buddies → Generate Store Graphics.
/// </summary>
public static class StoreGraphics
{
    public const string Folder = "StoreListing";
    public const string IconPath = Folder + "/icon-512.png";
    public const string FeaturePath = Folder + "/feature-graphic.png";

    const int W = 1024, H = 500;
    static readonly Color SkyTop = new Color32(0x6C, 0x8C, 0xFF, 0xFF);
    static readonly Color SkyBottom = new Color32(0xFF, 0x9A, 0xD5, 0xFF);
    static readonly Color OutlineInk = new Color(0.16f, 0.08f, 0.32f, 1f); // UiFactory.Text outline color
    const string Tagline = "No ads. No tracking. Just play!";

    [MenuItem("Block Buddies/Generate Store Graphics")]
    public static void GenerateMenu()
    {
        Generate();
        EditorUtility.RevealInFinder(FeaturePath);
    }

    public static void Generate()
    {
        Directory.CreateDirectory(Folder);

        var icon = IconGenerator.PlayStoreIcon(512);
        File.WriteAllBytes(IconPath, icon.EncodeToPNG());
        Object.DestroyImmediate(icon);

        var feature = FeatureGraphic();
        File.WriteAllBytes(FeaturePath, feature.EncodeToPNG());
        Object.DestroyImmediate(feature);

        Debug.Log($"[Block Buddies] Store graphics written to {Path.GetFullPath(Folder)}");
    }

    // ---------------- feature graphic ----------------

    static Texture2D FeatureGraphic()
    {
        var px = new Color[W * H];

        // Sky gradient (pink at the bottom, blue at the top) with a soft glow behind the buddies.
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            var c = Color.Lerp(SkyBottom, SkyTop, y / (H - 1f));
            float dx = (x - 770f) / H, dy = (y - 240f) / H;
            float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.55f);
            c = Color.Lerp(c, Color.white, glow * glow * 0.4f);
            c.a = 1;
            px[y * W + x] = c;
        }
        Sparkle(px, 610, 430, 18);
        Sparkle(px, 975, 410, 13);
        Sparkle(px, 960, 95, 16);
        Sparkle(px, 52, 455, 12);
        Sparkle(px, 520, 62, 10);
        Sparkle(px, 600, 150, 9);

        DrawBuddies(px);
        DrawTitle(px);

        var tex = new Texture2D(W, H, TextureFormat.RGB24, false); // 24-bit: Play rejects alpha in feature graphics
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>
    /// A little stack: caramel Cup, sky-blue O, lilac Mini and an orange T, with the mint Star falling towards the
    /// Cup's gap (motion streaks above it). Each piece is one joined-up buddy with one face, like in the game.
    /// </summary>
    static void DrawBuddies(Color[] px)
    {
        const int cell = 62, lift = 26;
        const int ox = 770 - cell * 3; // stack is 6 cells wide, centered on the glow
        const int oy = 52;

        var pieces = new List<(PieceType type, CoreCell[] cells, Face face, int dy)>
        {
            (PieceType.Cup, Cells((0, 0), (1, 0), (2, 0), (0, 1), (2, 1)), Face.Happy, 0),
            (PieceType.O, Cells((3, 0), (4, 0), (3, 1), (4, 1)), Face.LookLeft, 0),
            (PieceType.Mini, Cells((5, 0), (5, 1), (5, 2)), Face.Blink, 0),
            (PieceType.T, Cells((2, 2), (3, 2), (4, 2), (3, 3)), Face.LookLeft, 0),
            (PieceType.Star, Cells((1, 3), (0, 4), (1, 4), (2, 4), (1, 5)), Face.Happy, lift),
        };

        // Soft shadow under every block.
        var shadow = new float[W * H];
        foreach (var p in pieces)
        foreach (var c in p.cells)
            FillRoundedRect(shadow, ox + c.X * cell + 4, oy + c.Y * cell + p.dy - 12, cell - 8, cell - 8, 16);
        BoxBlur(shadow, 9);
        BoxBlur(shadow, 9);
        for (int i = 0; i < px.Length; i++)
            px[i] = Over(px[i], new Color(0.18f, 0.08f, 0.35f, shadow[i] * 0.35f));

        // Motion streaks above the falling Star.
        int fx = ox + cell + cell / 2, fy = oy + 6 * cell + lift;
        Streak(px, fx - 20, fy + 10, 22);
        Streak(px, fx + 1, fy + 13, 32);
        Streak(px, fx + 22, fy + 10, 20);

        foreach (var p in pieces)
        {
            int faceAt = Board.FaceIndex(p.cells);
            for (int i = 0; i < p.cells.Length; i++)
            {
                var tex = SpriteFactory.BlockTexture(p.type, cell, i == faceAt ? p.face : Face.None,
                    Board.JoinMask(p.cells, i));
                Blit(px, tex, ox + p.cells[i].X * cell, oy + p.cells[i].Y * cell + p.dy);
                Object.DestroyImmediate(tex);
            }
        }
    }

    static CoreCell[] Cells(params (int x, int y)[] xy)
    {
        var cells = new CoreCell[xy.Length];
        for (int i = 0; i < xy.Length; i++) cells[i] = new CoreCell(xy[i].x, xy[i].y);
        return cells;
    }

    // ---------------- title text ----------------

    /// <summary>"Block" / "Buddies" in rainbow letters with an outline and soft shadow, plus the tagline below.</summary>
    static void DrawTitle(Color[] px)
    {
        const int maxWidth = 500;
        var font = UiFactoryFont();

        // Fit the longer word into maxWidth.
        int size = 150;
        while (size > 60 && LineWidth(font, "Buddies", size) > maxWidth) size -= 2;
        int tagSize = 38;
        while (tagSize > 20 && LineWidth(font, Tagline, tagSize) > maxWidth) tagSize -= 1;

        // Request every glyph first: each request may rebuild the font atlas, so read it only afterwards.
        font.RequestCharactersInTexture("BlockBuddies", size, FontStyle.Bold);
        font.RequestCharactersInTexture(Tagline, tagSize, FontStyle.Bold);
        var atlas = ReadAtlas(font);

        int letter = 0;
        var line1 = RenderLine(font, atlas, "Block", size, ref letter);
        var line2 = RenderLine(font, atlas, "Buddies", size, ref letter);
        int none = -1;
        var tag = RenderLine(font, atlas, Tagline, tagSize, ref none);
        Object.DestroyImmediate(atlas);

        int gap = Mathf.RoundToInt(size * 0.02f), tagGap = 30;
        int total = line1.h + gap + line2.h + tagGap + tag.h;
        int top = H / 2 + total / 2 + 6;
        int left = 58;

        Stamp(px, line1, left, top - line1.h, outline: 7, shadow: 7);
        Stamp(px, line2, left, top - line1.h - gap - line2.h, outline: 7, shadow: 7);
        Stamp(px, tag, left + 4, top - line1.h - gap - line2.h - tagGap - tag.h, outline: 4, shadow: 4);
    }

    static Font UiFactoryFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    static int LineWidth(Font font, string s, int size)
    {
        font.RequestCharactersInTexture(s, size, FontStyle.Bold);
        int w = 0;
        foreach (char ch in s)
            if (font.GetCharacterInfo(ch, out var ci, size, FontStyle.Bold)) w += ci.advance;
        return w;
    }

    /// <summary>Copies the dynamic font atlas (GPU-only) into a readable texture.</summary>
    static Texture2D ReadAtlas(Font font)
    {
        var src = font.material.mainTexture;
        var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        var prev = RenderTexture.active;
        Graphics.Blit(src, rt);
        RenderTexture.active = rt;
        var tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false, true);
        tex.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        RenderTexture.ReleaseTemporary(rt);
        return tex;
    }

    /// <summary>A rendered line: coverage mask plus letter colors, cropped to the ink.</summary>
    struct Line
    {
        public int w, h;
        public float[] alpha;
        public Color[] color;
    }

    /// <summary>
    /// Renders one line. Letters get the rainbow piece colors in UiFactory.Rainbow's order when
    /// <paramref name="letter"/> is 0 or more (it carries on across lines); -1 means plain white.
    /// </summary>
    static Line RenderLine(Font font, Texture2D atlas, string s, int size, ref int letter)
    {
        int pad = size / 2;
        int bw = LineWidth(font, s, size) + 2 * pad, bh = size * 2;
        int baseline = pad;
        var alpha = new float[bw * bh];
        var color = new Color[bw * bh];
        int pen = pad;
        foreach (char ch in s)
        {
            if (!font.GetCharacterInfo(ch, out var ci, size, FontStyle.Bold)) continue;
            Color fill = Color.white;
            if (ch != ' ' && letter >= 0)
                fill = SpriteFactory.PieceColors[letter++ % SpriteFactory.PieceColors.Length];

            int gx0 = pen + ci.minX, gy0 = baseline + ci.minY;
            int gw = ci.maxX - ci.minX, gh = ci.maxY - ci.minY;
            for (int y = 0; y < gh; y++)
            for (int x = 0; x < gw; x++)
            {
                int tx = gx0 + x, ty = gy0 + y;
                if (tx < 0 || ty < 0 || tx >= bw || ty >= bh) continue;
                float u = (x + 0.5f) / gw, v = (y + 0.5f) / gh;
                Vector2 uv = ci.uvBottomLeft + u * (ci.uvBottomRight - ci.uvBottomLeft) + v * (ci.uvTopLeft - ci.uvBottomLeft);
                float a = atlas.GetPixelBilinear(uv.x, uv.y).a;
                if (a <= alpha[ty * bw + tx]) continue;
                alpha[ty * bw + tx] = a;
                // Candy shading: a little lighter towards the top of each letter.
                color[ty * bw + tx] = Color.Lerp(fill, Color.white, 0.22f * v * v);
            }
            pen += ci.advance;
        }
        return Crop(alpha, color, bw, bh);
    }

    static Line Crop(float[] alpha, Color[] color, int bw, int bh)
    {
        int x0 = bw, y0 = bh, x1 = -1, y1 = -1;
        for (int y = 0; y < bh; y++)
        for (int x = 0; x < bw; x++)
            if (alpha[y * bw + x] > 0.01f)
            {
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
                y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
        var line = new Line { w = x1 - x0 + 1, h = y1 - y0 + 1 };
        line.alpha = new float[line.w * line.h];
        line.color = new Color[line.w * line.h];
        for (int y = 0; y < line.h; y++)
        for (int x = 0; x < line.w; x++)
        {
            line.alpha[y * line.w + x] = alpha[(y + y0) * bw + x + x0];
            line.color[y * line.w + x] = color[(y + y0) * bw + x + x0];
        }
        return line;
    }

    /// <summary>Draws a line at (left, bottom): blurred drop shadow, then a round outline, then the letters.</summary>
    static void Stamp(Color[] px, Line line, int left, int bottom, int outline, int shadow)
    {
        int m = outline + shadow * 3;
        int ew = line.w + 2 * m, eh = line.h + 2 * m;
        var ring = new float[ew * eh];
        for (int y = 0; y < eh; y++)
        for (int x = 0; x < ew; x++)
        {
            float best = 0;
            for (int dy = -outline; dy <= outline && best < 1; dy++)
            for (int dx = -outline; dx <= outline; dx++)
            {
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > outline + 0.5f) continue;
                int sx = x - m + dx, sy = y - m + dy;
                if (sx < 0 || sy < 0 || sx >= line.w || sy >= line.h) continue;
                float a = line.alpha[sy * line.w + sx] * Mathf.Clamp01(outline + 0.5f - d);
                if (a > best) best = a;
            }
            ring[y * ew + x] = best;
        }

        var shade = (float[])ring.Clone();
        BoxBlur(shade, ew, eh, shadow);

        for (int y = 0; y < eh; y++)
        for (int x = 0; x < ew; x++)
        {
            int sx = left - m + x, sy = bottom - m + y;
            int shx = sx + shadow, shy = sy - shadow;
            if (shx >= 0 && shy >= 0 && shx < W && shy < H)
                px[shy * W + shx] = Over(px[shy * W + shx], new Color(OutlineInk.r, OutlineInk.g, OutlineInk.b, shade[y * ew + x] * 0.35f));
        }
        for (int y = 0; y < eh; y++)
        for (int x = 0; x < ew; x++)
        {
            int sx = left - m + x, sy = bottom - m + y;
            if (sx < 0 || sy < 0 || sx >= W || sy >= H) continue;
            var c = Over(px[sy * W + sx], new Color(OutlineInk.r, OutlineInk.g, OutlineInk.b, ring[y * ew + x]));
            int lx = x - m, ly = y - m;
            if (lx >= 0 && ly >= 0 && lx < line.w && ly < line.h)
            {
                var fill = line.color[ly * line.w + lx];
                fill.a = line.alpha[ly * line.w + lx];
                c = Over(c, fill);
            }
            px[sy * W + sx] = c;
        }
    }

    // ---------------- pixel helpers ----------------

    static Color Over(Color dst, Color src)
    {
        float a = src.a + dst.a * (1 - src.a);
        if (a <= 0.0001f) return new Color(0, 0, 0, 0);
        var c = (src * src.a + dst * dst.a * (1 - src.a)) / a;
        c.a = a;
        return c;
    }

    static void Blit(Color[] dst, Texture2D src, int ox, int oy)
    {
        var s = src.GetPixels();
        for (int y = 0; y < src.height; y++)
        for (int x = 0; x < src.width; x++)
        {
            int tx = ox + x, ty = oy + y;
            if (tx < 0 || ty < 0 || tx >= W || ty >= H) continue;
            dst[ty * W + tx] = Over(dst[ty * W + tx], s[y * src.width + x]);
        }
    }

    static void FillRoundedRect(float[] mask, int x0, int y0, int w, int h, float r)
    {
        for (int y = y0; y < y0 + h; y++)
        for (int x = x0; x < x0 + w; x++)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) continue;
            float px = x + 0.5f - (x0 + w / 2f), py = y + 0.5f - (y0 + h / 2f);
            float qx = Mathf.Abs(px) - w / 2f + r, qy = Mathf.Abs(py) - h / 2f + r;
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            mask[y * W + x] = Mathf.Max(mask[y * W + x], Mathf.Clamp01(0.5f - d));
        }
    }

    static void BoxBlur(float[] m, int r) => BoxBlur(m, W, H, r);

    static void BoxBlur(float[] m, int w, int h, int r)
    {
        if (r <= 0) return;
        var tmp = new float[m.Length];
        for (int y = 0; y < h; y++)
        {
            float sum = 0;
            for (int x = -r; x <= r; x++) sum += m[y * w + Mathf.Clamp(x, 0, w - 1)];
            for (int x = 0; x < w; x++)
            {
                tmp[y * w + x] = sum / (2 * r + 1);
                sum += m[y * w + Mathf.Min(x + r + 1, w - 1)] - m[y * w + Mathf.Max(x - r, 0)];
            }
        }
        for (int x = 0; x < w; x++)
        {
            float sum = 0;
            for (int y = -r; y <= r; y++) sum += tmp[Mathf.Clamp(y, 0, h - 1) * w + x];
            for (int y = 0; y < h; y++)
            {
                m[y * w + x] = sum / (2 * r + 1);
                sum += tmp[Mathf.Min(y + r + 1, h - 1) * w + x] - tmp[Mathf.Max(y - r, 0) * w + x];
            }
        }
    }

    /// <summary>White vertical rounded line (motion streak), fading towards the top.</summary>
    static void Streak(Color[] px, int cx, int bottom, int length)
    {
        const float w = 6f;
        for (int y = bottom - 7; y < bottom + length + 7; y++)
        for (int x = cx - 10; x <= cx + 10; x++)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) continue;
            float cy = Mathf.Clamp(y, bottom, bottom + length);
            float d = new Vector2(x - cx, y - cy).magnitude - w;
            float a = Mathf.Clamp01(0.5f - d) * Mathf.Lerp(0.95f, 0.25f, (cy - bottom) / length);
            px[y * W + x] = Over(px[y * W + x], new Color(1, 1, 1, a));
        }
    }

    /// <summary>Four-pointed twinkle, like the app icon's.</summary>
    static void Sparkle(Color[] px, int cx, int cy, int radius)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) continue;
            float dx = Mathf.Abs(x - cx) / (float)radius, dy = Mathf.Abs(y - cy) / (float)radius;
            float star = Mathf.Pow(dx, 0.5f) + Mathf.Pow(dy, 0.5f);
            float a = Mathf.Clamp01((1f - star) * 3f) * 0.9f;
            px[y * W + x] = Over(px[y * W + x], new Color(1, 1, 1, a));
        }
    }
}
