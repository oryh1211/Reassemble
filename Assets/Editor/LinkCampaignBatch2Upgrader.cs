using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LinkPiece;

internal sealed class LinkCampaignBatch2Upgrader
{
    private readonly LinkCampaignMap map;

    private LinkCampaignBatch2Upgrader(GameObject root)
    {
        map = root.GetComponent<LinkCampaignMap>();
        if (!map) throw new InvalidOperationException($"Missing LinkCampaignMap on {root.name}");
    }

    [MenuItem("Tools/Link/Maps/Apply Batch 2 Upgrade (L04-L06)")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出 Play Mode 后再升级关卡。");

        for (int i = 4; i <= 6; i++)
        {
            string path = $"Assets/Resources/Campaign/Level{i:00}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var upgrade = new LinkCampaignBatch2Upgrader(root);
                switch (i)
                {
                    case 4: upgrade.Level04(); break;
                    case 5: upgrade.Level05(); break;
                    case 6: upgrade.Level06(); break;
                }
                EditorUtility.SetDirty(upgrade.map);
                if (!LinkMapEditor.CheckMap(upgrade.map))
                    throw new InvalidOperationException($"{path} 检查失败，未保存该关。");
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) throw new InvalidOperationException($"保存失败 {path}");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
        Debug.Log("LINK BATCH 2 已升级 Level04–06");
    }

    private LinkMapItem Find(string label, LinkPiece kind, Func<LinkMapItem, bool> match = null)
    {
        var hits = map.GetComponentsInChildren<LinkMapItem>(true)
            .Where(p => p.name == label && p.kind == kind && (match == null || match(p))).ToArray();
        if (hits.Length != 1)
            throw new InvalidOperationException($"{map.name} / {label} ({kind}) 匹配到 {hits.Length} 件");
        return hits[0];
    }

    private static void Record(LinkMapItem p)
    {
        if (!PrefabUtility.IsPartOfPrefabInstance(p)) return;
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.gameObject);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
        PrefabUtility.RecordPrefabInstancePropertyModifications(p);
    }

    private static void Edit(LinkMapItem p, Action<LinkMapItem> change)
    {
        Record(p);
        change(p);
        Record(p);
    }

    private static void Place(LinkMapItem p, float x, float y, float width, float height)
    {
        var t = p.transform;
        t.position = new Vector3(x, y, t.position.z);
        t.localScale = new Vector3(width, height, t.localScale.z);
    }

    private LinkMapItem Put(string group, LinkPiece kind, string label, float x, float y,
        float width, float height, Action<LinkMapItem> configure = null)
    {
        var parent = map.transform.Find(group);
        if (!parent) throw new InvalidOperationException($"{map.name} 缺少 {group}");
        var existing = map.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == label);
        GameObject go;
        if (existing)
        {
            if (existing.parent != parent) throw new InvalidOperationException($"{label} 不在 {group} 下");
            go = existing.gameObject;
        }
        else
        {
            string path = $"Assets/LinkMaps/Parts/{kind}.prefab";
            var partPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!partPrefab) throw new InvalidOperationException($"找不到 {path}");
            go = (GameObject)PrefabUtility.InstantiatePrefab(partPrefab, parent);
        }
        var item = go.GetComponent<LinkMapItem>();
        if (!item || item.kind != kind) throw new InvalidOperationException($"{label} 需要 {kind}");
        Edit(item, p =>
        {
            p.name = label;
            Place(p, x, y, width, height);
            configure?.Invoke(p);
        });
        return item;
    }

    private static void Move(LinkMapItem item, float x, float y)
    {
        Edit(item, p => p.transform.position = new Vector3(x, y, p.transform.position.z));
    }

    private LinkMapItem AtX(string label, LinkPiece kind, params float[] positions) =>
        Find(label, kind, p => positions.Any(x => Mathf.Abs(p.Pos.x - x) < .02f));

    private void Flag(int order, float x, float y, LinkMapItem source)
    {
        Put("Checkpoints", Checkpoint, $"Checkpoint {order:00}", x, y, .71f, .46f, p =>
        {
            p.order = order;
            p.inputs = new[] { source };
        });
    }

    private void View(string label, float x, float y, float width, float height, float zoom)
    {
        Put("CameraZones", CameraZone, label, x, y, width, height, p => p.zoom = zoom);
    }

    private void Level04()
    {
        map.overviewZoom = 6.5f;
        var upper = AtX("Vertical 1", SplitPad, 12f);
        var lower = AtX("Vertical 0", SplitPad, 13f);
        foreach (var pad in new[] { upper, lower })
            Edit(pad, p => { p.latch = false; p.holdSeconds = 3.5f; });

        var first = AtX("信号闸", Gate, 17f);
        Edit(first, p =>
        {
            p.latch = true;
            p.anyInput = false;
            p.inputs = new[] { upper, lower };
        });
        // The original relay and checkpoint must outlive the timed pads.
        var waist = Find("下身持续供电", SplitPad);
        Edit(waist, p => p.inputs = new[] { first });
        Edit(Find("Checkpoint 01", Checkpoint), p => p.inputs = new[] { first });
        var safety = Find("上身保险", SplitPad);
        Move(safety, 33.5f, 5.08f);
        Edit(Find("悬廊", Floor), p => Place(p, 25.8f, 4.55f, 3f, .9f));
        var landing = Find("断廊", Floor);
        Edit(landing, p => Place(p, 32.8f, 4.55f, 5f, .9f));

        var plate = Put("Mechanisms", PressurePlate, "配重压板", 25f, -.31f, 1.06f, .26f, p =>
        {
            p.accepts = LinkWeight.Part;
            p.latch = false;
            p.keepUntil = null;
            // Reeling the triangle releases the foot before the landing is registered.
            p.holdSeconds = 3.5f;
            p.inputs = new[] { first };
        });
        var lift = Put("Mechanisms", MovingPlatform, "反相配重梯", 28.8f, -.35f, 2.6f, .18f, p =>
        {
            p.travel = new Vector2(0, 5.25f);
            p.speed = 3.4f;
        });
        var transfer = Put("Mechanisms", PressurePlate, "接驳压板", 28.8f, -.1f, 1.6f, .24f, p =>
        {
            p.followPlatform = lift;
            p.accepts = LinkWeight.Body;
            p.latch = false;
            p.holdSeconds = 2f;
            p.inputs = new[] { safety };
        });
        Edit(lift, p =>
        {
            p.anyInput = true;
            p.inputs = new[] { plate, transfer };
        });
        Put("Mechanisms", MovingPlatform, "反向平衡块", 19.2f, .1f, 1.8f, .18f, p =>
        {
            p.travel = new Vector2(0, 4.8f);
            p.speed = 3.4f;
            p.inputs = new[] { plate };
            p.invertInput = true;
        });
        var landingGate = AtX("信号闸", Gate, 30.3f, 31.4f);
        Move(landingGate, 31.4f, 7.7f);
        Edit(landingGate, p =>
        {
            p.keepUntil = safety;
            p.anyInput = true;
            p.inputs = new[] { waist, plate };
        });
        var roof = Put("Terrain", Floor, "高塔顶廊", 42.5f, 9f, 15f, .9f);
        Put("Decorations", Takeoff, "左臂牵引点", 32.2f, 5.05f, .9f, .09f);
        map.anchor = Put("Mechanisms", Triangle, "左手牵引锚", 37.2f, 12.1f, 1.11f, 1.11f, p =>
        {
            p.anyInput = true;
            p.inputs = new[] { plate, safety };
            p.from = landing;
            p.to = roof;
            p.reusable = true;
        });
        Flag(2, 38.5f, 9.45f, map.anchor);
        var merge = map.GetComponentsInChildren<LinkMapItem>(true).Single(p => p.kind == Gate &&
            (p.name == "汇合总闸" || (p.name == "信号闸" && Mathf.Abs(p.Pos.x - 35.5f) < .02f)));
        Edit(merge, p =>
        {
            p.name = "汇合总闸";
            Place(p, 40.5f, 12.15f, .36f, 5.4f);
            p.latch = p.anyInput = true;
            p.inputs = new[] { safety, map.anchor };
        });
        var timer = Put("Mechanisms", Square, "顶廊开关", 44f, 11.4f, 1f, 1f, p =>
        {
            p.holdSeconds = 4.5f;
            p.inputs = new[] { merge };
        });
        Put("Mechanisms", Gate, "终闸", 45.6f, 12.15f, .36f, 5.4f, p =>
        {
            p.latch = false;
            p.inputs = new[] { timer };
        });
        Move(map.exit, 48f, 10.55f);
        Edit(map.exit, p => p.inputs = new[] { map.anchor, timer });
        View("分层井", 26f, 4.5f, 22f, 16f, 2f);
        View("顶廊视角", 42f, 10.5f, 18f, 10f, 1.5f);
    }

    private void Level05()
    {
        map.overviewZoom = 6.5f;
        Edit(Find("留手", PressurePlate), p =>
        {
            p.holdSeconds = 4f;
            p.keepUntil = null;
        });
        var cabin = Find("观景吊舱", MovingPlatform);
        Edit(cabin, p =>
        {
            p.travel = new Vector2(0, 5.2f);
            p.arcWidth = -3.2f;
            p.speed = 2.25f;
        });
        var gallery = Find("乐园灯廊", Floor);
        Edit(gallery, p => Place(p, .5f, 10.55f, 12f, .8f));
        // At gondola top (Y=9.49), the ring reaches Y=15.55 (+4.60m above 乐园灯廊 Top=10.95) for a clean swing arc.
        var ring = Put("Mechanisms", Circle, "摩天轮挂环", -8f, 10.35f, 1.11f, 1.11f, p =>
        {
            p.followPlatform = cabin;
            p.reusable = true;
            p.from = cabin;
            p.to = gallery;
            p.inputs = new[] { Find("登舱", PressurePlate) };
        });
        Flag(2, -4f, 10.95f, ring);
        var left = Find("Vertical 0", SplitPad);
        var right = Find("Vertical 1", SplitPad);
        Move(left, -2.5f, 11.03f);
        Move(right, 2.5f, 11.03f);
        foreach (var pad in new[] { left, right })
            Edit(pad, p => p.inputs = new[] { ring });
        var gate = AtX("信号闸", Gate, .4f, 4.2f);
        Move(gate, 4.2f, 13.65f);
        Edit(gate, p =>
        {
            p.latch = true;
            p.inputs = new[] { left, right };
        });
        Put("Decorations", Takeoff, "双臂冲刺", 5.9f, 11f, .9f, .09f);
        Edit(Find("花车", Floor), p => Place(p, 19.2f, 10.33f, 8.2f, 1.25f));
        Move(map.exit, 21.5f, 12.1f);
        Edit(map.exit, p => p.inputs = new[] { map.anchor, ring, gate });
        View("环轨全景", -10f, 9f, 15f, 16f, 2.4f);
        View("花车落点", 10.5f, 12f, 22f, 9f, 2f);
    }

    private void Level06()
    {
        map.overviewZoom = 7.5f;
        var carrier = Put("Mechanisms", MovingPlatform, "垂直吊架", 5.8f, 10.7f, 2.2f, .22f, p =>
        {
            p.inputs = Array.Empty<LinkMapItem>();
            p.travel = new Vector2(0, 2.8f);
            p.speed = 1.6f;
        });
        // Restore solid collision on carriers created by the previous upgrade.
        var collider = carrier.GetComponent<Collider2D>();
        collider.isTrigger = false;
        PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        Move(map.anchor, 5.8f, 9.2f);
        Edit(map.anchor, p =>
        {
            p.followPlatform = carrier;
            p.reusable = true;
        });
        Edit(Find("塔顶", Floor), p => Place(p, 18.5f, 7.25f, 12f, .9f));
        var spring = Put("Mechanisms", Diamond, "二段弹簧", 16.5f, 9.8f, 1.11f, 1.11f, p =>
        {
            p.reusable = true;
            p.inputs = new[] { map.returnAnchor };
        });
        LinkMapItem Pad(string label, float x, int owner) =>
            Put("Mechanisms", SplitPad, label, x, 7.78f, 1.2f, .15f, p =>
            {
                p.form = LinkForm.Vertical;
                p.owner = owner;
                p.inputs = new[] { spring };
            });
        var left = Pad("二段左板", 18f, 0);
        var right = Pad("二段右板", 21f, 1);
        var gate = Put("Mechanisms", Gate, "二段起跳闸", 22.6f, 10.4f, .36f, 5.4f, p =>
        {
            p.latch = true;
            p.inputs = new[] { spring, left, right };
        });
        Put("Decorations", Takeoff, "冲天起跳", 23.9f, 7.75f, .9f, .09f);
        var relay = Put("Terrain", Floor, "中继塔", 36.1f, 10.2f, 7.8f, .9f);
        Flag(3, 34.5f, 10.65f, gate);
        Move(AtX("投掷点", Takeoff, 21.45f, 37.45f), 37.45f, 10.7f);
        var tower = Find("发射塔", Floor);
        Edit(tower, p => Place(p, 52.73f, 13.5f, 14.55f, 2.7f));
        var high = Find("牵引锚", Triangle, p => p != map.anchor);
        Move(high, 46.2f, 17.8f);
        Edit(high, p =>
        {
            p.from = relay;
            p.to = tower;
            p.inputs = new[] { gate };
        });
        Move(AtX("Vertical 0", SplitPad, 33f, 49f), 49f, 14.93f);
        Move(AtX("Vertical 1", SplitPad, 36f, 52f), 52f, 14.93f);
        Move(AtX("信号闸", Gate, 38f, 54f), 54f, 17.55f);
        var timer = Find("发射器", Square);
        Move(timer, 56f, 17.2f);
        Edit(timer, p => p.holdSeconds = 4.5f);
        var last = AtX("信号闸", Gate, 41f, 57f);
        Move(last, 57f, 17.55f);
        Edit(last, p => p.latch = false);
        Move(map.exit, 58.8f, 15.95f);
        View("冲天飞跃", 29f, 11f, 22f, 12f, 2.4f);
        Move(AtX("瞄准区", CameraZone, 22f, 38f), 38f, 11.7f);
        Move(Find("广播中心", CameraZone), 51f, 16f);
    }
}
