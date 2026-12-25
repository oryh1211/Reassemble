using UnityEngine;

// Handles Circle (swing) and Triangle (pull) anchor interactions via LinkTethers2D's pin API.
internal sealed class LinkAnchorMechanism2D
{
    private static Color IdleColor => (LinkStylePlate.Current ?? LinkStylePlate.Print).MechanismReady;
    private static Color ActiveColor => (LinkStylePlate.Current ?? LinkStylePlate.Print).MechanismLive;

    internal LinkMechanismKind Kind { get; private set; }
    internal bool Activated { get; private set; }
    internal bool Attached => pinnedPart.HasValue;
    internal bool Traversed { get; private set; }
    internal bool IsReleased => released;
    internal bool LandingReady => Traversed || (Kind == LinkMechanismKind.Swing && released);

    private LinkTethers2D boundTethers;
    private LinkPart? pinnedPart;
    private LinkPart lastPinnedPart;
    private SpriteRenderer face;
    private bool released, swinging, pulling, waitForReturn;
    private bool leftward;

    internal void Reset(LinkMechanismKind kind, SpriteRenderer renderer, bool saved = false, bool moveLeft = false)
    {
        Detach();
        Kind = kind;
        face = renderer;
        leftward = moveLeft;
        Activated = saved;
        Traversed = saved;
        released = swinging = pulling = waitForReturn = false;
    }

    internal void ApplyThemeStyle(LinkStylePlate plate)
    {
        if (!face) return;
        plate ??= LinkStylePlate.Print;
        face.color = (Attached || Traversed) ? plate.MechanismLive : plate.MechanismReady;
    }

    internal void Detach()
    {
        if (pinnedPart.HasValue && boundTethers != null)
            boundTethers.ReleasePin(pinnedPart.Value, zeroVelocity: true);
        pinnedPart = null;
        boundTethers = null;
    }

    private void Cancel()
    {
        Detach();
        waitForReturn = true;
        released = swinging = pulling = false;
        Activated = Traversed;
        LinkStageMaterials.SetMechanism(face, Traversed, reset: true);
        if (face) face.color = Traversed ? ActiveColor : IdleColor;
    }

    private bool OverEdge(float x, float edge) => leftward ? x < edge : x > edge;

    internal void Detect(LinkBody2D bodies, LinkTethers2D tethers, Collider2D zone, Vector2 target,
        float edge, float gap, LinkMapItem piece, System.Func<LinkPart, bool> accepts)
    {
        if (Attached || (Traversed && (!piece || !piece.reusable))) return;
        if (Traversed && released)
        {
            if (tethers.IsOut(lastPinnedPart)) return;
            released = swinging = pulling = waitForReturn = false;
        }
        if (released)
        {
            int owner = LinkTethers2D.Owner(lastPinnedPart, bodies.Form);
            if (bodies.IsGrounded(owner) && (piece && piece.to
                ? bodies.Collider(owner).bounds.min.y >= piece.to.Top - .16f && bodies.Body(owner).position.x >= piece.to.Left - .1f && bodies.Body(owner).position.x <= piece.to.Right + .1f
                : bodies.Body(owner).position.x >= edge + gap - .1f))
            {
                Traversed = true;
                if (face) face.color = ActiveColor;
            }
            else if (bodies.IsGrounded(owner) && (piece || bodies.Body(owner).position.x < edge))
                Cancel();
            return;
        }
        if (waitForReturn)
        {
            if (tethers.IsOut(lastPinnedPart)) return;
            waitForReturn = false;
        }
        if (bodies.IsSplit && (!piece || Kind == LinkMechanismKind.Pull)) return;

        for (int i = 0; i < LinkTethers2D.Count; i++)
        {
            var part = (LinkPart)i;
            if (!accepts(part) || !tethers.IsOut(part) ||
                !tethers.ProjectileCollider(part).Distance(zone).isOverlapped) continue;
            // Do not steal a part already pinned by a pressure plate or another mechanism.
            if (piece && tethers.IsPinned(part)) continue;
            if (!tethers.PinPart(part, target, fitRopeToPin: true)) continue;

            Activated = true;
            LinkStageMaterials.SetMechanism(face, true, pulse: true);
            if (face) face.color = ActiveColor;
            pinnedPart = part;
            lastPinnedPart = part;
            boundTethers = tethers;
            return;
        }
    }

    internal void Drive(LinkBody2D bodies, LinkControl control, bool reel, Vector2 target, float edge, LinkMapItem piece)
    {
        if (!pinnedPart.HasValue || boundTethers == null) return;
        LinkPart part = pinnedPart.Value;
        boundTethers.MovePinnedPart(part, target);
        int owner = LinkTethers2D.Owner(part, bodies.Form);
        Rigidbody2D body = bodies.Body(owner);
        Vector2 delta = target - body.position;

        if (Kind == LinkMechanismKind.Swing)
        {
            if (control.Jump || reel)
            {
                released = swinging && OverEdge(body.position.x, edge) && !bodies.IsGrounded(owner);
                Detach();
                if (!released) Cancel();
                else if (piece && piece.passOnRelease) Traversed = true;
                return;
            }
            float nextLength = Mathf.MoveTowards(boundTethers.GetRopeLength(part), 3.22f, Time.fixedDeltaTime * 2.6f);
            boundTethers.SetRopeLength(part, nextLength);
            Vector2 tangent = new Vector2(delta.y, -delta.x).normalized;
            float along = Vector2.Dot(body.linearVelocity, tangent);
            if (Mathf.Abs(along) < 9f || along * control.Horizontal < 0)
                body.AddForce(tangent * (body.mass * control.Horizontal * 10f));
            if (!bodies.IsGrounded(owner) && OverEdge(body.position.x, edge)) swinging = true;
        }
        else if (control.Jump)
        {
            Cancel();
        }
        else if (reel)
        {
            pulling = true;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, delta.normalized * 11f, 48f * Time.fixedDeltaTime);
            if (delta.magnitude < .95f || (leftward ? delta.x > -.45f : delta.x < .45f))
            {
                released = true;
                Detach();
                if (piece && piece.passOnRelease) Traversed = true;
                body.linearVelocity = Vector2.ClampMagnitude(body.linearVelocity, 4.5f);
            }
        }
    }

    internal string Hint(LinkForm form, bool missing)
    {
        bool split = form != LinkForm.Whole;
        if (Traversed) return missing ? "人到了，还有谁在加班？按住右键收回，收头先按 1" : "往右进绿门，记得带上自己";
        bool lowerHalf = form == LinkForm.Waist && LinkTethers2D.Owner(lastPinnedPart, form) == 1;
        if (Attached) return Kind == LinkMechanismKind.Swing
            ? (lowerHalf
                ? (leftward
                    ? (swinging ? "过圆心到左侧，按 Space 脱钩，下身按住 ← 飞！" : "挂稳了！按住 ←，让下身荡起来")
                    : (swinging ? "过圆心到右侧，按 Space 脱钩，下身按住 → 飞！" : "挂稳了！按住 →，让下身荡起来"))
                : (leftward
                    ? (swinging ? "过圆心到左侧，按 Space 脱钩，按住 A 飞！" : "挂稳了！按住 A，给自己荡个秋千")
                    : (swinging ? "过圆心到右侧，按 Space 脱钩，按住 D 飞！" : "挂稳了！按住 D，给自己荡个秋千")))
            : (pulling ? "本人配送中。按住右键，到三角形自动松手" : "这回手收你！按住右键拉向三角形，Space 取消");
        if (released) return lowerHalf
            ? (leftward ? "下身按住 ← 飞到对岸，落地再按住右键收回" : "下身按住 → 飞到对岸，落地再按住右键收回")
            : (leftward ? "按住 A 飞到对岸，落地再按住右键收回" : "按住 D 飞到对岸，落地再按住右键收回");
        if (split) return "先合体！我可不想只寄走半个自己";
        if (missing) return "抓空了？按住右键收回，收头先按 1。再瞄准上沿扔";
        return Kind == LinkMechanismKind.Swing
            ? "全身都能荡！橙线前停下，1–5 任选，左键瞄准圆环上沿"
            : "三角形得用手抓！橙线停下，按 2 或 3，左键瞄准三角尖";
    }
}
