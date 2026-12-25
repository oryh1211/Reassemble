using UnityEngine;

// Shared runtime materials for the scene and prefab maps.
internal sealed class LinkStageMaterials
{
    internal Material Sky { get; }
    internal Material Floor { get; }
    internal Material Gate { get; }
    internal Material Hazard { get; }
    internal Material Mechanism { get; }
    internal bool Supported => Sky != null;

    private int lastChapter = -1;
    private LinkStylePlate lastPlate;
    private float lastTension = -1f;
    private float lastSafeMode = -1f;

    private static readonly int ChapterId = Shader.PropertyToID("_Chapter");
    private static readonly int SkyId = Shader.PropertyToID("_Sky");
    private static readonly int StyleId = Shader.PropertyToID("_Style");
    private static readonly int InkId = Shader.PropertyToID("_Ink");
    private static readonly int PaperId = Shader.PropertyToID("_Paper");
    private static readonly int AccentId = Shader.PropertyToID("_Accent");
    private static readonly int Accent2Id = Shader.PropertyToID("_Accent2");
    private static readonly int DotScaleId = Shader.PropertyToID("_DotScale");
    private static readonly int TensionId = Shader.PropertyToID("_Tension");
    private static readonly int SafeModeId = Shader.PropertyToID("_SafeMode");

    internal LinkStageMaterials()
    {
        Shader shader = Resources.Load<Shader>("PrintedStage");
        if (!shader || !shader.isSupported) return;
        Sky = Create(shader, 0f);
        Floor = Create(shader, 1f);
        Gate = Create(shader, 2f);
        Hazard = Create(shader, 3f);
        Shader mechanism = Resources.Load<Shader>("PrintedMechanism");
        if (mechanism && mechanism.isSupported)
        {
            Mechanism = new Material(mechanism);
            ApplyPlate(Mechanism, LinkStylePlate.Current ?? LinkStylePlate.Print);
        }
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

    internal void Sync(int artTheme, Color skyColor, LinkStylePlate plate = null)
    {
        if (!Supported) return;
        plate ??= LinkStylePlate.ForTheme(artTheme);
        if (lastChapter != artTheme)
        {
            lastChapter = artTheme;
            Sky.SetFloat(ChapterId, artTheme);
            Floor.SetFloat(ChapterId, artTheme);
            Gate.SetFloat(ChapterId, artTheme);
            Hazard.SetFloat(ChapterId, artTheme);
        }
        if (lastPlate != plate)
        {
            lastPlate = plate;
            ApplyPlate(Sky, plate);
            ApplyPlate(Floor, plate);
            ApplyPlate(Gate, plate);
            ApplyPlate(Hazard, plate);
            ApplyPlate(Mechanism, plate);
        }
        Sky.SetColor(SkyId, skyColor);
    }

    internal void SetTension(float tension, LinkPrintQuality quality = LinkPrintQuality.Full)
    {
        if (!Supported) return;
        tension = Mathf.Clamp01(tension);
        float skyTension = tension;
        if (tension > 0.35f && quality != LinkPrintQuality.Full)
        {
            float drive = (tension - 0.35f) / 0.65f;
            float scale = quality == LinkPrintQuality.Safe ? 0.55f : 0.25f;
            skyTension = 0.35f + drive * scale * 0.65f;
        }
        float safe = quality == LinkPrintQuality.Full ? 0f : 1f;
        if (Mathf.Abs(safe - lastSafeMode) >= 0.5f)
        {
            lastSafeMode = safe;
            Sky.SetFloat(SafeModeId, safe);
        }
        if (Mathf.Abs(skyTension - lastTension) < 0.002f) return;
        lastTension = skyTension;
        Sky.SetFloat(TensionId, skyTension);
    }

    internal static void ApplyPlate(Material mat, LinkStylePlate plate)
    {
        if (!mat || plate == null) return;
        mat.SetFloat(StyleId, plate.ShaderStyleId);
        mat.SetVector(InkId, LinkPalette.ShaderGamma(plate.Ink));
        mat.SetVector(PaperId, LinkPalette.ShaderGamma(plate.Paper));
        mat.SetVector(AccentId, LinkPalette.ShaderGamma(plate.Accent));
        mat.SetVector(Accent2Id, LinkPalette.ShaderGamma(plate.Accent2));
        mat.SetFloat(DotScaleId, plate.DotScale);
    }

    internal static bool IsMechanism(LinkPiece kind) => kind is
        LinkPiece.Square or LinkPiece.Diamond or LinkPiece.Hexagon or LinkPiece.Circle or
        LinkPiece.Triangle or LinkPiece.PressurePlate or LinkPiece.SplitPad or
        LinkPiece.Takeoff or LinkPiece.Checkpoint;

    // Renderer copies the block. Read it back before each write to retain other overrides.
    private static MaterialPropertyBlock block;
    private static readonly int Pulse = Shader.PropertyToID("_PulseTime");
    private static readonly int Drain = Shader.PropertyToID("_Drain");
    private static readonly int Badge = Shader.PropertyToID("_BadgeType");
    private static readonly int State = Shader.PropertyToID("_BadgeState");
    private static readonly int Axis = Shader.PropertyToID("_PadAxis");

    internal static void SetMechanism(SpriteRenderer face, bool active, int badge = 0,
        bool vertical = false, float drain = 0f, bool pulse = false, bool reset = false)
    {
        if (!face) return;
        block ??= new MaterialPropertyBlock();
        face.GetPropertyBlock(block);
        block.SetFloat(Badge, badge);
        block.SetFloat(State, active ? 1f : 0f);
        block.SetFloat(Axis, vertical ? 1f : 0f);
        block.SetFloat(Drain, drain);
        if (reset || !active) block.SetFloat(Pulse, -10f);
        else if (pulse) block.SetFloat(Pulse, Time.timeSinceLevelLoad);
        face.SetPropertyBlock(block);
    }

    internal void ApplyToMapItem(LinkMapItem item)
    {
        if (!Supported || !item || !item.face) return;
        if (Mechanism && IsMechanism(item.kind)) item.face.sharedMaterial = Mechanism;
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
        if (Mechanism) Object.Destroy(Mechanism);
    }
}
