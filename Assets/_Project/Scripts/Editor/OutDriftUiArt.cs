using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

// =============================================================
// OutDriftBuilder (Editor only)  - part 3: UI art and fonts
// PURPOSE: Draws the sci-fi UI graphics in code and saves them as sprites
//          in Assets/_Project/UI/Generated (so they can be rebuilt any time):
//            Panel Frame      9-slice panel with cut corners and a glowing cyan edge (Shop, Controls)
//            Menu Rail        the full-height main-menu column: stepped side rails that bulge
//                             around the title, a thin inner rail, dark translucent fill
//            Button Frame     dark button, thin cyan edge, bright corner ticks
//            Button Selected  rose-pink version for the highlighted button
//            Glow Line        a soft horizontal line that fades at both ends
//            Grid             faint tiling grid for the menu background
//            Streak           a shooting-star streak (bright head, fading tail)
//            Soft Dot         a round glow (cursor glow, pointer dot)
//          Panel art in the same language as the main menu (approved UI redesign):
//            Column Rail      centred full-height column (Pause, results): the menu's stepped rails
//            Wide Rail        full-screen frame (Shop, Controls): stepped rails down both sides
//            Card Frame       dark card with a thin cyan edge and corner ticks (Shop upgrades, HUD panels)
//            Key Cap          small dark key box with a cyan outline (Controls)
//            Slant Segment    slanted health segment (HUD)
//            Shield Blocks    five blocks, used as a filled bar (HUD shield)
//            Round Pip        small solid circle (HUD weapon level pips)
//            Ammo Blaster / Ammo Spread / Ammo Power Shot / Ammo Laser
//                             drawn ammunition icons for the HUD weapon panel (white, tinted in Unity)
//          Also creates the TextMesh Pro font assets for Orbitron (titles,
//          buttons) and Rajdhani (labels, prompts) from Assets/_Project/Fonts.
// ATTACH TO: nothing (editor build step, called by Build Everything).
// =============================================================
public static partial class OutDriftBuilder
{
    const string UiDir = Root + "/UI/Generated";
    static Sprite sprRail, sprPanel, sprButton, sprButtonSel, sprGlowLine, sprGrid, sprStreak, sprDot;
    static Sprite sprColRail, sprWideRail, sprCard, sprKeyCap, sprSlant, sprShieldBlocks, sprRoundPip;
    static Sprite sprAmmoBlaster, sprAmmoSpread, sprAmmoPower, sprAmmoLaser;
    static TMP_FontAsset fontTitle, fontLabel;

    static void BuildUiArt()
    {
        EnsureFolder(UiDir);
        Color cyan = Hex("38BDF8"), rose = Hex("F472B6");
        sprPanel = SaveSprite("Panel Frame", Frame(256, 256, 34, 3f, Hex("0B0D1C", 0.82f), cyan, true, false), new Vector4(48, 48, 48, 48));
        sprRail = SaveSprite("Menu Rail", MenuRail(cyan, rose), Vector4.zero);
        sprButton = SaveSprite("Button Frame", Frame(128, 64, 0, 1.4f, Hex("13223D", 0.72f), new Color(cyan.r, cyan.g, cyan.b, 0.6f), false, true),
                               new Vector4(20, 20, 20, 20));
        sprButtonSel = SaveSprite("Button Selected", Frame(128, 64, 0, 1.6f, Hex("4A1A44", 0.82f), rose, false, false, true),
                                  new Vector4(20, 20, 20, 20));
        sprGlowLine = SaveSprite("Glow Line", GlowLine(256, 16), Vector4.zero);
        sprGrid = SaveSprite("Grid", Grid(128, 32), Vector4.zero, true);
        sprStreak = SaveSprite("Streak", Streak(256, 16), Vector4.zero);
        sprDot = SaveSprite("Soft Dot", Dot(64), Vector4.zero);

        // Panels and HUD in the main menu's style (same rail drawing, same cyan and rose).
        sprColRail = SaveSprite("Column Rail", ColumnRail(cyan), Vector4.zero);
        sprWideRail = SaveSprite("Wide Rail", WideRail(cyan), Vector4.zero);
        sprCard = SaveSprite("Card Frame", Frame(192, 192, 0, 1.4f, Hex("0A0F1F", 0.86f), new Color(cyan.r, cyan.g, cyan.b, 0.6f), false, true),
                             new Vector4(22, 22, 22, 22));
        sprKeyCap = SaveSprite("Key Cap", Frame(96, 48, 0, 1.6f, Hex("0E1122", 0.92f), new Color(cyan.r, cyan.g, cyan.b, 0.8f), false, false),
                               new Vector4(14, 14, 14, 14));
        sprSlant = SaveSprite("Slant Segment", Slant(40, 24, 8), Vector4.zero);
        sprShieldBlocks = SaveSprite("Shield Blocks", Blocks(250, 20, 5, 8), Vector4.zero);
        sprRoundPip = SaveSprite("Round Pip", Circle(32), Vector4.zero);
        // Ammunition icons, pointing right (the way the shots fly across the panel).
        sprAmmoBlaster = SaveSprite("Ammo Blaster", Ammo(new[] { (new Vector2(34, 40), new Vector2(108, 40), 5.5f) }), Vector4.zero);
        sprAmmoSpread = SaveSprite("Ammo Spread", Ammo(new[]
        {
            (new Vector2(30, 40), new Vector2(104, 40), 5f), (new Vector2(30, 34), new Vector2(98, 12), 5f),
            (new Vector2(30, 46), new Vector2(98, 68), 5f),
        }), Vector4.zero);
        sprAmmoPower = SaveSprite("Ammo Power Shot", Ammo(new[] { (new Vector2(48, 40), new Vector2(100, 40), 13f) }, 2.2f), Vector4.zero);
        sprAmmoLaser = SaveSprite("Ammo Laser", Ammo(new[]
        {
            (new Vector2(8, 28), new Vector2(120, 28), 3.5f), (new Vector2(8, 52), new Vector2(120, 52), 3.5f),
        }, 1.4f, false), Vector4.zero);

        fontTitle = MakeFont("Orbitron.ttf", "Orbitron SDF");
        fontLabel = MakeFont("Rajdhani-Bold.ttf", "Rajdhani SDF");
        AssetDatabase.SaveAssets();
    }

    // ---------------- drawing helpers ----------------
    static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

    /// <summary>Signed distance inside a rectangle with optional cut corners (top-right and bottom-left).</summary>
    static float InsideDistance(float x, float y, float w, float h, float pad, float cut)
    {
        float l = x - pad, r = w - pad - x, b = y - pad, t = h - pad - y;
        float d = Mathf.Min(Mathf.Min(l, r), Mathf.Min(b, t));
        if (cut > 0f)
        {
            d = Mathf.Min(d, (r + t - cut) * 0.7071f);   // top-right corner
            d = Mathf.Min(d, (l + b - cut) * 0.7071f);   // bottom-left corner
        }
        return d;
    }

    static Texture2D Frame(int w, int h, float cut, float border, Color fill, Color edge, bool glow, bool ticks, bool brackets = false)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float pad = glow ? 10f : 2f;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float d = InsideDistance(x + 0.5f, y + 0.5f, w, h, pad, cut);
            Color c = new Color(0, 0, 0, 0);
            if (d > 0f) c = fill;
            float line = Smooth(-0.8f, 0.4f, d) * (1f - Smooth(border - 0.4f, border + 0.8f, d));
            if (line > 0f) c = Color.Lerp(c, edge, Mathf.Clamp01(line));
            if (glow && d <= 0f)
            {
                float g = Mathf.Exp(d / 3.5f) * 0.45f;
                c = new Color(edge.r, edge.g, edge.b, Mathf.Max(c.a, g));
            }
            if (ticks)
            {
                // Bright L-shaped ticks in the four corners.
                float cx = Mathf.Min(x, w - 1 - x), cy = Mathf.Min(y, h - 1 - y);
                bool tick = (cx < 14 && cy < 4) || (cy < 14 && cx < 4);
                if (tick && d > -0.5f) c = new Color(Mathf.Min(1f, edge.r * 1.25f), Mathf.Min(1f, edge.g * 1.25f), Mathf.Min(1f, edge.b * 1.25f), 1f);
            }
            if (brackets)
            {
                // Selected button: a soft fill gradient (brighter on the left) and bold "[ ]" brackets at both ends.
                if (d > 0f) c = Color.Lerp(c, new Color(edge.r, edge.g, edge.b, c.a), 0.22f * (1f - x / (float)w));
                float ex = Mathf.Min(x, w - 1 - x);
                bool bar = ex >= 2 && ex < 5 && y > 2 && y < h - 3;
                bool cap = ex >= 2 && ex < 12 && (y >= 2 && y < 5 || y >= h - 5 && y < h - 2);
                if (bar || cap) c = new Color(Mathf.Min(1f, edge.r * 1.15f), Mathf.Min(1f, edge.g * 1.15f), Mathf.Min(1f, edge.b * 1.15f), 1f);
            }
            px[y * w + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Distance from p to the segment a-b.</summary>
    static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    /// <summary>x of a vertical polyline (points listed top to bottom) at height y.</summary>
    static float PathX(Vector2[] path, float y)
    {
        for (int i = 0; i < path.Length - 1; i++)
            if (y >= path[i].y && y <= path[i + 1].y)
                return Mathf.Lerp(path[i].x, path[i + 1].x, Mathf.InverseLerp(path[i].y, path[i + 1].y, y));
        return path[path.Length - 1].x;
    }

    /// <summary>The main-menu column, 720x1080, drawn to sit at x = 40 on a 1920x1080 screen. Its rails run off
    /// the top and bottom and step outward around the title, like the menu reference.</summary>
    static Texture2D MenuRail(Color cyan, Color rose)
    {
        // Paths in texture pixels, y measured from the TOP.
        Vector2[] left =
        {
            new Vector2(48, -20), new Vector2(48, 160), new Vector2(76, 190), new Vector2(76, 292), new Vector2(48, 322),
            new Vector2(48, 870), new Vector2(76, 898), new Vector2(76, 1100)
        };
        Vector2[] right =
        {
            new Vector2(628, -20), new Vector2(628, 150), new Vector2(666, 186), new Vector2(666, 298), new Vector2(628, 334),
            new Vector2(628, 876), new Vector2(612, 892), new Vector2(612, 1100)
        };
        return Rails(720, 1080, left, right, cyan, 0.9f);
    }

    /// <summary>The menu rails mirrored into a centred column (Pause and results), 640x1080.</summary>
    static Texture2D ColumnRail(Color cyan)
    {
        Vector2[] left =
        {
            new Vector2(60, -20), new Vector2(60, 140), new Vector2(28, 172), new Vector2(28, 300), new Vector2(60, 332),
            new Vector2(60, 880), new Vector2(84, 904), new Vector2(84, 1100)
        };
        return Rails(640, 1080, left, Mirror(left, 640), cyan, 0.88f);
    }

    /// <summary>Full-screen frame (Shop, Controls): the menu rails down both screen edges, 1920x1080.</summary>
    static Texture2D WideRail(Color cyan)
    {
        Vector2[] left =
        {
            new Vector2(48, -20), new Vector2(48, 110), new Vector2(22, 136), new Vector2(22, 250), new Vector2(48, 276),
            new Vector2(48, 880), new Vector2(76, 906), new Vector2(76, 1100)
        };
        return Rails(1920, 1080, left, Mirror(left, 1920), cyan, 0.86f);
    }

    static Vector2[] Mirror(Vector2[] path, int w)
    {
        var o = new Vector2[path.Length];
        for (int i = 0; i < path.Length; i++) o[i] = new Vector2(w - path[i].x, path[i].y);
        return o;
    }

    /// <summary>Dark translucent fill between two stepped rails, each with a glow, a bright core and a thin inner rail.</summary>
    static Texture2D Rails(int W, int H, Vector2[] left, Vector2[] right, Color cyan, float fillAlpha)
    {
        Vector2[] Inset(Vector2[] path, float dx)
        {
            var o = new Vector2[path.Length];
            for (int i = 0; i < path.Length; i++) o[i] = new Vector2(path[i].x + dx, path[i].y);
            return o;
        }
        Vector2[] innerL = Inset(left, 16), innerR = Inset(right, -16);
        float Dist(Vector2[] path, Vector2 q)
        {
            float d = 1e9f;
            for (int i = 0; i < path.Length - 1; i++) d = Mathf.Min(d, SegDist(q, path[i], path[i + 1]));
            return d;
        }
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var px = new Color[W * H];
        Color fill = Hex("0A0F1F", fillAlpha);
        for (int ty = 0; ty < H; ty++)
        for (int x = 0; x < W; x++)
        {
            float y = H - 1 - ty;                       // texture rows run bottom-up
            var q = new Vector2(x + 0.5f, y + 0.5f);
            float lx = PathX(left, q.y), rx = PathX(right, q.y);
            Color c = new Color(0, 0, 0, 0);
            if (q.x > lx && q.x < rx)
            {
                float shade = 0.85f + 0.15f * Mathf.Sin(q.y / H * Mathf.PI);
                c = new Color(fill.r * shade, fill.g * shade, fill.b * shade, fill.a);
            }
            // Far from both rails nothing but the fill shows (keeps the full-screen frame quick to draw).
            if (Mathf.Min(Mathf.Abs(q.x - lx), Mathf.Abs(q.x - rx)) > 60f) { px[ty * W + x] = c; continue; }
            float dOuter = Mathf.Min(Dist(left, q), Dist(right, q));
            float dInner = Mathf.Min(Dist(innerL, q), Dist(innerR, q));
            // Glow, bright core, then the thin inner rail.
            float glow = Mathf.Exp(-dOuter / 5f) * 0.55f;
            float core = 1f - Smooth(1.0f, 2.2f, dOuter);
            float inner = (1f - Smooth(0.3f, 1.2f, dInner)) * 0.38f;
            Color edge = cyan;
            if (glow > 0.01f) c = new Color(Mathf.Lerp(c.r, edge.r, glow), Mathf.Lerp(c.g, edge.g, glow), Mathf.Lerp(c.b, edge.b, glow), Mathf.Max(c.a, glow));
            if (inner > 0f) c = Color.Lerp(c, new Color(edge.r, edge.g, edge.b, 1f), inner);
            if (core > 0f) c = Color.Lerp(c, new Color(0.75f, 0.95f, 1f, 1f), core);
            px[ty * W + x] = c;
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Slanted (parallelogram) segment, white, for tinting.</summary>
    static Texture2D Slant(int w, int h, int slant)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float off = slant * (y / (float)(h - 1));            // top row shifted right
            float l = x + 0.5f - off, r = (w - slant) - (x + 0.5f - off);
            float a = Mathf.Clamp01(Mathf.Min(l, r) + 0.5f) * Mathf.Clamp01(Mathf.Min(y + 1f, h - y));
            tex.SetPixel(x, y, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return tex;
    }

    /// <summary>A row of equal blocks with gaps, white; used as a filled bar so it empties block by block.</summary>
    static Texture2D Blocks(int w, int h, int count, int gap)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        float bw = (w - gap * (count - 1)) / (float)count;
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x % (bw + gap);
            tex.SetPixel(x, y, new Color(1, 1, 1, u < bw ? 1f : 0f));
        }
        tex.Apply();
        return tex;
    }

    /// <summary>Ammunition icon, 128x80: glowing capsule shots (start, end, radius), each with a bright core,
    /// a soft glow and (for bolts) a fading tail behind it.</summary>
    static Texture2D Ammo((Vector2 a, Vector2 b, float r)[] shots, float glow = 1f, bool tail = true)
    {
        const int W = 128, H = 80;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        for (int y = 0; y < H; y++)
        for (int x = 0; x < W; x++)
        {
            var q = new Vector2(x + 0.5f, y + 0.5f);
            float a = 0f;
            foreach (var (s0, s1, r) in shots)
            {
                float d = SegDist(q, s0, s1) - r;
                float core = Mathf.Clamp01(0.5f - d);                       // solid shot
                // Soft glow that reaches zero well inside the texture, so no box edge shows.
                float halo = Mathf.Max(0f, Mathf.Exp(-Mathf.Max(0f, d) / (3f * glow)) * 0.5f - 0.03f);
                float t = 0f;
                if (tail)
                {
                    // Fading trail behind the shot (opposite the flight direction).
                    Vector2 dir = (s1 - s0).normalized;
                    Vector2 back0 = s0 - dir * 26f;
                    float along = Mathf.Clamp01(Vector2.Dot(q - back0, dir) / 26f);
                    float dt = SegDist(q, back0, s0) - r * 0.55f;
                    t = Mathf.Clamp01(0.5f - dt) * along * 0.55f;
                }
                a = Mathf.Max(a, Mathf.Max(core, Mathf.Max(halo, t)));
            }
            tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a)));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D Circle(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
            tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d + 0.5f)));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D GlowLine(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1), v = Mathf.Abs(y - (h - 1) * 0.5f) / (h * 0.5f);
            float ends = Smooth(0f, 0.25f, u) * Smooth(1f, 0.75f, u);
            float core = Mathf.Exp(-v * v * 40f) + Mathf.Exp(-v * v * 6f) * 0.35f;
            tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(core * ends)));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D Grid(int size, int cell)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool line = x % cell == 0 || y % cell == 0;
            bool major = x % (cell * 4) == 0 || y % (cell * 4) == 0;
            tex.SetPixel(x, y, new Color(1, 1, 1, major ? 0.18f : line ? 0.08f : 0f));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D Streak(int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = x / (float)(w - 1), v = Mathf.Abs(y - (h - 1) * 0.5f) / (h * 0.5f);
            float tail = Mathf.Pow(u, 2.2f);
            float width = Mathf.Lerp(0.15f, 1f, u);
            float a = tail * Mathf.Exp(-(v * v) / (0.05f * width));
            float head = Mathf.Exp(-((1 - u) * (1 - u)) * 400f - v * v * 8f);
            tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a + head)));
        }
        tex.Apply();
        return tex;
    }

    static Texture2D Dot(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = (x - (size - 1) * 0.5f) / (size * 0.5f), dy = (y - (size - 1) * 0.5f) / (size * 0.5f);
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(Mathf.Exp(-r * r * 6f) * 1.2f)));
        }
        tex.Apply();
        return tex;
    }

    static Sprite SaveSprite(string name, Texture2D tex, Vector4 border, bool repeat = false)
    {
        string path = UiDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spriteBorder = border;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite PlanetSprite()
    {
        string path = Root + "/UI/Planet.png";
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return null;
        if (ti.textureType != TextureImporterType.Sprite)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>A static TextMesh Pro font asset (atlas baked now) so the build needs no source font at runtime.</summary>
    static TMP_FontAsset MakeFont(string file, string assetName)
    {
        string fontPath = Root + "/Fonts/" + file;
        Font src = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        if (src == null)
        {
            Debug.LogWarning("OutDrift: missing font " + fontPath + " (falling back to the default TMP font).");
            return null;
        }
        string outPath = Root + "/Fonts/" + assetName + ".asset";
        AssetDatabase.DeleteAsset(outPath);
        TMP_FontAsset fa = TMP_FontAsset.CreateFontAsset(src, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                                                         AtlasPopulationMode.Dynamic, true);
        fa.name = assetName;
        AssetDatabase.CreateAsset(fa, outPath);
        fa.atlasTextures[0].name = assetName + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = assetName + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·", out _);
        EditorUtility.SetDirty(fa);
        return fa;
    }
}
