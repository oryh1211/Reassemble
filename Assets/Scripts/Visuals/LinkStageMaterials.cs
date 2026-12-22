using UnityEngine;

// Centralizes the four PrintedStage shader materials so neither LinkComicArt nor prefab runners steal materials via transform.Find.
internal sealed class LinkStageMaterials
{
    internal Material Sky { get; }
    internal Material Floor { get; }
    internal Material Gate { get; }
    internal Material Hazard { get; }
    internal bool Supported => Sky != null;

    private int lastChapter = -1;

    internal LinkStageMaterials()
    {
        Shader shader = Resources.Load<Shader>("PrintedStage");
        if (!shader || !shader.isSupported) return;
        Sky = Create(shader, 0f);
        Floor = Create(shader, 1f);
        Gate = Create(shader, 2f);
        Hazard = Create(shader, 3f);
    }

    private static Material Create(Shader shader, float kind)
    {
        var mat = new Material(shader);
        mat.SetFloat("_Kind", kind);
        mat.SetVector("_Ink", LinkPalette.ShaderGamma(LinkPalette.Ink));
        mat.SetVector("_Paper", LinkPalette.ShaderGamma(LinkPalette.Paper));
        mat.SetVector("_Accent", LinkPalette.ShaderGamma(LinkPalette.Scarlet));
        return mat;
    }

    internal void Sync(int artTheme, Color skyColor)
    {
        if (!Supported) return;
        if (lastChapter != artTheme)
        {
            lastChapter = artTheme;
            Sky.SetFloat("_Chapter", artTheme);
            Floor.SetFloat("_Chapter", artTheme);
        }
        Sky.SetColor("_Sky", skyColor);
    }

    internal void ApplyToMapItem(LinkMapItem item)
    {
        if (!Supported || !item || !item.face) return;
        switch (item.kind)
        {
            case LinkPiece.Floor:
            case LinkPiece.MovingPlatform:
                item.face.sharedMaterial = Floor;
                break;
            case LinkPiece.Gate:
                item.face.sharedMaterial = Gate;
                break;
            case LinkPiece.Hazard:
                item.face.sharedMaterial = Hazard;
                break;
        }
    }

    internal void Dispose()
    {
        if (Sky) Object.Destroy(Sky);
        if (Floor) Object.Destroy(Floor);
        if (Gate) Object.Destroy(Gate);
        if (Hazard) Object.Destroy(Hazard);
    }
}
