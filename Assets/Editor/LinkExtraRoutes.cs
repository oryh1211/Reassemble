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

        if (routeStage == 18 && section < 5)
        {
            switch (section)
            {
                case 0: if (At(1.4f)) Cast(Head, new Vector2(3, -2)); break;
                case 1: localFrame.Arrows = Approach(tethers.Projectile(Head).position.x, 3.4f); if (tethers.Projectile(Head).position.y < -1) section++; break;
                case 2:
                    localFrame.Arrows = Approach(tethers.Projectile(Head).position.x, 11.4f);
                    Go(9);
                    if (x < 2 && on) player.PendingJumpA = true;
                    if (m.transport.Top > -.05f) section++;
                    break;
                case 3: Recall(9); break;
                case 4: if (on && x < 9.6f) player.PendingJumpA = true; if (At(14.5f)) section++; break;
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
                        float b = bodies.Body(1).position.x + bodies.LateralOffset(1);
                        Go(l.GateOpen ? 15.5f : 5.45f);
                        localFrame.Arrows = Approach(b, l.GateOpen ? 15.5f : bodies.Body(1).position.y > 3.7f ? 12 : 8.25f);
                        if (l.GateOpen && Mathf.Abs(x - b) < .55f && x > 15) { player.PendingToggle = LinkForm.Vertical; section++; }
                        break;
                    case 4: if (At(20.45f)) { player.PendingToggle = LinkForm.Waist; section++; } break;
                    case 5: Go(22.6f); if (x > 22.3f) Legs(18.8f); if (on && y > 4.9f) section++; break;
                    case 6:
                        Go(32); Legs(18.8f); if (on && x > 27 && x < 28) player.PendingJumpA = true;
                        if (m.exit.inputs[0].active) section++; break;
                    case 7: JoinAt(34.85f); break;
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
                    case 4: Hook(m.anchor, 9.3f, RightArm); break;
                    case 5: Swing(m.anchor, -1); break;
                    case 6: Recall(-7); if (on && x < -.8f && x > -2) player.PendingJumpA = true; break;
                    case 7: Go(-11); if (PartNamed("登舱").active) section++; break;
                    case 8: if (y > 11.59f && on) section++; break;
                    case 9: if (At(-5)) section++; break;
                    case 10: Pair(-7, -1.4f, -4.2f, m.exit.inputs[1]); break;
                    default: Exit(); if (on && x > 2.2f && x < 3) player.PendingJumpA = true; break;
                }
                break;
            case 14:
                switch (section)
                {
                    case 0: Cast(Head, m.firstSwitch.Pos + Vector2.up * .44f); break;
                    case 1: if (l.Hit) Recall(2); break;
                    case 2: Pair(4, 7, 5.5f, m.mainGate); break;
                    case 3: if (At(16)) section++; if (on && x > 9.5f && x < 10) player.PendingJumpA = true; break;
                    case 4: Hook(m.anchor, 14.55f, LeftArm); break;
                    case 5: Pull(); break;
                    case 6: Recall(1); break;
                    case 7: Hook(m.returnAnchor, 4.95f, RightArm); break;
                    case 8: Swing(m.returnAnchor, 1); break;
                    case 9: Recall(19); break;
                    case 10: Hook(System.Array.Find(m.items, p => p.kind == LinkPiece.Triangle && p != m.anchor), 21.45f, RightArm); break;
                    case 11: var tx = System.Array.Find(m.items, p => p.kind == LinkPiece.Triangle && p != m.anchor); localFrame.Reel = tx.device.Attached || tx.active; if (tx.active) section++; break;
                    case 12: Recall(31); break;
                    case 13: Pair(33, 36, 34.5f, m.exit.inputs[1].inputs[0]); break;
                    case 14: if (At(37)) Cast(Head, new Vector2(40, 14.64f)); break;
                    case 15: if (m.exit.inputs[1].active) Recall(39); break;
                    default: Exit(); break;
                }
                break;
            case 15:
                switch (section)
                {
                    case 0: Hook(m.anchor, 4.4f, LeftArm); break;
                    case 1: Swing(m.anchor, 1); break;
                    case 2: Cast(RightArm, m.returnAnchor.Pos + Vector2.up * .55f); break;
                    case 3: Swing(m.returnAnchor, 1); break;
                    case 4: Recall(27.6f); break;
                    case 5: player.PendingToggle = LinkForm.Waist; section++; break;
                    case 6: Go(27.6f); Legs(30.8f); if (y > 8.4f && on) section++; break;
                    case 7: Go(18); Legs(30.8f); if (bodies.Body(1).position.y > 9.1f) section++; break;
                    case 8: JoinAt(16.8f); break;
                    case 9: Pair(10, 13, 11.5f, m.exit.inputs[0]); break;
                    default: Exit(); break;
                }
                break;
            case 16:
                switch (section)
                {
                    case 0:
                        if (At(19.7f)) Cast(RightLeg, m.firstSwitch.Pos + Vector2.up * .22f);
                        if (on && ((x > 8 && x < 9) || (x > 15.5f && x < 16.5f))) player.PendingJumpA = true; break;
                    case 1: if (l.Hit) Recall(25.8f); break;
                    case 2: if (y > 6.7f && on) section++; break;
                    case 3:
                        if (on && ((x < 21 && x > 20) || (x < 12.5f && x > 11.5f))) player.PendingJumpA = true;
                        Hook(m.anchor, 6.6f, LeftLeg); break;
                    case 4: Swing(m.anchor, -1); break;
                    case 5: Recall(-5.5f); break;
                    case 6: Go(-9); if (PartNamed("登舱").active) section++; break;
                    case 7: if (y > 14.25f && on) section++; break;
                    case 8: if (At(-5)) Cast(Head, new Vector2(-1.8f, 16.14f)); break;
                    case 9: if (PartNamed("寻星镜").active) Recall(1.6f); break;
                    case 10: Pair(3, 6, 4.5f, m.exit.inputs[1]); break;
                    default: Exit(); break;
                }
                break;
            case 17:
                switch (section)
                {
                    case 0:
                        Go(-6); if (on && x < -.85f && x > -1.5f) player.PendingJumpA = true;
                        if (x < -5.8f && on) Cast(LeftArm, m.pressure.Pos); break;
                    case 1: if (At(-13)) section++; break;
                    case 2: Recall(-14.7f); break;
                    case 3: player.PendingToggle = LinkForm.Waist; section++; break;
                    case 4: Go(-17); if (x < -16.6f) Legs(-13); if (y > 4.4f && on) section++; break;
                    case 5: Go(-25); Legs(-13); if (m.mainGate.inputs[0].active) section++; break;
                    case 6: Go(-17); Legs(-11.6f); if (x > -18.2f) section++; break;
                    case 7: Go(-13); Legs(-11.6f); if (y < 1 && on) { player.PendingJumpA = true; section++; } break;
                    case 8: JoinAt(-12.6f); break;
                    case 9: localFrame.Reel = true; if (At(-5.3f) && m.transport.Top < .15f) section++; break;
                    case 10: if (At(-3)) { if (!bodies.IsSplit) player.PendingToggle = LinkForm.Vertical; else if (y > 5.15f) section++; } break;
                    case 11: Pair(-4.55f, -1.45f, -3.1f, System.Array.Find(m.items, p => p.name == "北翼同步")); break;
                    case 12: Pair(-6, -2.9f, -4.3f, m.mainGate.inputs[1].inputs[0]); break;
                    case 13: Pair(-3.55f, -.4f, -3, m.mainGate.inputs[1]); break;
                    case 14: Go(7); if (on && x < 0 && x > -4) player.PendingJumpA = true; if (x > 4 && on) section++; break;
                    case 15: Hook(m.anchor, 9.45f, RightArm); break;
                    case 16: Pull(); break;
                    case 17: Recall(21); break;
                    default: Exit(); break;
                }
                break;
            case 18:
                switch (section)
                {
                    case 5: Cast(RightLeg, new Vector2(17.6f, 2)); break;
                    case 6: if (System.Array.Exists(m.items, p => p.kind == LinkPiece.Square && p.inputs.Length == 0 && p != m.firstSwitch && p.active)) section++; break;
                    case 7: Recall(19.45f); break;
                    case 8: Hook(m.anchor, 19.45f, RightArm); break;
                    case 9: Pull(); break;
                    case 10: Recall(30); break;
                    case 11: Cast(RightArm, new Vector2(26.7f, 4.35f)); break;
                    case 12: if (At(23)) section++; break;
                    case 13: Recall(21.6f); break;
                    case 14: Cast(Head, new Vector2(18.4f, 6.69f)); break;
                    case 15: if (l.SpringActive) Recall(15.5f); break;
                    case 16: Pair(12, 15, 13.5f, System.Array.Find(m.items, p => p.kind == LinkPiece.Gate && p.inputs.Length == 2)); break;
                    case 17: if (At(1)) section++; if (on && x < 9.5f && x > 9) player.PendingJumpA = true; break;
                    case 18: Hook(m.returnAnchor, 3.3f, RightArm); break;
                    case 19: Swing(m.returnAnchor, 1); break;
                    case 20: Recall(17.2f); break;
                    case 21: player.PendingToggle = LinkForm.Waist; section++; break;
                    case 22: Go(19.75f); if (x > 19.4f) Legs(15.2f); if (y > 13.7f && on) section++; break;
                    case 23: Go(28); Legs(15.2f); if (PartNamed("上身保险").active) section++; break;
                    case 24: Go(24); Legs(17.5f); if (System.Array.Find(m.items, p => p.kind == LinkPiece.Circle && p != m.returnAnchor).from.Top < 7.72f) section++; break;
                    case 25: Go(24); Legs(19.75f); if (bodies.Body(1).position.y > 14.35f) section++; break;
                    case 26: JoinAt(24); break;
                    case 27: Hook(System.Array.Find(m.items, p => p.kind == LinkPiece.Circle && p != m.returnAnchor), 19.62f, RightArm); break;
                    case 28: Swing(System.Array.Find(m.items, p => p.kind == LinkPiece.Circle && p != m.returnAnchor), -1); break;
                    default: Exit(); break;
                }
                break;
        }
        frame = localFrame;
    }
}
