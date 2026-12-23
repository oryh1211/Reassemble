using UnityEngine;
using static LinkPart;

internal static partial class LinkRouteTester
{
    private static int ringCastTick;

    private static void DriveExtra(LinkPlayer2D player, ref LinkInputFrame frame, float x)
    {
        var l = player.DemoLevel;
        var m = l.map;
        var bodies = player.Bodies;
        var tethers = player.Tethers;
        if (ticks == 12 || ticks == 13)
        {
            switch (l.Penalty)
            {
                case LinkRestriction.NoSide: player.PendingToggle = LinkForm.Vertical; break;
                case LinkRestriction.NoWaist: player.PendingToggle = LinkForm.Waist; break;
                case LinkRestriction.NoJump: player.PendingJumpA = player.PendingJumpB = true; break;
                case LinkRestriction.NoHead: player.QueuedPart = Head; break;
                case LinkRestriction.NoLeft: player.QueuedPart = LeftArm; break;
                case LinkRestriction.NoRight: player.QueuedPart = RightArm; break;
                case LinkRestriction.NoHands: player.QueuedPart = ticks == 12 ? LeftArm : RightArm; break;
                case LinkRestriction.NoFeet: player.QueuedPart = ticks == 12 ? LeftLeg : RightLeg; break;
                default: FailRoute(player, "missing restriction"); break;
            }
            player.QueuedTarget = new Vector2(3, 2);
            return;
        }
        if (ticks == 14 && (bodies.IsSplit || player.JoinedCount != 5 || bodies.Body(0).linearVelocity.y > 1))
        { FailRoute(player, "restriction bypass"); return; }

        LinkInputFrame localFrame = frame;
        LinkMapItem PartNamed(string label) => System.Array.Find(m.items, p => p.name == label);
        var body = bodies.Body(0);
        bool on = bodies.IsGrounded(0);
        float y = body.position.y;

        void Go(float target) => localFrame.Wasd = Approach(x, target);
        bool At(float target)
        {
            Go(target);
            return on && Mathf.Abs(x - target) < .17f && Mathf.Abs(body.linearVelocity.x) < .25f;
        }
        void Cast(LinkPart part, Vector2 target)
        {
            player.SelectedPart = part;
            player.QueuedPart = part;
            player.QueuedTarget = target;
            section++;
        }
        void Recall(float target)
        {
            localFrame.Reel = true;
            if (At(target) && player.JoinedCount == 5) section++;
        }
        void Legs(float dest) => localFrame.Arrows = Approach(bodies.Body(1).position.x, dest);
        void JoinAt(float dest)
        {
            if (!bodies.IsSplit) { section++; return; }
            Go(dest); Legs(dest);
            if (Mathf.Abs(x - dest) < .3f && Mathf.Abs(bodies.Body(1).position.x - dest) < .3f && on && bodies.IsGrounded(1))
                player.PendingToggle = LinkForm.Waist;
        }
        void Exit()
        {
            Go(m.exit.Pos.x);
            localFrame.Reel = true;
        }
        void Pair(float left, float right, float merge, LinkMapItem signal)
        {
            if (!bodies.IsSplit)
            {
                if (signal.active) section++;
                else player.PendingToggle = LinkForm.Vertical;
                return;
            }
            float b = bodies.Body(1).position.x + bodies.LateralOffset(1);
            Go(signal.active ? merge : left);
            localFrame.Arrows = Approach(b, signal.active ? merge : right);
            if (signal.active && Mathf.Abs(x - b) < .6f && Mathf.Abs(x - merge) < .35f) player.PendingToggle = LinkForm.Vertical;
        }
        void Hook(LinkMapItem p, float mark, LinkPart hand)
        {
            if (At(mark)) Cast(hand, p.Pos + Vector2.up * (p.kind == LinkPiece.Circle ? .55f : 2.65f));
        }
        void Swing(LinkMapItem p, int sign)
        {
            localFrame.Wasd = new LinkControl(sign, false, false);
            if (p.device.Attached && (x - p.Pos.x) * sign > 1) player.PendingJumpA = true;
            if (p.active) section++;
        }
        void Pull()
        {
            localFrame.Reel = m.anchor.device.Attached || m.anchor.active;
            if (m.anchor.active) section++;
        }

        if (routeStage == 11 && section < 5)
        {
            var head = tethers.Projectile(Head);
            switch (section)
            {
                case 0:
                    if (At(1.4f)) Cast(Head, new Vector2(3f, -2f));
                    break;
                case 1:
                    localFrame.Arrows = Approach(head.position.x, head.position.y < -1f ? 6.6f : 3.4f);
                    if (PartNamed("头部感应 A").active)
                    {
                        Go(9f);
                        player.PendingJumpA = true;
                        section++;
                    }
                    break;
                case 2:
                    Go(9f);
                    if (PartNamed("身体保险 B").active) section++;
                    else localFrame.Arrows = Approach(head.position.x, 6.6f);
                    break;
                case 3:
                    localFrame.Arrows = Approach(head.position.x, 11.45f);
                    if (PartNamed("头部升降感应").active && PartNamed("反相气闸").active && m.transport.Top > -.05f)
                    {
                        if (on && x > 9.1f && x < 9.8f) player.PendingJumpA = true;
                        if (At(11.2f)) section++;
                    }
                    else Go(9f);
                    break;
                case 4:
                    player.SelectedPart = Head;
                    localFrame.Reel = true;
                    if (player.JoinedCount == 5 && At(14.4f) && l.Checkpoint >= 1) section++;
                    break;
            }
            frame = localFrame;
            return;
        }

        switch (routeStage)
        {
            case 11:
                switch (section)
                {
                    case 5: if (At(17.35f)) { player.PendingToggle = LinkForm.Waist; section++; } break;
                    case 6: Go(19.6f); if (x > 19.25f) Legs(15.6f); if (y > 4.95f && on) section++; break;
                    case 7: Go(28); Legs(15.6f); if (PartNamed("上身保险").active) section++; break;
                    case 8: JoinAt(31); break;
                    case 9:
                        localFrame.Reel = tethers.IsOut(RightArm);
                        if (At(34.4f) && !localFrame.Reel && m.anchor.Pos.x < 39.8f)
                        {
                            ringCastTick = ticks;
                            Cast(RightArm, m.anchor.Pos + Vector2.up * .55f);
                        }
                        break;
                    case 10:
                        // Stay on the ledge until the moving ring catches the arm.
                        if (m.anchor.device.Activated) Swing(m.anchor, 1);
                        else if ((ticks - ringCastTick) * Time.fixedDeltaTime > .8f) section = 9;
                        break;
                    default: Exit(); break;
                }
                break;
            case 12:
                switch (section)
                {
                    case 0: Cast(Head, m.firstSwitch.Pos + Vector2.up * .44f); break;
                    case 1: if (l.Hit) Recall(3); break;
                    case 2: player.PendingToggle = LinkForm.Vertical; section++; break;
                    case 3:
                        if (!bodies.IsSplit) { section++; break; }
                        float b = bodies.Body(1).position.x + bodies.LateralOffset(1);
                        // GateOpen is the lower passage at 11, not the latched gate at 17.
                        var tier1Gate = System.Array.Find(m.items, p => p.kind == LinkPiece.Gate &&
                            p.name == "信号闸" && Mathf.Abs(p.Pos.x - 17f) < .02f);
                        bool through = tier1Gate.active;
                        Go(through ? 15.5f : l.GateOpen ? 13f : 5.45f);
                        localFrame.Arrows = Approach(b, through ? 15.5f : bodies.Body(1).position.y > 3.7f ? 12f : 8.25f);
                        if (through && Mathf.Abs(x - b) < .55f && x > 15f && on && bodies.IsGrounded(1))
                            player.PendingToggle = LinkForm.Vertical;
                        break;
                    case 4:
                        if (At(28.8f))
                            Cast(LeftLeg, PartNamed("配重压板").Pos + Vector2.up * .28f);
                        // The idle lift lip is .18 m above the tunnel. Step over it only if blocked.
                        else if (on && x > 27f && x < 27.4f && Mathf.Abs(body.linearVelocity.x) < .1f)
                            player.PendingJumpA = true;
                        else if (!on && x > 27f)
                            localFrame.Wasd = new LinkControl(Mathf.Clamp(28.8f - x, -.25f, .25f), false, false);
                        break;
                    case 5:
                        var lift = PartNamed("反相配重梯");
                        if (!on || !PartNamed("配重压板").active || lift.Top < 4.97f || y < 5.5f) break;
                        if (x < lift.Left || x > lift.Right) break;
                        // Hop fixes horizontal velocity at takeoff for the entire flight.
                        localFrame.Wasd = new LinkControl(Mathf.Clamp01((32f - x) / 5.15f), false, false);
                        player.PendingJumpA = true;
                        section++;
                        break;
                    case 6:
                        if (!on || y < 5.5f || !tethers.IsOut(LeftLeg) || !PartNamed("配重压板").active) break;
                        if (x < 31.2f) { localFrame.Wasd = new LinkControl(.65f, false, false); player.PendingJumpA = true; }
                        else if (x <= m.anchor.from.Right)
                            Cast(LeftArm, m.anchor.Pos + Vector2.up * 1.65f);
                        break;
                    case 7: Pull(); break;
                    case 8: Recall(41.5f); break;
                    case 9: Cast(Head, PartNamed("顶廊开关").Pos + Vector2.up * .44f); break;
                    case 10: if (PartNamed("顶廊开关").active) { Exit(); section++; } break;
                    default: Exit(); break;
                }
                break;
            case 13:
                switch (section)
                {
                    case 0: Cast(Head, m.firstSwitch.Pos + Vector2.up * .44f); break;
                    case 1: if (l.Hit) Recall(2); break;
                    case 2: Cast(LeftArm, m.pressure.Pos + Vector2.up * .12f); break;
                    case 3: if (At(11.8f) && y > 6.2f) section++; break;
                    case 4: if (At(9.3f)) section++; break;
                    case 5: Recall(9.3f); break;
                    case 6:
                        if (m.pressure.active && m.pressure.holdRemaining > 0f)
                            Hook(m.anchor, 9.3f, RightArm);
                        else FailRoute(player, "留手余电已耗尽");
                        break;
                    case 7: Swing(m.anchor, -1); break;
                    case 8: Recall(-7); if (on && x < -.8f && x > -2) player.PendingJumpA = true; break;
                    case 9: Go(-11); if (PartNamed("登舱").active) section++; break;
                    case 10:
                        var ring = PartNamed("摩天轮挂环");
                        localFrame.Reel = tethers.IsOut(RightArm);
                        if (on && !localFrame.Reel && y > 9.9f && ring.from.Top > 9.56f && Mathf.Abs(ring.from.Pos.x + 11f) < .15f)
                        {
                            ringCastTick = ticks;
                            Cast(RightArm, ring.Pos + Vector2.up * .45f);
                        }
                        break;
                    case 11:
                        var wheel = PartNamed("摩天轮挂环");
                        if (!wheel.device.Activated)
                        {
                            if ((ticks - ringCastTick) * Time.fixedDeltaTime > .8f) section = 10;
                            break;
                        }
                        localFrame.Wasd = new LinkControl(1, false, false);
                        if (wheel.device.Attached && x > wheel.Pos.x + 1f)
                            player.PendingJumpA = true;
                        if (wheel.device.Traversed) section++;
                        break;
                    case 12: Recall(-1f); break;
                    case 13: Pair(-2.5f, 2.5f, 0f, m.exit.inputs[2]); break;
                    case 14:
                        Go(18f);
                        if (x >= 3.2f) Cast(LeftArm, new Vector2(x + 6f, 13.5f));
                        break;
                    case 15:
                        Go(18f);
                        if (x >= 4f && tethers.IsOut(LeftArm)) Cast(RightArm, new Vector2(x + 6f, 13.5f));
                        break;
                    case 16:
                        Go(18f);
                        if (on && x >= 5.9f && x <= 6.3f && tethers.AttachedArms == 0)
                        {
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 17: Go(18f); if (on && x >= 15.1f && y > 11f) section++; break;
                    default: Exit(); break;
                }
                break;
            case 14:
                switch (section)
                {
                    case 0: Cast(Head, m.firstSwitch.Pos + Vector2.up * .44f); break;
                    case 1: if (l.Hit) Recall(2); break;
                    case 2: Pair(4, 7, 5.5f, m.mainGate); break;
                    case 3: if (At(16)) section++; if (on && x > 9.5f && x < 10) player.PendingJumpA = true; break;
                    case 4:
                        // Wait for the descent so the carrier stays in range during the throw.
                        if (At(14.55f) && m.anchor.Pos.y >= 11.4f) section++;
                        break;
                    case 5:
                        if (At(14.55f) && m.anchor.Pos.y > 9.8f && m.anchor.Pos.y < 10.15f)
                        {
                            Cast(LeftArm, m.anchor.Pos + Vector2.up * 2.5f);
                        }
                        break;
                    case 6:
                        if (!m.anchor.device.Attached && !m.anchor.device.Activated) Go(14.05f);
                        Pull();
                        break;
                    case 7: Recall(1); break;
                    case 8:
                        // The reusable triangle also accepts the right arm. Let it clear the shot.
                        if (At(4.95f) && m.anchor.Pos.y > 11.5f)
                            Cast(RightArm, m.returnAnchor.Pos + Vector2.up * .55f);
                        break;
                    case 9: Swing(m.returnAnchor, 1); break;
                    case 10: Recall(14.5f); break;
                    case 11: Cast(Head, PartNamed("二段弹簧").Pos + Vector2.up * .44f); break;
                    case 12: if (PartNamed("二段弹簧").active) Recall(17f); break;
                    case 13:
                        // Only the first gate checks spring readiness. Stretch fully before merging.
                        if (!bodies.IsSplit) { player.PendingToggle = LinkForm.Vertical; break; }
                        float rightX = bodies.Body(1).position.x + bodies.LateralOffset(1);
                        Go(18f);
                        localFrame.Arrows = Approach(rightX, 21f);
                        if (PartNamed("二段起跳闸").active && rightX - x >= 2.5f) section++;
                        break;
                    case 14:
                        if (!bodies.IsSplit) { section++; break; }
                        Go(19.5f);
                        float otherX = bodies.Body(1).position.x + bodies.LateralOffset(1);
                        localFrame.Arrows = Approach(otherX, 19.5f);
                        if (Mathf.Abs(x - otherX) < .6f && Mathf.Abs(x - 19.5f) < .35f)
                            player.PendingToggle = LinkForm.Vertical;
                        break;
                    case 15:
                        Go(35f);
                        if (x >= 21.5f) Cast(RightArm, new Vector2(x + 6f, 11f));
                        break;
                    case 16:
                        Go(35f);
                        if (on && x >= 23.8f && x <= 24.2f && tethers.AttachedArms == 1)
                        {
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 17: Go(35f); if (on && x >= 32.2f && y > 11f) section++; break;
                    case 18: Recall(37.45f); break;
                    case 19:
                    case 20:
                        var high = System.Array.Find(m.items, p => p.kind == LinkPiece.Triangle && p != m.anchor);
                        if (section == 19) { Hook(high, 37.45f, RightArm); break; }
                        if (!high.device.Attached && !high.device.Activated) Go(39.3f);
                        localFrame.Reel = high.device.Attached || high.active;
                        if (high.device.Traversed) section++;
                        break;
                    case 21: Recall(47f); break;
                    case 22: Pair(49f, 52f, 50.5f, m.exit.inputs[1].inputs[0]); break;
                    case 23: if (At(53f)) Cast(Head, m.exit.inputs[1].Pos + Vector2.up * .44f); break;
                    case 24: if (m.exit.inputs[1].active) { Exit(); section++; } break;
                    default: Exit(); break;
                }
                break;
            case 15:
            {
                var relay = PartNamed("空中接力锚");
                var legRing = PartNamed("下身腿环");
                var lower = bodies.Body(1);
                switch (section)
                {
                    case 0: Hook(m.anchor, 4.4f, LeftArm); break;
                    case 1: Swing(m.anchor, 1); break;
                    case 2:
                        Go(15f);
                        Cast(RightArm, relay.Pos + Vector2.up * .75f);
                        break;
                    case 3:
                        Go(15f);
                        localFrame.Reel = relay.device.Attached || (relay.active && tethers.IsOut(RightArm));
                        if (relay.active && !tethers.IsOut(RightArm))
                            Cast(RightArm, m.returnAnchor.Pos + Vector2.up * .75f);
                        break;
                    case 4: Swing(m.returnAnchor, 1); break;
                    case 5: Recall(30.5f); break;
                    case 6:
                        if (!bodies.IsSplit) { if (At(33.6f)) player.PendingToggle = LinkForm.Waist; }
                        else section++;
                        break;
                    case 7:
                        Go(33.6f);
                        Legs(38.1f);
                        if (bodies.IsGrounded(1) && Mathf.Abs(lower.position.x - 38.1f) < .17f &&
                            Mathf.Abs(lower.linearVelocity.x) < .25f)
                            Cast(LeftLeg, legRing.Pos + Vector2.up * .55f);
                        break;
                    case 8:
                        if (legRing.device.Attached || lower.position.x < 44.5f)
                            localFrame.Arrows = new LinkControl(1f, false, false);
                        else
                            Legs(46.5f);
                        if (legRing.device.Attached && lower.position.x > legRing.Pos.x + 1f)
                            player.PendingJumpB = true;
                        if (legRing.active) section++;
                        break;
                    case 9:
                        localFrame.Pointer = new Vector2(Screen.width * .5f, Screen.height * .25f);
                        localFrame.Reel = true;
                        Legs(46.5f);
                        if (player.JoinedCount == 5 && y > 8.4f && on) section++;
                        break;
                    case 10:
                        Go(24f);
                        Legs(46.5f);
                        if (PartNamed("上身保险").active) section++;
                        break;
                    case 11:
                        Go(21.5f);
                        Legs(50.7f);
                        if (lower.position.y > 9.1f && bodies.IsGrounded(1)) section++;
                        break;
                    case 12: JoinAt(21.5f); break;
                    case 13: Pair(10f, 13f, 11.5f, m.exit.inputs[0]); break;
                    default: Exit(); break;
                }
                break;
            }
            case 16:
                switch (section)
                {
                    case 0:
                        if (At(19.7f)) Cast(RightLeg, m.firstSwitch.Pos + Vector2.up * .22f);
                        if (on && ((x > 8 && x < 9) || (x > 15.5f && x < 16.5f))) player.PendingJumpA = true;
                        break;
                    case 1: if (l.Hit) Recall(25.8f); break;
                    case 2: if (y > 6.7f && on) section++; break;
                    case 3:
                        if (on && x < 21f && x > 20f) player.PendingJumpA = true;
                        if (At(12.6f)) Cast(RightLeg, PartNamed("跷跷板开关").Pos + Vector2.up * .18f);
                        break;
                    case 4:
                        if (PartNamed("跷跷板开关").active)
                        {
                            localFrame.Reel = true;
                            Go(6.6f);
                            if (player.JoinedCount == 5) section++;
                        }
                        break;
                    case 5:
                        Go(6.6f);
                        if (on && x < 11.9f && x > 11.45f)
                        {
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 6:
                        if (At(6.6f) && m.anchor.Pos.x > 3.2f && m.anchor.Pos.x < 4.5f)
                            Cast(LeftLeg, m.anchor.Pos + Vector2.up * .55f);
                        break;
                    case 7: Swing(m.anchor, -1); break;
                    case 8: Recall(-5.5f); break;
                    case 9: Go(-9); if (PartNamed("登舱").active) section++; break;
                    case 10: if (y > 14.25f && on) section++; break;
                    case 11: if (At(-5)) Cast(Head, PartNamed("寻星镜").Pos + Vector2.up * .44f); break;
                    case 12: if (PartNamed("寻星镜").active) Recall(1.6f); break;
                    case 13: Pair(3, 6, 4.5f, m.exit.inputs[1]); break;
                    default: Exit(); break;
                }
                break;
            case 17:
            {
                var westLift = PartNamed("西翼暗井");
                var lower = bodies.Body(1);
                var northLock = m.mainGate.inputs[1];
                var low = PartNamed("东下压板");
                var high = PartNamed("东中压板");
                switch (section)
                {
                    case 0:
                        Go(-6);
                        if (on && x < -.85f && x > -1.5f) player.PendingJumpA = true;
                        if (x < -5.8f && on) Cast(LeftArm, m.pressure.Pos);
                        break;
                    case 1: if (At(-13) && PartNamed("西锁").active) section++; break;
                    case 2: Recall(-14.7f); break;
                    case 3: player.PendingToggle = LinkForm.Waist; section++; break;
                    case 4: Go(-17); if (x < -16.6f) Legs(-13); if (y > 4.4f && on) section++; break;
                    case 5: Go(-25); Legs(-13); if (m.mainGate.inputs[0].active) section++; break;
                    case 6:
                        Go(-19.5f);
                        Legs(-14.7f);
                        if (westLift.Top < -.2f) section++;
                        break;
                    case 7:
                        Go(-19.5f);
                        Legs(-17f);
                        if (lower.position.y > 5.08f && bodies.IsGrounded(1)) section++;
                        break;
                    case 8: JoinAt(-19.5f); break;
                    case 9: if (At(-8f) && y > 5f) section++; break;
                    case 10: Pair(-4.55f, -1.45f, -3.1f, PartNamed("北翼同步")); break;
                    case 11: Pair(-6f, -2.9f, -4.3f, northLock.inputs[0]); break;
                    case 12:
                        // The previous left pad is latched. Cross before the lock lowers the lift.
                        if (!bodies.IsSplit && !northLock.active && !At(-.65f)) break;
                        Pair(-1f, -.4f, -.7f, northLock);
                        break;
                    case 13:
                        Go(.8f);
                        if (on && x > 0f && PartNamed("北东天桥").Top < 4.55f) section++;
                        break;
                    case 14:
                        Go(6f);
                        if (on && x > 4.35f && y > 4f) player.PendingJumpA = true;
                        if (At(6f) && y < 1f) Cast(RightArm, PartNamed("东翼延绳").Pos + Vector2.up * .15f);
                        break;
                    case 15: if (PartNamed("东翼延绳").active) Recall(14f); break;
                    case 16: Cast(LeftArm, low.Pos + Vector2.up * .22f); break;
                    case 17:
                        Go(14f);
                        if (!low.active || !tethers.IsPinned(LeftArm)) break;
                        if (Mathf.Abs(tethers.GetRopeLength(LeftArm) - 14f) > .01f)
                        {
                            FailRoute(player, "Expected 14m extension at lower plate");
                            return;
                        }
                        if (on && y > 5.14f) section++;
                        break;
                    case 18:
                        if (At(20.6f)) Cast(LeftLeg, high.Pos + Vector2.up * .12f);
                        break;
                    case 19:
                        if (low.active && high.active && tethers.IsOut(LeftArm) && tethers.IsPinned(LeftArm)
                            && tethers.IsOut(LeftLeg) && tethers.IsPinned(LeftLeg))
                            Cast(RightArm, m.anchor.Pos + Vector2.up * 2.65f);
                        break;
                    case 20: Pull(); break;
                    case 21:
                        localFrame.Reel = true;
                        Go(31f);
                        if (PartNamed("东顶锁").active) section++;
                        break;
                    case 22: Recall(28f); break;
                    case 23:
                        Go(19f);
                        if (on && x < 27.8f && x > 27f) player.PendingJumpA = true;
                        if (on && x < 22f && y > 5f) section++;
                        break;
                    case 24:
                        Go(1.2f);
                        if (on && x < 17f && x > 16f) player.PendingJumpA = true;
                        if (on && x < 3f && x > 2.4f) player.PendingJumpA = true;
                        if (PartNamed("中庭落桥板").active) section++;
                        break;
                    case 25:
                        Go(1.2f);
                        if (PartNamed("东归桥").Top < -5f && At(1.2f)) section++;
                        break;
                    default: Exit(); break;
                }
                break;
            }

            case 18:
            {
                var head = tethers.Projectile(Head);
                var lower = bodies.Body(1);
                var legRing = PartNamed("金顶腿环");
                var cloudRing = PartNamed("云端天车环");
                var timer = PartNamed("终闸开关");
                switch (section)
                {
                    // Roll into the first step before crossing the gap with the body.
                    case 0: Cast(RightArm, PartNamed("五体延绳").Pos + Vector2.up * .15f); break;
                    case 1:
                        if (PartNamed("五体延绳").active) Recall(5.35f);
                        break;
                    case 2: Cast(Head, new Vector2(6.95f, -2f)); break;
                    case 3:
                        localFrame.Arrows = Approach(head.position.x, head.position.y < -.85f ? 10.5f : 7.35f);
                        if (m.firstSwitch.active)
                        {
                            Go(11.2f);
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 4:
                        Go(11.2f);
                        localFrame.Arrows = Approach(head.position.x, 12.6f);
                        if (PartNamed("中桥板").active && PartNamed("底阶反相气闸").active) section++;
                        break;
                    case 5:
                        Go(14.5f);
                        localFrame.Arrows = Approach(head.position.x, 16.9f);
                        if (PartNamed("底阶升梯开关").active && m.transport.Top > -.05f) section++;
                        break;
                    case 6:
                        player.SelectedPart = Head;
                        localFrame.Reel = true;
                        if (At(16.9f) && player.JoinedCount == 5) section++;
                        break;
                    case 7:
                        if (At(20.5f) && l.Checkpoint >= 1)
                            Cast(RightLeg, PartNamed("脚踏开关").Pos + Vector2.up * .2f);
                        break;

                    // Pull up through the one-way corridor, then release the timed plate.
                    case 8:
                        if (PartNamed("脚踏开关").active) Recall(26.2f);
                        break;
                    case 9:
                        if (At(26.2f) && !tethers.IsOut(RightArm))
                        {
                            ringCastTick = ticks;
                            Cast(RightArm, m.anchor.Pos + Vector2.up * 2.65f);
                        }
                        else localFrame.Reel = tethers.IsOut(RightArm);
                        break;
                    case 10:
                        if (m.anchor.device.Activated) Pull();
                        else if ((ticks - ringCastTick) * Time.fixedDeltaTime > .95f) section = 9;
                        break;
                    case 11: Recall(35.2f); break;
                    case 12: Cast(RightArm, m.pressure.Pos + Vector2.up * .12f); break;
                    case 13:
                        if (m.pressure.active && PartNamed("中层回廊桥").Top > 4.95f) section++;
                        break;
                    case 14:
                        localFrame.Reel = true;
                        Go(26f);
                        if (PartNamed("中层保险").active && player.JoinedCount == 5) section++;
                        break;
                    case 15:
                        if (At(24.5f) && l.Checkpoint >= 2) Cast(Head, PartNamed("反向弹射").Pos);
                        break;
                    case 16: if (l.SpringActive) Recall(18.7f); break;
                    case 17: Pair(17.2f, 20.2f, 18.7f, m.mainGate); break;
                    case 18:
                        Go(7.5f);
                        if (on && x <= 16.5f) Cast(RightArm, new Vector2(7.5f, 6f));
                        break;
                    case 19:
                        Go(7.5f);
                        if (on && x <= 15.15f && tethers.IsOut(RightArm))
                        {
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 20:
                        Go(7.5f);
                        if (on && y > 9f && x < 8.55f) section++;
                        break;

                    // Land before reeling so each anchor records a real traversal.
                    case 21: Recall(7.8f); break;
                    case 22: Hook(m.returnAnchor, 7.8f, RightArm); break;
                    case 23: if (m.returnAnchor.device.Activated) Swing(m.returnAnchor, 1); break;
                    case 24: Recall(18.5f); break;
                    case 25:
                        if (bodies.IsSplit) section++;
                        else if (l.Checkpoint >= 3 && At(26.65f)) player.PendingToggle = LinkForm.Waist;
                        break;
                    case 26:
                        Go(26.65f);
                        Legs(31.2f);
                        if (bodies.IsGrounded(1) && Mathf.Abs(lower.position.x - 31.2f) < .17f &&
                            Mathf.Abs(lower.linearVelocity.x) < .25f)
                            Cast(LeftLeg, legRing.Pos + Vector2.up * .55f);
                        break;
                    case 27:
                        if (legRing.device.Attached || lower.position.x < 38f)
                            localFrame.Arrows = new LinkControl(1f, false, false);
                        else Legs(40.5f);
                        if (legRing.device.Attached && lower.position.x > legRing.Pos.x + 1f)
                            player.PendingJumpB = true;
                        if (legRing.device.Traversed) section++;
                        break;
                    case 28:
                        Legs(40.5f);
                        localFrame.Pointer = new Vector2(Screen.width * .5f, Screen.height * .25f);
                        localFrame.Reel = true;
                        // The upper half's pivot is at its feet in Waist form.
                        if (player.JoinedCount == 5 && on && bodies.HeadOffset().y + y > 16.5f &&
                            PartNamed("金顶升降机").Top > 15.98f) section++;
                        break;
                    case 29:
                        Legs(40.5f);
                        if (At(29.8f))
                        {
                            // Arrow keys steer the legs in Waist form. Use the high ballistic
                            // arc through the clearance point so the head drops onto the sensor.
                            Vector2 origin = body.position + tethers.LaunchOffset(Head);
                            Vector2 delta = new Vector2(33.2f, 19.8f) - origin;
                            float gravity = -Physics2D.gravity.y;
                            const float speedSquared = 11.5f * 11.5f;
                            float rise = speedSquared + Mathf.Sqrt(speedSquared * speedSquared -
                                gravity * (gravity * delta.x * delta.x + 2f * delta.y * speedSquared));
                            Cast(Head, origin + new Vector2(gravity * delta.x, rise));
                        }
                        break;
                    case 30:
                        Legs(40.5f);
                        if (head.position.x > 33.3f && head.position.y < 16.6f)
                        {
                            player.SelectedPart = Head;
                            localFrame.Pointer = new Vector2(Screen.width * .5f, Screen.height * .75f);
                            localFrame.Reel = true;
                        }
                        if (PartNamed("顶缝头感").active) section++;
                        break;
                    case 31:
                        Legs(40.5f);
                        player.SelectedPart = Head;
                        localFrame.Pointer = new Vector2(Screen.width * .5f, Screen.height * .75f);
                        localFrame.Reel = true;
                        if (tethers.HeadSeated) section++;
                        break;
                    case 32:
                        Go(36.5f);
                        Legs(40.5f);
                        if (PartNamed("上身保险").active) section++;
                        break;
                    case 33:
                        Go(38f);
                        Legs(44.8f);
                        if (lower.position.y > 16.6f && bodies.IsGrounded(1) &&
                            PartNamed("下身接驳舱").Top > 15.98f) section++;
                        break;
                    case 34: JoinAt(38f); break;

                    // The first jump consumed the charge. Stretch again before starting the clock.
                    case 35:
                        if (At(38f) && l.Checkpoint >= 4)
                            Cast(RightArm, PartNamed("穹顶弹簧").Pos + Vector2.up * .3f);
                        break;
                    case 36: if (l.SpringActive) Recall(35f); break;
                    case 37:
                        if (!bodies.IsSplit) player.PendingToggle = LinkForm.Vertical;
                        else
                        {
                            Go(33.5f);
                            float rightX = lower.position.x + bodies.LateralOffset(1);
                            localFrame.Arrows = Approach(rightX, 36.5f);
                            if (rightX - x > 2.6f && on && bodies.IsGrounded(1)) section++;
                        }
                        break;
                    case 38:
                        if (!bodies.IsSplit) section++;
                        else
                        {
                            Go(35f);
                            float rightX = lower.position.x + bodies.LateralOffset(1);
                            localFrame.Arrows = Approach(rightX, 35f);
                            if (Mathf.Abs(x - rightX) < .5f && on && bodies.IsGrounded(1))
                                player.PendingToggle = LinkForm.Vertical;
                        }
                        break;
                    case 39:
                        // Start the timer near the west turnaround so the hook meets the returning rail.
                        if (At(28.5f) && cloudRing.Pos.x < 16.75f)
                            Cast(RightArm, timer.Pos + Vector2.up * .95f);
                        break;
                    case 40:
                        if (timer.active) Recall(28.5f);
                        break;
                    case 41:
                        Go(4f);
                        if (on && x <= 26.1f)
                        {
                            player.PendingJumpA = true;
                            section++;
                        }
                        break;
                    case 42:
                        Go(4f);
                        if (y > 20.4f)
                            Cast(RightArm, cloudRing.Pos + Vector2.up * .6f);
                        break;
                    case 43: Swing(cloudRing, -1); break;
                    case 44: Recall(11.5f); break;
                    case 45:
                        if (timer.active && timer.holdRemaining > 1.1f) section = 47;
                        else if (At(12.9f) && !timer.active) Cast(RightArm, timer.Pos + Vector2.up * 1.9f);
                        break;
                    case 46: if (timer.active) Recall(12.9f); break;
                    default: Exit(); break;
                }
                break;
            }
        }
        frame = localFrame;
    }
}
