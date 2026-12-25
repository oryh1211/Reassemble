using UnityEngine;

internal sealed class LinkPrototypeView2D
{
    // 15 source pixels at 50 pixels/unit. Never derive art size from the physics circle.
    internal const float HeadDisplayDiameter = 15f / 50f;
    private readonly SpriteRenderer head;
    private readonly InkRope headRope;
    internal static readonly Color Ink = LinkPalette.Ink;
    private static readonly string[] Names = { "HEAD", "LEFT ARM", "RIGHT ARM", "LEFT LEG", "RIGHT LEG" };

    private readonly SpriteRenderer[] art = new SpriteRenderer[LinkTethers2D.Count];
    private readonly InkRope[] rope = new InkRope[LinkTethers2D.Count];
    private readonly SpriteRenderer[] aimGuide = new SpriteRenderer[4];
    private readonly InkRope bodyRope;
    private readonly LimbTrail[] trails = new LimbTrail[LinkTethers2D.Count];
    private readonly LinkSpriteAnimation2D animation;
    private Sprite square;
    private Sprite disc;
    private Material spriteMaterial;
    private Material characterMaterial;
    private Material ropeMaterial;

    public PhysicsMaterial2D Surface { get; private set; }

    public LinkPrototypeView2D(Transform root, Texture2D atlas)
    {
        MakeArt();
        Material fill = characterMaterial ?? spriteMaterial;
        animation = new LinkSpriteAnimation2D(root, atlas, fill);
        disc = animation.CreateHead(HeadDisplayDiameter);
        head = MakeSprite("HEAD", root, disc, Ink, 4, fill);
        headRope = new InkRope("HEAD rope", root, ropeMaterial);
        for (int index = 1; index < art.Length; index++)
        {
            art[index] = MakeSprite(Names[index], root, square, Ink, 4, fill);
            rope[index] = new InkRope(Names[index] + " rope", root, ropeMaterial);
        }
        bodyRope = new InkRope("Elastic body rope", root, ropeMaterial);
        for (int i = 0; i < aimGuide.Length; i++)
        {
            aimGuide[i] = MakeSprite("Aim guide " + i, root, square, LinkPalette.Scarlet, 3);
            aimGuide[i].enabled = false;
        }
        for (int i = 0; i < trails.Length; i++)
            trails[i] = new LimbTrail(this, root, i);
    }

    internal bool Opening { get; set; }
    public void Reset()
    {
        animation.Reset();
        ClearTrails();
    }

    private void ClearTrails()
    {
        foreach (var trail in trails) trail.Clear();
    }

    public void Render(LinkBody2D bodies, LinkTethers2D tethers, LinkMovement2D movement,
        LinkPart selected, Vector2 aimOrigin, Vector2 direction, bool hasAim, float slack, float limit)
    {
        animation.Render(bodies, tethers, movement);
        Vector2 a = bodies.Body(0).transform.position;
        Vector2 b = bodies.Body(1).transform.position;
        bool vertical = bodies.Form == LinkForm.Vertical;
        if (vertical)
        {
            Vector2 anchorA = a + bodies.RopeOffset(0);
            Vector2 anchorB = b + bodies.RopeOffset(1);
            float tension = Mathf.InverseLerp(slack, limit, (anchorB - anchorA).magnitude);
            bodyRope.Draw(anchorA, anchorB, 0.056f, tension,
                Color.Lerp(LinkPalette.Cobalt, (LinkStylePlate.Current ?? LinkStylePlate.Print).Accent, tension));
        }
        else bodyRope.Hide();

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
            sprite.enabled = tethers.IsOut(kind);
            if (!sprite.enabled)
            {
                rope[index].Hide();
                trails[index].Clear();
                continue;
            }

            Rigidbody2D shot = tethers.Projectile(kind);
            Transform projectile = shot.transform;
            sprite.sprite = animation.LimbProjectile(kind);
            sprite.transform.SetPositionAndRotation(projectile.position, projectile.rotation);
            Vector3 sourceSize = sprite.sprite.bounds.size;
            sprite.transform.localScale = new Vector3(size.x / sourceSize.x, size.y / sourceSize.y, 1f);
            Vector2 from = Opening && tethers.AttachedLegs == 0 ? origin + Vector2.down * .46f : origin + mount;
            rope[index].DrawPart(from, projectile.position, tethers.GetRopeLength(kind), kind == selected);
            trails[index].Sample(sprite, owner, shot.linearVelocity.sqrMagnitude);
        }

        bool aiming = hasAim && !tethers.IsOut(selected);
        Vector2 side = Vector2.Perpendicular(direction);
        for (int i = 0; i < aimGuide.Length; i++)
        {
            SpriteRenderer dash = aimGuide[i];
            dash.enabled = aiming;
            if (!aiming) continue;
            Vector2 start = aimOrigin + direction * (0.15f + i * 0.22f) + side * (i % 2 == 0 ? -0.007f : 0.007f);
            DrawBar(dash, start, start + direction * (0.10f + i * 0.02f), 0.016f + i * 0.005f);
        }
    }

    private void RenderHead(LinkBody2D bodies, LinkTethers2D tethers, LinkPart selected)
    {
        const LinkPart kind = LinkPart.Head;
        int owner = tethers.Owner(kind);
        Vector2 mount = (Vector2)bodies.Body(owner).transform.position + tethers.Mount(kind);
        // A single unit-scale renderer across seated and thrown poses.
        head.transform.localScale = Vector3.one;
        head.color = Ink;
        if (tethers.IsOut(kind))
        {
            Rigidbody2D shot = tethers.Projectile(kind);
            Vector2 projectile = shot.transform.position;
            head.transform.position = projectile;
            Vector2 from = Opening ? (Vector2)bodies.Body(0).transform.position + Vector2.down * .46f : mount;
            headRope.DrawPart(from, projectile, tethers.GetRopeLength(kind), kind == selected);
            trails[0].Sample(head, owner, shot.linearVelocity.sqrMagnitude);
        }
        else
        {
            headRope.Hide();
            trails[0].Clear();
            Vector2 center = animation.SeatedHeadPosition ?? mount;
            head.transform.position = center;
        }
    }

    internal static Color PartColor(LinkPart kind, LinkPart selected, int owner)
    {
        if (kind == LinkPart.Head)
            return Ink;
        return kind == selected ? LinkPalette.Scarlet : owner == 1 ? LinkPalette.Cobalt : Ink;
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
        else
        {
            Shader ink = Resources.Load<Shader>("InkSprite");
            if (ink && ink.isSupported)
            {
                characterMaterial = new Material(ink);
                characterMaterial.SetVector("_Ink", LinkPalette.ShaderGamma(Ink));
                characterMaterial.SetVector("_Paper", LinkPalette.ShaderGamma(LinkPalette.Paper));
                characterMaterial.SetVector("_Accent", LinkPalette.ShaderGamma(LinkPalette.Scarlet));
            }
        }
        Shader line = Shader.Find("Sprites/Default");
        ropeMaterial = line ? new Material(line) : spriteMaterial;
    }

    private SpriteRenderer MakeSprite(string objectName, Transform parent, Sprite sprite, Color color, int order, Material fill = null)
    {
        GameObject art = new GameObject(objectName);
        art.transform.SetParent(parent, false);
        SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = order;
        Material material = fill ?? spriteMaterial;
        if (material != null) renderer.sharedMaterial = material;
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

    private sealed class InkRope
    {
        private readonly Vector3[] points = new Vector3[9];
        private readonly LineRenderer main, fringe;
        private readonly int seed;

        internal InkRope(string name, Transform root, Material material)
        {
            var taper = new AnimationCurve(new Keyframe(0f, 0.55f),
                new Keyframe(0.5f, 1.15f), new Keyframe(1f, 0.55f));
            main = MakeLine(name, root, 2);
            fringe = MakeLine("Scarlet offset", main.transform, 1);
            seed = main.GetInstanceID();

            LineRenderer MakeLine(string label, Transform parent, int order)
            {
                var line = new GameObject(label).AddComponent<LineRenderer>();
                line.transform.SetParent(parent, false);
                line.enabled = false;
                line.useWorldSpace = true;
                line.positionCount = points.Length;
                line.numCapVertices = line.numCornerVertices = 2;
                line.widthCurve = taper;
                line.sortingOrder = order;
                line.sharedMaterial = material;
                return line;
            }
        }

        internal void Hide()
        {
            main.enabled = fringe.enabled = false;
        }

        internal void DrawPart(Vector2 from, Vector2 to, float maxLen, bool selected)
        {
            float tension = maxLen > 0.05f ? Mathf.InverseLerp(maxLen * 0.55f, maxLen, (to - from).magnitude) : 1f;
            Draw(from, to, selected ? 0.056f : 0.036f, tension,
                Color.Lerp(LinkPalette.InkSoft, (LinkStylePlate.Current ?? LinkStylePlate.Print).Accent, Mathf.SmoothStep(0.6f, 1f, tension)));
        }

        internal void Draw(Vector2 from, Vector2 to, float width, float tension, Color color)
        {
            Vector2 delta = to - from;
            Vector2 normal = Vector2.Perpendicular(delta.normalized);
            float sag = (1f - tension) * Mathf.Min(0.28f, delta.magnitude * 0.18f);
            int tick = Mathf.FloorToInt(Time.time * 10f);
            points[0] = from;
            points[points.Length - 1] = to;
            for (int i = 1; i < points.Length - 1; i++)
            {
                float t = (float)i / (points.Length - 1);
                float wobble = 0.015f * LinkComicArt.InkNoise(seed, tick, i);
                points[i] = from + delta * t + (Vector2.down * sag + normal * wobble) * (4f * t * (1f - t));
            }
            Paint(main, width, color);
            fringe.enabled = tension > 0.65f;
            if (!fringe.enabled) return;

            float jitter = LinkComicArt.InkNoise(seed, Mathf.FloorToInt(Time.time * 12f), 0);
            Vector3 shift = normal * (Mathf.Sign(jitter) * Mathf.Lerp(0.03f, 0.065f, Mathf.Abs(jitter)));
            for (int i = 0; i < points.Length; i++) points[i] += shift;
            float alpha = Mathf.Lerp(0.45f, 0.85f, (tension - 0.65f) / 0.35f);
            Paint(fringe, width, LinkPalette.WithAlpha((LinkStylePlate.Current ?? LinkStylePlate.Print).Accent, alpha));
        }

        private void Paint(LineRenderer line, float width, Color color)
        {
            line.widthMultiplier = width;
            line.startColor = line.endColor = color;
            line.SetPositions(points);
            line.enabled = true;
        }
    }

    private sealed class LimbTrail
    {
        private const float Interval = 1f / 12f;
        private readonly SpriteRenderer[] ghosts = new SpriteRenderer[3];
        private int newest, count;
        private float stepClock;

        internal LimbTrail(LinkPrototypeView2D view, Transform root, int index)
        {
            for (int i = 0; i < ghosts.Length; i++)
            {
                ghosts[i] = view.MakeSprite("Afterimage " + index + "_" + i, root, null, Ink, 2);
                ghosts[i].enabled = false;
            }
        }

        internal void Clear()
        {
            stepClock = 0f;
            if (count == 0) return;
            foreach (var ghost in ghosts) ghost.enabled = false;
            newest = count = 0;
        }

        internal void Sample(SpriteRenderer source, int owner, float speedSquared)
        {
            stepClock += Time.deltaTime;
            if (stepClock < Interval) return;
            int ticks = Mathf.FloorToInt(stepClock / Interval);
            stepClock %= Interval;
            if (speedSquared <= 6.25f)
            {
                while (count > 0 && ticks-- > 0)
                {
                    count--;
                    ghosts[(newest + count) % ghosts.Length].enabled = false;
                }
                return;
            }

            // The renderers themselves hold the three snapshots. Undo slip before aging.
            Vector3 slip = new Vector3(0.03f, -0.02f, 0f);
            if (count > 0) ghosts[newest].transform.position -= slip;
            newest = (newest + ghosts.Length - 1) % ghosts.Length;
            count = Mathf.Min(count + 1, ghosts.Length);
            SpriteRenderer next = ghosts[newest];
            Transform tr = source.transform;
            next.sprite = source.sprite;
            next.transform.SetPositionAndRotation(tr.position + slip, tr.rotation);
            next.transform.localScale = tr.localScale;
            next.color = LinkPalette.WithAlpha(owner == 1 ? LinkPalette.Cobalt : LinkPalette.Scarlet, 0.34f);
            next.enabled = true;
            if (count >= 2) ghosts[(newest + 1) % ghosts.Length].color = LinkPalette.WithAlpha(Ink, 0.24f);
            if (count == 3) ghosts[(newest + 2) % ghosts.Length].color = LinkPalette.WithAlpha(Ink, 0.12f);
        }
    }

    public void Dispose()
    {
        animation.Dispose();
        Object.Destroy(square);
        Object.Destroy(disc);
        Object.Destroy(characterMaterial);
        if (ropeMaterial != spriteMaterial) Object.Destroy(ropeMaterial);
        Object.Destroy(spriteMaterial);
        Object.Destroy(Surface);
    }
}
