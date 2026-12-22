using UnityEngine;

// This is the only place to define gameplay and UI palette colors.
internal static class LinkPalette
{
    internal static readonly Color Ink = new Color32(15, 15, 21, 255);
    internal static readonly Color InkDeep = new Color32(6, 6, 9, 255);
    internal static readonly Color InkSoft = new Color32(58, 56, 72, 255);
    internal static readonly Color Paper = new Color32(255, 250, 232, 255);
    internal static readonly Color Scarlet = new Color32(224, 43, 54, 255);
    internal static readonly Color Cobalt = new Color32(22, 88, 170, 255);
    internal static readonly Color Live = new Color32(24, 176, 124, 255);
    internal static readonly Color Ready = new Color32(245, 136, 26, 255);
    internal static readonly Color Divider = Ink;

    internal static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    // PrintedStage converts gamma RGB to linear after shading.
    internal static Vector4 ShaderGamma(Color c) => new Vector4(c.r, c.g, c.b, 1);
}
