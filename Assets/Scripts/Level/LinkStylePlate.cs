using UnityEngine;

public enum LinkStyleOverride
{
    Auto = 0,
    Print = 1,
    Graffiti = 2,
    Watercolor = 3,
    Collage = 4,
    Cyber = 5
}

internal enum LinkStyleKind
{
    Print = 0,
    Graffiti = 1,
    Watercolor = 2,
    Collage = 3,
    Cyber = 4
}

// Central multiverse style plate specification shared by PrintedStage shader, mechanisms, character animation cadence, and comic contours.
internal sealed class LinkStylePlate
{
    internal readonly LinkStyleKind Kind;
    internal readonly string Name;
    internal readonly Color Ink;
    internal readonly Color Paper;
    internal readonly Color Accent;
    internal readonly Color Accent2;
    internal readonly Color MechanismReady;
    internal readonly Color MechanismLive;
    internal readonly Color MechanismCharging;
    internal readonly Color SplitPadA;
    internal readonly Color SplitPadB;
    internal readonly Color MechanismInk;
    internal readonly float DotScale;
    internal readonly float JitterScale;
    internal readonly float LineBoilHz;
    internal readonly float ContourWidthScale;
    internal readonly float PrimaryFps;
    internal readonly float SecondaryFps;

    internal int ShaderStyleId => (int)Kind;

    private LinkStylePlate(
        LinkStyleKind kind,
        string name,
        Color ink,
        Color paper,
        Color accent,
        Color accent2,
        Color mechanismReady,
        Color mechanismLive,
        Color mechanismCharging,
        Color splitPadA,
        Color splitPadB,
        Color mechanismInk,
        float dotScale,
        float jitterScale,
        float lineBoilHz,
        float contourWidthScale,
        float primaryFps,
        float secondaryFps)
    {
        Kind = kind;
        Name = name;
        Ink = ink;
        Paper = paper;
        Accent = accent;
        Accent2 = accent2;
        MechanismReady = mechanismReady;
        MechanismLive = mechanismLive;
        MechanismCharging = mechanismCharging;
        SplitPadA = splitPadA;
        SplitPadB = splitPadB;
        MechanismInk = mechanismInk;
        DotScale = dotScale;
        JitterScale = jitterScale;
        LineBoilHz = lineBoilHz;
        ContourWidthScale = contourWidthScale;
        PrimaryFps = primaryFps;
        SecondaryFps = secondaryFps;
    }

    internal static readonly LinkStylePlate Print = new LinkStylePlate(
        LinkStyleKind.Print, "Print",
        ink: LinkPalette.Ink,
        paper: LinkPalette.Paper,
        accent: LinkPalette.Scarlet,
        accent2: LinkPalette.Cobalt,
        mechanismReady: LinkPalette.Ready,
        mechanismLive: LinkPalette.Live,
        mechanismCharging: new Color32(212, 42, 114, 255),
        splitPadA: new Color32(136, 65, 203, 255),
        splitPadB: new Color32(25, 112, 215, 255),
        mechanismInk: LinkPalette.Ink,
        dotScale: 1.0f,
        jitterScale: 1.0f,
        lineBoilHz: 10f,
        contourWidthScale: 1.0f,
        primaryFps: 12f,
        secondaryFps: 8f);

    internal static readonly LinkStylePlate Graffiti = new LinkStylePlate(
        LinkStyleKind.Graffiti, "Graffiti",
        ink: new Color32(18, 16, 26, 255),
        paper: new Color32(250, 245, 230, 255),
        accent: new Color32(232, 28, 110, 255),
        accent2: new Color32(255, 210, 30, 255),
        mechanismReady: new Color32(255, 196, 24, 255),
        mechanismLive: new Color32(34, 224, 122, 255),
        mechanismCharging: new Color32(236, 36, 126, 255),
        splitPadA: new Color32(168, 56, 232, 255),
        splitPadB: new Color32(24, 156, 244, 255),
        mechanismInk: new Color32(18, 16, 26, 255),
        dotScale: 1.25f,
        jitterScale: 1.25f,
        lineBoilHz: 10f,
        contourWidthScale: 1.12f,
        primaryFps: 12f,
        secondaryFps: 8f);

    internal static readonly LinkStylePlate Watercolor = new LinkStylePlate(
        LinkStyleKind.Watercolor, "Watercolor",
        ink: new Color32(34, 33, 56, 255),
        paper: new Color32(255, 247, 242, 255),
        accent: new Color32(255, 92, 157, 255),
        accent2: new Color32(42, 199, 192, 255),
        mechanismReady: new Color32(242, 124, 96, 255),
        mechanismLive: new Color32(36, 192, 174, 255),
        mechanismCharging: new Color32(238, 76, 146, 255),
        splitPadA: new Color32(144, 86, 198, 255),
        splitPadB: new Color32(52, 148, 214, 255),
        mechanismInk: new Color32(34, 33, 56, 255),
        dotScale: 0.0f,
        jitterScale: 0.60f,
        lineBoilHz: 6f,
        contourWidthScale: 0.78f,
        primaryFps: 8f,
        secondaryFps: 6f);

    internal static readonly LinkStylePlate Collage = new LinkStylePlate(
        LinkStyleKind.Collage, "Collage",
        ink: new Color32(14, 13, 18, 255),
        paper: new Color32(234, 227, 210, 255),
        accent: new Color32(224, 43, 54, 255),
        accent2: new Color32(148, 141, 128, 255),
        mechanismReady: new Color32(235, 92, 36, 255),
        mechanismLive: new Color32(46, 178, 120, 255),
        mechanismCharging: new Color32(224, 43, 54, 255),
        splitPadA: new Color32(158, 48, 126, 255),
        splitPadB: new Color32(46, 102, 168, 255),
        mechanismInk: new Color32(14, 13, 18, 255),
        dotScale: 0.56f,
        jitterScale: 1.55f,
        lineBoilHz: 14f,
        contourWidthScale: 1.16f,
        primaryFps: 12f,
        secondaryFps: 24f);

    // Restrained, calm, cool-white streamlined future (zero boil, crisp 1s precision).
    internal static readonly LinkStylePlate Cyber = new LinkStylePlate(
        LinkStyleKind.Cyber, "Cyber",
        ink: new Color32(20, 25, 35, 255),
        paper: new Color32(244, 247, 250, 255),
        accent: new Color32(24, 168, 216, 255),
        accent2: new Color32(203, 215, 228, 255),
        mechanismReady: new Color32(24, 156, 214, 255),
        mechanismLive: new Color32(20, 206, 164, 255),
        mechanismCharging: new Color32(104, 124, 240, 255),
        splitPadA: new Color32(106, 98, 218, 255),
        splitPadB: new Color32(22, 118, 198, 255),
        mechanismInk: new Color32(20, 25, 35, 255),
        dotScale: 1.0f,
        jitterScale: 0.0f,
        lineBoilHz: 0f,
        contourWidthScale: 0.88f,
        primaryFps: 0f,
        secondaryFps: 0f);

    internal static LinkStylePlate Current { get; private set; } = Print;

    internal static void SetCurrent(LinkStylePlate plate) => Current = plate ?? Print;

    internal static LinkStylePlate ForKind(LinkStyleKind kind) => kind switch
    {
        LinkStyleKind.Graffiti => Graffiti,
        LinkStyleKind.Watercolor => Watercolor,
        LinkStyleKind.Collage => Collage,
        LinkStyleKind.Cyber => Cyber,
        _ => Print
    };

    internal static LinkStylePlate ForTheme(int artTheme)
    {
        if (artTheme <= 10) return Print;
        if (artTheme <= 12) return Graffiti;
        if (artTheme <= 14) return Watercolor;
        if (artTheme <= 16) return Collage;
        return Cyber;
    }

    internal static LinkStylePlate Resolve(int artTheme, LinkStyleOverride styleOverride) =>
        styleOverride == LinkStyleOverride.Auto
            ? ForTheme(artTheme)
            : ForKind((LinkStyleKind)((int)styleOverride - 1));

    internal static string DisplayName(LinkStyleOverride styleOverride) => styleOverride switch
    {
        LinkStyleOverride.Print => "印刷漫画 Print",
        LinkStyleOverride.Graffiti => "街头涂鸦 Graffiti",
        LinkStyleOverride.Watercolor => "水彩漫染 Watercolor",
        LinkStyleOverride.Collage => "拼贴朋克 Collage",
        LinkStyleOverride.Cyber => "流线未来 Cyber",
        _ => "跟随城市背景"
    };

    internal static string DisplayName(LinkStyleKind kind) => kind switch
    {
        LinkStyleKind.Graffiti => "街头涂鸦 Graffiti",
        LinkStyleKind.Watercolor => "水彩漫染 Watercolor",
        LinkStyleKind.Collage => "拼贴朋克 Collage",
        LinkStyleKind.Cyber => "流线未来 Cyber",
        _ => "印刷漫画 Print"
    };

    internal float StepInterval(int ownerIndex)
    {
        float fps = ownerIndex == 1 ? SecondaryFps : PrimaryFps;
        return fps <= 0.01f ? 0f : 1f / fps;
    }
}
