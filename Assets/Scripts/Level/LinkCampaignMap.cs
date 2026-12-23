using UnityEngine;
using System.Linq;

public class LinkCampaignMap : MonoBehaviour
{
    [HideInInspector] public bool workshop;
    public string displayName;
    public int sortKey;
    [Range(0,10)] public int theme;
    [Tooltip("背景、地板与机关风格覆盖；Auto 按城市背景自动匹配")]
    public LinkStyleOverride styleOverride = LinkStyleOverride.Auto;
    public bool rollHead;
    [Tooltip("先上下分裂过矮道，再左右分裂蓄力")] public bool waistRelay;
    [Header("主路线引用 · 可直接拖入场景对象")]
    public LinkMapItem spawn, exit, firstSwitch, mainGate, runway, island, anchor, pressure;
    public LinkMapItem transport, returnAnchor;
    [Header("能力限制")]
    public LinkRestriction restriction;
    [Tooltip("分裂后独立跟随两半并向运动方向偏移")] public bool focusHalves;
    [Tooltip("低于这个世界坐标则复活")] public float fallY = -8;

    [Min(0f), Tooltip("按住 Tab 宏观览图时的额外拉远幅度（0 表示使用默认 5.5）")] public float overviewZoom;

    internal LinkMapItem[] items;
    internal LinkMapItem flag;
    internal bool charged, used, relayDone;
    private SpriteRenderer[] decorationSprites;

    internal LinkStylePlate ResolveStylePlate(int resolvedArtTheme) =>
        LinkStylePlate.Resolve(resolvedArtTheme, styleOverride);

    internal LinkMapItem Pad(LinkForm form, int owner) =>
        items.FirstOrDefault(p => p.kind == LinkPiece.SplitPad && p.form == form && p.owner == owner);

    internal void Init()
    {
        items = GetComponentsInChildren<LinkMapItem>();
        foreach (var p in items) p.Setup();
        decorationSprites = CollectDecorationSprites();
        if (workshop)
        {
            if (!anchor) anchor = items.FirstOrDefault(i => i.kind == LinkPiece.Circle || i.kind == LinkPiece.Triangle);
            if (!firstSwitch) firstSwitch = items.FirstOrDefault(i => i.kind == LinkPiece.Diamond || i.kind == LinkPiece.Square) ?? spawn;
            if (!runway) runway = items.FirstOrDefault(i => i.kind == LinkPiece.Floor) ?? spawn;
            if (!island) island = runway;
        }
        Physics2D.SyncTransforms();
    }

    internal SpriteRenderer[] CollectDecorationSprites()
    {
        var list = new System.Collections.Generic.List<SpriteRenderer>();
        CollectGroup(transform.Find("Decorations"), list);
        CollectGroup(transform.Find("Restrictions"), list);
        return list.ToArray();
    }

    private static void CollectGroup(Transform group, System.Collections.Generic.List<SpriteRenderer> list)
    {
        if (!group) return;
        foreach (var sr in group.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (!sr || sr.GetComponentInParent<LinkMapItem>()) continue;
            list.Add(sr);
        }
    }

    internal void ApplyThemeStyle(LinkStylePlate plate, LinkStageMaterials materials = null)
    {
        plate ??= LinkStylePlate.Print;
        LinkMapItem[] targets = items ?? GetComponentsInChildren<LinkMapItem>(true);
        for (int i = 0; i < targets.Length; i++)
        {
            LinkMapItem p = targets[i];
            if (!p) continue;
            materials?.ApplyToMapItem(p);
            p.ApplyThemeStyle(plate);
        }
        ApplyDecorationStyle(plate);
    }

    internal void ApplyDecorationStyle(LinkStylePlate plate)
    {
        plate ??= LinkStylePlate.Print;
        SpriteRenderer[] sprites = decorationSprites ?? CollectDecorationSprites();
        for (int i = 0; i < sprites.Length; i++)
        {
            SpriteRenderer sr = sprites[i];
            if (!sr) continue;
            float alpha = sr.color.a;
            // Preservation of original alpha keeps warning slashes (>0.55) distinct from ink silhouettes (<=0.55) across repeated style switches.
            Color baseColor = alpha > 0.55f ? plate.Accent : plate.MechanismInk;
            sr.color = LinkPalette.WithAlpha(baseColor, alpha);
        }
    }

    internal void Save(LinkMapItem point, LinkSpringBonus2D spring, bool tunnel)
    {
        flag = point;
        flag.Signal(true);
        charged = spring.Ready;
        used = spring.Used && !spring.Active;
        relayDone = tunnel;
        foreach (var p in items) p.saved = p.active;
    }

    internal void Release()
    {
        if (items == null) return;
        foreach (var p in items)
        {
            p.Release();
            p.device?.Unbind();
        }
    }

    internal void RebuildSavedPlatforms()
    {
        if (!flag || items == null) return;
        foreach (var p in items)
            if (p.kind == LinkPiece.MovingPlatform)
                p.SnapPlatformToEndIfPowered();
    }

    internal void UpdateDeployableLandings()
    {
        if (items == null) return;
        foreach (var p in items)
            if (p.deployFrom)
                p.UpdateLanding();
    }

    internal void CameraAt(Vector2 position, out Vector2 shift, out float zoom, bool forSplit = false)
    {
        shift = Vector2.zero;
        zoom = 0;
        if (items == null) return;
        foreach (var p in items)
        {
            if (p.kind != LinkPiece.CameraZone) continue;
            var bounds = p.zone.bounds;
            float d = Mathf.Max(Mathf.Abs(position.x - bounds.center.x) / bounds.extents.x,
                Mathf.Abs(position.y - bounds.center.y) / bounds.extents.y);
            float w = Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - d) * 3));
            if (!forSplit || p.affectSplitOffset) shift += w * p.cameraOffset;
            zoom += w * p.zoom;
        }
    }
}
