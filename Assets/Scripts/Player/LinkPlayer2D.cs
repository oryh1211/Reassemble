using UnityEngine;

[DisallowMultipleComponent]
public sealed class LinkPlayer2D : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField, Min(0.1f)] private float walkSpeed = 5f;
    [SerializeField, Min(0.1f)] private float crawlSpeed = 3.1f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 7f;
    [SerializeField, Range(0f, 0.8f)] private float speedBonusPerMissingArm = 0.24f;
    [SerializeField] private LayerMask solidLayers = ~0;

    [Header("Head and limb tethers")]
    [SerializeField, Min(1f)] private float headRopeLength = 5.5f;
    [SerializeField, Min(1f)] private float limbRopeLength = 9f;
    [SerializeField, Min(0.1f)] private float throwSpeed = 11.5f;
    [SerializeField, Min(0.1f)] private float limbThrowSpeed = 16.5f;
    [SerializeField, Range(-80f, 0f)] private float minThrowAngle = -25f;
    [SerializeField, Range(0f, 80f)] private float maxThrowAngle = 65f;
    [SerializeField, Min(0.1f)] private float reelSpeed = 8f;

    [Header("Vertical split tether")]
    [SerializeField, Min(0.65f)] private float bodyRopeSlack = 1.35f;
    [SerializeField, Min(0.8f)] private float bodyRopeLimit = 3.8f;
    [SerializeField, Min(0f)] private float bodySpringStrength = 22f;
    [SerializeField, Min(0f)] private float bodySpringDamping = 4f;

    [Header("Scene references")]
    [SerializeField] private LinkDemoLevel2D demoLevel = null;
    [SerializeField] private Texture2D spriteAtlas = null;
    [SerializeField] private bool followCamera = true;
    [SerializeField] private Camera viewCamera = null;
    [SerializeField, Min(0.05f)] private float splitTransitionSeconds = 0.40f;
    [SerializeField, Min(1f)] private float cameraSize = 4.2f;

    [Header("Music and actions")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.36f;
    [SerializeField, Range(0f, 1f)] private float actionVolume = 0.68f;

    private readonly LinkUI ui = new LinkUI();
    private ILinkInputSource inputSource = new LinkHardwareInputSource();
    private Transform runtimeRoot;
    private LinkAudio2D sound;
    private LinkGameFlow flow;
    private LinkBody2D bodies;
    private LinkTethers2D tethers;
    private LinkMovement2D movement;
    private LinkSplitCamera2D cameraRig;
    private LinkPrototypeView2D view;
    private LinkComicArt comic;
    private LinkPortalVisuals portals;
    private Transform viewRoot;
    private bool interact;

    private LinkInputFrame input;
    private bool jumpA;
    private bool jumpB;
    private bool reset;
    private LinkForm toggle;
    private LinkPart selected;
    private LinkPart? queuedPart;
    private Vector2 queuedTarget;

    internal const float SignalHintDelaySeconds = 90f;
    private float levelAttemptSeconds;
    private int lastHintCheckpoint;
    private bool prevHit;
    private bool prevGateOpen;
    private ulong prevActiveMapSwitchMask;
    private float tension;
    private float completeAge;
    private bool InMapAttempt => demoLevel && demoLevel.UsesPrefabMap && !demoLevel.Complete;
    private bool MapHintsEnabled => LinkHintSettings.Enabled;
    private float SignalButtonFade => !InMapAttempt
        ? 0f
        : MapHintsEnabled
            ? 1f
            : levelAttemptSeconds > SignalHintDelaySeconds
                ? Mathf.Clamp01((levelAttemptSeconds - SignalHintDelaySeconds) / 2.5f)
                : 0f;
    private bool SignalButtonVisible => SignalButtonFade > 0f;
    private bool OverSignalButton => SignalButtonVisible && ui.HitSignalButton(input.Pointer);

    private bool TryClickSignalButton()
    {
        if (!OverSignalButton) return false;
        LinkHintSettings.Toggle();
        return true;
    }

    internal int JoinedCount => tethers.AttachedArms + tethers.AttachedLegs + (tethers.HeadSeated ? 1 : 0);

#if UNITY_EDITOR
    internal System.Action<LinkPlayer2D> EditorRouteDriver;
    internal System.Action<string> EditorRouteFail;
    internal bool IsRouteTesting => EditorRouteDriver != null;
    internal LinkDemoLevel2D DemoLevel => demoLevel;
    internal LinkGameFlow Flow => flow;
    internal LinkBody2D Bodies => bodies;
    internal LinkTethers2D Tethers => tethers;
    internal float LevelAttemptSeconds { get => levelAttemptSeconds; set => levelAttemptSeconds = value; }
    internal bool MapSignalsEnabled { get => LinkHintSettings.Enabled; set => LinkHintSettings.Enabled = value; }
    internal bool IsSignalButtonVisible => SignalButtonVisible;
    internal bool TryClickSignalButtonForTest() => TryClickSignalButton();
    internal float CurrentTension => tension;
    internal float CompleteAge => completeAge;
    internal LinkInputFrame CurrentInput { get => input; set => input = value; }
    internal LinkPart SelectedPart { get => selected; set => selected = value; }
    internal LinkPart? QueuedPart { get => queuedPart; set => queuedPart = value; }
    internal Vector2 QueuedTarget { get => queuedTarget; set => queuedTarget = value; }
    internal LinkForm PendingToggle { get => toggle; set => toggle = value; }
    internal bool PendingJumpA { get => jumpA; set => jumpA = value; }
    internal bool PendingJumpB { get => jumpB; set => jumpB = value; }
    internal bool PendingReset { get => reset; set => reset = value; }
    private float? scaleBeforeRoute;
    private bool? runInBackgroundBeforeRoute;

    internal void BeginRouteTesting(float scale)
    {
        StopRouteTesting();
        scaleBeforeRoute = Time.timeScale;
        runInBackgroundBeforeRoute = Application.runInBackground;
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += StopRouteTesting;
        UnityEditor.EditorApplication.playModeStateChanged += OnRouteModeChanged;
        Application.logMessageReceived += OnRouteLog;
        Application.runInBackground = true;
        Time.timeScale = scale;
    }

    private void OnRouteModeChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) StopRouteTesting();
    }

    private void OnRouteLog(string message, string stack, LogType type)
    {
        if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
            StopRouteTesting();
    }

    internal void StopRouteTesting()
    {
        EditorRouteDriver = null;
        EditorRouteFail = null;
        if (!scaleBeforeRoute.HasValue) return;
        float restored = scaleBeforeRoute.Value;
        scaleBeforeRoute = null;
        if (runInBackgroundBeforeRoute.HasValue)
        {
            Application.runInBackground = runInBackgroundBeforeRoute.Value;
            runInBackgroundBeforeRoute = null;
        }
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= StopRouteTesting;
        UnityEditor.EditorApplication.playModeStateChanged -= OnRouteModeChanged;
        Application.logMessageReceived -= OnRouteLog;
        if (flow != null) flow.RestoreRouteScale(restored);
        else Time.timeScale = restored;
    }

    private void OnDisable() => StopRouteTesting();
    internal void AdvancePrologueLine()
    {
        if (demoLevel && demoLevel.IsPrologue && demoLevel.Prologue.TryAdvanceLine())
            EnterLevel(demoLevel.Current.NextIndex);
    }
#endif

    private LinkMechanisms2D Mechanisms => demoLevel ? demoLevel.ActiveExtension : null;
    private float Slack => Mechanisms?.Slack(bodyRopeSlack) ?? bodyRopeSlack;
    private float EffectiveRopeLimit => Mathf.Max(Mechanisms?.Limit(bodyRopeLimit) ?? bodyRopeLimit, Slack + 0.1f);

    private void Awake()
    {
        runtimeRoot = new GameObject("Link Prototype Runtime").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(runtimeRoot.gameObject, gameObject.scene);
        sound = new LinkAudio2D(runtimeRoot, this, musicVolume);
        flow = new LinkGameFlow(
            EnterLevel,
            () =>
            {
                input = default;
                ClearActions();
                cameraRig?.ClearImpact();
                LinkPrintPass.ClearTear();
                if (flow != null && !flow.IsPlaying)
                {
                    comic?.SetTension(0f, LinkPrintPass.Quality);
                    LinkPrintPass.SetTension(0f);
                }
            },
            () =>
            {
                cameraRig?.ClearImpact();
                LinkPrintPass.ClearTear();
                tension = 0f;
                completeAge = 0f;
                comic?.SetTension(0f, LinkPrintPass.Quality);
                LinkPrintPass.SetTension(0f);
#if UNITY_EDITOR
                StopRouteTesting();
#endif
            },
            HandlePlayMenuInput);
        Vector2 spawn = transform.position;
        viewRoot = new GameObject("Player artwork").transform;
        viewRoot.SetParent(runtimeRoot, false);
        view = new LinkPrototypeView2D(viewRoot, spriteAtlas);
        bodies = new LinkBody2D(runtimeRoot, spawn, solidLayers, view.Surface);
        tethers = new LinkTethers2D(bodies, runtimeRoot, view.Surface);
        movement = new LinkMovement2D(bodies, tethers);
        cameraRig = new LinkSplitCamera2D(viewCamera, runtimeRoot, followCamera,
            splitTransitionSeconds, cameraSize);
        if (demoLevel != null)
            demoLevel.ResetLevel();
        if (demoLevel)
        {
            comic = new LinkComicArt(runtimeRoot, demoLevel.transform);
            demoLevel.SetMaterialPalette(comic.Materials);
            portals = new LinkPortalVisuals(runtimeRoot);
        }
        Render(0f);
        if (demoLevel) flow.ChangePage(LinkPage.Title);
        else flow.StartDirectPlay();
#if UNITY_EDITOR
        int preview = UnityEditor.SessionState.GetInt("Link.Preview", -1);
        UnityEditor.SessionState.EraseInt("Link.Preview");
        if (demoLevel && preview >= LinkLevelCatalog.FirstCampaignIndex && preview <= LinkLevelCatalog.LastIndex)
            EnterLevel(preview);
#endif
    }

    internal void EnterLevel(int index)
    {
#if UNITY_EDITOR
        StopRouteTesting();
#endif
        flow.ChangePage(LinkPage.Play);
        cameraRig.ResetLayout();
        demoLevel.SelectLevel(index);
        ResetPlayer();
        Render(0);
    }

    private bool HandlePlayMenuInput(LinkMenuInputFrame menu)
    {
        if (!demoLevel) return false;
        if (demoLevel.IsPrologue)
            return !menu.Escape && HandlePrologueMenuInput(menu);
        if (!demoLevel.Complete) return false;
#if UNITY_EDITOR
        if (IsRouteTesting) return !menu.Escape;
#endif
        if (menu.Escape)
        {
            if (!demoLevel.CanAdvanceOnAnyKey)
            {
                flow.ExitToTitle();
                return true;
            }
            return false;
        }
        if (completeAge < 0.35f) return true;

        bool advancePressed = menu.AnyKey || menu.Click || menu.Confirm;
        if (demoLevel.HasMoreCompleteLines)
        {
            if (advancePressed || menu.Reset) demoLevel.TryAdvanceCompleteLine();
        }
        else if (menu.Reset || (demoLevel.CanAdvanceOnAnyKey && advancePressed))
        {
            input = default;
            ClearActions();
            demoLevel.Advance();
            ResetPlayer();
        }
        return true;
    }

    private bool HandlePrologueMenuInput(LinkMenuInputFrame menu)
    {
#if UNITY_EDITOR
        if (IsRouteTesting) return true;
#endif
        if (menu.Reset)
        {
            EnterLevel(LinkLevelCatalog.PrologueIndex);
            return true;
        }
        if ((menu.Confirm || menu.Click) && !demoLevel.Prologue.IsAssembling)
        {
            if (demoLevel.Prologue.TryAdvanceLine())
                EnterLevel(demoLevel.Current.NextIndex);
        }
        else
        {
            input.Reel = demoLevel.Prologue.IsAssembling && menu.ReelHeld;
        }
        return true;
    }

    private LinkStyleKind AudioStyle =>
        demoLevel && (flow.Page == LinkPage.Play || flow.Page == LinkPage.Pause)
            ? demoLevel.StylePlate.Kind
            : LinkStyleKind.Print;

    private void Update()
    {
        sound?.UpdateMusic(AudioStyle, musicVolume);
        if (demoLevel && flow.ReadMenus(inputSource.ReadMenu())) return;
        if (flow.IsPlaying && InMapAttempt)
        {
            if (demoLevel.Checkpoint > lastHintCheckpoint)
            {
                lastHintCheckpoint = demoLevel.Checkpoint;
                levelAttemptSeconds = 0f;
            }
            if (!MapHintsEnabled)
                levelAttemptSeconds += Time.deltaTime;
        }
        input = inputSource.ReadPlay();
        jumpA |= input.Wasd.Jump;
        jumpB |= input.Arrows.Jump;
        reset |= input.Reset;
        interact |= input.Interact;
        if (input.FormPressed != LinkForm.Whole)
            toggle = input.FormPressed;
        if (input.Selection >= 0)
            selected = (LinkPart)input.Selection;
        else if (input.Wheel != 0)
            selected = LinkInput2D.Cycle(selected, input.Wheel);
        if (input.Throw && TryClickSignalButton()) return;
        if (input.Throw && TryTarget(selected, out Vector2 target))
        {
            queuedPart = selected;
            queuedTarget = target;
        }
    }

    private void FixedUpdate()
    {
#if UNITY_EDITOR
        EditorRouteDriver?.Invoke(this);
#endif
        if (!flow.IsPlaying) return;
        StepPlayer();
        // Include pressure-plate recalls, new throws and owner-filtered reels before physics.
        tethers.SyncGateCollisions();
    }

    private void StepPlayer()
    {
        if (demoLevel && demoLevel.IsPrologue)
        {
            StepPrologue();
            return;
        }
        if (demoLevel != null && demoLevel.Complete)
        {
#if UNITY_EDITOR
            if (IsRouteTesting && demoLevel.ReadyForNext)
            {
                demoLevel.Advance();
                ResetPlayer();
            }
#endif
            ClearActions();
            return;
        }
        bool manualReset = reset;
        bool fallen = demoLevel ? demoLevel.IsFallen(bodies) : bodies.Fallen;
        bool triggerExit = interact;
#if UNITY_EDITOR
        if (IsRouteTesting) triggerExit = true;
#endif
        bool hazardHit = !manualReset && !fallen && demoLevel != null && demoLevel.Step(bodies, tethers, input.Reel, triggerExit);
        if (manualReset || fallen || hazardHit)
        {
#if UNITY_EDITOR
            EditorRouteFail?.Invoke("reset or fall");
#endif
            ResetPlayer(false);
            if (!manualReset)
            {
                LinkPrintPass.TriggerTear();
                ui.SpawnFallSfx(bodies.Body(0).position);
            }
            ClearActions();
            return;
        }

        EmitLevelSfx();

        if (demoLevel != null && demoLevel.Complete)
        {
            portals?.TriggerExitWarp();
            ui.SpawnSplitSfx(demoLevel.ExitWorldPos, LinkForm.Vertical);
            ClearActions();
            return;
        }
        if (demoLevel && demoLevel.Anchor?.Attached == true)
        {
            demoLevel.Anchor.Drive(bodies, new LinkControl(Mathf.Clamp(input.Wasd.Horizontal + input.Arrows.Horizontal, -1f, 1f), jumpA || jumpB, false), input.Reel);
            ClearActions();
            return;
        }
        if (demoLevel && demoLevel.Penalty != LinkRestriction.None)
        {
            bool denied = false;
            if ((demoLevel.Penalty == LinkRestriction.NoSide && toggle == LinkForm.Vertical) ||
                (demoLevel.Penalty == LinkRestriction.NoWaist && toggle == LinkForm.Waist))
            { toggle = LinkForm.Whole; denied = true; }
            if (demoLevel.Penalty == LinkRestriction.NoJump && (jumpA || jumpB))
            { jumpA = jumpB = false; denied = true; }
            if (queuedPart.HasValue && demoLevel.Blocked(queuedPart.Value))
            { queuedPart = null; denied = true; }
            if (denied) ui.Complain(demoLevel.Complaint);
        }
        bool formChanged = toggle != LinkForm.Whole &&
            bodies.TryToggle(toggle, tethers.HeadSeated, Slack, EffectiveRopeLimit);
        if (formChanged)
        {
            if (bodies.IsSplit)
            {
                sound?.PlayAction(AudioStyle, 3, bodies.Form == LinkForm.Vertical, actionVolume);
                ui.OnSplit(bodies.Form);
                ui.SpawnSplitSfx(bodies.Body(0).position, bodies.Form);
            }
            else
            {
                ui.SpawnJoinSfx(bodies.Body(0).position);
                cameraRig?.TriggerImpact(bodies.Body(0).position);
            }
        }
        if (!formChanged && queuedPart.HasValue)
        {
            LinkPart part = queuedPart.Value;
            int ownerIndex = tethers.Owner(part);
            Rigidbody2D owner = bodies.Body(ownerIndex);
            Vector2 origin = owner.position + tethers.LaunchOffset(part);
            Vector2 direction = AimDirection(part, origin, queuedTarget);
            bool isHead = part == LinkPart.Head;
            if (tethers.Throw(part, direction, isHead ? throwSpeed : limbThrowSpeed,
                isHead && demoLevel && demoLevel.HeadRoute ? 12f : Mechanisms?.Length(isHead, isHead ? headRopeLength : limbRopeLength) ?? (isHead ? headRopeLength : limbRopeLength)))
            {
                sound?.PlayThrow(AudioStyle, part, actionVolume);
                ui.OnThrown(part);
                ui.SpawnThrowSfx(part, origin, direction, ownerIndex);
            }
        }
        bool rolling = demoLevel && demoLevel.HeadRoute && !bodies.IsSplit && !tethers.HeadSeated && !input.Reel;
        if (rolling)
            tethers.SetHeadRollSpeed(input.Arrows.Horizontal * 4.6f);
        LinkControl primary = rolling || bodies.IsSplit ? input.Wasd.WithJump(jumpA)
            : new LinkControl(Mathf.Clamp(input.Wasd.Horizontal + input.Arrows.Horizontal, -1f, 1f),
                jumpA || jumpB, input.Wasd.Crouch || input.Arrows.Crouch);

        bool postureChanged = movement.ApplyPosture(0, primary.Crouch);
        if (bodies.IsSplit)
            postureChanged |= movement.ApplyPosture(1, input.Arrows.Crouch);
        if (formChanged || postureChanged)
            tethers.RefreshMounts();
        if (input.Reel)
            ReelParts();

        float jump = demoLevel ? demoLevel.JumpSpeed(jumpSpeed, bodies) : jumpSpeed;
        bool tookOff = movement.Step(0, primary, walkSpeed, crawlSpeed, jump, speedBonusPerMissingArm);
        if (tookOff && jump > jumpSpeed)
        {
            demoLevel.ReleaseSpring();
#if UNITY_EDITOR
            if (IsRouteTesting && demoLevel.JumpSpeed(jumpSpeed, bodies) != jumpSpeed)
                EditorRouteFail?.Invoke("spring charge was not consumed");
#endif
        }
        if (demoLevel && bodies.Form == LinkForm.Vertical && bodySpringStrength > 0)
            demoLevel.StoreSpring(Vector2.Distance(bodies.Body(0).position + bodies.RopeOffset(0),
                bodies.Body(1).position + bodies.RopeOffset(1)) - bodyRopeSlack);
        if (bodies.IsSplit)
            movement.Step(1, input.Arrows.WithJump(jumpB), walkSpeed, crawlSpeed, jumpSpeed, speedBonusPerMissingArm);
        bodies.ApplyElasticTension(Slack, bodySpringStrength, bodySpringDamping);
        ClearActions();
    }

    private void StepPrologue()
    {
        if (demoLevel.Prologue.IsAssembling && input.Reel)
            ReelParts();
        bool reel = input.Reel;
        bool wasAssembling = demoLevel.Prologue.IsAssembling;
        demoLevel.Prologue.StepAssembly(JoinedCount, ref reel);
        if (wasAssembling && !demoLevel.Prologue.IsAssembling)
            cameraRig?.TriggerImpact(bodies.Body(0).position);
        input.Reel = reel;
        ClearActions();
    }

    private void ReelParts()
    {
        LinkPart? throughWallsUntil = demoLevel && demoLevel.CanReelThroughWalls
            ? (demoLevel.Penalty == LinkRestriction.NoHands ? LinkPart.RightLeg : LinkPart.RightArm)
            : null;
        bool reelHead = selected == LinkPart.Head && !tethers.HeadSeated;
        if (!bodies.IsSplit || !cameraRig.SupportsSplitView)
        {
            if (reelHead)
                tethers.Reel(LinkPart.Head, reelSpeed);
            else
                tethers.ReelLimbs(reelSpeed, throughWallsUntil: throughWallsUntil);
            return;
        }

        int? owner = cameraRig.VisibleOwnerAt(bodies.Form, input.Pointer);
        if (!owner.HasValue)
            return;

        tethers.ReelLimbs(reelSpeed, owner.Value, throughWallsUntil);
        if (reelHead && tethers.Owner(LinkPart.Head) == owner.Value)
            tethers.Reel(LinkPart.Head, reelSpeed);
    }

    private void ResetPlayer(bool fresh = true)
    {
        cameraRig?.ClearImpact();
        LinkPrintPass.ClearTear();
        tension = 0f;
        completeAge = 0f;
        comic?.SetTension(0f, LinkPrintPass.Quality);
        LinkPrintPass.SetTension(0f);
        if (fresh)
        {
            levelAttemptSeconds = 0f;
            lastHintCheckpoint = 0;
        }
        ui.ClearQuip();
        ui.ClearOnomatopoeia();
        tethers.Reset();
        bodies.Reset();
        tethers.RefreshMounts();
        movement.Reset();
        view.Reset();
        if (demoLevel != null)
        {
            demoLevel.ResetAttempt(bodies, tethers, headRopeLength, limbRopeLength, fresh);
            if (demoLevel.UsesPrefabMap)
            {
                if (fresh && demoLevel.Complaint != null) ui.Complain(demoLevel.Complaint);
                tethers.RefreshMounts();
                cameraRig.ResetLayout();
            }
        }
        SyncLevelSfxState();
        selected = LinkPart.Head;
        view.Opening = demoLevel && demoLevel.IsPrologue;
        if (demoLevel && !demoLevel.IsPrologue)
            portals?.TriggerSpawn(bodies.Body(0).position - Vector2.up * LinkBody2D.LegHeight,
                demoLevel.PreviousStylePlate, demoLevel.StylePlate);
    }

    private void SyncLevelSfxState()
    {
        prevHit = demoLevel && demoLevel.Hit;
        prevGateOpen = demoLevel && demoLevel.GateOpen;
        prevActiveMapSwitchMask = SampleActiveMapSwitchMask(out _);
    }

    private void EmitLevelSfx()
    {
        if (!demoLevel || demoLevel.IsPrologue) return;

        bool hitNow = demoLevel.Hit;
        bool gateNow = demoLevel.GateOpen;

        if (demoLevel.UsesPrefabMap)
        {
            ulong maskNow = SampleActiveMapSwitchMask(out Vector2 newlyActivatedPos);
            if ((maskNow & ~prevActiveMapSwitchMask) != 0UL)
                ui.SpawnSwitchSfx(newlyActivatedPos);
            prevActiveMapSwitchMask = maskNow;
        }
        else if (!prevHit && hitNow)
        {
            ui.SpawnSwitchSfx(demoLevel.Target);
        }

        if (!prevGateOpen && gateNow)
        {
            Vector2 gatePos = demoLevel.UsesPrefabMap && demoLevel.Map && demoLevel.Map.mainGate
                ? demoLevel.Map.mainGate.Pos
                : demoLevel.Current.Tutorial != null
                    ? new Vector2(demoLevel.Current.Tutorial.GateX, 2.1f)
                    : bodies.Body(0).position + Vector2.right * 2.5f;
            ui.SpawnGateSfx(gatePos);
        }

        prevHit = hitNow;
        prevGateOpen = gateNow;
    }

    private ulong SampleActiveMapSwitchMask(out Vector2 newlyActivatedPos)
    {
        newlyActivatedPos = Vector2.zero;
        if (!demoLevel || !demoLevel.UsesPrefabMap || !demoLevel.Map || demoLevel.Map.items == null)
            return 0UL;
        ulong mask = 0UL;
        int bit = 0;
        var items = demoLevel.Map.items;
        for (int i = 0; i < items.Length && bit < 64; i++)
        {
            var item = items[i];
            if (!item) continue;
            if (item.kind != LinkPiece.Square && item.kind != LinkPiece.Diamond && item.kind != LinkPiece.PressurePlate)
                continue;
            ulong flag = 1UL << bit++;
            if (item.active)
            {
                mask |= flag;
                if ((prevActiveMapSwitchMask & flag) == 0UL)
                    newlyActivatedPos = item.Pos;
            }
        }
        return mask;
    }

    internal void ClearActions()
    {
        jumpA = jumpB = reset = interact = false;
        toggle = LinkForm.Whole;
        queuedPart = null;
    }

    private void LateUpdate() { if (flow.IsPlaying) Render(Time.unscaledDeltaTime); }

    private void Render(float deltaTime)
    {
        Vector2 a = bodies.Body(0).transform.position;
        Vector2 b = bodies.IsSplit ? (Vector2)bodies.Body(1).transform.position : a;
        a.x += bodies.LateralOffset(0);
        if (bodies.IsSplit)
            b.x += bodies.LateralOffset(1);
        cameraRig.SetSky(
            demoLevel ? demoLevel.ArtTheme : 1,
            demoLevel && demoLevel.IsPrologue,
            deltaTime,
            demoLevel ? demoLevel.SkyApproach(a.x, bodies.IsSplit) : 0f);
        bool overviewHeld = input.Overview && demoLevel && demoLevel.UsesPrefabMap && !demoLevel.Complete;
        cameraRig.Update(bodies.Form, a, b, deltaTime, demoLevel, overviewHeld);
        if (demoLevel && demoLevel.HeadRoute && !bodies.IsSplit && !tethers.HeadSeated)
            cameraRig.HeadView(tethers.Projectile(LinkPart.Head).position);
        Vector2 origin = (Vector2)bodies.Body(tethers.Owner(selected)).transform.position + tethers.LaunchOffset(selected);
        Vector2 target = default;
        bool validAim = (!demoLevel || !demoLevel.IsPrologue) && !OverSignalButton && TryTarget(selected, out target);
        Vector2 aim = validAim ? AimDirection(selected, origin, target) : Vector2.zero;
        // The renderer computes world-space anchors. Apply the entrance only after posing.
        viewRoot.localPosition = Vector3.zero;
        viewRoot.localScale = Vector3.one;
        view.Render(bodies, tethers, movement, selected, origin, aim, validAim, Slack, EffectiveRopeLimit);
        portals?.UpdateAndRender(demoLevel, bodies, viewRoot, JoinedCount, deltaTime);
        float targetTension = ComputeTension();
        float tensionRate = targetTension > tension ? 4.5f : 3.0f;
        tension = deltaTime > 0f ? Mathf.MoveTowards(tension, targetTension, deltaTime * tensionRate) : targetTension;
        LinkStylePlate plate = demoLevel ? demoLevel.StylePlate : LinkStylePlate.Print;
        comic?.Sync(demoLevel ? demoLevel.ArtTheme : 1, cameraRig.Sky, plate);
        demoLevel?.SyncVisualTheme(plate);
        comic?.SetTension(tension, LinkPrintPass.Quality);
        LinkPrintPass.SetTension(tension);
        completeAge = (demoLevel && !demoLevel.IsPrologue && demoLevel.Complete) ? completeAge + deltaTime : 0f;
    }

    private float ComputeTension()
    {
        if (!flow.IsPlaying || (demoLevel && (demoLevel.IsPrologue || demoLevel.Complete)))
            return 0f;
        float peak = 0f;
        if (bodies.Form == LinkForm.Vertical)
        {
            float dist = Vector2.Distance(
                bodies.Body(0).position + bodies.RopeOffset(0),
                bodies.Body(1).position + bodies.RopeOffset(1));
            float span = Mathf.Max(0.1f, EffectiveRopeLimit - Slack);
            peak = Mathf.Max(peak, Mathf.Clamp01((dist - Slack) / span));
        }
        for (int i = 0; i < LinkTethers2D.Count; i++)
        {
            LinkPart part = (LinkPart)i;
            if (!tethers.IsOut(part)) continue;
            float ropeLen = tethers.GetRopeLength(part);
            if (ropeLen <= 0.05f) continue;
            Vector2 anchor = bodies.Body(tethers.Owner(part)).position + tethers.LaunchOffset(part);
            float dist = Vector2.Distance(anchor, tethers.Projectile(part).position);
            peak = Mathf.Max(peak, Mathf.Clamp01(dist / ropeLen));
        }
        return peak;
    }

    private bool TryTarget(LinkPart part, out Vector2 target)
    {
        Camera camera = cameraRig.ForOwner(tethers.Owner(part), bodies.Form);
        return LinkAim2D.TryTarget(camera, input.Pointer, out target);
    }

    private Vector2 AimDirection(LinkPart part, Vector2 origin, Vector2 target)
    {
        if (demoLevel && demoLevel.HeadRoute && part == LinkPart.Head) return (target - origin).normalized;
        return LinkAim2D.Direction(part, origin, target, movement.Facing(tethers.Owner(part)), minThrowAngle, maxThrowAngle);
    }

    private void OnGUI()
    {
        if (view == null)
            return;
        if (!flow.IsPlaying)
        {
            ui.DrawMenu(flow.Page, flow.Cursor, demoLevel);
            return;
        }
        ui.DrawSignals(demoLevel, cameraRig, bodies, MapHintsEnabled);
        cameraRig.DrawDivider(ui.Style);
        ui.DrawOnomatopoeia(cameraRig, bodies);
        portals?.DrawPrompt(ui.Style, cameraRig, bodies, demoLevel);
        if (demoLevel && !demoLevel.IsPrologue && demoLevel.Complete)
            ui.DrawClearSpread(demoLevel, completeAge);
        else
            ui.DrawHud(selected, tethers.IsOut(selected), bodies.IsSplit && cameraRig.SupportsSplitView, demoLevel, JoinedCount,
                SignalButtonFade, MapHintsEnabled, OverSignalButton);
    }

    private void OnDestroy()
    {
        LinkPrintPass.SetTension(0f);
        LinkPrintPass.ClearTear();
#if UNITY_EDITOR
        StopRouteTesting();
#endif
        flow?.RestoreTimeScale();
        cameraRig?.Restore();
        portals?.Dispose();
        comic?.Dispose();
        ui.Dispose();
        view?.Dispose();
        if (runtimeRoot != null)
            Destroy(runtimeRoot.gameObject);
    }
}
