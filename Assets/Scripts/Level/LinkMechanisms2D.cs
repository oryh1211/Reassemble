using UnityEngine;

// Facade/adapter unifying tutorial marker visuals with LinkCableExtender2D and LinkAnchorMechanism2D.
internal sealed class LinkMechanisms2D
{
    private readonly LinkCableExtender2D extender = new LinkCableExtender2D();
    private readonly LinkAnchorMechanism2D anchor = new LinkAnchorMechanism2D();

    internal LinkMechanismKind Kind { get; private set; }
    internal bool Extended => Kind == LinkMechanismKind.Extender && extender.Activated;
    internal bool Activated => Kind == LinkMechanismKind.Extender ? extender.Activated : anchor.Activated;
    internal bool Attached => Kind != LinkMechanismKind.Extender && anchor.Attached;
    internal bool IsReleased => Kind != LinkMechanismKind.Extender && anchor.IsReleased;
    internal bool LandingReady => Kind != LinkMechanismKind.Extender && anchor.LandingReady;
    internal bool Traversed => Kind != LinkMechanismKind.Extender && anchor.Traversed;

    private GameObject marker;
    private PolygonCollider2D zone;
    private SpriteRenderer face;
    private Texture2D texture;
    private Sprite sprite;
    private float offset;
    private Vector2? customTarget;
    private float customGap;
    private LinkMapItem piece;
    private bool leftward;

    internal Vector2 Target => piece ? piece.Pos : customTarget ?? (Vector2.right * offset + LocalTarget);
    private Vector2 LocalTarget => Kind == LinkMechanismKind.Extender ? new Vector2(3.2f, 2.1f) :
        Kind == LinkMechanismKind.Swing ? new Vector2(6.65f, 4.65f) : new Vector2(11.8f, 3.45f);
    internal float Edge => piece
        ? (piece.from ? (leftward ? piece.from.Left : piece.from.Right) : piece.Pos.x - 2f)
        : Kind == LinkMechanismKind.Extender ? 16f : offset + 5f;
    internal float Gap => piece && piece.to ? Mathf.Max(.1f, leftward ? Edge - piece.to.Right : piece.to.Left - Edge) :
        customGap > 0 ? customGap :
        Kind == LinkMechanismKind.Extender ? 4f :
        Kind == LinkMechanismKind.Swing ? 5.1f : 6.1f;
    internal float GateX => Kind == LinkMechanismKind.Extender ? 13.3f : Edge + Gap + 2.8f;
    internal bool Accepts(LinkPart p) => piece ? piece.Accept(p) : Kind != LinkMechanismKind.Pull || p is LinkPart.LeftArm or LinkPart.RightArm;

    internal void Reset(LinkMechanismKind kind, Transform parent, float origin = 0, Vector2? target = null, float gap = 0)
    {
        anchor.Detach();
        piece = null;
        Kind = kind;
        offset = origin;
        customTarget = target;
        customGap = gap;
        leftward = false;
        extender.Reset();
        anchor.Reset(kind, face);
        if (marker) marker.SetActive(false);
        if (kind == LinkMechanismKind.None) return;
        if (!marker)
        {
            marker = new GameObject(origin == 0 ? "Tutorial mechanism" : "Crossing anchor");
            marker.transform.SetParent(parent, false);
            face = marker.AddComponent<SpriteRenderer>();
            face.sortingOrder = 1;
            zone = marker.AddComponent<PolygonCollider2D>();
            zone.isTrigger = true;
        }
        anchor.Reset(kind, face);
        marker.transform.localPosition = Target;
        LinkStageMaterials.SetMechanism(face, false);
        if (!sprite || sprite.name != "Mechanism " + kind) DrawSymbol();
        face.color = (LinkStylePlate.Current ?? LinkStylePlate.Print).MechanismReady;
        marker.SetActive(true);
    }

    internal void ApplyThemeStyle(LinkStylePlate plate)
    {
        if (!face || Kind == LinkMechanismKind.None) return;
        plate ??= LinkStylePlate.Print;
        if (Kind == LinkMechanismKind.Extender)
            face.color = extender.Activated ? plate.MechanismLive : plate.MechanismReady;
        else
            anchor.ApplyThemeStyle(plate);
    }

    internal void Bind(LinkMapItem p)
    {
        piece = p;
        Kind = p.kind == LinkPiece.Hexagon ? LinkMechanismKind.Extender :
            p.kind == LinkPiece.Circle ? LinkMechanismKind.Swing : LinkMechanismKind.Pull;
        customTarget = p.Pos;
        leftward = p.from && p.to && p.to.Pos.x < p.from.Pos.x;
        offset = (p.from ? (leftward ? p.from.Left : p.from.Right) : p.Pos.x - 2) - 5;
        customGap = p.to ? Mathf.Max(.1f, p.to.Left - Edge) : 2;
        face = p.face;
        zone = p.GetComponent<PolygonCollider2D>();
        extender.Reset(Kind == LinkMechanismKind.Extender && p.saved);
        anchor.Reset(Kind, face, Kind != LinkMechanismKind.Extender && p.saved, leftward);
    }

    internal void Unbind() => anchor.Detach();

    internal float Length(bool head, float normal) => Kind == LinkMechanismKind.Extender ? extender.Length(head, normal) : normal;
    internal float Limit(float normal) => Kind == LinkMechanismKind.Extender ? extender.Limit(normal) : normal;
    internal float Slack(float normal) => Kind == LinkMechanismKind.Extender ? extender.Slack(normal) : normal;

    internal void Detect(LinkBody2D bodies, LinkTethers2D tethers)
    {
        if (piece)
        {
            if (!piece.Powered || (piece.lowerEntry && piece.from && bodies.Body(0).position.y > piece.from.Top + 3 && !anchor.IsReleased)) return;
        }
        if (Kind == LinkMechanismKind.None) return;
        if (Kind == LinkMechanismKind.Extender)
        {
            bool wasActive = extender.Activated;
            extender.TryActivate(bodies, tethers, zone, face, Accepts, allowWhileSplit: piece != null);
            if (!wasActive && extender.Activated) LinkStageMaterials.SetMechanism(face, true, pulse: true);
            return;
        }
        anchor.Detect(bodies, tethers, zone, Target, Edge, Gap, piece, Accepts);
    }

    internal void Drive(LinkBody2D bodies, LinkControl control, bool reel)
    {
        if (Kind == LinkMechanismKind.Swing || Kind == LinkMechanismKind.Pull)
            anchor.Drive(bodies, control, reel, Target, Edge, piece);
    }

    internal string Hint(LinkForm form, bool missing, bool gate, bool past) =>
        Kind == LinkMechanismKind.Extender
            ? extender.Hint(form, missing, gate, past)
            : anchor.Hint(form, missing);

    // A single polygon defines both the trigger and the visible outline.
    private void DrawSymbol()
    {
        Dispose();
        int count = Kind == LinkMechanismKind.Extender ? 6 : Kind == LinkMechanismKind.Swing ? 48 : 3;
        float radius = Kind == LinkMechanismKind.Pull ? 1.08f : 0.79f;
        var pts = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float a = i * 2 * Mathf.PI / count + (Kind == LinkMechanismKind.Pull ? Mathf.PI / 2 : 0);
            pts[i] = radius * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
        zone.points = pts;
        const int size = 192;
        texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[size * size];
        for (int j = 0; j < pixels.Length; j++)
        {
            Vector2 p = new Vector2(j % size + 0.5f, j / size + 0.5f) / 80f - Vector2.one * 1.2f;
            bool inside = true;
            for (int k = 0; k < count; k++)
            {
                Vector2 d = pts[(k + 1) % count] - pts[k], r = p - pts[k];
                if (d.x * r.y < d.y * r.x) { inside = false; break; }
            }
            if (!inside) continue;
            float x = Mathf.Abs(p.x), y = p.y;
            bool ink;
            if (Kind == LinkMechanismKind.Extender)
                ink = (Mathf.Abs(y) < .045f && x < .48f) ||
                    (x > .26f && x < .51f && Mathf.Abs(Mathf.Abs(y) + x - .5f) < .065f);
            else if (Kind == LinkMechanismKind.Swing)
                ink = Mathf.Abs(p.magnitude - .4f) < .065f || p.magnitude < .135f;
            else
                ink = x < .33f && (Mathf.Abs(y + x - .43f) < .075f || Mathf.Abs(y + x - .10f) < .075f);
            pixels[j] = ink ? new Color32(21, 25, 36, 255) : new Color32(255, 255, 255, 255);
        }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, 80, 0, SpriteMeshType.FullRect);
        sprite.name = "Mechanism " + Kind;
        face.sprite = sprite;
    }

    internal void Dispose()
    {
        if (sprite) Object.Destroy(sprite);
        if (texture) Object.Destroy(texture);
    }
}
