using System.Collections.Generic;
using UnityEngine;

internal enum LinkPart
{
    Head,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg
}

internal sealed class LinkTethers2D
{
    public const int Count = 5;

    private sealed class Part
    {
        public Rigidbody2D Body;
        public Collider2D Collider;
        public DistanceJoint2D Limit;
        public Vector2 Size;
        public float? SavedRopeLength;
        public bool Reeling;
        public Vector2 ReelSeat;
        public bool PlateRecall;
        public bool ReelThroughWalls;
    }

    private readonly LinkBody2D bodies;
    private readonly Part[] parts = new Part[Count];
    private readonly List<LinkPart> launchedLimbs = new List<LinkPart>(Count - 1);
    private readonly LinkPart[] reelTargets = new LinkPart[Count - 1];
    private readonly List<Collider2D> closedGates = new List<Collider2D>(8);

    public LinkTethers2D(LinkBody2D bodies, Transform root, PhysicsMaterial2D material)
    {
        this.bodies = bodies;
        for (int index = 0; index < parts.Length; index++)
        {
            LinkPart kind = (LinkPart)index;
            bool head = kind == LinkPart.Head;
            Part part = new Part { Body = LinkBody2D.MakeRigidbody(root, kind.ToString(), head ? 0.45f : 0.29f) };
            if (head)
            {
                CircleCollider2D circle = part.Body.gameObject.AddComponent<CircleCollider2D>();
                circle.radius = 0.22f;
                part.Collider = circle;
                part.Size = Vector2.one * (circle.radius * 2f);
            }
            else
            {
                BoxCollider2D box = part.Body.gameObject.AddComponent<BoxCollider2D>();
                box.size = new Vector2(0.13f, 0.43f);
                part.Collider = box;
                part.Size = box.size;
            }
            part.Collider.sharedMaterial = material;
            part.Limit = part.Body.gameObject.AddComponent<DistanceJoint2D>();
            part.Limit.enabled = false;
            part.Limit.autoConfigureConnectedAnchor = false;
            part.Limit.autoConfigureDistance = false;
            // Slack until taut, then a fixed maximum distance. This joint has no spring.
            part.Limit.maxDistanceOnly = true;
            part.Limit.enableCollision = false;
            part.Limit.anchor = Vector2.zero;
            part.Body.simulated = false;
            parts[index] = part;
            bodies.Register(part.Collider);
        }
        RefreshMounts();
    }

    public static int Owner(LinkPart part, LinkForm form)
    {
        switch (form)
        {
            case LinkForm.Waist:
                return part == LinkPart.LeftLeg || part == LinkPart.RightLeg ? 1 : 0;
            case LinkForm.Vertical:
                return part == LinkPart.RightArm || part == LinkPart.RightLeg ? 1 : 0;
            default:
                return 0;
        }
    }

    public int Owner(LinkPart part) => Owner(part, bodies.Form);
    public bool IsOut(LinkPart kind) => parts[(int)kind].Body.simulated;
    public bool HeadSeated => !IsOut(LinkPart.Head);
    public Rigidbody2D Projectile(LinkPart kind) => parts[(int)kind].Body;
    public Collider2D ProjectileCollider(LinkPart kind) => parts[(int)kind].Collider;
    public Vector2 Size(LinkPart kind) => parts[(int)kind].Size;
    public bool IsPinned(LinkPart kind) => parts[(int)kind].Body.bodyType != RigidbodyType2D.Dynamic;
    public bool IsRecallTrigger(LinkPart kind) => parts[(int)kind].Collider.isTrigger;
    public void SetRecallTrigger(LinkPart kind, bool enabled)
    {
        Part part = parts[(int)kind];
        part.PlateRecall = enabled;
        part.Collider.isTrigger = enabled;
    }

    private static void ClearRecall(Part part)
    {
        part.PlateRecall = part.Reeling = part.ReelThroughWalls = false;
        part.Collider.isTrigger = false;
    }

    public float GetRopeLength(LinkPart kind) => parts[(int)kind].Limit.distance;
    public void SetRopeLength(LinkPart kind, float length) => parts[(int)kind].Limit.distance = length;

    public bool PinPart(LinkPart kind, Vector2? targetPosition = null, bool fitRopeToPin = false)
    {
        Part part = parts[(int)kind];
        if (!part.Body.simulated || part.Body.bodyType != RigidbodyType2D.Dynamic)
            return false;
        ClearRecall(part);
        part.Body.linearVelocity = Vector2.zero;
        part.Body.angularVelocity = 0f;
        part.Body.bodyType = RigidbodyType2D.Kinematic;
        if (targetPosition.HasValue)
            part.Body.position = targetPosition.Value;
        if (fitRopeToPin)
        {
            part.SavedRopeLength = part.Limit.distance;
            Vector2 pinPos = targetPosition ?? part.Body.position;
            part.Limit.distance = Vector2.Distance(pinPos, bodies.Body(Owner(kind)).position + part.Limit.connectedAnchor);
        }
        return true;
    }

    public void MovePinnedPart(LinkPart kind, Vector2 targetPosition)
    {
        var body = parts[(int)kind].Body;
        if (!body.simulated || body.bodyType != RigidbodyType2D.Kinematic) return;
        body.position = targetPosition;
        body.transform.position = targetPosition;
    }

    public void ReleasePin(LinkPart kind, bool zeroVelocity = false)
    {
        Part part = parts[(int)kind];
        if (part.SavedRopeLength.HasValue)
        {
            part.Limit.distance = part.SavedRopeLength.Value;
            part.SavedRopeLength = null;
        }
        if (part.Body.bodyType != RigidbodyType2D.Dynamic)
            part.Body.bodyType = RigidbodyType2D.Dynamic;
        if (zeroVelocity)
            part.Body.linearVelocity = Vector2.zero;
    }

    public void SetHeadRollSpeed(float horizontalSpeed)
    {
        Part head = parts[(int)LinkPart.Head];
        if (!head.Body.simulated || head.Body.bodyType != RigidbodyType2D.Dynamic)
            return;
        if (horizontalSpeed != 0f || head.Body.position.y < 0f)
            head.Body.linearVelocity = new Vector2(horizontalSpeed, head.Body.linearVelocity.y);
    }

    internal void AddClosedGate(Collider2D gate)
    {
        if (!gate) return;
        if (!closedGates.Contains(gate)) closedGates.Add(gate);
    }

    internal void RemoveClosedGate(Collider2D gate)
    {
        if (!closedGates.Remove(gate)) return;
        foreach (var part in parts)
            RestorePair(gate, part);
    }

    private static void RestorePair(Collider2D gate, Part part)
    {
        if (gate && gate.isActiveAndEnabled && part.Body.simulated &&
            Physics2D.GetIgnoreCollision(gate, part.Collider))
            Physics2D.IgnoreCollision(gate, part.Collider, false);
    }

    private static bool CanCrossGate(Bounds bounds, Vector2 seat, Vector2 position, Vector2 velocity)
    {
        // Only motion normal to the gate matters. A gate between the two ends must
        // always let a recall start, even while the projectile is still braking.
        int axis = bounds.size.x <= bounds.size.y ? 0 : 1;
        float center = bounds.center[axis];
        float offset = position[axis] - center;
        if ((seat[axis] - center) * offset <= 0f) return true;
        return velocity[axis] * offset >= 0f || velocity[axis] * (seat[axis] - position[axis]) > 0f;
    }

    private bool OverlapsTerrain(Part part)
    {
        return part.Collider is CircleCollider2D circle
            ? bodies.CircleBlocked(part.Body.position, circle.radius)
            : bodies.BoxBlocked(part.Body.position, part.Size, part.Body.rotation);
    }

    internal void SyncGateCollisions()
    {
        foreach (var part in parts)
        {
            if (!part.Body.simulated) continue;
            bool movable = part.Body.bodyType == RigidbodyType2D.Dynamic;
            Vector2 position = part.Body.position;
            Vector2 velocity = part.Body.linearVelocity;
            Vector2 toSeat = part.ReelSeat - position;
            // Reject outgoing throws using world motion along the main return axis.
            int axis = Mathf.Abs(toSeat.x) >= Mathf.Abs(toSeat.y) ? 0 : 1;
            bool wallPass = part.Reeling && part.ReelThroughWalls && velocity[axis] * toSeat[axis] >= 0f;
            Bounds sweep = default;
            if (wallPass)
            {
                sweep = part.Collider.bounds;
                Vector2 travel = velocity * Time.fixedDeltaTime;
                sweep.center += (Vector3)(travel * 0.5f);
                sweep.Expand(new Vector3(Mathf.Abs(travel.x), Mathf.Abs(travel.y), 0f));
                sweep.Expand(2f * Physics2D.defaultContactOffset);
            }
            foreach (var gate in closedGates)
            {
                if (!gate || !gate.isActiveAndEnabled) continue;
                bool ignored = Physics2D.GetIgnoreCollision(gate, part.Collider);
                Bounds bounds = gate.bounds;
                bool crossing = part.Reeling && CanCrossGate(bounds, part.ReelSeat, position, velocity);
                // A global trigger would bypass a solid gate even with IgnoreCollision off.
                if (wallPass && !crossing && sweep.Intersects(bounds)) wallPass = false;
                // Only extend an existing pass through this particular doorway.
                bool pass = movable && (part.PlateRecall || crossing ||
                    (ignored && gate.Distance(part.Collider).isOverlapped));
                if (pass != ignored)
                    Physics2D.IgnoreCollision(gate, part.Collider, pass);
            }
            // Releasing a manual recall inside terrain must not cause a separation impulse.
            bool trigger = movable && (part.PlateRecall || wallPass ||
                (part.Collider.isTrigger && OverlapsTerrain(part)));
            if (part.Collider.isTrigger != trigger) part.Collider.isTrigger = trigger;
            part.Reeling = part.ReelThroughWalls = false;
        }
    }

    public int AttachedArms => (IsOut(LinkPart.LeftArm) ? 0 : 1) + (IsOut(LinkPart.RightArm) ? 0 : 1);
    public int AttachedLegs => (IsOut(LinkPart.LeftLeg) ? 0 : 1) + (IsOut(LinkPart.RightLeg) ? 0 : 1);

    public Vector2 Mount(LinkPart kind)
    {
        SeatedPose(kind, Vector2.zero, out Vector2 mount, out _);
        return mount;
    }

    public Vector2 LaunchOffset(LinkPart kind)
    {
        SeatedPose(kind, Vector2.zero, out Vector2 mount, out Vector2 tip);
        return PartCenter(mount, tip);
    }

    private static Vector2 PartCenter(Vector2 mount, Vector2 tip) => (mount + tip) * 0.5f;

    internal static Vector2 LaunchVelocity(LinkPart kind, Vector2 direction, float speed, Vector2 ownerVelocity)
    {
        return direction * speed + (kind == LinkPart.Head ? ownerVelocity : Vector2.zero);
    }

    internal static float ProjectileRotation(LinkPart kind, Vector2 direction)
    {
        return kind == LinkPart.Head ? 0f : Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
    }

    public void SeatedPose(LinkPart kind, Vector2 step, out Vector2 mount, out Vector2 tip)
    {
        if (kind == LinkPart.Head)
        {
            mount = tip = bodies.HeadOffset();
            return;
        }

        int owner = Owner(kind);
        float side = kind == LinkPart.LeftArm || kind == LinkPart.LeftLeg ? -1f : 1f;
        bool arm = kind == LinkPart.LeftArm || kind == LinkPart.RightArm;
        if (bodies.Form == LinkForm.Vertical)
        {
            mount = new Vector2(arm ? side * 0.06f : -side * 0.09f, arm ? -0.21f : -0.32f);
            tip = new Vector2(side * (arm ? 0.21f : -0.18f), -0.61f);
        }
        else if (arm)
        {
            bool supportsBody = bodies.Form == LinkForm.Waist || (bodies.Form == LinkForm.Whole && AttachedLegs == 0);
            float handY = supportsBody ? (bodies.Form == LinkForm.Waist ? 0.055f : -0.59f) : 0.04f;
            mount = new Vector2(side * 0.16f, 0.48f);
            tip = new Vector2(side * 0.29f, handY);
        }
        else
        {
            mount = new Vector2(side * 0.11f, -0.04f);
            tip = new Vector2(side * 0.20f, -0.62f);
        }

        mount = bodies.InPose(owner, mount);
        tip = bodies.InPose(owner, tip) + step;
    }

    public bool Throw(LinkPart kind, Vector2 direction, float speed, float length)
    {
        Part part = parts[(int)kind];
        if (part.Body.simulated)
            return false;

        Rigidbody2D owner = bodies.Body(Owner(kind));
        SeatedPose(kind, Vector2.zero, out Vector2 mount, out Vector2 tip);
        Vector2 center = owner.position + PartCenter(mount, tip);
        float rotation = ProjectileRotation(kind, direction);
        if (kind == LinkPart.Head)
        {
            if (bodies.CircleBlocked(center, part.Size.x * 0.5f))
                return false;
            bodies.SetHeadSeated(false);
        }
        else
        {
            Vector2 size = new Vector2(part.Size.x, Mathf.Max(part.Size.x, (mount - tip).magnitude));
            if (bodies.BoxBlocked(center, size, rotation))
                return false;
            ((BoxCollider2D)part.Collider).size = size;
            part.Size = size;
        }

        part.Body.transform.SetPositionAndRotation(center, Quaternion.Euler(0f, 0f, rotation));
        part.Body.position = center;
        part.Body.rotation = rotation;
        part.Body.simulated = true;
        ClearRecall(part);
        foreach (var gate in closedGates) RestorePair(gate, part);
        part.Limit.connectedBody = owner;
        part.Limit.connectedAnchor = mount;
        part.Limit.distance = length;
        part.Limit.enabled = true;
        bodies.IgnoreOwnCollisions();
        part.Body.linearVelocity = LaunchVelocity(kind, direction, speed, owner.linearVelocity);
        if (kind != LinkPart.Head)
            launchedLimbs.Add(kind);
        return true;
    }

    public void ReelLimbs(float speed, int? owner = null, LinkPart? throughWallsUntil = null)
    {
        // Select the targets before reeling, since docking a limb removes it from the launch order.
        int count = CollectLimbReelTargets(launchedLimbs, bodies.Form, owner, reelTargets);
        for (int index = 0; index < count; index++)
        {
            LinkPart target = reelTargets[index];
            Reel(target, speed);
            Part part = parts[(int)target];
            part.ReelThroughWalls = part.Reeling && throughWallsUntil.HasValue && target <= throughWallsUntil.Value;
        }
    }

    internal static int CollectLimbReelTargets(IReadOnlyList<LinkPart> launched,
        LinkForm form, int? owner, LinkPart[] targets)
    {
        if (launched.Count == 0)
            return 0;
        if (!owner.HasValue)
        {
            targets[0] = launched[launched.Count - 1];
            return 1;
        }

        int count = 0;
        foreach (LinkPart limb in launched)
        {
            if (Owner(limb, form) == owner.Value)
                targets[count++] = limb;
        }
        return count;
    }

    public void Reel(LinkPart kind, float speed)
    {
        Part part = parts[(int)kind];
        if (!part.Body.simulated || IsPinned(kind))
            return;

        Rigidbody2D owner = bodies.Body(Owner(kind));
        SeatedPose(kind, Vector2.zero, out Vector2 mount, out Vector2 tip);
        Vector2 seat = owner.position + PartCenter(mount, tip);
        Vector2 toSeat = seat - part.Body.position;
        if (toSeat.sqrMagnitude < 0.20f * 0.20f &&
            (kind != LinkPart.Head || !bodies.CircleBlocked(seat, part.Size.x * 0.5f)))
        {
            Dock(kind);
            bodies.IgnoreOwnCollisions();
            return;
        }

        part.Reeling = true;
        part.ReelSeat = seat;
        Vector2 targetVelocity = owner.linearVelocity + toSeat.normalized * speed;
        Vector2 acceleration = Vector2.ClampMagnitude((targetVelocity - part.Body.linearVelocity) * 12f, 65f);
        part.Body.AddForce(acceleration * part.Body.mass);
    }

    public void RefreshMounts()
    {
        for (int index = 0; index < parts.Length; index++)
        {
            LinkPart kind = (LinkPart)index;
            DistanceJoint2D joint = parts[index].Limit;
            Rigidbody2D owner = bodies.Body(Owner(kind));
            if (joint.connectedBody != owner)
                joint.connectedBody = owner;
            joint.connectedAnchor = Mount(kind);
        }
    }

    // Start the prologue with the same five simulated bodies and joints used for throws.
    internal void Scatter(float headLength, float limbLength)
    {
        Vector2[] offsets =
        {
            new Vector2(-2.6f, 1.8f), new Vector2(-3.9f, .25f),
            new Vector2(3.5f, 1.45f), new Vector2(-1.65f, -.32f), new Vector2(2.15f, -.2f)
        };
        float[] angles = { 0, 55, -45, 70, -68 };
        bodies.SetHeadSeated(false);
        for (int i = 0; i < Count; i++)
        {
            var p = parts[i];
            var kind = (LinkPart)i;
            var origin = bodies.Body(0);
            p.Body.gravityScale = 0;
            p.Body.simulated = true;
            p.Body.position = origin.position + offsets[i];
            p.Body.rotation = angles[i];
            p.Body.linearVelocity = Vector2.zero;
            p.Limit.connectedBody = origin;
            p.Limit.connectedAnchor = Mount(kind);
            p.Limit.distance = i == 0 ? headLength : limbLength;
            p.Limit.enabled = true;
            if (i != 0) launchedLimbs.Add(kind);
        }
        bodies.IgnoreOwnCollisions();
    }

    public void Reset()
    {
        for (int index = 0; index < parts.Length; index++)
            Dock((LinkPart)index);
        closedGates.Clear();
        RefreshMounts();
    }

    private void Dock(LinkPart kind)
    {
        Part part = parts[(int)kind];
        ClearRecall(part);
        foreach (var gate in closedGates) RestorePair(gate, part);
        part.Limit.enabled = false;
        if (part.SavedRopeLength.HasValue)
        {
            part.Limit.distance = part.SavedRopeLength.Value;
            part.SavedRopeLength = null;
        }
        if (part.Body.bodyType != RigidbodyType2D.Dynamic)
            part.Body.bodyType = RigidbodyType2D.Dynamic;
        if (part.Body.simulated)
            part.Body.linearVelocity = Vector2.zero;
        part.Body.simulated = false;
        part.Body.gravityScale = 1f;
        if (kind == LinkPart.Head)
            bodies.SetHeadSeated(true);
        else
            launchedLimbs.Remove(kind);
    }
}
