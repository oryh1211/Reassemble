using UnityEngine;

public enum LinkPiece { Floor, Square, Diamond, Hexagon, Circle, Triangle, PressurePlate, Gate,
    MovingPlatform, Checkpoint, CameraZone, Hazard, SpawnPoint, Exit, SplitPad, Takeoff }
public enum LinkWeight { Any, Body, Part = 3 }

[DisallowMultipleComponent]
public sealed class LinkMapItem : MonoBehaviour
{
    // Serialized fields preserved verbatim for prefab compatibility.
    public LinkPiece kind;
    [Tooltip("持续压力板接受的部件")] public LinkWeight accepts;
    [Tooltip("门或升降台的信号源，默认全部有效才通电")] public LinkMapItem[] inputs = new LinkMapItem[0];
    [Tooltip("通电一次后永久开启。持续压力门请取消勾选")] public bool latch;
    [Tooltip("分裂板要求的形态")] public LinkForm form;
    [Range(0,1)] public int owner;
    [Tooltip("两块板或检查点的先后顺序")] public int order;
    [Tooltip("圆环或三角形的起跳台和落脚平台")] public LinkMapItem from, to;
    [Tooltip("升降台相对位移")] public Vector2 travel = new Vector2(0,3);
    [Min(.1f)] public float speed = 2.6f;
    [Tooltip("弧线中点水平偏移，0 为直线")] public float arcWidth;
    [Tooltip("相机偏移量，范围内平滑生效")] public Vector2 cameraOffset;
    [Range(-1,5)] public float zoom;

    [Tooltip("信号亮起前禁止收走压板部件")] public LinkMapItem keepUntil, reverseWhen, enableAfter;
    public bool passOnRelease, lowerEntry;
    [Tooltip("关联圆环完成摆荡后展开平台")] public LinkMapItem deployFrom;

    [Tooltip("CameraZone 在分屏状态下是否也应用相机偏移")] public bool affectSplitOffset;
    [Tooltip("菱形弹簧消耗后可再次击中重充，或锚点完成后可反复使用")] public bool reusable;
    [Tooltip("任意一个输入有效即通电（OR 逻辑）；取消勾选为全部有效（AND 逻辑）")] public bool anyInput;
    [Tooltip("反转输入通电结果（NOT 逻辑）")] public bool invertInput;
    [Min(0f), Tooltip("限时保持秒数（>0 时，触发或断电后保持激活指定秒数再自动复位）")] public float holdSeconds;
    [Tooltip("跟随指定 MovingPlatform 同步位移（避免受平台非均匀缩放影响）")] public LinkMapItem followPlatform;

    internal float holdRemaining;
    internal bool rearmPending, waitingRelease;
    internal bool active, saved;
    internal LinkMechanisms2D device;
    internal Collider2D zone;
    internal SpriteRenderer face;
    internal Vector2 home;
    internal Color tint;

    private LinkMovingPlatformController platformController;
    private LinkPressurePlateController plateController;
    private LinkDeployableFloorController deployController;
    private SpriteRenderer[] childRenderers;

    internal Vector2 Pos => transform.position;
    internal float Left => zone.bounds.min.x;
    internal float Right => zone.bounds.max.x;
    internal float Top => zone.bounds.max.y;
    internal bool Powered => LinkSignalRules.EvaluatePowered(this);
    internal Vector2 CurrentPos
    {
        get
        {
            if (kind == LinkPiece.MovingPlatform && platformController != null)
                return platformController.CurrentPosition;
            var body = zone ? zone.attachedRigidbody : null;
            return body && body.transform == transform ? body.position : Pos;
        }
    }

    private void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        // A child collider can share its parent's rigidbody. Never move the parent here.
        if (zone && zone.attachedRigidbody && zone.attachedRigidbody.transform == transform)
            zone.attachedRigidbody.position = position;
    }

    internal void SyncFollowPlatform()
    {
        if (!followPlatform) return;
        SetPosition(home + (followPlatform.CurrentPos - followPlatform.home));
        if (kind == LinkPiece.PressurePlate) plateController?.SyncHeldPosition(this);
    }

    internal bool Hold(bool triggered)
    {
        if (holdSeconds <= 0f || latch) return triggered;
        holdRemaining = triggered ? holdSeconds : Mathf.Max(0f, holdRemaining - Time.fixedDeltaTime);
        return holdRemaining > 0f;
    }

    internal void UpdateCountdown()
    {
        if (!active || holdSeconds <= 0f || holdRemaining <= 0f || !face || !face.enabled) return;
        LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
        float ratio = Mathf.Clamp01(holdRemaining / holdSeconds);
        ApplyMechanismBlock(drain: 1f - ratio);
        face.color = ratio < .35f
            ? Color.Lerp(plate.MechanismLive, plate.MechanismCharging, Mathf.PingPong(Time.time * 8f, 1f))
            : Color.Lerp(plate.MechanismReady, plate.MechanismLive, .45f + .55f * ratio);
    }

    internal bool Accept(LinkPart part) => kind switch
    {
        LinkPiece.Triangle => part is LinkPart.LeftArm or LinkPart.RightArm,
        LinkPiece.PressurePlate => accepts != LinkWeight.Body,
        LinkPiece.Square or LinkPiece.Diamond or LinkPiece.Hexagon or LinkPiece.Circle => true,
        _ => false
    };

    internal void Setup()
    {
        zone = GetComponent<Collider2D>();
        face = GetComponent<SpriteRenderer>();
        home = Pos;
        if (kind == LinkPiece.Checkpoint)
        {
            Transform flag = transform.Find("Flag");
            if (flag) face = flag.GetComponent<SpriteRenderer>();
        }
        if (face) tint = face.color;
        childRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        if (kind == LinkPiece.MovingPlatform)
        {
            platformController ??= new LinkMovingPlatformController();
            platformController.Init(home);
        }
        if (kind == LinkPiece.PressurePlate) plateController ??= new LinkPressurePlateController();
        if (deployFrom) deployController ??= new LinkDeployableFloorController();
    }

    internal bool Over(Collider2D other) => zone && zone.enabled && other.enabled && zone.Distance(other).isOverlapped;
    internal bool Touch(LinkBody2D b) => Over(b.Collider(0)) || (b.IsSplit && Over(b.Collider(1)));

    private void ApplyMechanismBlock(bool triggerPulse = false, float drain = 0f, bool reset = false)
    {
        if (!face || !LinkStageMaterials.IsMechanism(kind)) return;
        int badge = kind switch
        {
            LinkPiece.Square => 1,
            LinkPiece.SplitPad => owner == 0 ? 2 : 3,
            LinkPiece.PressurePlate => 4,
            _ => 0
        };
        LinkStageMaterials.SetMechanism(face, active || (!reset && device?.Attached == true),
            badge, form == LinkForm.Vertical, drain, triggerPulse, reset);
    }

    internal void Signal(bool value)
    {
        bool changed = active != value;
        active = value;
        if (!face || !LinkStageMaterials.IsMechanism(kind)) return;
        if (changed) ApplyMechanismBlock(triggerPulse: value);
        LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
        face.color = value ? plate.MechanismLive : tint;
    }

    internal void ApplyThemeStyle(LinkStylePlate plate)
    {
        plate ??= LinkStylePlate.Print;
        SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
        SpriteRenderer primary = kind == LinkPiece.Checkpoint
            ? (face ? face : transform.Find("Flag")?.GetComponent<SpriteRenderer>())
            : (face ? face : rootRenderer);

        switch (kind)
        {
            case LinkPiece.Square:
            case LinkPiece.Diamond:
            case LinkPiece.Hexagon:
            case LinkPiece.Circle:
            case LinkPiece.Triangle:
            case LinkPiece.PressurePlate:
            case LinkPiece.Checkpoint:
                tint = plate.MechanismReady;
                if (primary) primary.color = active ? plate.MechanismLive : tint;
                break;
            case LinkPiece.SplitPad:
                tint = owner == 0 ? plate.SplitPadA : plate.SplitPadB;
                if (primary) primary.color = active ? plate.MechanismLive : tint;
                break;
            case LinkPiece.Takeoff:
                tint = plate.MechanismReady;
                if (primary) primary.color = tint;
                break;
        }

        ApplyMechanismBlock(drain: active && holdSeconds > 0f && holdRemaining > 0f
            ? 1f - Mathf.Clamp01(holdRemaining / holdSeconds) : 0f);
        SpriteRenderer[] renderers = childRenderers ?? GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer sr = renderers[i];
            if (!sr || sr == rootRenderer || sr == primary) continue;
            string childName = sr.gameObject.name;
            if (kind == LinkPiece.Exit && childName == "Frame")
                sr.color = plate.MechanismLive;
            else if (kind == LinkPiece.MovingPlatform && childName == "Lift strip")
                sr.color = plate.MechanismReady;
            else if (childName == "Ink outline" || childName == "Spring" ||
                     childName == "Socket" || childName == "Contact" ||
                     childName == "Mast" || childName == "Cross")
                sr.color = plate.MechanismInk;
        }

        if (kind == LinkPiece.Floor)
            deployController?.ApplyThemeStyle(plate);
        if (device != null)
            device.ApplyThemeStyle(plate);
    }

    internal void Release() => plateController?.Release();

    internal void Restore()
    {
        holdRemaining = 0f;
        rearmPending = waitingRelease = false;
        if (followPlatform) SetPosition(home);
        switch (kind)
        {
            case LinkPiece.Square:
                Signal(holdSeconds <= 0f && saved);
                break;
            case LinkPiece.MovingPlatform:
                platformController?.Restore(this);
                break;
            case LinkPiece.PressurePlate:
                plateController?.Restore(this);
                break;
            case LinkPiece.Gate:
                LinkGateController.Apply(this, latch && saved);
                break;
            case LinkPiece.SplitPad:
                Signal(latch && saved);
                break;
            default:
                Signal(saved);
                break;
        }
        ApplyMechanismBlock(reset: true);
    }

    internal void SnapPlatformToEndIfPowered() => platformController?.SnapToEndIfPowered(this);
    internal void UpdateLanding() => deployController?.Update(this);
    internal void StepMovingPlatform(LinkBody2D bodies) => platformController?.Step(this, bodies);
    internal void StepPressurePlate(LinkBody2D bodies, LinkTethers2D tethers, bool reel) => plateController?.Step(this, bodies, tethers, reel);
    internal void StepGate(LinkBody2D bodies, LinkTethers2D tethers, bool allowOpen) => LinkGateController.Step(this, bodies, tethers, allowOpen);

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (kind == LinkPiece.CameraZone || kind == LinkPiece.Hazard || kind == LinkPiece.Exit)
        {
            Gizmos.color = kind == LinkPiece.CameraZone ? Color.cyan : kind == LinkPiece.Exit ? Color.green : Color.red;
            Gizmos.DrawWireCube(transform.position, transform.lossyScale);
        }
        if (followPlatform)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(transform.position, followPlatform.transform.position);
        }
        Gizmos.color = Color.yellow;
        foreach (var source in inputs) if (source) Gizmos.DrawLine(transform.position, source.transform.position);
        if (kind == LinkPiece.MovingPlatform)
        {
            Vector2 previous = Pos;
            for (int j = 1; j <= 24; j++)
            {
                float u = j / 24f;
                var next = Pos + travel * (.5f - .5f * Mathf.Cos(u * Mathf.PI)) + Vector2.right * (arcWidth * Mathf.Sin(u * Mathf.PI));
                Gizmos.DrawLine(previous, next); previous = next;
            }
            Gizmos.DrawWireCube(Pos + travel, transform.lossyScale);
        }
        if (kind != LinkPiece.Floor && kind != LinkPiece.Hazard)
            UnityEditor.Handles.Label(Pos + Vector2.up * .45f, name);
    }
#endif
}
