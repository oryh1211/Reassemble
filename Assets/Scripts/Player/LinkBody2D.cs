using System.Collections.Generic;
using UnityEngine;

public enum LinkForm
{
    Whole,
    Waist,
    Vertical
}

internal sealed class LinkBody2D
{
    public const float LegHeight = 0.68f;
    private const float MergeRange = 0.93f;
    private const float HeadRadius = 0.22f;

    private readonly Rigidbody2D[] bodies = new Rigidbody2D[2];
    private readonly BoxCollider2D[] boxes = new BoxCollider2D[2];
    private readonly float[] scales = { 1f, 1f };
    private readonly List<Collider2D> playerColliders = new List<Collider2D>(8);
    private readonly Collider2D[] overlaps = new Collider2D[32];
    private readonly RaycastHit2D[] casts = new RaycastHit2D[16];
    private readonly ContactFilter2D solids;
    private readonly CircleCollider2D headSeat;
    private readonly DistanceJoint2D splitLimit;
    private readonly Vector2 spawn;

    public LinkForm Form { get; private set; }
    public bool IsSplit => Form != LinkForm.Whole;

    public LinkBody2D(Transform root, Vector2 spawn, LayerMask solidLayers, PhysicsMaterial2D material)
    {
        this.spawn = spawn;
        solids = new ContactFilter2D { useTriggers = false };
        solids.SetLayerMask(solidLayers);
        for (int index = 0; index < bodies.Length; index++)
        {
            bodies[index] = MakeRigidbody(root, index == 0 ? "Body A" : "Body B", index == 0 ? 1.55f : 1.25f);
            boxes[index] = bodies[index].gameObject.AddComponent<BoxCollider2D>();
            boxes[index].sharedMaterial = material;
            Register(boxes[index]);
        }

        headSeat = bodies[0].gameObject.AddComponent<CircleCollider2D>();
        headSeat.radius = HeadRadius;
        Register(headSeat);

        splitLimit = bodies[1].gameObject.AddComponent<DistanceJoint2D>();
        splitLimit.enabled = false;
        splitLimit.autoConfigureConnectedAnchor = false;
        splitLimit.autoConfigureDistance = false;
        splitLimit.anchor = splitLimit.connectedAnchor = Vector2.zero;
        splitLimit.connectedBody = bodies[0];
        splitLimit.maxDistanceOnly = true;
        splitLimit.enableCollision = false;
        Reset();
    }

    public Rigidbody2D Body(int index) => bodies[index];
    public Collider2D Collider(int index) => boxes[index];
    public float Scale(int index) => scales[index];
    public float LateralOffset(int index) => boxes[index].offset.x;
    public Vector2 RopeOffset(int index) => new Vector2(LateralOffset(index), -0.25f);

    public void Register(Collider2D collider) => playerColliders.Add(collider);

    public static Rigidbody2D MakeRigidbody(Transform root, string name, float mass)
    {
        GameObject part = new GameObject(name);
        part.transform.SetParent(root, false);
        Rigidbody2D body = part.AddComponent<Rigidbody2D>();
        body.mass = mass;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        return body;
    }

    public void Reset()
    {
        splitLimit.enabled = false;
        bodies[1].simulated = false;
        bodies[0].position = spawn + Vector2.up * LegHeight;
        bodies[0].linearVelocity = Vector2.zero;
        Form = LinkForm.Whole;
        SetShape(0, 1f);
        SetShape(1, 1f);
        SetHeadSeated(true);
    }

    public bool Fallen => bodies[0].position.y < spawn.y - 8f ||
        (IsSplit && bodies[1].position.y < spawn.y - 8f);

    public void SetHeadSeated(bool seated)
    {
        headSeat.offset = HeadOffset();
        headSeat.enabled = seated;
    }

    public Vector2 HeadOffset()
    {
        return InPose(0, Vector2.up * (Form == LinkForm.Vertical ? 0.08f : 0.79f));
    }

    public Vector2 InPose(int owner, Vector2 local)
    {
        float floor = Floor(Form, owner);
        return new Vector2(local.x + LateralOffset(owner), floor + (local.y - floor) * scales[owner]);
    }

    public bool TryToggle(LinkForm requested, bool headSeated, float slack, float limit)
    {
        if (Form == LinkForm.Whole)
            return TrySplit(requested, headSeated, slack, limit);
        return Form == requested && TryMerge(headSeated);
    }

    private bool TrySplit(LinkForm form, bool headSeated, float slack, float limit)
    {
        Vector2 waist = bodies[0].position;
        float stance = scales[0];
        if (!Fits(form, 0, waist, stance, headSeated) || !Fits(form, 1, waist, stance, false))
            return false;

        // The seam is the original waist pivot. Only local collider offsets identify each side.
        Form = form;
        bodies[1].transform.position = waist;
        bodies[1].position = waist;
        bodies[1].simulated = true;
        bodies[1].linearVelocity = bodies[0].linearVelocity;
        SetShape(0, stance);
        SetShape(1, stance);
        if (form == LinkForm.Vertical)
        {
            splitLimit.anchor = RopeOffset(1);
            splitLimit.connectedAnchor = RopeOffset(0);
            splitLimit.distance = Mathf.Max(limit, slack + 0.1f);
            splitLimit.enabled = true;
        }
        IgnoreOwnCollisions();
        return true;
    }

    private bool TryMerge(bool headSeated)
    {
        Vector2 a = bodies[0].position;
        Vector2 b = bodies[1].position;
        Vector2 firstFeet = Feet(0);
        Vector2 secondFeet = Feet(1);
        Vector2 separation = secondFeet - firstFeet;
        if (separation.sqrMagnitude > MergeRange * MergeRange ||
            WorldBetween(firstFeet + Vector2.up * 0.20f, separation))
            return false;

        Vector2 target = Form == LinkForm.Waist ? b : (a + b) * 0.5f;
        if (!Fits(LinkForm.Whole, 0, target, 1f, headSeated))
            return false;

        Vector2 velocity = (bodies[0].linearVelocity + bodies[1].linearVelocity) * 0.5f;
        splitLimit.enabled = false;
        bodies[1].simulated = false;
        bodies[0].position = target;
        bodies[0].linearVelocity = velocity;
        Form = LinkForm.Whole;
        SetShape(0, 1f);
        SetShape(1, 1f);
        return true;
    }

    public void ApplyElasticTension(float slack, float stiffness, float damping)
    {
        if (Form != LinkForm.Vertical)
            return;

        Vector2 separation = (bodies[1].position + RopeOffset(1)) - (bodies[0].position + RopeOffset(0));
        float distance = separation.magnitude;
        if (distance <= slack)
            return;

        Vector2 direction = separation / distance;
        float separationSpeed = Vector2.Dot(bodies[1].linearVelocity - bodies[0].linearVelocity, direction);
        float tension = Mathf.Max(0f, stiffness * (distance - slack) + damping * separationSpeed);
        bodies[0].AddForce(direction * tension);
        bodies[1].AddForce(-direction * tension);
    }

    public bool SetPosture(int index, float desiredScale, bool headSeated)
    {
        if (Mathf.Approximately(scales[index], desiredScale))
            return false;

        if (desiredScale > scales[index] && !Fits(Form, index, bodies[index].position, desiredScale, headSeated))
            return false;

        SetShape(index, desiredScale);
        return true;
    }

    private void SetShape(int index, float scale)
    {
        scales[index] = scale;
        Shape(Form, index, scale, out Vector2 center, out Vector2 size);
        boxes[index].offset = center;
        boxes[index].size = size;
        if (index == 0)
            headSeat.offset = HeadOffset();
    }

    private static float Floor(LinkForm form, int index) => form == LinkForm.Waist && index == 0 ? 0f : -LegHeight;

    internal static void Shape(LinkForm form, int index, float scale, out Vector2 center, out Vector2 size)
    {
        float bottom = Floor(form, index);
        float top = form == LinkForm.Vertical ? -0.12f : form == LinkForm.Waist && index == 1 ? 0f : 0.62f;
        float height = (top - bottom) * scale;
        bool vertical = form == LinkForm.Vertical;
        float halfOffset = index == 0 ? -0.16f : 0.16f;
        center = new Vector2(vertical ? halfOffset : 0f, bottom + height * 0.5f);
        size = new Vector2(vertical ? 0.32f : 0.64f, height);
    }

    private bool Fits(LinkForm form, int index, Vector2 waist, float scale, bool headSeated)
    {
        Shape(form, index, scale, out Vector2 center, out Vector2 size);
        int count = Physics2D.OverlapBox(waist + center, size - Vector2.one * 0.025f, 0f, solids, overlaps);
        if (ContainsWorld(count))
            return false;

        if (!headSeated || index != 0)
            return true;
        float floor = Floor(form, index);
        float head = form == LinkForm.Vertical ? 0.08f : 0.79f;
        return !CircleBlocked(waist + new Vector2(center.x, floor + (head - floor) * scale), HeadRadius);
    }

    private Vector2 Feet(int index) => bodies[index].position + new Vector2(LateralOffset(index), Floor(Form, index));

    public bool IsGrounded(int index)
    {
        BoxCollider2D box = boxes[index];
        Vector2 foot = Feet(index);
        int count = Physics2D.BoxCast(foot + Vector2.up * 0.09f,
            new Vector2(box.size.x * 0.77f, 0.08f), 0f, Vector2.down, solids, casts, 0.13f);
        for (int hit = 0; hit < count; hit++)
        {
            if (casts[hit].normal.y > 0.55f && IsWorld(casts[hit].collider))
                return true;
        }
        return false;
    }

    private bool WorldBetween(Vector2 origin, Vector2 delta)
    {
        if (delta.sqrMagnitude < 0.0001f)
            return false;
        int count = Physics2D.Raycast(origin, delta.normalized, solids, casts, delta.magnitude);
        for (int hit = 0; hit < count; hit++)
        {
            if (IsWorld(casts[hit].collider))
                return true;
        }
        return false;
    }

    public bool CircleBlocked(Vector2 center, float radius)
    {
        int count = Physics2D.OverlapCircle(center, radius - 0.012f, solids, overlaps);
        return ContainsWorld(count);
    }

    public bool BoxBlocked(Vector2 center, Vector2 size, float angle)
    {
        int count = Physics2D.OverlapBox(center, size - Vector2.one * 0.012f, angle, solids, overlaps);
        return ContainsWorld(count);
    }

    private bool ContainsWorld(int count)
    {
        for (int hit = 0; hit < count; hit++)
        {
            if (IsWorld(overlaps[hit]))
                return true;
        }
        return false;
    }

    private bool IsWorld(Collider2D collider) => collider != null && !playerColliders.Contains(collider);

    public void IgnoreOwnCollisions()
    {
        for (int a = 0; a < playerColliders.Count; a++)
        {
            Collider2D first = playerColliders[a];
            if (!first.enabled || !first.attachedRigidbody.simulated)
                continue;

            for (int b = a + 1; b < playerColliders.Count; b++)
            {
                Collider2D second = playerColliders[b];
                if (second.enabled && second.attachedRigidbody.simulated &&
                    first.attachedRigidbody != second.attachedRigidbody)
                    Physics2D.IgnoreCollision(first, second);
            }
        }
    }
}
