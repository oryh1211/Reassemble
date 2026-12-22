using System.Collections.Generic;
using UnityEngine;

// Owns procedural paper-cut UI textures, dynamic font/GUIStyle, and shared palette colors.
internal sealed class LinkUIStyle
{
    internal static readonly Color PaperWhite = new Color32(255, 250, 232, 255);
    internal static readonly Color Black = new Color32(15, 15, 21, 255);
    internal static readonly Color Red = new Color32(224, 43, 54, 255);

    private Font font;
    private GUIStyle label;
    private Texture2D badge, bubble, dot, grain, shard;

    internal GUIStyle Label => label;
    internal Texture2D Badge => badge ? badge : (badge = Paper(190, 104, true));
    internal Texture2D Bubble => bubble ? bubble : (bubble = Paper(896, 152, false));
    internal Texture2D Dot { get { EnsureMenuArt(); return dot; } }
    internal Texture2D Grain { get { EnsureMenuArt(); return grain; } }
    internal Texture2D Shard { get { EnsureMenuArt(); return shard; } }

    internal static float MenuScale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
    internal static float HudScale => Mathf.Min(Screen.width / 965f, Screen.height / 720f);

    internal void InitLettering()
    {
        if (label != null) return;

#if UNITY_EDITOR
        // EditorTextSettings retains IMGUI fonts across Play Mode reloads.
        font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/Editor/Microsoft YaHei UI.fontsettings");
#else
        font = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "PingFang SC", "Noto Sans CJK SC" }, 28);
#endif
        label = new GUIStyle(GUI.skin.label)
        {
            font = font,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(),
            wordWrap = false,
            clipping = TextClipping.Clip
        };
        label.normal.textColor = Color.white;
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
    private static Texture2D Paper(int width, int height, bool corner)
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
        Color32 ink = new Color32(6, 6, 9, 255), white = Color.white;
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
        if (badge) Object.Destroy(badge);
        if (bubble) Object.Destroy(bubble);
#if !UNITY_EDITOR
        if (font) Object.Destroy(font);
#endif
        font = null;
        if (dot) Object.Destroy(dot);
        if (grain) Object.Destroy(grain);
        if (shard) Object.Destroy(shard);
    }
}

