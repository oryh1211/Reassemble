using UnityEngine;

internal sealed class LinkPrototypeView2D
{
    // 15 source pixels at 50 pixels/unit. Never derive art size from the physics circle.
    internal const float HeadDisplayDiameter = 15f / 50f;
    private readonly SpriteRenderer head;
    private readonly SpriteRenderer headRope;
    internal static readonly Color Ink = new Color32(28,42,67,255);
    private static readonly Color Teal = new Color32(6, 133, 130, 255);
    private static readonly Color Gold = new Color32(232, 104, 8, 255);
    private static readonly Color Muted = new Color32(69, 88, 128, 255);
    private static readonly string[] Names = { "HEAD", "LEFT ARM", "RIGHT ARM", "LEFT LEG", "RIGHT LEG" };

    private readonly SpriteRenderer[] art = new SpriteRenderer[LinkTethers2D.Count];
    private readonly SpriteRenderer[] rope = new SpriteRenderer[LinkTethers2D.Count];
    private readonly SpriteRenderer aimGuide;
    private readonly SpriteRenderer bodyRope;
    private readonly LinkSpriteAnimation2D animation;
    private Sprite square;
    private Sprite disc;
    private Material spriteMaterial;

    public PhysicsMaterial2D Surface { get; private set; }

    public LinkPrototypeView2D(Transform root, Texture2D atlas)
    {
        MakeArt();
        animation = new LinkSpriteAnimation2D(root, atlas, spriteMaterial);
        disc = animation.CreateHead(HeadDisplayDiameter);
        head = MakeSprite("HEAD", root, disc, Ink, 4);
        headRope = MakeSprite("HEAD rope", root, square, Muted, 2);
        for (int index = 1; index < art.Length; index++)
        {
            art[index] = MakeSprite(Names[index], root, square, Ink, 4);
            rope[index] = MakeSprite(Names[index] + " rope", root, square, Muted, 2);
        }
        aimGuide = MakeSprite("Aim guide", root, square, Gold, 3);
        bodyRope = MakeSprite("Elastic body rope", root, square, Teal, 2);

    }

    internal bool Opening { get; set; }
    public void Reset() => animation.Reset();

    public void Render(LinkBody2D bodies, LinkTethers2D tethers, LinkMovement2D movement,
        LinkPart selected, Vector2 aimOrigin, Vector2 direction, bool hasAim, float slack, float limit)
    {
        animation.Render(bodies, tethers, movement);
        Vector2 a = bodies.Body(0).transform.position;
        Vector2 b = bodies.Body(1).transform.position;
        bool vertical = bodies.Form == LinkForm.Vertical;
        bodyRope.enabled = vertical;
        if (vertical)
        {
            Vector2 anchorA = a + bodies.RopeOffset(0);
            Vector2 anchorB = b + bodies.RopeOffset(1);
            DrawBar(bodyRope, anchorA, anchorB, 0.046f);
            bodyRope.color = Color.Lerp(Teal, Gold, Mathf.InverseLerp(slack, limit, (anchorB - anchorA).magnitude));
        }

        RenderHead(bodies, tethers, selected);
        for (int index = 1; index < art.Length; index++)
        {
            LinkPart kind = (LinkPart)index;
            int owner = tethers.Owner(kind);
            Rigidbody2D driver = bodies.Body(owner);
            Vector2 origin = driver.transform.position;
            Vector2 mount = tethers.Mount(kind);
            SpriteRenderer sprite = art[index];
            Vector2 size = tethers.Size(kind);
            sprite.color = PartColor(kind, selected, owner);
            rope[index].enabled = tethers.IsOut(kind);
            sprite.enabled = rope[index].enabled;
            if (!sprite.enabled) continue;

            Transform projectile = tethers.Projectile(kind).transform;
            sprite.sprite = animation.LimbProjectile(kind);
            sprite.transform.SetPositionAndRotation(projectile.position, projectile.rotation);
            Vector3 sourceSize = sprite.sprite.bounds.size;
            sprite.transform.localScale = new Vector3(size.x / sourceSize.x, size.y / sourceSize.y, 1f);
            DrawBar(rope[index], Opening && tethers.AttachedLegs == 0 ? origin + Vector2.down * .46f : origin + mount, projectile.position, kind == selected ? 0.04f : 0.025f);
        }

        aimGuide.enabled = hasAim && !tethers.IsOut(selected);
        if (aimGuide.enabled)
            DrawBar(aimGuide, aimOrigin + direction * 0.15f, aimOrigin + direction * 0.97f, 0.025f);
    }

    private void RenderHead(LinkBody2D bodies, LinkTethers2D tethers, LinkPart selected)
    {
        const LinkPart kind = LinkPart.Head;
        int owner = tethers.Owner(kind);
        Vector2 mount = (Vector2)bodies.Body(owner).transform.position + tethers.Mount(kind);
        // A single unit-scale renderer across seated and thrown poses.
        head.transform.localScale = Vector3.one;
        head.color = Ink;
        headRope.enabled = tethers.IsOut(kind);
        if (headRope.enabled)
        {
            Vector2 projectile = tethers.Projectile(kind).transform.position;
            head.transform.position = projectile;
            DrawBar(headRope, Opening ? (Vector2)bodies.Body(0).transform.position + Vector2.down * .46f : mount, projectile, kind == selected ? 0.04f : 0.025f);
        }
        else
        {
            Vector2 center = animation.SeatedHeadPosition ?? mount;
            head.transform.position = center;
        }
    }

    internal static Color PartColor(LinkPart kind, LinkPart selected, int owner)
    {
        if (kind == LinkPart.Head)
            return Ink;
        return kind == selected ? Gold : owner == 1 ? Teal : Ink;
    }

    private void MakeArt()
    {
        Texture2D white = Texture2D.whiteTexture;
        square = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            Vector2.one * 0.5f, white.width, 0, SpriteMeshType.FullRect);

        Surface = new PhysicsMaterial2D("Link player surface") { friction = 0.32f, bounciness = 0f };
        var pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        if (pipeline != null && pipeline.GetType().Name == "UniversalRenderPipelineAsset")
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlit != null)
                spriteMaterial = new Material(unlit);
        }
    }

    private SpriteRenderer MakeSprite(string objectName, Transform parent, Sprite sprite, Color color, int order)
    {
        GameObject art = new GameObject(objectName);
        art.transform.SetParent(parent, false);
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        if (spriteMaterial != null)
            renderer.sharedMaterial = spriteMaterial;
        return renderer;
    }

    private static void DrawBar(SpriteRenderer sprite, Vector2 from, Vector2 to, float width)
    {
        Vector2 delta = to - from;
        Transform bar = sprite.transform;
        bar.localPosition = (from + to) * 0.5f;
        bar.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        bar.localScale = new Vector3(delta.magnitude, width, 1f);
    }

    public void Dispose()
    {
        animation.Dispose();
        Object.Destroy(square);
        Object.Destroy(disc);
        Object.Destroy(spriteMaterial);
        Object.Destroy(Surface);
    }
}
