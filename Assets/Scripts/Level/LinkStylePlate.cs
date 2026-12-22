using UnityEngine;

internal enum LinkStyleKind
{
    Print = 0,
    Graffiti = 1,
    Watercolor = 2,
    Collage = 3,
    Cyber = 4
}

// Central multiverse style plate specification shared by PrintedStage shader, character animation cadence, and comic contours.
internal sealed class LinkStylePlate
{
    internal readonly LinkStyleKind Kind;
    internal readonly string Name;
    internal readonly Color Ink;
    internal readonly Color Paper;
    internal readonly Color Accent;
    internal readonly Color Accent2;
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
        dotScale: 1.0f,
        jitterScale: 0.0f,
        lineBoilHz: 0f,
        contourWidthScale: 0.88f,
        primaryFps: 0f,
        secondaryFps: 0f);

    internal static LinkStylePlate Current { get; private set; } = Print;

    internal static void SetCurrent(LinkStylePlate plate) => Current = plate ?? Print;

    internal static LinkStylePlate ForTheme(int artTheme)
    {
        if (artTheme <= 4) return Print;
        if (artTheme <= 8) return Graffiti;
        if (artTheme <= 12) return Watercolor;
        if (artTheme <= 15) return Collage;
        return Cyber;
    }

    internal float StepInterval(int ownerIndex)
    {
        float fps = ownerIndex == 1 ? SecondaryFps : PrimaryFps;
        return fps <= 0.01f ? 0f : 1f / fps;
    }
}
