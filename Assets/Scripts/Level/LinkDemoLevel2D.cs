using UnityEngine;

[DisallowMultipleComponent]
public sealed class LinkDemoLevel2D : MonoBehaviour
{
    [SerializeField] private GameObject gate = null;
    [SerializeField] private Collider2D switchZone = null;
    [SerializeField] private SpriteRenderer switchArt = null;
    [SerializeField] private Collider2D hazardZone = null;
    [SerializeField] private Collider2D finishZone = null;

    [Header("Switch appearance")]
    [SerializeField] private LinkSwitchShape standardShape = LinkSwitchShape.Square;
    [SerializeField] private LinkSwitchShape springShape = LinkSwitchShape.Diamond;

    [SerializeField, Min(0.01f)] private float chargeExtension = 0.85f;
    [SerializeField, Min(0.1f)] private float springJumpBonus = 2.5f;

    private readonly LinkSpringBonus2D spring = new LinkSpringBonus2D();
    private readonly LinkPrefabMapRunner prefabRunner = new LinkPrefabMapRunner();
    private LinkTutorialRunner tutorialRunner;
    private LinkStageMaterials stageMaterials;
    private LinkLevelSpec current;
    private LinkStylePlate lastAppliedPlate;
    private LinkStyleKind? lastUniverseKind;

    private LinkTethers2D prologueParts;

    internal bool PrologueJoined(LinkPart part, int joinedCount) =>
        prologueParts != null ? !prologueParts.IsOut(part) : (int)part < joinedCount;

    private void OnDisable()
    {
        lastUniverseKind = null;
        prologueParts = null;
    }
    private LinkCampaignMap lastAppliedMap;
    private bool lastAppliedUsesPrefab;

    internal readonly LinkPrologueController Prologue = new LinkPrologueController();
    internal LinkLevelSpec Current => current ??= LinkLevelCatalog.Get(LinkLevelCatalog.FirstTutorialIndex);

    private LinkTutorialRunner TutorialRunner => tutorialRunner ??= new LinkTutorialRunner(
        transform, gate, switchZone, switchArt, hazardZone, finishZone, standardShape, springShape);

    internal int CurrentIndex => Current.Index;
    internal bool IsPrologue => Current.IsPrologue;
    internal bool UsesPrefabMap => Current.UsesPrefabMap;
    internal LinkCampaignMap Map => prefabRunner.Map;
    internal LinkCampaignMap map => prefabRunner.Map;
    internal string Title => Current.Title;
    internal string NumberText => Current.NumberText;
    internal string BadgeText => Current.BadgeText;
    internal int ArtTheme => UsesPrefabMap && Map && Map.theme > 0
        ? LinkLevelCatalog.FirstCampaignIndex - 1 + Mathf.Clamp(Map.theme, 1, LinkLevelCatalog.CampaignCount)
        : Current.DefaultArtTheme;
    internal LinkStylePlate StylePlate => UsesPrefabMap && Map
        ? Map.ResolveStylePlate(ArtTheme)
        : LinkStylePlate.ForTheme(ArtTheme);

    internal LinkMechanisms2D Mechanisms => TutorialRunner.Mechanisms;
    internal LinkMechanisms2D Extension => prefabRunner.Extension;
    internal LinkMechanisms2D Anchor => UsesPrefabMap ? prefabRunner.Anchor : TutorialRunner.Mechanisms;
    internal LinkMechanisms2D ActiveExtension => UsesPrefabMap ? prefabRunner.Extension : TutorialRunner.Mechanisms;
    internal bool CanReelThroughWalls => UsesPrefabMap && prefabRunner.CanReelThroughWalls;

    internal LinkRestriction Penalty => UsesPrefabMap ? prefabRunner.Penalty : LinkRestriction.None;
    internal string Complaint => LinkRestrictionRules.Complaint(Penalty);
    internal bool Blocked(LinkPart part) => LinkRestrictionRules.IsPartBlocked(Penalty, part);

    internal bool HeadRoute => UsesPrefabMap && prefabRunner.HeadRoute;
    internal int Checkpoint => UsesPrefabMap ? prefabRunner.Checkpoint : 0;
    internal bool RespawnNotice => UsesPrefabMap && prefabRunner.RespawnNotice;

    internal bool AtExitReady => UsesPrefabMap ? prefabRunner.AtExitReady : TutorialRunner.AtExitReady;
    internal bool ExitReadyForPortal => UsesPrefabMap ? prefabRunner.ExitReadyForPortal : TutorialRunner.ExitReadyForPortal;
    internal Vector2 ExitWorldPos => UsesPrefabMap ? prefabRunner.ExitPos + Vector2.up * .15f
        : new Vector2(finishZone.transform.position.x, 1.18f);
    internal LinkStylePlate NextStylePlate => LinkStylePlate.ForTheme(LinkLevelCatalog.Get(Current.NextIndex).DefaultArtTheme);
    internal LinkStylePlate PreviousStylePlate => CurrentIndex <= LinkLevelCatalog.FirstTutorialIndex ? StylePlate
        : LinkStylePlate.ForTheme(LinkLevelCatalog.Get(CurrentIndex - 1).DefaultArtTheme);
    public bool Complete => UsesPrefabMap ? prefabRunner.Complete : TutorialRunner.Complete;
    private int completeLineIndex;
    internal bool HasMoreCompleteLines => Complete && Current.CompleteMessages != null
        && completeLineIndex + 1 < Current.CompleteMessages.Length;
    internal bool CanAdvanceOnAnyKey => Complete && Current.AutoAdvance;
    internal string ActiveCompleteMessage
    {
        get
        {
            string[] lines = Current.CompleteMessages;
            return lines != null && lines.Length > 0
                ? lines[Mathf.Clamp(completeLineIndex, 0, lines.Length - 1)]
                : Current.CompleteMessage;
        }
    }

    internal bool TryAdvanceCompleteLine()
    {
        if (!HasMoreCompleteLines) return false;
        completeLineIndex++;
        return true;
    }

    public bool GateOpen => UsesPrefabMap ? prefabRunner.GateOpen : TutorialRunner.GateOpen;
    public bool ReadyForNext => Current.AutoAdvance && Time.time - (UsesPrefabMap ? prefabRunner.CompletedAt : TutorialRunner.CompletedAt) > 1.2f;
    internal bool Hit => UsesPrefabMap ? prefabRunner.Hit : TutorialRunner.Hit;

    internal bool SpringActive => spring.Active;
    internal string SpringLabel => spring.Ready ? "弹跳增强 × 1" :
        (UsesPrefabMap ? prefabRunner.CurrentForm : TutorialRunner.CurrentForm) == LinkForm.Vertical && !Waist
            ? "蓄力 " + Mathf.FloorToInt(spring.Progress * 100) + "%"
            : "弹簧已激活";

    internal bool Waist => UsesPrefabMap ? prefabRunner.Waist : TutorialRunner.Waist(Current);
    internal bool Sprint => !UsesPrefabMap && TutorialRunner.Sprint(Current);
    internal LinkForm Required => UsesPrefabMap ? prefabRunner.Required : TutorialRunner.Required(Current);
    internal float Edge => UsesPrefabMap ? prefabRunner.Edge : TutorialRunner.Edge(Current);
    internal float Gap => UsesPrefabMap ? prefabRunner.Gap : TutorialRunner.Gap(Current);
    internal float ExitX => UsesPrefabMap ? prefabRunner.ExitX : TutorialRunner.ExitX(Current);
    internal float RunwayY => UsesPrefabMap ? prefabRunner.RunwayY : 0f;
    internal float PadX(int i) => UsesPrefabMap ? prefabRunner.PadX(i) : TutorialRunner.PadX(Current, i);
    internal Vector2 Target => UsesPrefabMap ? prefabRunner.Target : TutorialRunner.Target(Current);

    internal void SetMaterialPalette(LinkStageMaterials materials) => stageMaterials = materials;
    internal void SelectLevel(int index)
    {
        completeLineIndex = 0;
        current = LinkLevelCatalog.Get(index);
    }
    internal void Advance() => SelectLevel(Current.NextIndex);
    internal bool IsFallen(LinkBody2D bodies) => !IsPrologue && !UsesPrefabMap && bodies.Fallen;

    internal void SyncVisualTheme(LinkStylePlate plate, bool force = false)
    {
        plate ??= StylePlate;
        if (plate != null && isActiveAndEnabled)
        {
            if (lastUniverseKind.HasValue && lastUniverseKind.Value != plate.Kind)
                LinkPrintPass.TriggerTear();
            lastUniverseKind = plate.Kind;
        }
        LinkCampaignMap activeMap = UsesPrefabMap ? Map : null;
        if (!force && lastAppliedPlate == plate && lastAppliedUsesPrefab == UsesPrefabMap && lastAppliedMap == activeMap)
            return;
        lastAppliedPlate = plate;
        lastAppliedUsesPrefab = UsesPrefabMap;
        lastAppliedMap = activeMap;
        if (UsesPrefabMap)
        {
            if (activeMap) activeMap.ApplyThemeStyle(plate, stageMaterials);
        }
        else if (tutorialRunner != null)
        {
            tutorialRunner.ApplyThemeStyle(plate);
        }
    }

    internal float SkyApproach(float playerX, bool isSplit)
    {
        if (isSplit || !Current.WideCameraApproach) return 0f;
        if (Current.AlwaysWideCamera) return 1f;
        return GateOpen ? Mathf.Min((playerX - Edge + 5f) / 5f, (ExitX - playerX) / 5f) : 0f;
    }

    internal void ResetLevel()
    {
        completeLineIndex = 0;
        LinkStylePlate plate = StylePlate;
        LinkStylePlate.SetCurrent(plate);
        TutorialRunner.Reset(Current, spring);
        SyncVisualTheme(plate, force: true);
    }

    internal void ResetAttempt(LinkBody2D bodies, LinkTethers2D tethers, float headRopeLength, float limbRopeLength, bool fresh)
    {
        completeLineIndex = 0;
        prefabRunner.EndAttempt(fresh);
        prologueParts = IsPrologue ? tethers : null;
        if (UsesPrefabMap)
        {
            prefabRunner.Reset(Current, gameObject.scene, gameObject, bodies, spring, stageMaterials);
            LinkStylePlate mapPlate = StylePlate;
            LinkStylePlate.SetCurrent(mapPlate);
            SyncVisualTheme(mapPlate, force: true);
            return;
        }
        LinkStylePlate tutorialPlate = StylePlate;
        LinkStylePlate.SetCurrent(tutorialPlate);
        TutorialRunner.Reset(Current, spring);
        SyncVisualTheme(tutorialPlate, force: true);
        if (IsPrologue)
            Prologue.Reset(tethers, headRopeLength, limbRopeLength);
    }

    internal bool Accepts(LinkPart part) =>
        UsesPrefabMap ? prefabRunner.Accepts(part) : TutorialRunner.Accepts(Current, part);

    internal bool Step(LinkBody2D bodies, LinkTethers2D tethers, bool reel = false, bool interact = false) =>
        UsesPrefabMap
            ? prefabRunner.Step(bodies, tethers, spring, reel, interact)
            : TutorialRunner.Step(Current, bodies, tethers, spring, interact);

    internal void StoreSpring(float extension)
    {
        if (!spring.Active || Waist) return;
        spring.Sample(extension, chargeExtension);
        if (!UsesPrefabMap && spring.Ready) TutorialRunner.MarkSpringReadyVisual();
    }

    internal float JumpSpeed(float standard, LinkBody2D bodies) =>
        UsesPrefabMap
            ? prefabRunner.JumpSpeed(standard, springJumpBonus, bodies, spring)
            : TutorialRunner.JumpSpeed(Current, standard, springJumpBonus, bodies, spring);

    internal void ReleaseSpring()
    {
        if (!spring.Ready) return;
        spring.Consume();
        if (UsesPrefabMap) prefabRunner.OnSpringConsumed();
    }

    private string lastHint, portalHint;

    public string Hint(bool split)
    {
        if (IsPrologue) return Prologue.CurrentLine;
        if (Complete) return ActiveCompleteMessage;
        if (UsesPrefabMap && AtExitReady) return "纸洞已撕开！按 F 穿越到下一关";
        string hint = UsesPrefabMap
            ? prefabRunner.Hint(Current, split, spring)
            : TutorialRunner.Hint(Current, split, spring);
        // Campaign and mechanism hints still refer to the original painted frame.
        if (hint != lastHint)
        {
            lastHint = hint;
            portalHint = hint?.Replace("绿门", "传送门");
        }
        return portalHint;
    }

    private void OnDestroy()
    {
        tutorialRunner?.Dispose();
        prefabRunner.EndAttempt(true);
    }
}
