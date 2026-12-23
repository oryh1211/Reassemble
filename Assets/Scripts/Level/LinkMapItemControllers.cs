using UnityEngine;

// Centralizes boolean signal rules across inputs, keepUntil, reverseWhen, enableAfter, and latch.
internal static class LinkSignalRules
{
    public static bool IsActive(LinkMapItem item) => item != null && item.active;

    public static bool AllPowered(LinkMapItem[] inputs)
    {
        if (inputs == null) return true;
        for (int i = 0; i < inputs.Length; i++)
            if (!IsActive(inputs[i])) return false;
        return true;
    }

    public static bool EvaluatePowered(LinkMapItem item)
    {
        var inputs = item.inputs;
        bool raw;
        if (!item.anyInput || inputs == null || inputs.Length == 0)
            raw = AllPowered(inputs);
        else
        {
            raw = false;
            foreach (var source in inputs)
                if (IsActive(source)) { raw = true; break; }
        }
        return item.invertInput ? !raw : raw;
    }

    public static bool ShouldPlatformAdvance(LinkMapItem item) =>
        (item.Powered || IsActive(item.keepUntil)) && !IsActive(item.reverseWhen);

    public static bool ShouldGateOpen(LinkMapItem item) =>
        (item.enableAfter != null && !item.enableAfter.active)
        || IsActive(item.keepUntil)
        || (item.active && item.latch)
        || item.Powered;

    public static bool CanReleasePlate(LinkMapItem item, bool reel) =>
        reel && (item.keepUntil == null || item.keepUntil.active);
}

internal sealed class LinkMovingPlatformController
{
    private float phase;
    internal float HorizontalStep { get; private set; }
    // MovePosition queues a physics step. Followers need its destination immediately.
    internal Vector2 CurrentPosition { get; private set; }

    internal void Init(Vector2 home) => CurrentPosition = home;

    public void Restore(LinkMapItem item)
    {
        CurrentPosition = item.home;
        phase = 0f;
        HorizontalStep = 0f;
        if (item.zone && item.zone.attachedRigidbody)
            item.zone.attachedRigidbody.position = item.home;
        item.Signal(false);
    }

    public void SnapToEndIfPowered(LinkMapItem item)
    {
        if (item.inputs.Length > 0 && LinkSignalRules.ShouldPlatformAdvance(item))
        {
            CurrentPosition = item.home + item.travel;
            item.zone.attachedRigidbody.position = CurrentPosition;
        }
    }

    public void Step(LinkMapItem item, LinkBody2D bodies)
    {
        Rigidbody2D rb = item.zone.attachedRigidbody;
        if (item.inputs.Length == 0)
            phase += item.speed * Time.fixedDeltaTime / Mathf.Max(.01f, item.travel.magnitude);

        float fraction = item.inputs.Length == 0
            ? Mathf.PingPong(phase, 1f)
            : (LinkSignalRules.ShouldPlatformAdvance(item) ? 1f : 0f);

        Vector2 next = Vector2.MoveTowards(rb.position, Track(item, fraction), item.speed * Time.fixedDeltaTime);
        if (item.arcWidth != 0f && item.inputs.Length > 0 && Mathf.Abs(item.travel.y) > .01f)
        {
            float current = Mathf.Clamp01((rb.position.y - item.home.y) / item.travel.y);
            float u = Mathf.Acos(1f - 2f * current) / Mathf.PI;
            float arcStep = item.speed * Time.fixedDeltaTime /
                (Mathf.PI * Mathf.Max(Mathf.Abs(item.arcWidth), Mathf.Abs(item.travel.y) * .5f));
            u = Mathf.MoveTowards(u, fraction, arcStep);
            next = item.home + item.travel * (.5f - .5f * Mathf.Cos(u * Mathf.PI))
                + Vector2.right * (item.arcWidth * Mathf.Sin(u * Mathf.PI));
        }

        HorizontalStep = next.x - rb.position.x;
        CurrentPosition = next;
        rb.MovePosition(next);
        item.active = fraction > 0f;

        // Transfer the shuttle's lateral motion to grounded riders.
        if (item.travel.x != 0f || item.arcWidth != 0f)
        {
            int count = bodies.IsSplit ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                Bounds bounds = bodies.Collider(i).bounds;
                if (Mathf.Abs(bounds.min.y - item.Top) < .09f
                    && bounds.center.x >= item.Left && bounds.center.x <= item.Right
                    && bodies.IsGrounded(i))
                {
                    bodies.Body(i).position += Vector2.right * HorizontalStep;
                }
            }
        }
    }

    private static Vector2 Track(LinkMapItem item, float u) =>
        item.home + item.travel * u + Vector2.right * (item.arcWidth * Mathf.Sin(u * Mathf.PI));
}

internal sealed class LinkPressurePlateController
{
    private LinkTethers2D heldTethers;
    private LinkPart? heldPart;
    private int slot = -1;
    private bool releasing;
    private bool recalling;
    private Vector2 lastPos;

    public void SyncHeldPosition(LinkMapItem item)
    {
        Vector2 position = item.Pos;
        Vector2 delta = position - lastPos;
        lastPos = position;
        if (!heldPart.HasValue || heldTethers == null || delta.sqrMagnitude == 0f) return;
        // Preserve the contact point instead of snapping an edge hit to the plate centre.
        LinkPart part = heldPart.Value;
        heldTethers.MovePinnedPart(part, heldTethers.Projectile(part).position + delta);
    }

    public void Release()
    {
        if (heldPart.HasValue && heldTethers != null)
            heldTethers.ReleasePin(heldPart.Value);
        heldPart = null;
        heldTethers = null;
    }

    public void Restore(LinkMapItem item)
    {
        Release();
        lastPos = item.home;
        recalling = false;
        slot = -1;
        releasing = false;
        item.Signal(item.latch && item.saved);
    }

    public void Step(LinkMapItem item, LinkBody2D bodies, LinkTethers2D tethers, bool reel)
    {
        bool canRelease = LinkSignalRules.CanReleasePlate(item, reel);
        if (heldPart.HasValue && !canRelease) SyncHeldPosition(item);

        if (heldPart.HasValue && (canRelease || !tethers.IsOut(heldPart.Value) || !item.Over(tethers.ProjectileCollider(heldPart.Value))))
        {
            if (canRelease && tethers.IsOut(heldPart.Value))
            {
                tethers.SetRecallTrigger(heldPart.Value, true);
                recalling = true;
            }
            Release();
            releasing = true;
        }

        if (recalling)
        {
            var returning = (LinkPart)slot;
            if (tethers.IsOut(returning) && tethers.IsRecallTrigger(returning))
            {
                if (!canRelease) tethers.Reel(returning, 8f);
            }
            else
            {
                recalling = false;
            }
        }

        if (!recalling && releasing && !canRelease
            && (slot < 0 || !tethers.IsOut((LinkPart)slot) || !item.Over(tethers.ProjectileCollider((LinkPart)slot))))
        {
            releasing = false;
        }

        if (!heldPart.HasValue && !canRelease && !releasing)
        {
            for (int i = 0; i < LinkTethers2D.Count; i++)
            {
                var p = (LinkPart)i;
                if (!item.Accept(p) || !tethers.IsOut(p) || tethers.IsRecallTrigger(p) || !item.Over(tethers.ProjectileCollider(p)))
                    continue;
                if (tethers.IsPinned(p) || !tethers.PinPart(p))
                    continue;
                heldPart = p;
                heldTethers = tethers;
                lastPos = item.Pos;
                slot = i;
                break;
            }
        }

        bool pressed = heldPart.HasValue || (item.accepts != LinkWeight.Part && item.Touch(bodies));
        item.Signal((item.active && item.latch) || item.Hold(pressed));
    }
}

internal static class LinkGateController
{
    public static void Apply(LinkMapItem item, bool open)
    {
        item.active = open;
        item.zone.enabled = !open;
        item.face.enabled = !open;
    }

    public static void Step(LinkMapItem item, LinkBody2D bodies, LinkTethers2D tethers, bool allowOpen)
    {
        bool open = LinkSignalRules.ShouldGateOpen(item);
        if (!item.active)
            open &= allowOpen;
        open = item.Hold(open);

        if (!open && item.active)
        {
            // Never crush a body in a closing door.
            bool occupied = false;
            var doorway = new Bounds(item.Pos, item.transform.lossyScale);
            int count = bodies.IsSplit ? 2 : 1;
            for (int j = 0; j < count; j++)
                occupied |= doorway.Intersects(bodies.Collider(j).bounds);
            if (occupied) return;
        }

        if (open != item.active)
            Apply(item, open);

        // Tethers may return through closed non-latched bars.
        if (!open && !item.latch)
        {
            for (int i = 0; i < LinkTethers2D.Count; i++)
            {
                var part = (LinkPart)i;
                if (tethers.IsOut(part))
                    Physics2D.IgnoreCollision(item.zone, tethers.ProjectileCollider(part));
            }
        }
    }
}

internal sealed class LinkDeployableFloorController
{
    private GameObject outline;
    private readonly System.Collections.Generic.List<SpriteRenderer> dashes = new System.Collections.Generic.List<SpriteRenderer>();

    public void Update(LinkMapItem item)
    {
        if (!item.deployFrom) return;
        bool open = item.deployFrom.device?.LandingReady == true;
        if (!outline)
        {
            outline = new GameObject("Retracted landing");
            outline.transform.SetParent(item.transform, false);
            dashes.Clear();
            Color dashColor = LinkPalette.WithAlpha((LinkStylePlate.Current ?? LinkStylePlate.Print).MechanismInk, 0.58f);
            float w = item.transform.lossyScale.x;
            float h = item.transform.lossyScale.y;
            void Stroke(float x, float y, float width, float height)
            {
                var go = new GameObject("Dash");
                go.transform.SetParent(outline.transform, false);
                go.transform.localPosition = new Vector3(x, y, 0);
                go.transform.localScale = new Vector3(width / w, height / h, 1);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = item.face.sprite;
                r.sortingOrder = 1;
                r.color = dashColor;
                dashes.Add(r);
            }
            int count = Mathf.CeilToInt(w / .57f);
            for (int j = 0; j < count; j++)
                Stroke((j + .5f) / count - .5f, .5f, .62f * w / count, .065f);
            foreach (int sign in new[] { -1, 1 })
                Stroke(.5f * sign, .5f - .13f / h, .07f, .32f);
        }
        if (item.zone.enabled != open) item.zone.enabled = open;
        item.face.enabled = open;
        if (outline.activeSelf == open) outline.SetActive(!open);
    }

    public void ApplyThemeStyle(LinkStylePlate plate)
    {
        if (dashes.Count == 0) return;
        Color dashColor = LinkPalette.WithAlpha((plate ?? LinkStylePlate.Print).MechanismInk, 0.58f);
        for (int i = 0; i < dashes.Count; i++)
            if (dashes[i]) dashes[i].color = dashColor;
    }
}
