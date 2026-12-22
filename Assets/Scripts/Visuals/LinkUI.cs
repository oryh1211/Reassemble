using UnityEngine;

// Thin UI facade coordinating quips, shared paper-cut style, HUD, menus, and signal visuals.
internal sealed partial class LinkUI
{
    internal const int BackSlot = 10;
    internal const int PrevPageSlot = 11;
    internal const int NextPageSlot = 12;

    internal static int Sheet;
    internal static int Sheets => (LinkLevelCatalog.SelectableCount - 1) / 10 + 1;
    internal static int Slots => Mathf.Min(10, LinkLevelCatalog.SelectableCount - 10 * Sheet);

    private readonly LinkUIStyle style = new LinkUIStyle();
    internal LinkUIStyle Style => style;
    private readonly LinkQuipController quips = new LinkQuipController();
    private readonly LinkOnomatopoeia sfx = new LinkOnomatopoeia();
    private readonly LinkHudRenderer hud;
    private readonly LinkMenuRenderer menu;

    internal bool HitSignalButton(Vector2 pointer) =>
        LinkHudRenderer.SignalButtonRect().Contains(new Vector2(pointer.x, Screen.height - pointer.y));

    public LinkUI()
    {
        hud = new LinkHudRenderer(style, quips);
        menu = new LinkMenuRenderer(style, sfx);
    }

    public void OnThrown(LinkPart part) => quips.OnThrown(part);
    public void OnSplit(LinkForm form) => quips.OnSplit(form);
    public void Complain(string line) => quips.Complain(line);
    public void ClearQuip() => quips.Clear();

    internal void ClearOnomatopoeia() => sfx.Clear();
    internal void SpawnThrowSfx(LinkPart part, Vector2 origin, Vector2 direction, int owner) => sfx.SpawnThrow(part, origin, direction, owner);
    internal void SpawnSplitSfx(Vector2 worldPos, LinkForm form) => sfx.SpawnSplit(worldPos, form);
    internal void SpawnJoinSfx(Vector2 worldPos) => sfx.SpawnJoin(worldPos);
    internal void SpawnSwitchSfx(Vector2 worldPos) => sfx.SpawnSwitchHit(worldPos);
    internal void SpawnGateSfx(Vector2 worldPos) => sfx.SpawnGateOpen(worldPos);
    internal void SpawnFallSfx(Vector2 worldPos) => sfx.SpawnFall(worldPos);
    internal void DrawOnomatopoeia(LinkSplitCamera2D rig, LinkBody2D body) => sfx.Draw(style, rig, body);

    public void DrawHud(LinkPart selected, bool outNow, bool splitView, LinkDemoLevel2D level, int joinedCount,
        float signalFade, bool signalsActive, bool signalHovered) =>
        hud.Draw(selected, outNow, splitView, level, joinedCount, signalFade, signalsActive, signalHovered);

    internal void DrawClearSpread(LinkDemoLevel2D level, float completeAge) =>
        hud.DrawClearSpread(level, sfx, completeAge);

    internal static int HitMenu(LinkPage page, Vector2 mouse) => LinkMenuRenderer.HitMenu(page, mouse);

    internal void DrawMenu(LinkPage page, int cursor, LinkDemoLevel2D level) =>
        menu.Draw(page, cursor, level);

    internal void Dispose()
    {
        sfx.Dispose();
        style.Dispose();
    }
}
