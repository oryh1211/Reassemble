using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static LinkPiece;

internal sealed class LinkCampaignBatch4Upgrader
{
    private const string Path = "Assets/Resources/Campaign/Level10.prefab";
    private readonly LinkCampaignMap map;
    private readonly Dictionary<string, (LinkPiece kind, Transform parent, Vector2 pos, Vector2 size)> manifest = new();
    private readonly Dictionary<string, LinkMapItem> items = new();

    private LinkCampaignBatch4Upgrader(GameObject root)
    {
        map = root.GetComponent<LinkCampaignMap>();
        if (!map || !map.spawn || !map.exit || map.spawn == map.exit ||
            !map.spawn.transform.IsChildOf(root.transform) || !map.exit.transform.IsChildOf(root.transform))
            throw new InvalidOperationException("Level10 缺少有效的地图、出生点或出口。");
    }

    [MenuItem("Tools/Link/Maps/Apply Batch 4 Upgrade (L10)")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出 Play Mode 后再升级关卡。");

        var root = PrefabUtility.LoadPrefabContents(Path);
        try
        {
            var upgrade = new LinkCampaignBatch4Upgrader(root);
            upgrade.Layout();
            upgrade.Reconcile();
            upgrade.Wire();
            foreach (var item in upgrade.items.Values)
            {
                Record(item.gameObject);
                Record(item.transform);
                Record(item);
            }
            EditorUtility.SetDirty(upgrade.map);
            if (root.GetComponentsInChildren<LinkMapItem>(true).Length != upgrade.manifest.Count ||
                !LinkMapEditor.CheckMap(upgrade.map))
                throw new InvalidOperationException("Level10 检查失败，未保存。");
            PrefabUtility.SaveAsPrefabAsset(root, Path, out bool saved);
            if (!saved) throw new InvalidOperationException($"保存失败 {Path}");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void Record(UnityEngine.Object obj)
    {
        EditorUtility.SetDirty(obj);
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
    }

    private Transform Group(string label)
    {
        var group = map.transform.Find(label);
        if (!group)
        {
            group = new GameObject(label).transform;
            group.SetParent(map.transform, false);
        }
        group.gameObject.SetActive(true);
        return group;
    }

    private void Layout()
    {
        var terrain = Group("Terrain");
        var mechanisms = Group("Mechanisms");
        var flags = Group("Checkpoints");
        var cameras = Group("CameraZones");
        var decorations = Group("Decorations");

        void Add(LinkPiece kind, string label, float x, float y, float w = 1f, float h = 1f)
        {
            var parent = kind switch
            {
                Floor => terrain,
                Checkpoint => flags,
                CameraZone => cameras,
                Takeoff => decorations,
                SpawnPoint => map.spawn.transform.parent,
                Exit => map.exit.transform.parent,
                _ => mechanisms
            };
            manifest.Add(label, (kind, parent, new Vector2(x, y), new Vector2(w, h)));
        }

        Add(SpawnPoint, "出生点", 0, 0);
        Add(Floor, "起程台", 1.5f, -.45f, 9, .9f);
        Add(Floor, "中桥台", 11.75f, -.25f, 7.5f, .5f);
        Add(Floor, "中阶暗道", 9.5f, -2.05f, 5, .5f);
        Add(Floor, "底阶暗道", 13.275f, -3.95f, 4.55f, .5f);
        Add(Floor, "底暗封墙", 18.6f, -2.55f, .6f, 3.3f);
        Add(Floor, "起跳东站", 22.9f, -.45f, 9.2f, .9f);
        Add(Hexagon, "五体延绳", 3, 2);
        Add(Square, "中阶限时开关", 10.5f, -1.3f, .8f, .8f);
        Add(Gate, "中桥护闸", 8.5f, 2, .36f, 4);
        Add(PressurePlate, "中桥板", 11.2f, .12f, 1.1f, .24f);
        Add(Gate, "底阶反相气闸", 13.2f, -2.75f, .3f, 1.9f);
        Add(Square, "底阶通道感应", 14.5f, -3.2f, .8f, .8f);
        Add(Square, "底阶升梯开关", 16.9f, -3.2f, .8f, .8f);
        Add(MovingPlatform, "暗管接驳梯", 16.9f, -3.8f, 2.6f, .18f);
        Add(Checkpoint, "Checkpoint 01", 20.5f, 0, .71f, .46f);

        Add(Square, "脚踏开关", 23.5f, 1.9f);
        Add(Gate, "东闸", 25.2f, 2.05f, .36f, 4.1f);
        Add(Takeoff, "东站投掷点", 26.2f, .05f, .9f, .09f);
        Add(Floor, "东侧接台", 35.5f, 2.5f, 6, 5);
        Add(MovingPlatform, "牵引升降轨", 33.5f, 8.25f, 1.8f, .2f);
        Add(Triangle, "移动牵引锚", 33.5f, 7.2f, 1.11f, 1.11f);
        Add(MovingPlatform, "中层回廊桥", 30.5f, -5f, 3.9f, .18f);
        Add(Floor, "中层西廊", 21.65f, 4.55f, 13.7f, .9f);
        Add(PressurePlate, "中层压板", 33.5f, 5.12f, 1.1f, .24f);
        Add(Gate, "中层反关闸", 28.2f, 6.75f, .36f, 3.5f);
        Add(PressurePlate, "中层保险", 26, 5.12f, 1.1f, .24f);
        Add(Checkpoint, "Checkpoint 02", 24.5f, 5, .71f, .46f);
        Add(Diamond, "反向弹射", 22, 7.2f, 1.11f, 1.11f);
        Add(SplitPad, "西廊左板", 17.2f, 5.08f, 1.4f, .16f);
        Add(SplitPad, "西廊右板", 20.2f, 5.08f, 1.4f, .16f);
        Add(Gate, "塔顶同步闸", 15.8f, 6.75f, .36f, 3.5f);
        Add(Takeoff, "弹射边缘", 15.2f, 5.05f, .9f, .09f);
        Add(Floor, "塔顶起跳", 4.3f, 8.05f, 8.4f, .9f);

        Add(Takeoff, "东向起荡点", 7.8f, 8.55f, .9f, .09f);
        Add(Circle, "东向摆荡环", 11.3f, 14.5f, 1.11f, 1.11f);
        Add(Floor, "金顶底座", 20.25f, 9.05f, 9.5f, .9f);
        Add(Checkpoint, "Checkpoint 03", 18.5f, 9.5f, .71f, .46f);
        Add(MovingPlatform, "金顶升降机", 26.65f, 9.41f, 3.18f, .18f);
        Add(Floor, "下身起荡台", 30.2f, 9.05f, 3.7f, .9f);
        Add(Takeoff, "金顶腿荡点", 31.2f, 9.55f, .9f, .09f);
        Add(Circle, "金顶腿环", 34.6f, 14.1f, 1.11f, 1.11f);
        Add(Floor, "东翼接驳台", 40.5f, 9.05f, 5.4f, .9f);
        Add(SplitPad, "下身持续供电", 40.5f, 9.58f, 1.85f, .18f);
        Add(MovingPlatform, "下身接驳舱", 44.8f, 9.41f, 3.18f, .18f);
        Add(PressurePlate, "下身接驳板", 44.8f, 9.62f, 1.6f, .24f);
        Add(Floor, "华盖", 35.75f, 15.55f, 14.9f, .9f);
        Add(Gate, "金顶护闸", 31.5f, 17.2f, .36f, 2.4f);
        Add(Square, "顶缝头感", 32.7f, 16.5f, 1.2f, .9f);
        Add(SplitPad, "上身保险", 36.5f, 16.08f, 1.85f, .18f);
        Add(Checkpoint, "Checkpoint 04", 38, 16, .71f, .46f);

        Add(Diamond, "穹顶弹簧", 34.5f, 18.2f, 1.11f, 1.11f);
        Add(Square, "终闸开关", 22.5f, 19.6f);
        Add(Takeoff, "云端起跳点", 26, 16.05f, .9f, .09f);
        Add(MovingPlatform, "穹顶天车", 16.5f, 24.4f, 2.4f, .22f);
        Add(Circle, "云端天车环", 16.5f, 22.6f, 1.11f, 1.11f);
        Add(Floor, "云端祭坛", 7.5f, 17.55f, 12, .9f);
        Add(Gate, "云端终闸", 7.5f, 20.2f, .36f, 4.4f);
        Add(Exit, "出口", 4, 18.7f);

        Add(CameraZone, "暗管折阶", 9.5f, -.5f, 24, 9);
        Add(CameraZone, "东站牵引", 29, 3.5f, 18, 10);
        Add(CameraZone, "中层西跳", 17, 6.5f, 24, 8);
        Add(CameraZone, "金顶西分屏", 25, 13, 12, 12);
        Add(CameraZone, "金顶东分屏", 37.5f, 13, 18, 12);
        Add(CameraZone, "云端终荡", 16.5f, 19.5f, 32, 12);
    }

    private void Reconcile()
    {
        items.Add("出生点", map.spawn);
        items.Add("出口", map.exit);
        foreach (var p in map.GetComponentsInChildren<LinkMapItem>(true))
        {
            if (!p || p == map.spawn || p == map.exit) continue;
            if (manifest.TryGetValue(p.name, out var spec) && p.kind == spec.kind &&
                p.transform.parent == spec.parent && !items.ContainsKey(p.name))
                items.Add(p.name, p);
            else
            {
                if (map.spawn.transform.IsChildOf(p.transform) || map.exit.transform.IsChildOf(p.transform))
                    throw new InvalidOperationException($"不能删除出生点或出口的父节点 {p.name}");
                UnityEngine.Object.DestroyImmediate(p.gameObject);
            }
        }

        foreach (var entry in manifest)
        {
            var (kind, parent, pos, size) = entry.Value;
            if (!items.TryGetValue(entry.Key, out var p))
            {
                string path = $"Assets/LinkMaps/Parts/{kind}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) throw new InvalidOperationException($"找不到 {path}");
                p = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).GetComponent<LinkMapItem>();
                items.Add(entry.Key, p);
            }
            if (!p || p.kind != kind) throw new InvalidOperationException($"{entry.Key} 需要 {kind}");
            p.name = entry.Key;
            p.gameObject.SetActive(true);
            p.transform.SetPositionAndRotation(pos, Quaternion.identity);
            p.transform.localScale = new Vector3(size.x, size.y, 1f);
            p.latch = p.anyInput = p.invertInput = p.reusable = false;
            p.passOnRelease = p.lowerEntry = p.affectSplitOffset = false;
            p.followPlatform = p.deployFrom = p.keepUntil = p.reverseWhen = p.enableAfter = null;
            p.from = p.to = null;
            p.form = LinkForm.Whole;
            p.order = p.owner = 0;
            p.accepts = LinkWeight.Any;
            p.inputs = Array.Empty<LinkMapItem>();
            p.travel = p.cameraOffset = Vector2.zero;
            p.speed = 2.6f;
            p.arcWidth = p.zoom = p.holdSeconds = 0f;
            if (kind != Floor && kind != MovingPlatform) continue;
            var box = p.GetComponent<BoxCollider2D>();
            box.usedByEffector = false;
            foreach (var eff in p.GetComponents<PlatformEffector2D>())
                UnityEngine.Object.DestroyImmediate(eff);
            if (p.name == "金顶升降机" || p.name == "下身接驳舱" || p.name == "中层回廊桥")
                BevelLift(p);
            else
            {
                box.size = Vector2.one;
                box.offset = Vector2.zero;
                Record(box);
                foreach (var ramp in p.GetComponents<PolygonCollider2D>())
                    UnityEngine.Object.DestroyImmediate(ramp);
            }
        }
    }

    private static void BevelLift(LinkMapItem lift)
    {
        var box = lift.GetComponent<BoxCollider2D>();
        box.size = new Vector2(.95f, 1f);
        box.offset = Vector2.zero;
        Record(box);
        var ramps = lift.GetComponents<PolygonCollider2D>();
        var ramp = ramps.Length == 0 ? lift.gameObject.AddComponent<PolygonCollider2D>() : ramps[0];
        for (int i = 1; i < ramps.Length; i++) UnityEngine.Object.DestroyImmediate(ramps[i]);
        ramp.offset = Vector2.zero;
        ramp.pathCount = 1;
        ramp.SetPath(0, new[]
        {
            new Vector2(-.5f, -.5f), new Vector2(.5f, -.5f),
            new Vector2(.5f, .3f), new Vector2(.475f, .5f),
            new Vector2(-.475f, .5f), new Vector2(-.5f, .3f)
        });
        Record(ramp);
    }

    private LinkMapItem Connect(string label, params LinkMapItem[] sources)
    {
        var p = items[label];
        p.inputs = sources;
        return p;
    }

    private LinkMapItem Track(string label, float dx, float dy, float speed, params LinkMapItem[] sources)
    {
        var p = Connect(label, sources);
        p.travel = new Vector2(dx, dy);
        p.speed = speed;
        return p;
    }

    private LinkMapItem Anchor(string label, LinkMapItem from, LinkMapItem to, LinkMapItem source)
    {
        var p = Connect(label, source);
        p.from = from;
        p.to = to;
        p.reusable = true;
        return p;
    }

    private LinkMapItem Pad(string label, LinkForm form, int owner, float hold, LinkMapItem source)
    {
        var p = Connect(label, source);
        p.form = form;
        p.owner = owner;
        p.holdSeconds = hold;
        return p;
    }

    private void View(string label, float zoom, float x, float y, bool split = false)
    {
        var p = items[label];
        p.zoom = zoom;
        p.cameraOffset = new Vector2(x, y);
        p.affectSplitOffset = split;
    }

    private void Wire()
    {
        map.restriction = LinkRestriction.NoLeft;
        map.rollHead = map.focusHalves = true;
        map.waistRelay = false;
        map.overviewZoom = 8f;
        map.fallY = -7f;
        map.island = items["起跳东站"];
        map.runway = items["中层西廊"];

        map.firstSwitch = Connect("中阶限时开关", items["五体延绳"]);
        map.firstSwitch.holdSeconds = 3.2f;
        Connect("中桥护闸", map.firstSwitch);
        var bridge = Connect("中桥板", map.firstSwitch);
        bridge.accepts = LinkWeight.Body;
        bridge.latch = true;
        Connect("底阶反相气闸", map.firstSwitch).invertInput = true;
        var chuteSensor = Connect("底阶通道感应", bridge);
        var liftSwitch = Connect("底阶升梯开关", chuteSensor);
        map.transport = Track("暗管接驳梯", 0, 3.71f, 4.2f, liftSwitch);
        Connect("Checkpoint 01", liftSwitch).order = 1;

        var foot = Connect("脚踏开关", liftSwitch);
        Connect("东闸", foot).latch = true;
        map.anchor = Anchor("移动牵引锚", map.island, items["东侧接台"], foot);
        map.anchor.followPlatform = Track("牵引升降轨", 0, .65f, 1.4f);
        Track("中层回廊桥", 0, 9.91f, 7f, map.anchor);
        map.pressure = Connect("中层压板", map.anchor);
        map.pressure.accepts = LinkWeight.Part;
        map.pressure.holdSeconds = 4f;
        Connect("中层反关闸", map.pressure).enableAfter = map.anchor;
        var safety = Connect("中层保险", map.pressure);
        safety.accepts = LinkWeight.Body;
        safety.latch = true;
        Connect("Checkpoint 02", safety).order = 2;
        Connect("反向弹射", safety).reusable = true;
        var left = Pad("西廊左板", LinkForm.Vertical, 0, 3.5f, safety);
        var right = Pad("西廊右板", LinkForm.Vertical, 1, 3.5f, safety);
        map.mainGate = Connect("塔顶同步闸", left, right);
        map.mainGate.latch = true;

        var landing = items["金顶底座"];
        map.returnAnchor = Anchor("东向摆荡环", items["塔顶起跳"], landing, map.mainGate);
        landing.deployFrom = map.returnAnchor;
        Connect("Checkpoint 03", map.returnAnchor).order = 3;
        var ring = Anchor("金顶腿环", items["下身起荡台"], items["东翼接驳台"], map.returnAnchor);
        var power = Pad("下身持续供电", LinkForm.Waist, 1, 2f, ring);
        var head = Connect("顶缝头感", power);
        var upper = Pad("上身保险", LinkForm.Waist, 0, 0, head);
        upper.latch = true;
        var lift = Track("金顶升降机", 0, 6.5f, 3.4f, power);
        lift.keepUntil = upper;
        var boarding = Connect("下身接驳板", upper);
        boarding.accepts = LinkWeight.Body;
        boarding.holdSeconds = 3.5f;
        boarding.followPlatform = Track("下身接驳舱", 0, 6.5f, 3.4f, boarding);
        var guard = Connect("金顶护闸", head, upper);
        guard.latch = guard.anyInput = true;
        Connect("Checkpoint 04", upper).order = 4;

        Connect("穹顶弹簧", upper).reusable = true;
        var timer = Connect("终闸开关", upper);
        timer.holdSeconds = 6.5f;
        var altar = items["云端祭坛"];
        var cloud = Anchor("云端天车环", lift, altar, upper);
        cloud.followPlatform = Track("穹顶天车", 2.6f, 0, 1.6f);
        altar.deployFrom = cloud;
        Connect("云端终闸", timer);
        Connect("出口", cloud, upper, map.mainGate);

        View("暗管折阶", 1.8f, .5f, -1);
        View("东站牵引", 1.8f, 1, 1.2f);
        View("中层西跳", 1.5f, -2, .6f);
        View("金顶西分屏", 1.6f, -1, .8f, true);
        View("金顶东分屏", 2, 1.2f, .6f, true);
        View("云端终荡", 2.4f, -1.5f, .8f);
    }
}
