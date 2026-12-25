using System.Collections.Generic;
using UnityEngine;

// Owns procedural paper-cut UI textures, dynamic font/GUIStyle, and shared palette colors.
internal sealed class LinkUIStyle
{
    internal static readonly Color PaperWhite = LinkPalette.Paper;
    internal static readonly Color Black = LinkPalette.Ink;
    internal static readonly Color Red = LinkPalette.Scarlet;

    private readonly Font[] titleFonts = new Font[5], bodyFonts = new Font[5], sfxFonts = new Font[5];
    private readonly List<Font> ownedDynamicFonts = new List<Font>();
    private Font collageAltFont;
    private GUIStyle label;
    private Texture2D dot, grain, shard;
    private readonly Texture2D[] badges = new Texture2D[5], bubbles = new Texture2D[5];

    internal Font Font => BodyFont(LinkStylePlate.Current?.Kind ?? LinkStyleKind.Print);
    internal Font TitleFont(LinkStyleKind kind) => titleFonts[(int)kind];
    internal Font BodyFont(LinkStyleKind kind) => bodyFonts[(int)kind];
    internal Font SfxFont(LinkStyleKind kind) => sfxFonts[(int)kind];
    internal Font CollageAltFont => collageAltFont;
    internal GUIStyle Label => label;
    internal Texture2D Badge => Sheet(badges, true);
    internal Texture2D Bubble => Sheet(bubbles, false);
    private static Texture2D Sheet(Texture2D[] sheets, bool corner)
    {
        var plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
        int i = (int)plate.Kind;
        if (!sheets[i]) sheets[i] = Paper(corner ? 190 : 896, corner ? 104 : 152, corner, plate);
        return sheets[i];
    }
    internal Texture2D Dot { get { EnsureMenuArt(); return dot; } }
    internal Texture2D Grain { get { EnsureMenuArt(); return grain; } }
    internal Texture2D Shard { get { EnsureMenuArt(); return shard; } }

    internal static float MenuScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
    internal static float HudScale => Mathf.Min(Screen.width / 965f, Screen.height / 720f);

    internal void InitLettering()
    {
        if (label != null) return;

        var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), System.StringComparer.OrdinalIgnoreCase);
        Font TryOsFont(params string[] names)
        {
            var available = new List<string>();
            foreach (string name in names)
                if (installed.Contains(name)) available.Add(name);
            if (available.Count == 0) return null;
            Font created = Font.CreateDynamicFontFromOSFont(available.ToArray(), 28);
            if (created) ownedDynamicFonts.Add(created);
            return created;
        }

        Font Load(string name) => Resources.Load<Font>("Fonts/" + name);
        bool Covers(Font f, string chars)
        {
            if (!f) return false;
            foreach (char c in chars)
                if (!f.HasCharacter(c)) return false;
            return true;
        }

        const string bodyChars = "五体投地关卡头左右手腿拼合暂停就绪";
        Font baseFont = Load("Body");
        if (!Covers(baseFont, bodyChars))
        {
            baseFont = null;
#if UNITY_EDITOR
            baseFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Editor/Microsoft YaHei UI.fontsettings");
#endif
            if (!baseFont) baseFont = TryOsFont("Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC",
                "Noto Sans CJK SC", "Source Han Sans SC", "Arial Unicode MS");
        }
        baseFont ??= GUI.skin.font ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        for (int i = 0; i < 5; i++)
            titleFonts[i] = bodyFonts[i] = sfxFonts[i] = baseFont;

        Font Title(Font candidate) => Covers(candidate, bodyChars) ? candidate : baseFont;
        Font Sfx(Font candidate, LinkStyleKind kind)
        {
            if (!candidate || !candidate.dynamic) return null;
            if (kind == LinkStyleKind.Watercolor && (!candidate.HasCharacter('ぱ') || !candidate.HasCharacter('っ')))
                return null;
            for (int i = 0; i <= (int)LinkSfxEvent.Clear; i++)
                if (!Covers(candidate, LinkOnomatopoeia.ResolveText(kind, (LinkSfxEvent)i))) return null;
            return candidate;
        }

        Font Japanese(Font candidate, LinkStyleKind kind)
        {
            Font result = Sfx(candidate, kind);
            if (result) return result;
            foreach (string family in new[] { "Yu Mincho", "MS PMincho", "Meiryo", "Microsoft YaHei UI",
                "KaiTi", "Yu Gothic", "Hiragino Sans", "Noto Sans CJK JP", "Noto Sans CJK SC" })
            {
                result = Sfx(TryOsFont(family), kind);
                if (result) return result;
            }
            return baseFont;
        }
        titleFonts[0] = Title(Load("Print_Title"));
        sfxFonts[0] = Sfx(Load("Print_Sfx"), LinkStyleKind.Print) ?? Japanese(baseFont, LinkStyleKind.Print);
        titleFonts[1] = Title(Load("Graffiti_Title") ?? TryOsFont("SimHei", "Microsoft YaHei UI"));
        Font spray = Sfx(Load("Graffiti_Sfx"), LinkStyleKind.Graffiti);
        sfxFonts[1] = spray ?? TryOsFont("Impact", "Arial Black", "SimHei") ?? baseFont;
        Font wash = Load("Watercolor_Title");
        bodyFonts[2] = titleFonts[2] = Title(wash ?? TryOsFont("KaiTi", "STKaiti", "FangSong", "Yu Mincho", "MS PMincho"));
        sfxFonts[2] = Japanese(wash, LinkStyleKind.Watercolor);
        sfxFonts[3] = Sfx(spray, LinkStyleKind.Collage) ?? TryOsFont("Impact", "Arial Black") ?? baseFont;
        collageAltFont = Sfx(Load("Collage_Alt"), LinkStyleKind.Collage) ?? TryOsFont("SimSun", "Georgia", "Times New Roman") ?? baseFont;
        titleFonts[4] = Title(Load("Cyber_Title"));
        sfxFonts[4] = Sfx(Load("Cyber_Sfx"), LinkStyleKind.Cyber)
            ?? TryOsFont("Consolas", "Bahnschrift", "Segoe UI Semibold", "Arial") ?? baseFont;
        label = new GUIStyle(GUI.skin.label)
        {
            font = baseFont,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(),
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        label.normal.textColor = Color.white;
    }

    internal void Wash(Vector2 center, float width, float height, Color pigment)
    {
        GUI.color = LinkPalette.WithAlpha(pigment, pigment.a * .052f);
        for (int i = 0; i < 6; i++)
        {
            float f = 1f - i * .095f;
            GUI.DrawTexture(new Rect(center.x - width * f * .5f, center.y - height * f * .5f,
                width * f, height * f), Dot);
        }
    }

    internal void EnsureMenuArt()
    {
        if (dot) return;
        Texture2D Cut(int w, int h, System.Func<float, float, bool> inside)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            Color32[] px = new Color32[w * h];
            for (int n = 0; n < px.Length; n++)
                if (inside((n % w + .5f) / w, 1 - (n / w + .5f) / h)) px[n] = Color.white;
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
        dot = Cut(192, 192, (x, y) => (x - .5f) * (x - .5f) + (y - .5f) * (y - .5f) < .245f);
        grain = Cut(32, 32, (x, y) => (x - .5f) * (x - .5f) + (y - .5f) * (y - .5f) < .049f);
        shard = Cut(640, 160, (x, y) => x > .055f * (1 - y) && x < 1 - .06f * y && y > .058f * x && y < .96f + .04f * x);
        shard.wrapMode = dot.wrapMode = TextureWrapMode.Clamp;
    }

    // Bake the cut-paper silhouettes once at double resolution.
    private static Texture2D Paper(int width, int height, bool corner, LinkStylePlate plate)
    {
        int w = width * 2, h = height * 2;
        var pixels = new Color32[w * h];
        var cuts = new List<float>();
        void Fill(Color32 color, params int[] p)
        {
            for (int row = 0; row < h; row++)
            {
                float y = (row + 0.5f) / 2;
                cuts.Clear();
                for (int i = 0, j = p.Length - 2; i < p.Length; j = i, i += 2)
                {
                    if ((p[i + 1] > y) == (p[j + 1] > y)) continue;
                    cuts.Add(p[i] + (y - p[i + 1]) * (p[j] - p[i]) / (p[j + 1] - p[i + 1]));
                }
                cuts.Sort();
                for (int k = 0; k + 1 < cuts.Count; k += 2)
                {
                    int end = Mathf.Min(w, Mathf.RoundToInt(2 * cuts[k + 1]));
                    for (int x = Mathf.Max(0, Mathf.RoundToInt(2 * cuts[k])); x < end; x++)
                        pixels[(h - 1 - row) * w + x] = color;
                }
            }
        }
        Color32 ink = plate.Kind == LinkStyleKind.Print ? LinkPalette.InkDeep : plate.Ink;
        Color32 white = plate.Kind == LinkStyleKind.Print ? Color.white : plate.Paper;
        if (corner)
        {
            Fill(ink, 2, 36, 30, 14, 65, 19, 92, 8, 121, 13, 179, 0, 166, 46, 188, 42, 154, 81, 111, 87, 96, 78, 35, 101, 41, 83, 9, 90, 15, 61);
            Fill(white, 7, 37, 31, 18, 66, 23, 93, 12, 122, 17, 174, 5, 161, 51, 179, 48, 151, 77, 112, 83, 96, 74, 40, 95, 47, 78, 14, 85, 19, 60);
            Fill(ink, 15, 39, 33, 24, 65, 29, 95, 18, 119, 23, 165, 12, 150, 72, 114, 77, 101, 64, 51, 85, 58, 68, 22, 78, 26, 58);
            Fill(white, 54, 73, 90, 62, 100, 66, 69, 72);
        }
        else
        {
            Fill(ink, 4, 55, 826, 25, 840, 74, 880, 91, 846, 97, 851, 149, 129, 133, 108, 145, 62, 105, 37, 111, 49, 88);
            Fill(white, 19, 60, 821, 31, 844, 142, 127, 127, 109, 138, 64, 98, 46, 102, 56, 86);
            Fill(ink, 36, 64, 817, 36, 838, 137, 125, 122, 110, 131, 66, 92, 55, 95, 63, 85);
            Fill(ink, 0, 66, 66, 35, 59, 19, 234, 0, 257, 44, 99, 57, 107, 66);
            Fill(white, 22, 61, 73, 37, 66, 23, 231, 5, 249, 40, 90, 53, 97, 61);
            Fill(ink, 774, 125, 851, 56, 893, 97);
            Fill(white, 792, 116, 851, 64, 882, 94);
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(pixels);
        tex.Apply(true, true);
        return tex;
    }

    internal void Dispose()
    {
        if (label != null) label.font = null;
        foreach (var sheet in badges) if (sheet) Object.Destroy(sheet);
        foreach (var sheet in bubbles) if (sheet) Object.Destroy(sheet);
        foreach (Font created in ownedDynamicFonts)
            if (created) Object.Destroy(created);
        ownedDynamicFonts.Clear();
        label = null;
        collageAltFont = null;
        for (int i = 0; i < 5; i++)
            titleFonts[i] = bodyFonts[i] = sfxFonts[i] = null;
        if (dot) Object.Destroy(dot);
        if (grain) Object.Destroy(grain);
        if (shard) Object.Destroy(shard);
    }
}

