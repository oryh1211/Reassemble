using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LinkPiece;

internal sealed class LinkCampaignBatch3Upgrader
{
    private readonly LinkCampaignMap map;

    private LinkCampaignBatch3Upgrader(GameObject root)
    {
        map = root.GetComponent<LinkCampaignMap>();
        if (!map) throw new InvalidOperationException($"Missing LinkCampaignMap on {root.name}");
    }

    [MenuItem("Tools/Link/Maps/Apply Batch 3 Upgrade (L07-L09)")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出 Play Mode 后再升级关卡。");

        for (int i = 7; i <= 9; i++)
        {
            string path = $"Assets/Resources/Campaign/Level{i:00}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var upgrade = new LinkCampaignBatch3Upgrader(root);
                switch (i)
                {
                    case 7: upgrade.Level07(); break;
                    case 8: upgrade.Level08(); break;
                    case 9: upgrade.Level09(); break;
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
        Debug.Log("LINK BATCH 3 已升级 Level07–09");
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

    private LinkMapItem Platform(string label, float x, float y, float width, float height,
        Vector2 travel, float speed, params LinkMapItem[] inputs) =>
        Put("Mechanisms", MovingPlatform, label, x, y, width, height, p =>
        {
            p.travel = travel;
            p.speed = speed;
            p.inputs = inputs;
        });

    private LinkMapItem Plate(string label, float x, float y, float width, float height,
        LinkWeight weight, float hold, LinkMapItem source) =>
        Put("Mechanisms", PressurePlate, label, x, y, width, height, p =>
        {
            p.accepts = weight;
            p.latch = hold == 0f;
            p.holdSeconds = hold;
            p.inputs = new[] { source };
        });

    private void SplitView(string label, float x, float y, float width, float zoom, Vector2 offset) =>
        Put("CameraZones", CameraZone, label, x, y, width, 14f, p =>
        {
            p.zoom = zoom;
            p.affectSplitOffset = true;
            p.cameraOffset = offset;
        });

    private static void AlignLiftTop(LinkMapItem lift, float top)
    {
        var box = lift.GetComponent<BoxCollider2D>();
        float offset = (top - lift.Pos.y - lift.travel.y) / lift.transform.lossyScale.y;
        box.offset = new Vector2(0f, offset - box.size.y * .5f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(box);
    }

    private static void BevelLift(LinkMapItem lift)
    {
        var box = lift.GetComponent<BoxCollider2D>();
        if (box)
        {
            box.size = new Vector2(.95f, 1f);
            box.offset = Vector2.zero;
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        }
        var ramp = lift.GetComponent<PolygonCollider2D>();
        if (!ramp) ramp = lift.gameObject.AddComponent<PolygonCollider2D>();
        ramp.pathCount = 1;
        ramp.SetPath(0, new[]
        {
            new Vector2(-.5f, -.5f), new Vector2(.5f, -.5f),
            new Vector2(.5f, .3f), new Vector2(.475f, .5f),
            new Vector2(-.475f, .5f), new Vector2(-.5f, .3f)
        });
        EditorUtility.SetDirty(ramp);
    }

    private static void ResetFloorBox(LinkMapItem floor)
    {
        var box = floor.GetComponent<BoxCollider2D>();
        if (box)
        {
            box.size = Vector2.one;
            box.offset = Vector2.zero;
            PrefabUtility.RecordPrefabInstancePropertyModifications(box);
        }
        var ramp = floor.GetComponent<PolygonCollider2D>();
        if (ramp) UnityEngine.Object.DestroyImmediate(ramp, true);
    }

    private void Level07()
    {
        map.overviewZoom = 7f;
        map.fallY = -4f;
        var runway = Find("助跑台", Floor);
        var landing = Find("窄门", Floor);
        Edit(map.anchor, p =>
        {
            p.from = runway;
            p.to = landing;
            p.passOnRelease = true;
            p.reusable = true;
        });
        var relay = Put("Mechanisms", Triangle, "空中接力锚", 15.2f, 6.2f, 1.11f, 1.11f, p =>
        {
            p.from = runway;
            p.to = landing;
            p.passOnRelease = p.reusable = true;
            p.inputs = new[] { map.anchor };
        });
        var crane = Platform("巡航天车", 18.5f, 7.8f, 2.2f, .22f, new Vector2(2.2f, 0), 1.3f);
        Move(map.returnAnchor, 18.5f, 5.8f);
        Edit(map.returnAnchor, p =>
        {
            p.from = runway;
            p.to = landing;
            p.followPlatform = crane;
            p.reusable = true;
            p.inputs = new[] { relay };
        });
        Edit(landing, p =>
        {
            Place(p, 27.55f, -.3f, 8.9f, .9f);
            p.deployFrom = map.returnAnchor;
        });
        Edit(Find("门楣", Floor), p => Place(p, 25.95f, 5.2f, .9f, 3.6f));
        var lowerGate = AtX("信号闸", Gate, 21f, 27f);
        Move(lowerGate, 27f, 2.85f);
        Edit(lowerGate, p => p.inputs = new[] { map.returnAnchor });
        Flag(1, 30.5f, .15f, map.returnAnchor);

        var start = Put("Terrain", Floor, "下身起荡台", 37f, -.3f, 3.4f, .9f);
        ResetFloorBox(start);
        Put("Decorations", Takeoff, "腿荡起跳", 38.1f, .2f, .9f, .09f);
        var east = Put("Terrain", Floor, "东塔下台", 46.5f, -.3f, 5.2f, .9f);
        var leg = Put("Mechanisms", Circle, "下身腿环", 41.4f, 4.75f, 1.11f, 1.11f, p =>
        {
            p.reusable = true;
            p.passOnRelease = false;
            p.from = start;
            p.to = east;
            p.inputs = new[] { map.returnAnchor };
        });
        var power = Find("下身持续供电", SplitPad);
        var safety = Find("上身保险", SplitPad);
        Move(power, 46.5f, .23f);
        Edit(power, p =>
        {
            p.inputs = new[] { leg };
            p.holdSeconds = 2f;
        });
        Move(safety, 24f, 8.58f);
        var leftLift = Find("上行左舱", MovingPlatform);
        Edit(leftLift, p =>
        {
            Place(p, 33.6f, .06f, 3.18f, .18f);
            p.travel = Vector2.up * 8.35f;
            p.inputs = new[] { power };
            p.keepUntil = safety;
            BevelLift(p);
        });
        var lowerLift = Find("下身接驳舱", MovingPlatform);
        var lowerBoard = Plate("下身接驳板", 50.7f, .27f, 1.6f, .24f, LinkWeight.Body, 3.5f, safety);
        Edit(lowerBoard, p => p.followPlatform = lowerLift);
        Edit(lowerLift, p =>
        {
            Place(p, 50.7f, .06f, 3.18f, .18f);
            p.travel = Vector2.up * 8.35f;
            p.inputs = new[] { lowerBoard };
            BevelLift(p);
        });
        Edit(Find("逆行天桥", Floor), p => Place(p, 16.5f, 8.25f, 31f, .5f));
        Put("Terrain", Floor, "东高廊", 42.2f, 8.25f, 13.8f, .5f);
        var upperGate = AtX("信号闸", Gate, 21.5f, 27.5f);
        Move(upperGate, 27.5f, 11.2f);
        Edit(upperGate, p =>
        {
            p.inputs = new[] { power };
            p.keepUntil = safety;
        });
        Flag(2, 21.5f, 8.5f, safety);
        foreach (var pad in new[] { Find("Vertical 0", SplitPad), Find("Vertical 1", SplitPad) })
            Edit(pad, p => { p.holdSeconds = 4f; p.latch = false; });
        var last = AtX("信号闸", Gate, 7.7f);
        Edit(map.exit, p => p.inputs = new[] { last, leg });
        Edit(AtX("瞄准区", CameraZone, 6f), p => Place(p, 6f, 3f, 12f, 10f));
        Edit(AtX("瞄准区", CameraZone, 12f, 18f), p =>
        {
            Place(p, 18f, 4f, 16f, 10f);
            p.zoom = 2.2f;
        });
        SplitView("西井分屏", 33.5f, 4.5f, 9f, 1.3f, new Vector2(-1f, .8f));
        SplitView("东井腿荡", 43.2f, 4f, 17.5f, 2f, new Vector2(1.2f, .6f));
    }

    private void Level08()
    {
        map.overviewZoom = 7f;
        var foot = Find("脚控换层", Square);
        var toggle = Put("Mechanisms", Square, "跷跷板开关", 15.5f, 7.95f, 1f, 1f, p =>
        {
            p.holdSeconds = 8f;
            p.inputs = new[] { foot };
        });
        Edit(Find("折叠桥 B", MovingPlatform), p =>
        {
            p.inputs = new[] { foot };
            p.reverseWhen = toggle;
            p.speed = 1.5f;
        });
        var bridge = Find("折叠桥 A", MovingPlatform);
        Edit(bridge, p =>
        {
            p.inputs = new[] { foot, toggle };
            p.keepUntil = map.anchor;
            p.speed = 4.2f;
        });
        var crane = Platform("摆荡天车", 2.8f, 12.2f, 2.2f, .22f, new Vector2(1.8f, 0), 1.4f);
        Move(map.anchor, 2.8f, 10.65f);
        Edit(map.anchor, p =>
        {
            p.from = bridge;
            p.to = Find("归途", Floor);
            p.inputs = new[] { foot };
            p.followPlatform = crane;
            p.reusable = true;
        });
        Flag(2, -4.6f, 6f, map.anchor);
        Edit(Find("寻星镜", Square), p => p.holdSeconds = 5.5f);
        Edit(AtX("信号闸", Gate, .2f), p => p.latch = false);
        var boarded = Find("登舱", PressurePlate);
        foreach (var pad in new[] { Find("Vertical 0", SplitPad), Find("Vertical 1", SplitPad) })
            Edit(pad, p =>
            {
                p.inputs = new[] { boarded };
                p.holdSeconds = 3.5f;
                p.latch = false;
            });
    }

    private void Level09()
    {
        map.overviewZoom = 7.5f;
        var safety = Find("上身保险", SplitPad);
        var west = Find("西翼暗井", MovingPlatform);
        var boarding = Plate("西翼下身接驳板", -17f, -.1f, 1.6f, .24f, LinkWeight.Body, 2.5f, safety);
        Edit(boarding, p => p.followPlatform = west);
        Edit(west, p =>
        {
            p.anyInput = true;
            p.inputs = new[] { Find("下身持续供电", SplitPad), boarding };
            p.keepUntil = null;
            AlignLiftTop(p, 4.5f);
        });
        Platform("西北连廊", -12.25f, 10f, 6.4f, .36f, Vector2.down * 5.68f, 4.2f, safety);
        Flag(2, -8f, 4.5f, safety);
        var north = Find("北锁", Gate);
        Edit(Find("北梯", MovingPlatform), p =>
        {
            p.anyInput = true;
            p.inputs = new[] { AtX("Vertical 0", SplitPad, -3f), safety };
            p.reverseWhen = north;
            p.travel = Vector2.up * 4.65f;
        });
        Edit(AtX("Vertical 0", SplitPad, -4.55f), p => p.holdSeconds = 3f);
        Edit(AtX("Vertical 1", SplitPad, -1.45f), p => p.holdSeconds = 3f);
        Platform("北东天桥", 3.5f, 9.5f, 3f, .36f, Vector2.down * 5.18f, 4f, north);
        Flag(3, 6f, 0f, north);

        Edit(Find("东岸", Floor), p => Place(p, 8.5f, -.45f, 7f, .9f));
        var extension = Put("Mechanisms", Hexagon, "东翼延绳", 8f, 2.2f, 1f, 1f,
            p => p.inputs = Array.Empty<LinkMapItem>());
        var low = Plate("东下压板", 10.5f, .12f, 1.06f, .26f, LinkWeight.Part, 4.5f, extension);
        Platform("东中电梯", 14f, -.35f, 3.2f, .18f, Vector2.up * 4.76f, 3.4f, low);
        var middle = Put("Terrain", Floor, "东中台", 19f, 4.05f, 6f, .9f);
        var high = Plate("东中压板", 18f, 4.62f, 1.06f, .26f, LinkWeight.Part, 4.5f, low);
        Move(Find("投掷点", Takeoff), 20.6f, 4.55f);
        var tower = Find("东台", Floor);
        Edit(tower, p => Place(p, 30.5f, 5.5f, 7f, 5f));
        Move(map.anchor, 26.2f, 11.2f);
        Edit(map.anchor, p =>
        {
            p.from = middle;
            p.to = tower;
            p.inputs = new[] { low, high };
            p.anyInput = false;
            p.reusable = true;
        });
        var top = Plate("东顶锁", 31f, 8.12f, 1.06f, .5f, LinkWeight.Body, 0f, map.anchor);
        Edit(map.mainGate, p => p.inputs = new[] { safety, north, top });

        // The bridge spans the trapdoor. Retract it once the player reaches the courtyard.
        var drop = Plate("中庭落桥板", 1.2f, .12f, 1.3f, .26f, LinkWeight.Body, 0f, map.mainGate);
        Edit(Find("东归桥", MovingPlatform), p =>
        {
            Place(p, 3.5f, -5.2f, 2.8f, .18f);
            p.travel = Vector2.up * 5.11f;
            p.inputs = new[] { map.mainGate };
            p.reverseWhen = drop;
        });
        // Keep the underground floor below the retracted bridge (bottom -5.29).
        Move(Find("地下出口", Floor), 3f, -5.8f);
        Move(map.exit, map.exit.Pos.x, -4.5f);
        Edit(Find("西翼仰视", CameraZone), p => p.affectSplitOffset = true);
        Edit(Find("中庭", CameraZone), p => p.affectSplitOffset = true);
        View("东翼三层", 20f, 5.5f, 28f, 15f, 2.4f);
    }
}
