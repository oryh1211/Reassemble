using UnityEngine;
using UnityEngine.SceneManagement;

// Runs Campaign and Workshop prefab maps independently from tutorial scene objects.
internal sealed class LinkPrefabMapRunner
{
    private readonly LinkCampaignHints hints = new LinkCampaignHints();
    private LinkCampaignMap map;
    private float savedNotice;
    private float controlUntil;
    private string controlText;
    private bool sawHead;
    private bool tunnelDone;
    private bool airborne, missing;
    private bool headSeated = true;
    private int attachedArms = 2, attachedLegs = 2;
    private Vector2 primaryPos, secondaryPos;
    private LinkMechanisms2D releasedAnchor;

    internal LinkCampaignMap Map => map;
    internal LinkMechanisms2D CurrentAnchor { get; private set; }
    internal LinkMechanisms2D Extension { get; private set; }
    internal LinkMechanisms2D Crossing => map ? map.anchor?.device : null;
    internal LinkMechanisms2D Anchor => CurrentAnchor ?? Crossing;

    internal bool Hit { get; private set; }
    internal bool AtExitReady { get; private set; }
    internal bool ExitReadyForPortal => GateOpen && !missing && CurrentForm == LinkForm.Whole &&
        map && map.exit && map.exit.Powered;
    internal Vector2 ExitPos => map && map.exit ? map.exit.Pos : Vector2.zero;
    internal bool Complete { get; private set; }
    internal float CompletedAt { get; private set; }
    internal LinkForm CurrentForm { get; private set; }
    internal bool GateOpen => !map || !map.mainGate || map.mainGate.active;
    internal int Checkpoint => map && map.flag ? map.flag.order : 0;
    internal bool RespawnNotice => Time.time < savedNotice;
    internal bool HeadRoute => map && map.rollHead;
    internal bool HasWaistRelay => map && map.waistRelay;
    internal bool Waist => HasWaistRelay && !tunnelDone;
    internal LinkForm Required => Waist ? LinkForm.Waist : LinkForm.Vertical;
    internal LinkRestriction Penalty => map ? map.restriction : LinkRestriction.None;
    internal bool CanReelThroughWalls => map && map.anchor && map.anchor.active;
    internal float RunwayY => map && map.runway ? map.runway.Top : 0f;
    internal float Edge => map && map.runway ? map.runway.Right : 0f;
    internal float Gap => map && map.island ? map.island.Left - Edge : 0f;
    internal float ExitX => map && map.exit ? map.exit.Pos.x : 0f;
    internal Vector2 Target => map && map.firstSwitch ? map.firstSwitch.Pos : Vector2.zero;

    internal float PadX(int i) => map ? map.Pad(Required, i).Pos.x : 0f;
    internal bool Accepts(LinkPart part) => map && map.firstSwitch && map.firstSwitch.Accept(part);

    internal void EndAttempt(bool fresh)
    {
        if (!map) return;
        map.Release();
        if (!fresh) return;
        map.gameObject.SetActive(false);
        Object.Destroy(map.gameObject);
        map = null;
    }

    internal void Reset(LinkLevelSpec spec, Scene targetScene, GameObject tutorialRoot,
        LinkBody2D bodies, LinkSpringBonus2D spring, LinkStageMaterials materials)
    {
        if (!map)
        {
            LinkCampaignMap asset = spec.LoadPrefab();
            map = Object.Instantiate(asset);
            SceneManager.MoveGameObjectToScene(map.gameObject, targetScene);
            map.Init();
        }
        hints.Bind(map, spec);
        tutorialRoot.SetActive(false);
        Extension = null;
        CurrentAnchor = null;
        releasedAnchor = null;
        spring.Reset();
        tunnelDone = map.relayDone;
        AtExitReady = Complete = missing = airborne = false;
        headSeated = true;
        attachedArms = attachedLegs = 2;
        CurrentForm = LinkForm.Whole;
        savedNotice = controlUntil = 0f;

        foreach (var p in map.items)
        {
            p.Restore();
            switch (p.kind)
            {
                case LinkPiece.Hexagon:
                case LinkPiece.Circle:
                case LinkPiece.Triangle:
                    p.device ??= new LinkMechanisms2D();
                    p.device.Bind(p);
                    if (p.kind == LinkPiece.Hexagon && (Extension == null || p.active)) Extension = p.device;
                    break;
                case LinkPiece.Diamond:
                    if (p.active) spring.Activate();
                    break;
                case LinkPiece.Floor:
                case LinkPiece.MovingPlatform:
                case LinkPiece.Gate:
                case LinkPiece.Hazard:
                    materials?.ApplyToMapItem(p);
                    break;
                case LinkPiece.Exit:
                    if (p.face) p.face.enabled = false;
                    foreach (var part in p.GetComponentsInChildren<SpriteRenderer>(true))
                        if (part.name == "Frame") part.enabled = false;
                    break;
                case LinkPiece.SpawnPoint:
                    p.face.enabled = false;
                    break;
            }
        }

        map.RebuildSavedPlatforms();
        SyncFollowers();
        map.UpdateDeployableLandings();
        if (map.charged || map.used) spring.Sample(1f, 1f);
        if (map.used)
        {
            spring.Consume();
            OnSpringConsumed();
        }
        Hit = map.firstSwitch.active;
        Vector2 startPos = (map.flag ? map.flag : map.spawn).Pos + Vector2.up * LinkBody2D.LegHeight;
        bodies.Body(0).position = startPos;
        primaryPos = secondaryPos = startPos;
        Physics2D.SyncTransforms();
    }

    private bool SyncFollowers()
    {
        bool moved = false;
        foreach (var p in map.items)
        {
            if (!p.followPlatform) continue;
            p.SyncFollowPlatform();
            moved = true;
        }
        return moved;
    }

    internal void OnSpringConsumed()
    {
        foreach (var p in map.items)
            if (p.kind == LinkPiece.Diamond && p.reusable && p.active)
                p.rearmPending = true;
    }

    internal static void StepSwitch(LinkMapItem p, LinkTethers2D tethers, LinkSpringBonus2D spring)
    {
        bool timed = p.kind == LinkPiece.Square && p.holdSeconds > 0f;
        if (p.active && timed)
        {
            p.holdRemaining = Mathf.Max(0f, p.holdRemaining - Time.fixedDeltaTime);
            if (p.holdRemaining <= 0f)
            {
                p.Signal(false);
                p.waitingRelease = true;
            }
        }
        if (!p.rearmPending && !p.waitingRelease && (p.active || !p.Powered)) return;
        for (int i = 0; i < LinkTethers2D.Count; i++)
        {
            var part = (LinkPart)i;
            if (!tethers.IsOut(part) || !p.Accept(part) || !p.Over(tethers.ProjectileCollider(part))) continue;
            if (p.waitingRelease || p.rearmPending) return;
            p.Signal(true);
            if (timed) p.holdRemaining = p.holdSeconds;
            if (p.kind == LinkPiece.Diamond) spring.Activate(allowReuse: true);
            return;
        }
        if (p.rearmPending) p.Signal(false);
        p.waitingRelease = p.rearmPending = false;
    }

    internal bool Step(LinkBody2D bodies, LinkTethers2D tethers, LinkSpringBonus2D spring, bool reel, bool interact = false)
    {
        AtExitReady = false;
        if (HeadRoute && !tethers.HeadSeated && !sawHead)
        {
            sawHead = true;
            controlText = "A / D  身体     ← / →  头部";
            controlUntil = Time.time + 3f;
        }

        Vector2 pos = bodies.Body(0).position;
        if (pos.y < map.fallY || (bodies.IsSplit && bodies.Body(1).position.y < map.fallY))
            return true;

        CurrentForm = bodies.Form;
        primaryPos = pos;
        secondaryPos = bodies.IsSplit ? bodies.Body(1).position : pos;
        airborne = !bodies.IsGrounded(0);
        headSeated = tethers.HeadSeated;
        attachedArms = tethers.AttachedArms;
        attachedLegs = tethers.AttachedLegs;
        missing = !headSeated || attachedArms < 2 || attachedLegs < 2;
        if (CurrentAnchor != null && !CurrentAnchor.Attached)
        {
            if (CurrentAnchor.IsReleased && !CurrentAnchor.Traversed)
                releasedAnchor = CurrentAnchor;
            CurrentAnchor = null;
        }
        if (releasedAnchor != null && (!releasedAnchor.IsReleased || releasedAnchor.Traversed))
            releasedAnchor = null;

        // Pass 1: sensors, switches, anchors, pressure plates, split pads.
        foreach (var p in map.items)
        {
            switch (p.kind)
            {
                case LinkPiece.Hazard:
                    if (p.Touch(bodies)) return true;
                    break;
                case LinkPiece.Square:
                case LinkPiece.Diamond:
                    StepSwitch(p, tethers, spring);
                    break;
                case LinkPiece.Hexagon:
                case LinkPiece.Circle:
                case LinkPiece.Triangle:
                    if (CurrentAnchor != null && CurrentAnchor != p.device) break;
                    p.device.Detect(bodies, tethers);
                    if (p.device.Attached) CurrentAnchor = p.device;
                    if (p.device.Extended) Extension = p.device;
                    p.active = p.device.Extended || p.device.Traversed;
                    break;
                case LinkPiece.PressurePlate:
                    if (p.Powered) p.StepPressurePlate(bodies, tethers, reel);
                    else
                    {
                        p.Release();
                        if (!p.latch) p.Signal(p.Hold(false));
                    }
                    break;
                case LinkPiece.SplitPad:
                    p.Signal((p.active && p.latch) || p.Hold(p.Powered && bodies.Form == p.form && bodies.IsGrounded(p.owner) && p.Over(bodies.Collider(p.owner))));
                    break;
            }
        }

        Hit = map.firstSwitch.active;
        if (Waist && Hit && map.Pad(LinkForm.Waist, 0)?.active == true && map.Pad(LinkForm.Waist, 1)?.active == true)
            tunnelDone = true;

        // Pass 2: deployable landings, relay split pads, moving platforms, gates.
        bool mainGateCondition = !Waist && (!spring.Active || spring.Ready);
        foreach (var p in map.items)
        {
            if (p.deployFrom) p.UpdateLanding();
            if (p.kind == LinkPiece.SplitPad && HasWaistRelay) p.gameObject.SetActive(p.form == Required);
            if (p.kind == LinkPiece.MovingPlatform) p.StepMovingPlatform(bodies);
        }
        if (SyncFollowers()) Physics2D.SyncTransforms();
        foreach (var p in map.items)
        {
            if (p.holdSeconds > 0f) p.UpdateCountdown();
            if (p.kind == LinkPiece.Gate)
                p.StepGate(bodies, tethers, allowOpen: p != map.mainGate || mainGateCondition);
        }

        // Pass 3: checkpoints & exit (grounded, whole, not attached to anchor).
        if (bodies.IsSplit || airborne || (CurrentAnchor != null && CurrentAnchor.Attached))
            return false;

        foreach (var p in map.items)
        {
            if (p.kind != LinkPiece.Checkpoint || !p.Powered || !p.Touch(bodies)) continue;
            if (map.flag && p.order < map.flag.order) continue;
            if (map.flag == p)
            {
                if (!missing) map.Save(p, spring, tunnelDone);
                continue;
            }
            if (missing) continue;
            map.Save(p, spring, tunnelDone);
            savedNotice = Time.time + 1.25f;
        }

        AtExitReady = ExitReadyForPortal && map.exit.Touch(bodies);
        if (AtExitReady && interact)
        {
            Complete = true;
            CompletedAt = Time.time;
            bodies.Body(0).linearVelocity = Vector2.zero;
        }
        return false;
    }

    internal float JumpSpeed(float standard, float bonus, LinkBody2D bodies, LinkSpringBonus2D spring)
    {
        if (!map || !spring.Ready || bodies.IsSplit) return standard;
        float x = bodies.Body(0).position.x;
        float feetY = bodies.Collider(0).bounds.min.y;
        foreach (var pad in map.items)
        {
            if (pad.kind == LinkPiece.Takeoff && Mathf.Abs(x - pad.Pos.x) < 1f &&
                Mathf.Abs(feetY - pad.Pos.y) < 0.4f)
                return spring.Speed(standard, bonus, true);
        }
        return standard;
    }

    internal string Hint(LinkLevelSpec spec, bool split, LinkSpringBonus2D spring)
    {
        if (Complete) return spec.CompleteMessage;
        if (RespawnNotice) return "已存档";
        if (LinkHintSettings.Enabled)
        {
            var state = new LinkMapHintState(
                CurrentForm,
                split,
                airborne,
                missing,
                headSeated,
                attachedArms,
                attachedLegs,
                tunnelDone,
                Checkpoint,
                GateOpen,
                primaryPos,
                secondaryPos,
                spring,
                CurrentAnchor,
                releasedAnchor);
            string guided = hints.Evaluate(in state);
            if (!string.IsNullOrEmpty(guided)) return guided;
        }
        if (Time.time < controlUntil) return controlText;
        return "";
    }
}
