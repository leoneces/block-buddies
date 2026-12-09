using System.Collections.Generic;
using System.IO;
using BlockBuddies.Core;
using BlockBuddies.Game;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Draws the app icon in code from the game's own block art and installs it as an Android
/// adaptive icon (separate background + foreground layers, shaped by the launcher). Unity 6.6
/// only supports adaptive icons on Android (Round/Legacy kinds are obsolete); the flat
/// AppIcon.png is kept as the project's default icon.
///
/// Adaptive layers are 108dp squares (432 px here). Launchers show only the middle 72dp and may
/// cut it to a circle, so everything important stays within a circle of radius ~144 px around
/// the center (the "safe zone").
///
/// Menu: Block Buddies → Generate App Icon. Preview sheet: Block Buddies → Preview App Icon.
/// </summary>
public static class IconGenerator
{
    // Drawing scale: 1 for the app icon layers; StoreGraphics draws at 2 for a sharp 512 px Play Store icon.
    // Every pixel measurement below goes through P() so the result is the same picture at any scale.
    static float scale = 1f;
    static int P(float v) => Mathf.RoundToInt(v * scale);
    static int Size => P(432);        // adaptive layer size (108dp at xxxhdpi)
    static int VisibleSize => P(288); // the 72dp a launcher actually shows
    static int Cell => P(42);         // block size in the foreground (Cup + falling Star = 5 cells tall, inside the safe zone)

    public const string BackgroundPath = "Assets/Art/IconBackground.png";
    public const string ForegroundPath = "Assets/Art/IconForeground.png";
    public const string LegacyPath = "Assets/Art/AppIcon.png";

    static readonly Color SkyTop = new Color32(0x6C, 0x8C, 0xFF, 0xFF);
    static readonly Color SkyBottom = new Color32(0xFF, 0x9A, 0xD5, 0xFF);

    [MenuItem("Block Buddies/Generate App Icon")]
    public static void GenerateAndApply()
    {
        Generate();
        Apply();
        Debug.Log("[Block Buddies] App icon generated and applied.");
    }

    [MenuItem("Block Buddies/Preview App Icon")]
    public static void PreviewMenu()
    {
        string path = Path.GetFullPath("Temp/icon-preview.png");
        RenderPreview(path);
        EditorUtility.RevealInFinder(path);
    }

    // ---------------- generation ----------------

    public static void Generate()
    {
        var bg = Background();
        var fg = Foreground();
        var full = Composite(bg, fg);
        var legacy = MaskedVisible(full, 512, cornerRadius: 0.22f);

        Directory.CreateDirectory("Assets/Art");
        Save(bg, BackgroundPath);
        Save(fg, ForegroundPath);
        Save(legacy, LegacyPath);
        foreach (var t in new[] { bg, fg, full, legacy }) Object.DestroyImmediate(t);
        foreach (var p in new[] { BackgroundPath, ForegroundPath, LegacyPath }) ImportIcon(p);
    }

    public static void Apply()
    {
        var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
        var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(ForegroundPath);
        var legacy = AssetDatabase.LoadAssetAtPath<Texture2D>(LegacyPath);
        if (bg == null || fg == null || legacy == null)
        {
            Debug.LogError("[Block Buddies] Icon textures missing; run Generate first.");
            return;
        }

        var android = NamedBuildTarget.Android;
        var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
        foreach (var icon in adaptive) icon.SetTextures(bg, fg);
        PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);

        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);
        AssetDatabase.SaveAssets();
    }

    static void ImportIcon(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) return;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None; // 432 px must not be stretched to 512
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void Save(Texture2D tex, string path) => File.WriteAllBytes(path, tex.EncodeToPNG());

    // ---------------- layers ----------------

    /// <summary>Sky gradient with a soft glow behind the blocks and a few sparkles.</summary>
    static Texture2D Background()
    {
        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
        for (int x = 0; x < Size; x++)
        {
            float v = y / (Size - 1f);
            var c = Color.Lerp(SkyBottom, SkyTop, v);
            float dx = (x - Size * 0.5f) / Size, dy = (y - Size * 0.48f) / Size;
            float glow = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.32f);
            c = Color.Lerp(c, Color.white, glow * glow * 0.35f);
            c.a = 1;
            px[y * Size + x] = c;
        }
        // Sparkles in the gaps around the stack, all inside the visible area.
        Sparkle(px, P(98), P(318), P(20));
        Sparkle(px, P(338), P(300), P(14));
        Sparkle(px, P(334), P(120), P(18));
        Sparkle(px, P(100), P(132), P(11));
        return ToTexture(px);
    }

    /// <summary>
    /// A caramel Cup buddy at the bottom and a lilac Star buddy falling into its gap (with motion
    /// streaks). Each piece is one joined-up buddy with a single face, like in the game, and both
    /// are Block Buddies' own shapes. Reads as "block puzzle" even at small size.
    /// </summary>
    static Texture2D Foreground()
    {
        var px = new Color[Size * Size];
        int lift = P(16);
        float gridW = Cell * 3, gridH = Cell * 5 + lift; // Cup: rows 0-1, Star: rows 2-4 (lifted)
        int ox = Mathf.RoundToInt(Size / 2f - gridW / 2f);
        int oy = Mathf.RoundToInt(Size / 2f - (gridH + P(30)) / 2f); // + room for the streaks above

        var cup = new List<BlockBuddies.Core.Cell> { new BlockBuddies.Core.Cell(0, 0), new BlockBuddies.Core.Cell(1, 0), new BlockBuddies.Core.Cell(2, 0), new BlockBuddies.Core.Cell(0, 1), new BlockBuddies.Core.Cell(2, 1) };
        var star = new List<BlockBuddies.Core.Cell> { new BlockBuddies.Core.Cell(1, 2), new BlockBuddies.Core.Cell(0, 3), new BlockBuddies.Core.Cell(1, 3), new BlockBuddies.Core.Cell(2, 3), new BlockBuddies.Core.Cell(1, 4) };
        var blocks = new List<(PieceType type, int cx, int cy, int dy, int join, bool face)>();
        void AddPiece(PieceType t, List<BlockBuddies.Core.Cell> cells, int dy)
        {
            int faceAt = Board.FaceIndex(cells);
            for (int i = 0; i < cells.Count; i++)
                blocks.Add((t, cells[i].X, cells[i].Y, dy, Board.JoinMask(cells, i), i == faceAt));
        }
        AddPiece(PieceType.Cup, cup, 0);
        AddPiece(PieceType.Star, star, lift);

        // Soft shadow under the whole stack.
        var shadow = new float[Size * Size];
        foreach (var b in blocks)
            FillRoundedRect(shadow, ox + b.cx * Cell + P(3), oy + b.cy * Cell + b.dy - P(9), Cell - P(6), Cell - P(6), 12 * scale);
        BoxBlur(shadow, P(7));
        BoxBlur(shadow, P(7));
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color(0.18f, 0.08f, 0.35f, shadow[i] * 0.35f);

        // Motion streaks above the falling block.
        int fx = ox + Cell + Cell / 2, fy = oy + 5 * Cell + lift; // above the Star's top arm
        Streak(px, fx - P(14), fy + P(8), P(16));
        Streak(px, fx + P(1), fy + P(10), P(24));
        Streak(px, fx + P(16), fy + P(8), P(14));

        foreach (var b in blocks)
        {
            var tex = SpriteFactory.BlockTexture(b.type, Cell, b.face, b.join);
            Blit(px, tex, ox + b.cx * Cell, oy + b.cy * Cell + b.dy);
            Object.DestroyImmediate(tex);
        }
        return ToTexture(px);
    }

    // ---------------- composition helpers ----------------

    static Texture2D Composite(Texture2D bg, Texture2D fg)
    {
        var a = bg.GetPixels();
        var b = fg.GetPixels();
        for (int i = 0; i < a.Length; i++) a[i] = Over(a[i], b[i]);
        return ToTexture(a);
    }

    /// <summary>Crops the visible 72dp, scales to outSize and cuts a rounded shape (0.5 = circle).</summary>
    static Texture2D MaskedVisible(Texture2D full, int outSize, float cornerRadius)
    {
        var px = new Color[outSize * outSize];
        float start = (Size - VisibleSize) / 2f;
        float half = outSize / 2f, r = cornerRadius * outSize;
        for (int y = 0; y < outSize; y++)
        for (int x = 0; x < outSize; x++)
        {
            float u = (start + (x + 0.5f) / outSize * VisibleSize) / Size;
            float v = (start + (y + 0.5f) / outSize * VisibleSize) / Size;
            var c = full.GetPixelBilinear(u, v);
            float qx = Mathf.Abs(x + 0.5f - half) - half + r, qy = Mathf.Abs(y + 0.5f - half) - half + r;
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            c.a *= Mathf.Clamp01(0.5f - d);
            px[y * outSize + x] = c;
        }
        return ToTexture(px, outSize);
    }

    static Texture2D ToTexture(Color[] px) => ToTexture(px, Size);

    static Texture2D ToTexture(Color[] px, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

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
            if (tx < 0 || ty < 0 || tx >= Size || ty >= Size) continue;
            dst[ty * Size + tx] = Over(dst[ty * Size + tx], s[y * src.width + x]);
        }
    }

    static void FillRoundedRect(float[] mask, int x0, int y0, int w, int h, float r)
    {
        for (int y = y0; y < y0 + h; y++)
        for (int x = x0; x < x0 + w; x++)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
            float px = x + 0.5f - (x0 + w / 2f), py = y + 0.5f - (y0 + h / 2f);
            float qx = Mathf.Abs(px) - w / 2f + r, qy = Mathf.Abs(py) - h / 2f + r;
            float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            mask[y * Size + x] = Mathf.Max(mask[y * Size + x], Mathf.Clamp01(0.5f - d));
        }
    }

    static void BoxBlur(float[] m, int r)
    {
        var tmp = new float[m.Length];
        for (int y = 0; y < Size; y++)
        {
            float sum = 0;
            for (int x = -r; x <= r; x++) sum += m[y * Size + Mathf.Clamp(x, 0, Size - 1)];
            for (int x = 0; x < Size; x++)
            {
                tmp[y * Size + x] = sum / (2 * r + 1);
                sum += m[y * Size + Mathf.Min(x + r + 1, Size - 1)] - m[y * Size + Mathf.Max(x - r, 0)];
            }
        }
        for (int x = 0; x < Size; x++)
        {
            float sum = 0;
            for (int y = -r; y <= r; y++) sum += tmp[Mathf.Clamp(y, 0, Size - 1) * Size + x];
            for (int y = 0; y < Size; y++)
            {
                m[y * Size + x] = sum / (2 * r + 1);
                sum += tmp[Mathf.Min(y + r + 1, Size - 1) * Size + x] - tmp[Mathf.Max(y - r, 0) * Size + x];
            }
        }
    }

    /// <summary>White vertical rounded line (motion streak), fading towards the top.</summary>
    static void Streak(Color[] px, int cx, int bottom, int length)
    {
        float w = 4.5f * scale;
        for (int y = bottom - P(4); y < bottom + length + P(4); y++)
        for (int x = cx - P(8); x <= cx + P(8); x++)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
            float cy = Mathf.Clamp(y, bottom, bottom + length);
            float d = new Vector2(x - cx, y - cy).magnitude - w;
            float a = Mathf.Clamp01(0.5f - d) * Mathf.Lerp(0.95f, 0.25f, (cy - bottom) / length);
            px[y * Size + x] = Over(px[y * Size + x], new Color(1, 1, 1, a));
        }
    }

    /// <summary>Four-pointed twinkle.</summary>
    static void Sparkle(Color[] px, int cx, int cy, int radius)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        for (int x = cx - radius; x <= cx + radius; x++)
        {
            if (x < 0 || y < 0 || x >= Size || y >= Size) continue;
            float dx = Mathf.Abs(x - cx) / (float)radius, dy = Mathf.Abs(y - cy) / (float)radius;
            // Astroid-like star: thin arms, bright core.
            float star = Mathf.Pow(dx, 0.5f) + Mathf.Pow(dy, 0.5f);
            float a = Mathf.Clamp01((1f - star) * 3f) * 0.9f;
            px[y * Size + x] = Over(px[y * Size + x], new Color(1, 1, 1, a));
        }
    }

    // ---------------- Play Store icon ----------------

    /// <summary>
    /// The launcher icon as one full-bleed square for the Play Store listing (512 px there). Drawn at twice the
    /// layer resolution so it stays sharp; no rounded corners or shadow, because Play adds its own mask.
    /// </summary>
    public static Texture2D PlayStoreIcon(int outSize = 512)
    {
        scale = 2f;
        try
        {
            var bg = Background();
            var fg = Foreground();
            var full = Composite(bg, fg);
            var icon = MaskedVisible(full, outSize, cornerRadius: 0f);
            foreach (var t in new[] { bg, fg, full }) Object.DestroyImmediate(t);
            return icon;
        }
        finally
        {
            scale = 1f;
        }
    }

    // ---------------- preview ----------------

    /// <summary>
    /// Writes a sheet showing the icon the way launchers will: circle, squircle and rounded square
    /// (different Android launchers use different masks), plus a phone-size version, on light and dark home screens.
    /// </summary>
    public static void RenderPreview(string path)
    {
        var bg = Background();
        var fg = Foreground();
        var full = Composite(bg, fg);
        const int tile = 220, small = 72, pad = 30;
        int w = pad + 4 * (tile + pad), h = pad + 2 * (tile + pad);
        var sheet = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
            sheet[y * w + x] = y < h / 2 ? new Color(0.13f, 0.13f, 0.16f) : new Color(0.93f, 0.94f, 0.96f);

        float[] shapes = { 0.5f, 0.36f, 0.22f };
        for (int row = 0; row < 2; row++)
        {
            int y0 = pad + row * (tile + pad);
            for (int i = 0; i < 3; i++)
                Paste(sheet, w, MaskedVisible(full, tile, shapes[i]), pad + i * (tile + pad), y0);
            Paste(sheet, w, MaskedVisible(full, small, 0.36f), pad + 3 * (tile + pad) + (tile - small) / 2, y0 + (tile - small) / 2);
        }
        var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        outTex.SetPixels(sheet);
        outTex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, outTex.EncodeToPNG());
        foreach (var t in new[] { bg, fg, full, outTex }) Object.DestroyImmediate(t);
    }

    static void Paste(Color[] sheet, int sheetW, Texture2D tex, int ox, int oy)
    {
        var s = tex.GetPixels();
        for (int y = 0; y < tex.height; y++)
        for (int x = 0; x < tex.width; x++)
        {
            int i = (oy + y) * sheetW + ox + x;
            sheet[i] = Over(sheet[i], s[y * tex.width + x]);
        }
        Object.DestroyImmediate(tex);
    }
}
