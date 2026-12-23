using UnityEngine;
using UnityEditor;

// Drives the regular FixedUpdate path externally via LinkPlayer2D internal test hooks.
// No warps, collider changes or switch overrides.
internal static partial class LinkRouteTester
{
    private static bool jumped, launched;
    private static int introTicks;
    private static int routeStage, ticks, section;
    private static bool castAnchor, castHead, climbed;

    private static void Attach(LinkPlayer2D player)
    {
        player.BeginRouteTesting(6f);
        player.EditorRouteDriver = DriveRoute;
        player.EditorRouteFail = reason => FailRoute(player, reason);
    }

    [MenuItem("Tools/Link/Check Prologue", true)]
    private static bool CanCheckIntro() => Application.isPlaying;

    [MenuItem("Tools/Link/Check Prologue")]
    private static void CheckIntro()
    {
        var player = Object.FindFirstObjectByType<LinkPlayer2D>();
        if (!player || !player.DemoLevel) { Debug.LogError("Open LinkPlayground first"); return; }
        player.Flow.ChangePage(LinkPage.Title);
        player.Flow.ConfirmMenu();
        introTicks = 0;
        Attach(player);
    }

    private static void DriveIntro(LinkPlayer2D player)
    {
        var level = player.DemoLevel;
        var frame = player.CurrentInput;
        if (++introTicks > 600) { FailRoute(player, "prologue timed out, joined=" + player.JoinedCount); return; }
        if (introTicks == 1 && player.JoinedCount != 0) { FailRoute(player, "expected five detached parts"); return; }
        if (!level.Prologue.IsAssembling && introTicks % 25 == 0)
        {
            if (level.Prologue.HasAssembled && player.JoinedCount != 5) { FailRoute(player, "missing part"); return; }
            player.AdvancePrologueLine();
            if (!level.IsPrologue && player.JoinedCount == 5)
            {
                player.StopRouteTesting();
                Debug.Log("LINK PROLOGUE PASS 5/5 -> 1");
            }
            return;
        }
        if (level.Prologue.IsAssembling)
        {
            player.AdvancePrologueLine();
            if (!level.Prologue.IsAssembling) { FailRoute(player, "assembly bypass"); return; }
            frame.Reel = introTicks > 95;
            player.CurrentInput = frame;
        }
    }

    [MenuItem("Tools/Link/Run Eight Stages", true)]
    private static bool CanCheck() => Application.isPlaying;

    [MenuItem("Tools/Link/Run Eight Stages")]
    private static void StartCheck()
    {
        var player = Object.FindFirstObjectByType<LinkPlayer2D>();
        if (!player || !player.DemoLevel) { Debug.LogError("Open LinkPlayground first"); return; }
        player.EnterLevel(LinkLevelCatalog.FirstTutorialIndex);
        player.ClearActions();
        routeStage = -1;
        Attach(player);
        Debug.Log("LINK | Running stages 1-8");
    }

    [MenuItem("Tools/Link/Run Campaign", true)]
    private static bool CanRunCampaign() => Application.isPlaying;

    [MenuItem("Tools/Link/Run Campaign")]
    private static void RunCampaign()
    {
        var player = Object.FindFirstObjectByType<LinkPlayer2D>();
        if (!player || !player.DemoLevel) { Debug.LogError("Open LinkPlayground first"); return; }
        player.EnterLevel(LinkLevelCatalog.FirstCampaignIndex);
        routeStage = -1;
        Attach(player);
    }

    private static void FailRoute(LinkPlayer2D player, string reason)
    {
        player.StopRouteTesting();
        var level = player.DemoLevel;
        Debug.LogError($"LINK FAIL stage {routeStage} tick {ticks} at {player.Bodies.Body(0).position}: {reason} phase={section}/{level.Checkpoint} gate={level.GateOpen} cast={castAnchor} anchor={level.Anchor?.Activated} crossed={level.Anchor?.Traversed}");
    }

    private static LinkControl Approach(float x, float target) =>
        new LinkControl(Mathf.Abs(target - x) < 0.14f ? 0f : Mathf.Sign(target - x), false, false);

    private static void DriveRoute(LinkPlayer2D player)
    {
        var level = player.DemoLevel;
        if (level.IsPrologue) { DriveIntro(player); return; }
        var bodies = player.Bodies;
        var tethers = player.Tethers;

        bool cancel = player.PendingReset;
        player.ClearActions();
        var frame = new LinkInputFrame { Selection = -1 };
        if (cancel)
        {
            player.StopRouteTesting();
            player.PendingReset = true;
            player.CurrentInput = frame;
            return;
        }

        if (level.CurrentIndex != routeStage)
        {
            routeStage = level.CurrentIndex;
            if (level.SpringActive) { FailRoute(player, "spring active before switch"); return; }
            ticks = 0; section = 0;
            jumped = launched = castAnchor = castHead = climbed = false;
            for (int i = 0; routeStage <= 10 && i < 5; i++)
            {
                var p = (LinkPart)i;
                if (LinkInput2D.Cycle(LinkInput2D.Cycle(p, 1), -1) != p ||
                    level.Accepts(p) != (routeStage != 8 || p is LinkPart.LeftArm or LinkPart.RightArm))
                { FailRoute(player, "selection or target filter"); return; }
            }
        }
        if (level.Complete)
        {
            if ((routeStage == 6 && !level.ActiveExtension.Extended) ||
                (routeStage >= 7 && routeStage <= 10 && !level.Anchor.Traversed) || (routeStage == 10 && !level.map.returnAnchor.active))
            { FailRoute(player, "mechanism bypassed"); return; }
            if (level.UsesPrefabMap)
            {
                foreach (var p in level.map.items)
                    if ((p.kind == LinkPiece.Circle || p.kind == LinkPiece.Triangle) && !p.device.Traversed)
                    { FailRoute(player, "missed " + p.name); return; }
                if (routeStage == 18) { player.StopRouteTesting(); Debug.Log("LINK CAMPAIGN PASS 10/10"); }
                else if (level.ReadyForNext) Debug.Log($"LINK CAMPAIGN PASS {routeStage - 8}/10");
            }
            else if (routeStage == 8) { player.StopRouteTesting(); Debug.Log("LINK PASS 8/8"); }
            else if (level.ReadyForNext) Debug.Log($"LINK PASS {routeStage}/8");
            player.CurrentInput = frame;
            return;
        }
        if (++ticks * Time.fixedDeltaTime > (routeStage is 9 or 10 or 11 ? 55f : level.UsesPrefabMap ? 47f : 30f)) { FailRoute(player, level.Hint(bodies.IsSplit)); return; }
        if (ticks < 12) { player.CurrentInput = frame; return; }
        float a = bodies.Body(0).position.x + bodies.LateralOffset(0);
        if (routeStage >= 11) { DriveExtra(player, ref frame, a); player.CurrentInput = frame; return; }
        bool secondCampaign = routeStage == 10;
        if (secondCampaign && ticks == 12) { player.PendingToggle = LinkForm.Waist; player.CurrentInput = frame; return; }
        if (secondCampaign && ticks == 13 && bodies.IsSplit) { FailRoute(player, "waist lock"); return; }
        if (level.UsesPrefabMap && (section > 0 || (secondCampaign ? level.GateOpen && !bodies.IsSplit : a > level.Edge + level.Gap && bodies.IsGrounded(0))))
        {
            DriveTower(player, ref frame, a);
            player.CurrentInput = frame;
            return;
        }
        if (routeStage == 7 || routeStage == 8)
        {
            var device = level.Anchor;
            bool swing = device.Kind == LinkMechanismKind.Swing;
            if (device.Attached)
            {
                if (swing)
                {
                    frame.Wasd = new LinkControl(1, false, false);
                    if (a > device.Target.x + 1f) player.PendingJumpA = true;
                }
                else frame.Reel = true;
                player.CurrentInput = frame;
                return;
            }
            if (!castAnchor)
            {
                float mark = device.Edge - (swing ? 1.6f : .55f);
                if (level.UsesPrefabMap && tethers.AttachedArms < 2) frame.Reel = true;
                frame.Wasd = Approach(a, mark);
                if (tethers.AttachedArms == 2 && Mathf.Abs(a - mark) < 0.16f && Mathf.Abs(bodies.Body(0).linearVelocity.x) < .2f)
                {
                    player.SelectedPart = LinkPart.RightArm;
                    player.QueuedPart = player.SelectedPart;
                    player.QueuedTarget = device.Target + Vector2.up * (swing ? .55f : secondCampaign ? 2.65f : 1.08f);
                    castAnchor = true;
                }
                player.CurrentInput = frame;
                return;
            }
            if (device.Activated)
            {
                frame.Wasd = Approach(a, level.ExitX);
                if (device.Traversed) frame.Reel = true;
            }
            player.CurrentInput = frame;
            return;
        }
        if (!level.Hit)
        {
            if (ticks == (secondCampaign ? 14 : 12))
            {
                player.SelectedPart = routeStage == 9 ? LinkPart.Head : routeStage == 10 ? LinkPart.RightLeg : routeStage == 1 || routeStage == 5 || routeStage == 6 ? LinkPart.Head : routeStage != 3 ? LinkPart.RightArm : LinkPart.RightLeg;
                player.QueuedPart = player.SelectedPart;
                player.QueuedTarget = level.Target + Vector2.up * (player.SelectedPart == LinkPart.Head ? 0.44f : 0.24f);
            }
            player.CurrentInput = frame;
            return;
        }
        if (!level.GateOpen && level.SpringActive != (routeStage == 4 || routeStage == 5 || routeStage == 9))
        { FailRoute(player, "unexpected spring activation"); return; }
        if (castHead && !level.ActiveExtension.Extended) { player.CurrentInput = frame; return; }
        if (!launched && (!tethers.HeadSeated || tethers.AttachedArms < 2 || tethers.AttachedLegs < 2))
        { frame.Reel = true; player.CurrentInput = frame; return; }

        if (secondCampaign && !level.ActiveExtension.Extended)
        {
            frame.Wasd = Approach(a, 3f);
            if (!castHead && Mathf.Abs(a - 3) < .16f && Mathf.Abs(bodies.Body(0).linearVelocity.x) < .2f)
            {
                player.SelectedPart = LinkPart.Head;
                player.QueuedPart = LinkPart.Head;
                player.QueuedTarget = level.Extension.Target + Vector2.up * .44f;
                castHead = true;
            }
            player.CurrentInput = frame;
            return;
        }

        if (!level.GateOpen || bodies.IsSplit)
        {
            if (!bodies.IsSplit) { player.PendingToggle = level.Required; player.CurrentInput = frame; return; }
            float b = bodies.Body(1).position.x + bodies.LateralOffset(1);
            bool merging = level.GateOpen || bodies.Form != level.Required;
            float meet = bodies.Form == LinkForm.Waist ? 9f : secondCampaign ? 11f : routeStage == 5 || routeStage == 9 ? 13f : routeStage == 6 ? 8f : 7f;
            if (merging && Mathf.Abs(a - b) < 0.6f && Mathf.Abs(a - meet) < 0.35f)
            { player.PendingToggle = bodies.Form; player.CurrentInput = frame; return; }
            frame.Wasd = Approach(a, merging ? meet : level.PadX(0));
            frame.Arrows = Approach(b, merging ? meet : level.PadX(1));
            player.CurrentInput = frame;
            return;
        }

        if (routeStage == 9 && !climbed && a >= level.map.runway.Left - 2.25f && bodies.IsGrounded(0))
        {
            player.PendingJumpA = true;
            climbed = true;
        }
        if ((level.Sprint || routeStage == 9) && !launched && a >= level.Edge - 2.5f)
        {
            player.SelectedPart = LinkPart.RightArm;
            player.QueuedPart = LinkPart.RightArm;
            player.QueuedTarget = new Vector2(a + 6, 2.25f + level.RunwayY);
            launched = true;
        }
        if (!jumped && a >= level.Edge - 0.5f && bodies.IsGrounded(0))
            player.PendingJumpA = jumped = true;
        if (launched && a > level.Edge + level.Gap && bodies.IsGrounded(0)) frame.Reel = true;
        frame.Wasd = Approach(a, level.UsesPrefabMap ? level.map.transport.Pos.x : level.ExitX);
        player.CurrentInput = frame;
    }

    private static void DriveTower(LinkPlayer2D player, ref LinkInputFrame frame, float x)
    {
        var level = player.DemoLevel;
        var m = level.map;
        var bodies = player.Bodies;
        var tethers = player.Tethers;
        var body = bodies.Body(0);
        float y = body.position.y;
        bool on = bodies.IsGrounded(0);
        LinkInputFrame localFrame = frame;

        void Walk(float dest) => localFrame.Wasd = Approach(x, dest);
        bool Stop(float dest)
        {
            Walk(dest);
            return Mathf.Abs(x - dest) < .17f && Mathf.Abs(body.linearVelocity.x) < .24f && on;
        }
        LinkMapItem PartNamed(string label) => System.Array.Find(m.items, p => p.name == label);
        void Toss(LinkPart part, Vector2 aim, int? next = null)
        {
            player.SelectedPart = part;
            player.QueuedPart = part;
            player.QueuedTarget = aim;
            section = next ?? (section + 1);
        }

        if (routeStage == 9)
        {
            switch (section)
            {
                case 0:
                    localFrame.Reel = tethers.AttachedArms < 2;
                    if (Stop(m.transport.Pos.x) && !localFrame.Reel) Toss(LinkPart.LeftArm, m.pressure.Pos + Vector2.up * .1f);
                    break;
                case 1:
                    if (y >= 6 && on) section++;
                    break;
                case 2:
                    Walk(51.8f);
                    if (x > 45.55f) localFrame.Reel = true;
                    if (x > 46.45f && on && y < 6.5f) player.PendingJumpA = true;
                    if (x > 51 && y > 7.6f && on) section++;
                    break;
                case 3:
                    Walk(41.6f);
                    if (x < 49.5f && on && y < 8) player.PendingJumpA = true;
                    if (y > 9 && on) section++;
                    break;
                case 4:
                    if (Stop(41.6f)) Toss(LinkPart.LeftArm, m.anchor.Pos + Vector2.up * .55f);
                    break;
                case 5:
                    Walk(31);
                    if (m.anchor.device.Attached && x < m.anchor.Pos.x - 1) player.PendingJumpA = true;
                    if (m.anchor.active) section++;
                    break;
                case 6:
                    localFrame.Reel = x >= 20.6f || x < 9.5f;
                    if (Stop(-1) && y < 6.2f && player.JoinedCount == 5) section++;
                    if (on && x < 20.6f && x > 18.2f && !tethers.IsOut(LinkPart.LeftArm))
                        Toss(LinkPart.LeftArm, body.position + new Vector2(-6f, 4f), 6);
                    if (on && ((x < 27.45f && x > 25f) ||
                        (x < 18.2f && x > 17.5f && tethers.IsOut(LinkPart.LeftArm)) ||
                        (x < 5.1f && x > 4.4f))) player.PendingJumpA = true;
                    break;
                case 7: if (Stop(-2.45f)) Toss(LinkPart.LeftArm, m.returnAnchor.Pos + Vector2.up * 2.65f); break;
                case 8: localFrame.Reel = m.returnAnchor.device.Attached || m.returnAnchor.active; if (m.returnAnchor.active) section++; break;
                case 9: localFrame.Reel = player.JoinedCount < 5; if (Stop(-15) && player.JoinedCount == 5) Toss(LinkPart.Head, new Vector2(-18, 11.84f)); break;
                case 10:
                    if (m.exit.Powered)
                    {
                        player.SelectedPart = LinkPart.Head;
                        localFrame.Reel = true;
                        Walk(m.exit.Pos.x);
                    }
                    break;
            }
        }
        else
        {
            switch (section)
            {
                case 0:
                    if (Stop(21.45f)) Toss(LinkPart.RightArm, m.anchor.Pos + Vector2.up * 2.65f);
                    break;
                case 1:
                    localFrame.Reel = m.anchor.device.Attached || m.anchor.active;
                    if (m.anchor.active) section++;
                    break;
                case 2:
                    localFrame.Reel = true;
                    Walk(40.65f);
                    if (on && ((x > 32.25f && y < 5.2f) || (x > 36.5f && y < 7))) player.PendingJumpA = true;
                    if (x > 40 && on && y > 8) section++;
                    break;
                case 3:
                    Walk(32);
                    if (x < 39.25f && on && y < 9) player.PendingJumpA = true;
                    if (x < 34 && y > 9.8f && on) section++;
                    break;
                case 4:
                    if (!Stop(31.3f)) break;
                    var power = PartNamed("摆渡电源");
                    if (!power.active)
                    {
                        if (m.transport.Pos.x > 27.8f && !tethers.IsOut(LinkPart.LeftArm))
                            Toss(LinkPart.LeftArm, power.Pos + Vector2.up * .3f, 4);
                        else if (m.transport.Pos.x < 26f) localFrame.Reel = true;
                        break;
                    }
                    localFrame.Reel = player.JoinedCount < 5;
                    if (!localFrame.Reel && m.transport.Pos.x > 27.8f) section++;
                    break;
                case 5:
                    Walk(m.transport.Pos.x - .35f);
                    if (x < 24 && on) Toss(LinkPart.LeftArm, m.returnAnchor.Pos + Vector2.up * 3.65f);
                    break;
                case 6:
                    localFrame.Reel = m.returnAnchor.device.Attached || m.returnAnchor.active;
                    if (m.returnAnchor.active) { section++; }
                    break;
                case 7:
                    localFrame.Reel = true;
                    if (Stop(11.5f) && PartNamed("Skybridge").Top < 13.55f && player.JoinedCount == 5)
                        section = 70;
                    break;
                case 70:
                    if (Stop(28f)) Toss(LinkPart.LeftLeg, new Vector2(28.90f, 13.75f));
                    break;
                case 71:
                    if (PartNamed("左腿压板").active)
                        Toss(LinkPart.RightLeg, new Vector2(29.95f, 13.75f));
                    break;
                case 72:
                    if (PartNamed("左腿压板").active && PartNamed("右腿压板").active && tethers.AttachedLegs == 0)
                        section++;
                    break;
                case 73:
                    if (Stop(35.5f) && PartNamed("越梁保险").active) section++;
                    break;
                case 74:
                    localFrame.Reel = true;
                    if (player.JoinedCount == 5) section = 8;
                    break;
                case 8:
                    localFrame.Reel = player.JoinedCount < 5;
                    if (Stop(42) && player.JoinedCount == 5) Toss(LinkPart.LeftArm, new Vector2(37, 13.84f));
                    break;
                case 9: if (y > 19.65f && on) section++; break;
                case 10: if (Stop(46.5f)) section++; break;
                case 11: localFrame.Reel = player.JoinedCount < 5; if (Stop(50.4f) && player.JoinedCount == 5) Toss(LinkPart.RightArm, new Vector2(53.65f, 24.2f)); break;
                case 12:
                    var ring = m.exit.inputs[2];
                    Walk(60); if (ring.device.Attached && x > 54.65f) player.PendingJumpA = true;
                    if (ring.active) section++; break;
                case 13: Walk(m.exit.Pos.x); localFrame.Reel = true; break;
            }
        }
        frame = localFrame;
    }
}
