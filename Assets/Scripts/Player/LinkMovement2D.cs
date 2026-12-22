using UnityEngine;

internal enum LinkGait
{
    Stranded,
    Run,
    Hop,
    HandsOnly,
    SplitCrawl,
    ArmWalk
}

internal sealed class LinkMovement2D
{
    private readonly LinkBody2D bodies;
    private readonly LinkTethers2D tethers;
    private readonly float[] facing = { 1f, 1f };

    public LinkMovement2D(LinkBody2D bodies, LinkTethers2D tethers)
    {
        this.bodies = bodies;
        this.tethers = tethers;
    }

    public float Facing(int owner) => facing[owner];
    public void Reset() => facing[0] = facing[1] = 1f;

    // Counts describe the limbs that are attached to the body being moved.
    public static LinkGait ResolveGait(LinkForm form, int owner, int arms, int legs)
    {
        if (form == LinkForm.Waist && owner == 0)
            return arms > 0 ? LinkGait.ArmWalk : LinkGait.Stranded;
        if (form == LinkForm.Vertical && arms > 0 && legs > 0)
            return LinkGait.SplitCrawl;
        if (legs >= 2)
            return LinkGait.Run;
        if (legs == 1)
            return LinkGait.Hop;
        return arms > 0 ? LinkGait.HandsOnly : LinkGait.Stranded;
    }

    public bool ApplyPosture(int owner, bool duck)
    {
        float scale = BodyGait(owner) == LinkGait.HandsOnly && bodies.Form == LinkForm.Whole
            ? 0.48f : duck ? 0.70f : 1f;
        return bodies.SetPosture(owner, scale, tethers.HeadSeated);
    }

    public bool Step(int owner, LinkControl input, float runSpeed, float crawlSpeed,
        float jumpSpeed, float boostPerMissingArm)
    {
        if (input.Horizontal != 0f)
            facing[owner] = Mathf.Sign(input.Horizontal);

        LinkGait gait = BodyGait(owner);
        if (gait == LinkGait.Stranded)
            return false;

        Rigidbody2D body = bodies.Body(owner);
        bool onGround = bodies.IsGrounded(owner) && body.linearVelocity.y <= 0.10f;
        bool crouched = bodies.Scale(owner) < 0.99f;
        bool jumped = false;
        Vector2 velocity = body.linearVelocity;
        float boost = 1f + (2 - tethers.AttachedArms) * boostPerMissingArm;
        if (gait == LinkGait.Hop)
        {
            // Direction is chosen at takeoff. Standing on one leg never starts a walk.
            if (!onGround)
                return false;
            jumped = input.Jump && !crouched;
            velocity.x = jumped ? input.Horizontal * runSpeed * 0.83f * boost : 0f;
            if (jumped)
                velocity.y = jumpSpeed * 0.88f;
        }
        else
        {
            bool handsOnly = gait == LinkGait.HandsOnly;
            bool crawl = gait == LinkGait.SplitCrawl || handsOnly;
            if (crawl && !onGround)
                return false;

            float speed = handsOnly ? crawlSpeed * 0.47f
                : crawl ? crawlSpeed * boost
                : gait == LinkGait.ArmWalk ? crawlSpeed * boost
                : runSpeed * boost;
            float postureSpeed = crouched && !handsOnly ? 0.66f : 1f;
            velocity.x = Mathf.MoveTowards(velocity.x, input.Horizontal * speed * postureSpeed,
                (onGround ? 44f : 13f) * Time.fixedDeltaTime);
            bool canJump = gait == LinkGait.Run || gait == LinkGait.ArmWalk;
            jumped = canJump && input.Jump && onGround && !crouched;
            if (jumped)
                velocity.y = gait == LinkGait.ArmWalk ? jumpSpeed * 0.78f : jumpSpeed;
        }
        body.linearVelocity = velocity;
        return jumped;
    }

    private LinkGait BodyGait(int owner)
    {
        int arms;
        int legs;
        switch (bodies.Form)
        {
            case LinkForm.Waist:
                arms = owner == 0 ? tethers.AttachedArms : 0;
                legs = owner == 1 ? tethers.AttachedLegs : 0;
                break;
            case LinkForm.Vertical:
                arms = tethers.IsOut(owner == 0 ? LinkPart.LeftArm : LinkPart.RightArm) ? 0 : 1;
                legs = tethers.IsOut(owner == 0 ? LinkPart.LeftLeg : LinkPart.RightLeg) ? 0 : 1;
                break;
            default:
                arms = tethers.AttachedArms;
                legs = tethers.AttachedLegs;
                break;
        }
        return ResolveGait(bodies.Form, owner, arms, legs);
    }
}
