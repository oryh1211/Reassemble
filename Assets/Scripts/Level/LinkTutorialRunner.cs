using UnityEngine;

internal enum LinkSwitchShape { Square, Diamond }

// Runs the built-in scene layout for the prologue floor and tutorial stages 1-8.
internal sealed class LinkTutorialRunner
{
    private static LinkStylePlate ActivePlate => LinkStylePlate.Current ?? LinkStylePlate.Print;

    private readonly Transform root;
    private readonly GameObject gate;
    private readonly Collider2D switchZone;
    private readonly SpriteRenderer switchArt;
    private readonly Collider2D hazardZone;
    private readonly Collider2D finishZone;
    private readonly LinkSwitchShape standardShape;
    private readonly LinkSwitchShape springShape;
    private readonly SpriteRenderer[] pads = new SpriteRenderer[2];
    private readonly SpriteRenderer[] exitMarkers = new SpriteRenderer[3];
    private readonly bool[] padSeated = new bool[2];
    private readonly System.Collections.Generic.List<SpriteRenderer> springCoils = new System.Collections.Generic.List<SpriteRenderer>();

    private SpriteRenderer stripe;
    private Transform springIcon;
    private LinkForm currentForm;
    private int arms;
    private bool paired, boosted, missing, pastEdge, airborne, tunnelDone, springCharging, springReady;

    internal readonly LinkMechanisms2D Mechanisms = new LinkMechanisms2D();
    internal bool Hit { get; private set; }
    internal bool AtExitReady { get; private set; }
    internal bool ExitReadyForPortal { get; private set; }
    internal bool Complete { get; private set; }
    internal float CompletedAt { get; private set; }
    internal bool GateOpen => !gate.activeSelf;
    internal LinkForm CurrentForm => currentForm;

    internal LinkTutorialRunner(
        Transform root,
        GameObject gate,
        Collider2D switchZone,
        SpriteRenderer switchArt,
        Collider2D hazardZone,
        Collider2D finishZone,
        LinkSwitchShape standardShape,
        LinkSwitchShape springShape)
    {
        this.root = root;
        this.gate = gate;
        this.switchZone = switchZone;
        this.switchArt = switchArt;
        this.hazardZone = hazardZone;
        this.finishZone = finishZone;
        this.standardShape = standardShape;
        this.springShape = springShape;
    }

    internal bool Waist(LinkLevelSpec spec) =>
        spec.Tutorial != null && (spec.Tutorial.PadForm == LinkForm.Waist || (spec.Tutorial.HasWaistRelay && !tunnelDone));

    internal bool Sprint(LinkLevelSpec spec) => spec.Tutorial != null && spec.Tutorial.RequiresSprint;
    internal LinkForm Required(LinkLevelSpec spec) => Waist(spec) ? LinkForm.Waist : LinkForm.Vertical;
    internal float Edge(LinkLevelSpec spec) => spec.Tutorial != null ? spec.Tutorial.Edge : 8f;
    internal float Gap(LinkLevelSpec spec) => spec.Tutorial != null ? spec.Tutorial.Gap : 1.5f;
    internal float ExitX(LinkLevelSpec spec) => Edge(spec) + Gap(spec) + 5f;
    internal float PadX(LinkLevelSpec spec, int i) =>
        Waist(spec) ? 5.4f + i * 3.6f : (i == 0 ? spec.Tutorial.Pad0X : spec.Tutorial.Pad1X);
    internal Vector2 Target(LinkLevelSpec spec) =>
        spec.Tutorial != null && spec.Tutorial.UsesMechanism ? Mechanisms.Target : new Vector2(3.2f, 2.1f);

    internal bool Accepts(LinkLevelSpec spec, LinkPart part) =>
        spec.Tutorial == null || !spec.Tutorial.UsesMechanism || Mechanisms.Accepts(part);

    internal void MarkSpringReadyVisual()
    {
        if (!springReady) LinkStageMaterials.SetMechanism(switchArt, true, pulse: true);
        springCharging = false;
        springReady = true;
        if (switchArt) switchArt.color = ActivePlate.MechanismLive;
    }

    internal void ApplyThemeStyle(LinkStylePlate plate)
    {
        plate ??= LinkStylePlate.Print;
        if (switchArt)
        {
            switchArt.color = !Hit
                ? plate.MechanismReady
                : (springCharging && !springReady ? plate.MechanismCharging : plate.MechanismLive);
        }
        for (int i = 0; i < springCoils.Count; i++)
            if (springCoils[i]) springCoils[i].color = plate.MechanismInk;
        if (stripe) stripe.color = plate.MechanismReady;
        for (int i = 0; i < exitMarkers.Length; i++)
            if (exitMarkers[i]) exitMarkers[i].color = plate.MechanismLive;
        for (int i = 0; i < pads.Length; i++)
            if (pads[i]) pads[i].color = padSeated[i] ? plate.MechanismLive : (i == 0 ? plate.SplitPadA : plate.SplitPadB);
        Mechanisms.ApplyThemeStyle(plate);
    }

    internal void Reset(LinkLevelSpec spec, LinkSpringBonus2D spring)
    {
        root.gameObject.SetActive(true);
        if (!stripe)
        {
            stripe = Mark("Takeoff");
            pads[0] = Mark("Pad WASD");
            pads[1] = Mark("Pad arrows");
            string[] sides = { "Left", "Right", "Top" };
            for (int i = 0; i < sides.Length; i++)
            {
                Transform marker = root.Find("Exit Marker " + sides[i]);
                exitMarkers[i] = marker ? marker.GetComponent<SpriteRenderer>() : null;
            }
        }

        LinkTutorialSpec tut = spec.Tutorial;
        bool deviceTutorial = tut != null && tut.UsesMechanism;
        Mechanisms.Reset(tut != null ? tut.Mechanism : LinkMechanismKind.None, root);
        switchZone.gameObject.SetActive(!spec.IsPrologue && !deviceTutorial);
        stripe.gameObject.SetActive(!spec.IsPrologue);
        spring.Reset();
        tunnelDone = pastEdge = false;
        foreach (var marker in exitMarkers)
            if (marker) marker.enabled = false;
        if (finishZone && finishZone.TryGetComponent<SpriteRenderer>(out var finishFace))
            finishFace.enabled = false;
        AtExitReady = ExitReadyForPortal = false;
        Complete = Hit = paired = boosted = missing = springCharging = springReady = false;
        padSeated[0] = padSeated[1] = false;
        currentForm = LinkForm.Whole;
        gate.SetActive(!spec.IsPrologue);

        float edge = Edge(spec);
        float gap = Gap(spec);
        float exitX = ExitX(spec);
        Vector2 target = Target(spec);

        Place(gate.transform, tut != null ? tut.GateX : 5.3f, 4f, 0.38f, 8f);
        Place(root.Find("Black Floor - Entry"), (edge - 7f) / 2f, -0.45f, edge + 7f, 0.9f);
        Place(root.Find("Black Floor - Exit"), exitX, -0.45f, 10f, 0.9f);
        Transform tunnel = root.Find("Black Low Passage");
        tunnel.gameObject.SetActive(tut != null && tut.HasLowPassage);
        Place(tunnel, 5.9f, 1.55f, 2.8f, 0.76f);
        Place(switchZone.transform, target.x, target.y, 1.05f, 1.05f);
        ConfigureSwitch(tut != null ? tut.SwitchMode : LinkSwitchMode.Standard);
        LinkStageMaterials.SetMechanism(switchArt, false, tut?.SwitchMode == LinkSwitchMode.Spring ? 0 : 1);
        Place(hazardZone.transform, edge + gap / 2f, -1.22f, gap, 2f);
        Place(finishZone.transform, exitX, 1.1f, 2.6f, 2.2f);
        Place(root.Find("Exit Marker Left"), exitX - 1.3f, 1.1f, 0.1f, 2.2f);
        Place(root.Find("Exit Marker Right"), exitX + 1.3f, 1.1f, 0.1f, 2.2f);
        Place(root.Find("Exit Marker Top"), exitX, 2.2f, 2.7f, 0.1f);
        Place(stripe.transform, edge - 0.48f, 0.04f, 0.88f, 0.09f);

        bool showPads = tut != null && tut.HasPads;
        for (int i = 0; i < 2; i++)
        {
            pads[i].gameObject.SetActive(showPads);
            LinkStageMaterials.SetMechanism(pads[i], false, 2 + i, Required(spec) == LinkForm.Vertical);
            if (showPads)
                Place(pads[i].transform, PadX(spec, i), 0.055f, 1.5f, 0.11f);
        }
        ApplyThemeStyle(ActivePlate);

        Physics2D.SyncTransforms();
    }

    internal bool Step(LinkLevelSpec spec, LinkBody2D bodies, LinkTethers2D tethers, LinkSpringBonus2D spring, bool interact = false)
    {
        AtExitReady = false;
        if (Touches(bodies, 0, hazardZone) || (bodies.IsSplit && Touches(bodies, 1, hazardZone))) return true;

        LinkTutorialSpec tut = spec.Tutorial;
        float edge = Edge(spec);
        float gap = Gap(spec);
        bool deviceTutorial = tut != null && tut.UsesMechanism;
        LinkSwitchMode switchMode = tut != null ? tut.SwitchMode : LinkSwitchMode.Standard;

        currentForm = bodies.Form;
        arms = tethers.AttachedArms;
        airborne = !bodies.IsGrounded(0);
        pastEdge = bodies.Body(0).position.x > edge;
        missing = !tethers.HeadSeated || tethers.AttachedArms < 2 || tethers.AttachedLegs < 2;

        if (deviceTutorial)
        {
            Mechanisms.Detect(bodies, tethers);
            Hit = Mechanisms.Activated;
            if (Mechanisms.Traversed) gate.SetActive(false);
        }

        for (int i = 0; !deviceTutorial && !Hit && i < LinkTethers2D.Count; i++)
        {
            LinkPart part = (LinkPart)i;
            if (Accepts(spec, part) && tethers.IsOut(part) && tethers.ProjectileCollider(part).Distance(switchZone).isOverlapped)
            {
                Hit = true;
                if (switchMode == LinkSwitchMode.Spring) spring.Activate();
                springCharging = spring.Active;
                LinkStylePlate plate = ActivePlate;
                switchArt.color = springCharging ? plate.MechanismCharging : plate.MechanismLive;
                LinkStageMaterials.SetMechanism(switchArt, true, switchMode == LinkSwitchMode.Spring ? 0 : 1, pulse: true);
            }
        }

        bool gateUsesSwitchOrPads = !deviceTutorial || tut.Mechanism == LinkMechanismKind.Extender;
        if (gateUsesSwitchOrPads && Hit && !GateOpen)
        {
            bool both = true;
            if (tut != null && tut.HasPads)
            {
                LinkForm required = Required(spec);
                LinkStylePlate plate = ActivePlate;
                for (int i = 0; i < 2; i++)
                {
                    bool seated = bodies.Form == required && bodies.IsGrounded(i) &&
                        Mathf.Abs(bodies.Body(i).position.x + bodies.LateralOffset(i) - PadX(spec, i)) <= .75f;
                    if (seated != padSeated[i])
                        LinkStageMaterials.SetMechanism(pads[i], seated, 2 + i, required == LinkForm.Vertical, pulse: seated);
                    padSeated[i] = seated;
                    pads[i].color = seated ? plate.MechanismLive : (i == 0 ? plate.SplitPadA : plate.SplitPadB);
                    both &= seated;
                }
            }
            if (both && tut != null && tut.HasWaistRelay && !tunnelDone)
            {
                tunnelDone = true;
                for (int i = 0; i < 2; i++)
                {
                    Place(pads[i].transform, PadX(spec, i), 0.055f, 1.5f, 0.11f);
                    LinkStageMaterials.SetMechanism(pads[i], padSeated[i], 2 + i, Required(spec) == LinkForm.Vertical);
                }
            }
            else if (both && (switchMode != LinkSwitchMode.Spring || spring.Ready))
            {
                paired = true;
                gate.SetActive(false);
            }
        }

        float x = bodies.Body(0).position.x;
        bool sprint = Sprint(spec);
        if (sprint && GateOpen && x > edge && x < edge + gap && !bodies.IsSplit &&
            tethers.AttachedArms < 2 && !bodies.IsGrounded(0))
            boosted = true;
        if (sprint && x > edge + gap && !boosted && bodies.IsGrounded(0)) return true;

        ExitReadyForPortal = GateOpen && !bodies.IsSplit && !missing &&
            (!sprint || boosted) && (switchMode != LinkSwitchMode.Spring || spring.Used);
        AtExitReady = ExitReadyForPortal && !airborne && Touches(bodies, 0, finishZone);
        if (AtExitReady && interact)
        {
            Complete = true;
            CompletedAt = Time.time;
            bodies.Body(0).linearVelocity = Vector2.zero;
        }
        return false;
    }

    internal float JumpSpeed(LinkLevelSpec spec, float standard, float bonus, LinkBody2D bodies, LinkSpringBonus2D spring)
    {
        float x = bodies.Body(0).position.x;
        float edge = Edge(spec);
        return spring.Speed(standard, bonus, GateOpen && !bodies.IsSplit && x >= edge - 1.25f && x <= edge + 0.3f);
    }

    internal string Hint(LinkLevelSpec spec, bool split, LinkSpringBonus2D spring)
    {
        if (Complete) return spec.CompleteMessage;
        if (AtExitReady) return "纸洞已撕开！按 F 穿越到下一关";
        LinkTutorialSpec tut = spec.Tutorial;
        if (tut != null && tut.UsesMechanism)
            return Mechanisms.Hint(currentForm, missing, GateOpen, pastEdge);

        LinkSwitchMode switchMode = tut != null ? tut.SwitchMode : LinkSwitchMode.Standard;
        LinkSwitchShape shape = switchMode == LinkSwitchMode.Spring ? springShape : standardShape;
        bool waist = Waist(spec);
        bool hasRelay = tut != null && tut.HasWaistRelay;
        bool sprint = Sprint(spec);

        if (!Hit)
        {
            string shapeText = shape == LinkSwitchShape.Diamond ? "菱形" : "方块";
            if (missing) return "扔偏了？按住右键收回。收头先按 1，换个部件也行！";
            if (switchMode == LinkSwitchMode.Spring) return "弹簧欠拍！1–5 任选头、手或脚，左键砸中橙色" + shapeText;
            return "谁去敲门？1–5 任选头、手或脚，瞄准橙色" + shapeText + "上沿按左键";
        }
        if (!paired && missing) return "谁还在外面？按住右键收回，收头先按 1";
        if (!paired && waist && split && currentForm == LinkForm.Waist) return "钻过矮道，上身踩紫板，下身踩蓝板。别串岗！";
        if (!paired && waist) return "腰借我折一下。按 E 上下分裂，钻过矮道";
        if (!paired && hasRelay && split && currentForm == LinkForm.Waist) return "换个切法！矮道右侧靠拢按 E 合体，再按 Q 左右分裂";
        if (!paired && spring.Active && !waist && currentForm == LinkForm.Vertical)
            return spring.Ready ? "绷住了！左身踩紫板，右身踩蓝板" : "左紫右蓝，往两边拉到满格。考验感情的时候到了！";
        if (!paired) return split && currentForm == LinkForm.Vertical
            ? "左身踩紫板，右身踩蓝板。谁先松脚谁洗碗！"
            : "一个人也能双排。按 Q 左右分裂，左紫右蓝";
        if (split) return waist ? "腰呢？矮道右侧靠拢，按 E 接回去" : "破镜重圆！两半靠拢按 Q 合体" + (switchMode == LinkSwitchMode.Spring ? "，保留弹力" : "");
        if (airborne && (pastEdge || spring.Used)) return "人在天上，手别乱收！按住 D，落地再说";
        if (spring.Used && !pastEdge) return "弹簧只管一跳。按 R 重来，这次踩准橙线！";
        if (sprint && !boosted && arms == 2) return "甩手就能提速！按 2 或 3，左键往右前方扔，落地再收";
        if (switchMode == LinkSwitchMode.Spring && !spring.Used) return "弹射名额仅一次！按住 D 助跑，橙线按 Space 起飞";
        if (sprint && !boosted) return "趁手还没回来！按住 D 助跑，橙线按 Space 起跳";
        if (missing) return "传送门要查缺勤。按住右键收齐部件再穿越";
        return pastEdge ? "腿没白长！往右进传送门" : "沟不大，别掉价。按住 D 向右，橙线按 Space 起跳";
    }

    internal void Dispose() => Mechanisms.Dispose();

    private void ConfigureSwitch(LinkSwitchMode mode)
    {
        LinkSwitchShape shape = mode == LinkSwitchMode.Spring ? springShape : standardShape;
        Transform target = switchZone.transform;
        float angle = shape == LinkSwitchShape.Diamond ? 45f : 0f;
        target.localRotation = Quaternion.Euler(0f, 0f, angle);
        if (mode == LinkSwitchMode.Spring && !springIcon)
        {
            springIcon = new GameObject("Spring symbol").transform;
            springIcon.SetParent(target, false);
            Vector2[] points =
            {
                new Vector2(0,.29f), new Vector2(0,.20f),
                new Vector2(-.17f,.14f), new Vector2(.17f,.05f),
                new Vector2(-.17f,-.05f), new Vector2(.17f,-.14f),
                new Vector2(0,-.20f), new Vector2(0,-.29f)
            };
            void Stroke(Vector2 from, Vector2 to)
            {
                var line = Mark("Coil");
                line.transform.SetParent(springIcon, false);
                line.sortingOrder = switchArt.sortingOrder + 1;
                line.color = ActivePlate.MechanismInk;
                Vector2 d = to - from;
                line.transform.localPosition = (from + to) * 0.5f;
                line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                line.transform.localScale = new Vector3(d.magnitude + 0.045f, 0.052f, 1f);
                springCoils.Add(line);
            }
            for (int i = 1; i < points.Length; i++) Stroke(points[i - 1], points[i]);
            Stroke(new Vector2(-.12f, .29f), new Vector2(.12f, .29f));
            Stroke(new Vector2(-.12f, -.29f), new Vector2(.12f, -.29f));
        }
        if (springIcon)
        {
            springIcon.gameObject.SetActive(mode == LinkSwitchMode.Spring);
            springIcon.localRotation = Quaternion.Euler(0f, 0f, -angle);
        }
    }

    private static void Place(Transform item, float x, float y, float w, float h)
    {
        item.localPosition = new Vector3(x, y, 0);
        item.localScale = new Vector3(w, h, 1);
    }

    private SpriteRenderer Mark(string label)
    {
        var item = new GameObject(label);
        item.transform.SetParent(root, false);
        var r = item.AddComponent<SpriteRenderer>();
        r.sprite = switchArt.sprite;
        r.sortingOrder = 1;
        return r;
    }

    private static bool Touches(LinkBody2D bodies, int index, Collider2D zone) =>
        bodies.Collider(index).Distance(zone).isOverlapped;
}
