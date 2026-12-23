using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class LinkMapExtensionsCheck
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const LinkPart Arm = LinkPart.LeftArm;

    [MenuItem("Tools/Link/Check Map Extensions")]
    public static void Run()
    {
        try
        {
            RunIsolated();
            Debug.Log("LINK MAP EXTENSIONS PASS 5/5");
        }
        catch (System.Exception error)
        {
            string reason = error.Message + "\n" + error.StackTrace;
            Debug.LogError("LINK MAP EXTENSIONS FAIL: " + reason);
        }
    }

    private static void RunIsolated()
    {
        Scene preview = default;
        GameObject root = null;
        try
        {
            if (!Application.isPlaying) preview = EditorSceneManager.NewPreviewScene();
            root = new GameObject("Temporary map extension checks");
            if (preview.IsValid()) SceneManager.MoveGameObjectToScene(root, preview);

            var level = root.AddComponent<LinkDemoLevel2D>();
            var map = Child(root.transform, "Map").AddComponent<LinkCampaignMap>();
            // Bind only this temporary level. Avoid loading a campaign asset or starting a route.
            var runner = (LinkPrefabMapRunner)typeof(LinkDemoLevel2D)
                .GetField("prefabRunner", PrivateInstance).GetValue(level);
            var mapField = typeof(LinkPrefabMapRunner).GetField("map", PrivateInstance);
            try
            {
                mapField.SetValue(runner, map);
                CheckCameras(level, map);
                var bodies = new LinkBody2D(root.transform, Vector2.zero, 0, null);
                var ropes = new LinkTethers2D(bodies, root.transform, null);
                CheckSprings(map, runner, ropes);
                CheckSignals(map, ropes);
                CheckPlates(map, runner, bodies, ropes);
                CheckAnchor(map, bodies, ropes);
            }
            finally
            {
                // OnDestroy normally asks the runner to destroy its campaign instance.
                mapField.SetValue(runner, null);
            }
        }
        finally
        {
            try
            {
                if (root) Object.DestroyImmediate(root);
            }
            finally
            {
                if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            }
        }
    }

    private static GameObject Child(Transform parent, string name)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static LinkMapItem Item(LinkCampaignMap map, LinkPiece kind, Vector2 pos)
    {
        var go = Child(map.transform, kind.ToString());
        go.transform.position = pos;
        Collider2D zone;
        if (kind == LinkPiece.Circle || kind == LinkPiece.Triangle)
        {
            var polygon = go.AddComponent<PolygonCollider2D>();
            polygon.points = new[] { Vector2.left, Vector2.up, Vector2.right, Vector2.down };
            zone = polygon;
        }
        else zone = go.AddComponent<BoxCollider2D>();
        zone.isTrigger = true;
        if (kind == LinkPiece.MovingPlatform)
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var item = go.AddComponent<LinkMapItem>();
        item.kind = kind;
        item.Setup();
        return item;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new System.InvalidOperationException(message);
    }

    private static void Near(float actual, float expected, string label)
    {
        Require(Mathf.Abs(actual - expected) < .002f, $"{label}: expected {expected}, got {actual}");
    }

    private static void CheckCameras(LinkDemoLevel2D level, LinkCampaignMap map)
    {
        var a = Item(map, LinkPiece.CameraZone, Vector2.left * 6f);
        var b = Item(map, LinkPiece.CameraZone, Vector2.right * 6f);
        a.zoom = 1f;
        b.zoom = 4f;
        a.cameraOffset = Vector2.right * 3f;
        b.cameraOffset = Vector2.left;
        b.affectSplitOffset = true;
        map.Init();
        map.CameraAt(a.Pos, out var shiftA, out float zoomA, forSplit: true);
        map.CameraAt(b.Pos, out var shiftB, out float zoomB, forSplit: true);
        Require(shiftA == Vector2.zero && shiftB == b.cameraOffset, "Split offset opt-in");
        Near(zoomA, 1f, "Zone A");
        Near(zoomB, 4f, "Zone B");
        map.CameraAt(a.Pos, out var whole, out _);
        Require(whole == a.cameraOffset, "Whole camera lost its offset");

        // Keep both cameras inactive so LinkPrintPass never creates a material or renders.
        var cameras = Child(map.transform, "Cameras");
        cameras.SetActive(false);
        var camera = Child(cameras.transform, "Primary").AddComponent<Camera>();
        var rig = new LinkSplitCamera2D(camera, cameras.transform, true, .1f, 5f);
        var first = rig.PrimaryCamera;
        var second = rig.SecondaryCamera;
        foreach (var form in new[] { LinkForm.Whole, LinkForm.Vertical, LinkForm.Waist })
        {
            rig.ResetLayout();
            Near(rig.OverviewBlend, 0f, "Reset overview");
            bool split = form != LinkForm.Whole;
            float scale = form == LinkForm.Waist ? .5f : 1f;
            map.overviewZoom = split ? 3f : 0f;
            float extra = (split ? 3f : 5.5f) * scale;
            void Tick(float dt, bool held) => rig.Update(form, a.Pos, b.Pos, dt, level, overviewHeld: held);
            if (split)
            {
                rig.Update(LinkForm.Whole, a.Pos, b.Pos, 0f, level);
                CheckTransition(rig, level, form, a.Pos, b.Pos, true);
            }
            Tick(2f, false);
            Require(second.enabled == split, form + " viewport state");
            Near(first.orthographicSize, 6f * scale, form + " primary zoom");
            if (split)
            {
                Near(second.orthographicSize, 9f * scale, form + " secondary zoom");
                Near(first.transform.position.x, a.Pos.x, form + " primary offset");
                Near(second.transform.position.x, b.Pos.x - 1f, form + " secondary offset");
            }

            void CheckSize(float blend)
            {
                Near(rig.OverviewBlend, blend, form + " overview blend");
                Near(first.orthographicSize, 6f * scale + extra * blend, form + " primary overview");
                if (split) Near(second.orthographicSize, 9f * scale + extra * blend, form + " secondary overview");
            }
            Tick(.1f, true);
            CheckSize(1f - Mathf.Exp(-.7f));
            Tick(2f, true);
            CheckSize(1f);
            rig.HeadView(b.Pos);
            Near(second.orthographicSize, 2.2f, "Head inset");
            Tick(.1f, false);
            CheckSize(Mathf.Exp(-.7f));
            Tick(2f, false);
            CheckSize(0f);
            if (split) CheckTransition(rig, level, form, a.Pos, b.Pos, false);
        }
    }

    private static void CheckTransition(LinkSplitCamera2D rig, LinkDemoLevel2D level,
        LinkForm layout, Vector2 a, Vector2 b, bool opening)
    {
        const float dt = .016f;
        var first = rig.PrimaryCamera;
        var second = rig.SecondaryCamera;
        bool horizontal = layout == LinkForm.Waist;
        for (int frame = 1; frame <= 7; frame++)
        {
            rig.Update(opening ? layout : LinkForm.Whole, a, b, dt, level);
            float elapsed = Mathf.Clamp01(frame * dt / .1f);
            float slice = .5f * Mathf.SmoothStep(0f, 1f, opening ? elapsed : 1f - elapsed);
            Near(horizontal ? first.rect.height : first.rect.width, 1f - slice, "Primary transition");
            Near(first.orthographicSize, 6f * first.rect.height, "Primary transition zoom");
            bool expectVisible = slice > 0f && (horizontal ? slice * Screen.height >= 2f : slice * Screen.width >= 2f);
            if (!expectVisible)
            {
                Require(!second.enabled, "Secondary remained visible below threshold");
                if (slice == 0f) Near(first.transform.position.x, a.x + 2.65f + 3f, "Merged focus");
                continue;
            }
            Require(second.enabled, "Missing secondary during split transition");
            Near(horizontal ? second.rect.height : second.rect.width, slice, "Secondary transition");
            Require(second.orthographicSize > 0f && !float.IsInfinity(second.orthographicSize),
                "Invalid secondary transition zoom");
        }
    }

    private static void LaunchAt(LinkTethers2D ropes, LinkMapItem item, LinkPart part = Arm)
    {
        Require(ropes.Throw(part, Vector2.right, 1f, 10f), "Throw at " + item.kind);
        var arm = ropes.Projectile(part);
        arm.transform.position = item.Pos;
        arm.position = item.Pos;
        Physics2D.SyncTransforms();
    }

    private static void CheckSprings(LinkCampaignMap map, LinkPrefabMapRunner runner, LinkTethers2D ropes)
    {
        var spring = new LinkSpringBonus2D();
        void ChargeAndConsume()
        {
            spring.Sample(1f, 1f);
            Require(spring.Ready, "Spring did not charge");
            Near(spring.Speed(5f, 2f, true), 7f, "Spring boost");
            spring.Consume();
            Require(spring.Used && !spring.Active && !spring.Ready, "Spring did not discharge");
            Near(spring.Speed(5f, 2f, true), 5f, "Consumed spring");
        }

        spring.Activate();
        ChargeAndConsume();
        spring.Activate();
        Require(!spring.Active, "Tutorial spring reactivated");
        spring.Activate(allowReuse: true);
        spring.Sample(.5f, 1f);
        spring.Activate(allowReuse: true);
        Near(spring.Progress, .5f, "Repeated hit lost charge");
        ChargeAndConsume();

        spring.Reset();
        var first = Item(map, LinkPiece.Diamond, Vector2.up * 2f);
        var next = Item(map, LinkPiece.Diamond, Vector2.up * 4f);
        next.reusable = true;
        map.Init();
        foreach (var diamond in new[] { first, next, next })
        {
            LaunchAt(ropes, diamond);
            LinkPrefabMapRunner.StepSwitch(diamond, ropes, spring);
            Require(diamond.active && spring.Active, "Diamond activation");
            ChargeAndConsume();
            runner.OnSpringConsumed();
            LinkPrefabMapRunner.StepSwitch(diamond, ropes, spring);
            Require(diamond.active && !spring.Active, "Diamond retriggered during overlap");
            ropes.Reset();
            LinkPrefabMapRunner.StepSwitch(diamond, ropes, spring);
            Require(first.active && !next.active && !next.rearmPending, "Diamond reset after withdrawal");
        }
    }

    private static void CheckSignals(LinkCampaignMap map, LinkTethers2D ropes)
    {
        var square = Item(map, LinkPiece.Square, Vector2.right * 3f);
        var other = Item(map, LinkPiece.Square, Vector2.left * 3f);
        var pad = Item(map, LinkPiece.SplitPad, Vector2.down);
        pad.inputs = new[] { square, other };
        for (int bits = 0; bits < 16; bits++)
        {
            square.Signal((bits & 1) != 0);
            other.Signal((bits & 2) != 0);
            pad.anyInput = (bits & 4) != 0;
            pad.invertInput = (bits & 8) != 0;
            bool raw = pad.anyInput ? (bits & 3) != 0 : (bits & 3) == 3;
            Require(pad.Powered == (raw ^ pad.invertInput), "Signal truth table row " + bits);
        }

        float duration = 2.5f * Time.fixedDeltaTime;
        pad.holdSeconds = duration;
        pad.Signal(pad.Hold(true));
        for (int tick = 1; tick <= 3; tick++)
        {
            pad.Signal(pad.Hold(false));
            Require(pad.active == (tick < 3), "Pad hold tick " + tick);
        }
        square.Restore();
        square.holdSeconds = duration;
        LaunchAt(ropes, square);
        var spring = new LinkSpringBonus2D();
        void Step() => LinkPrefabMapRunner.StepSwitch(square, ropes, spring);
        Step();
        Near(square.holdRemaining, duration, "Square timer start");
        Step();
        Step();
        Require(square.active, "Square expired early");
        Step();
        Step();
        Require(!square.active && square.waitingRelease, "Square retriggered before withdrawal");
        ropes.Reset();
        Step();
        Require(!square.waitingRelease, "Square did not rearm");
        square.saved = true;
        square.Signal(true);
        square.holdRemaining = duration;
        square.rearmPending = square.waitingRelease = true;
        square.Restore();
        Require(!square.active && square.holdRemaining == 0f && !square.rearmPending && !square.waitingRelease,
            "Restore left transient state");
        square.holdSeconds = 0f;
        square.Restore();
        Require(square.active, "Permanent square lost saved signal");
    }

    private static void CheckPlates(LinkCampaignMap map, LinkPrefabMapRunner runner,
        LinkBody2D bodies, LinkTethers2D ropes)
    {
        var source = Item(map, LinkPiece.Square, Vector2.left * 5f);
        var platform = Item(map, LinkPiece.MovingPlatform, Vector2.down * 3f);
        var plate = Item(map, LinkPiece.PressurePlate, Vector2.right * 4f);
        var spring = new LinkSpringBonus2D();
        var arm = ropes.Projectile(Arm);
        var offset = Vector2.right * .3f;
        plate.accepts = LinkWeight.Part;
        plate.inputs = new[] { source };
        plate.followPlatform = platform;
        map.firstSwitch = source;
        map.exit = Item(map, LinkPiece.Exit, Vector2.right * 20f);
        // Limit the runner to this fixture. The source is driven directly by the test.
        map.items = new[] { plate, platform };
        void Pin()
        {
            LaunchAt(ropes, plate);
            arm.transform.position = plate.Pos + offset;
            arm.position = plate.Pos + offset;
            Physics2D.SyncTransforms();
        }

        foreach (bool latch in new[] { false, true })
        {
            plate.latch = latch;
            plate.holdSeconds = 0f;
            platform.Restore();
            plate.Restore();
            source.Signal(true);
            Pin();
            runner.Step(bodies, ropes, spring, false);
            Require(plate.active && ropes.IsPinned(Arm), "Powered pressure plate failed to pin");
            Require(platform.CurrentPos.y > platform.home.y, "Platform target lagged behind Step");
            Require(plate.Pos == plate.home + (platform.CurrentPos - platform.home), "Follower lagged behind platform");
            Require(arm.position == plate.Pos + offset, "Follower lost the original contact point");
            source.Signal(false);
            runner.Step(bodies, ropes, spring, false);
            Require(!plate.Powered && !ropes.IsPinned(Arm) && arm.bodyType == RigidbodyType2D.Dynamic,
                "Unpowered plate retained arm, latch=" + latch);
            Require(plate.active == latch, "Unpowered plate latch state");
            ropes.Reset();
        }

        source.Signal(true);
        platform.inputs = new[] { source };
        platform.SnapPlatformToEndIfPowered();
        Require(platform.CurrentPos == platform.home + platform.travel, "Saved platform endpoint");
        platform.Restore();
        Require(platform.CurrentPos == platform.home, "Platform restore position");

        plate.latch = false;
        plate.followPlatform = null;
        plate.transform.SetParent(platform.transform, true);
        plate.Setup();
        plate.Restore();
        Pin();
        plate.StepPressurePlate(bodies, ropes, false);
        Require(ropes.IsPinned(Arm) && arm.position == plate.Pos + offset, "Child plate snapped edge hit");
        Vector2 before = plate.Pos;
        platform.transform.position += Vector3.left * 1.5f;
        Physics2D.SyncTransforms();
        plate.StepPressurePlate(bodies, ropes, false);
        Require(plate.CurrentPos == before + Vector2.left * 1.5f, "Child used parent body centre");
        Require(ropes.IsPinned(Arm) && arm.position == plate.Pos + offset, "Child plate lost pinned offset");
        plate.Release();
        ropes.Reset();
    }

    private static void CheckAnchor(LinkCampaignMap map, LinkBody2D bodies, LinkTethers2D ropes)
    {
        var platform = Item(map, LinkPiece.MovingPlatform, Vector2.down * 2f);
        var ring = Item(map, LinkPiece.Circle, new Vector2(1f, 3f));
        ring.followPlatform = platform;
        ring.reusable = ring.passOnRelease = true;
        var device = new LinkMechanisms2D();
        device.Bind(ring);
        var gate = Item(map, LinkPiece.Gate, Vector2.right * 8f);
        gate.inputs = new[] { ring };
        void Detect()
        {
            device.Detect(bodies, ropes);
            ring.active = device.Traversed;
        }

        LaunchAt(ropes, ring);
        Detect();
        var arm = ropes.Projectile(Arm);
        Require(device.Attached && arm.bodyType == RigidbodyType2D.Kinematic, "Initial anchor pin");
        platform.travel = Vector2.left * 3f;
        Require(platform.CurrentPos == platform.home, "Platform setup position");
        platform.StepMovingPlatform(bodies);
        var delta = platform.CurrentPos - platform.home;
        Require(delta.x < 0f, "No leftward motion in current step");
        var target = ring.home + delta;
        ring.SyncFollowPlatform();
        Physics2D.SyncTransforms();
        Require(ring.Pos == target && device.Target == target, "Moving anchor position");
        Near(device.Edge, ring.Pos.x - 2f, "Moving anchor without from");
        ropes.MovePinnedPart(Arm, target + Vector2.right);
        Require(arm.position == target + Vector2.right && (Vector2)arm.transform.position == arm.position,
            "MovePinnedPart did not move both endpoints");
        // The body is airborne beyond the default edge (ring.x - 2).
        device.Drive(bodies, default, false);
        Require(arm.position == target && (Vector2)arm.transform.position == target, "Drive lost moving pin");
        device.Drive(bodies, default, true);
        Detect();
        Require(!device.Attached && device.Traversed && gate.Powered, "Release did not preserve traversal");
        ropes.Reset();
        Detect();
        LaunchAt(ropes, ring);
        Detect();
        Require(device.Attached && device.Traversed && gate.Powered, "Reusable anchor lost its signal or failed to reattach");
        device.Unbind();
        ropes.Reset();

        var relay = Item(map, LinkPiece.Triangle, bodies.Body(0).position + Vector2.right * .7f);
        relay.passOnRelease = true;
        gate.inputs = new[] { relay };
        device.Bind(relay);
        LaunchAt(ropes, relay);
        device.Detect(bodies, ropes);
        Require(device.Attached && !device.Traversed, "Triangle did not attach before handoff");
        device.Drive(bodies, default, true);
        relay.active = device.Traversed;
        Require(!device.Attached && gate.Powered && !bodies.IsGrounded(0), "Airborne triangle handoff");
        device.Unbind();
        ropes.Reset();

        // IsGrounded queries the default physics scene, even when the fixture uses a preview scene.
        const int layer = 30;
        var floor = new GameObject("Temporary leg landing") { layer = layer, hideFlags = HideFlags.HideAndDontSave };
        try
        {
            Vector2 start = new Vector2(512f, 512f);
            floor.transform.position = start + new Vector2(4f, -.5f);
            floor.AddComponent<BoxCollider2D>().size = new Vector2(2f, 1f);
            var split = new LinkBody2D(map.transform, start, 1 << layer, null);
            var legs = new LinkTethers2D(split, map.transform, null);
            Require(split.TryToggle(LinkForm.Waist, true, 1f, 3f), "Waist split");
            var swing = Item(map, LinkPiece.Circle, start + new Vector2(1f, 4f));
            swing.to = Item(map, LinkPiece.Floor, start + new Vector2(4f, -.5f));
            device.Bind(swing);
            LaunchAt(legs, swing, LinkPart.LeftLeg);
            device.Detect(split, legs);
            Require(device.Attached, "Left leg did not attach");
            device.Drive(split, default, false);
            device.Drive(split, default, true);
            Require(!device.Attached && !device.Traversed, "Leg must land before traversal");
            var lower = split.Body(1);
            lower.transform.position = lower.position = start + new Vector2(4f, LinkBody2D.LegHeight + .01f);
            Physics2D.SyncTransforms();
            Require(!split.IsGrounded(0) && split.IsGrounded(1), "Only lower body should be grounded");
            device.Detect(split, legs);
            Require(device.Traversed, "Lower body landing did not complete leg swing");
            device.Unbind();
        }
        finally
        {
            Object.DestroyImmediate(floor);
        }
    }
}
