using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static LinkPiece;

internal sealed class LinkCampaignBatch1Upgrader
{
    private readonly LinkCampaignMap map;

    private LinkCampaignBatch1Upgrader(GameObject root)
    {
        map = root.GetComponent<LinkCampaignMap>();
        if (!map) throw new InvalidOperationException($"Missing LinkCampaignMap on {root.name}");
    }

    [MenuItem("Tools/Link/Maps/Apply Batch 1 Upgrade (L01-L03)")]
    private static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请退出 Play Mode 后再升级关卡。");

        for (int i = 1; i <= 3; i++)
        {
            string path = $"Assets/Resources/Campaign/Level{i:00}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var upgrade = new LinkCampaignBatch1Upgrader(root);
                switch (i)
                {
                    case 1: upgrade.Level01(); break;
                    case 2: upgrade.Level02(); break;
                    case 3: upgrade.Level03(); break;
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
        Debug.Log("LINK BATCH 1 已升级 Level01–03");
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

    private void TimedGate(LinkMapItem source, float seconds, float x)
    {
        Edit(source, p => p.holdSeconds = seconds);
        Edit(Find("信号闸", Gate, p => Mathf.Abs(p.Pos.x - x) < .01f && p.inputs.Contains(source)),
            p => p.latch = false);
    }

    private void Level01()
    {
        map.overviewZoom = 6f;
        Edit(Find("Second roof", Floor), p => Place(p, 20.30f, 7.75f, 5.40f, .60f));
        Edit(Find("Third roof", Floor), p => Place(p, 7f, 7.25f, 5.20f, .60f));
        Put("Decorations", Takeoff, "加速起跳", 18.10f, 8.09f, .90f, .09f);
        TimedGate(Find("天线电源", Square), 4.5f, -19.60f);
    }

    private void Level02()
    {
        map.overviewZoom = 6.5f;
        var east = Find("East hook", Triangle);
        var west = Find("West hook", Triangle);
        var power = Put("Mechanisms", Square, "摆渡电源", 28.54f, 11.45f, 1f, 1f, p =>
        {
            p.followPlatform = Find("Shuttle", MovingPlatform);
            p.inputs = new[] { east };
        });
        Edit(west, p => p.inputs = new[] { east, power });
        Put("Terrain", Floor, "低矮钢梁", 31.80f, 15.19f, 2.20f, 1.20f);
        var safety = Put("Mechanisms", PressurePlate, "越梁保险", 34.70f, 13.63f, 1.06f, .40f, p =>
        {
            p.accepts = LinkWeight.Body;
            p.latch = true;
            p.inputs = new[] { west };
        });
        LinkMapItem LegPlate(string label, float x) =>
            Put("Mechanisms", PressurePlate, label, x, 13.63f, .95f, .26f, p =>
            {
                p.accepts = LinkWeight.Part;
                p.latch = false;
                p.inputs = new[] { west };
                // Leave keepUntil unset so players can freely reel back a mistakenly thrown arm/head without resetting.
                p.keepUntil = null;
            });
        var left = LegPlate("左腿压板", 28.90f);
        var right = LegPlate("右腿压板", 29.95f);
        Put("Mechanisms", Gate, "检修闸", 33.50f, 16.20f, .36f, 5.40f, p =>
        {
            p.latch = false;
            p.inputs = new[] { left, right };
            p.keepUntil = safety;
        });
        // Extend west to X=27 while retaining the crane's original eastern boundary.
        Edit(Find("港口吊机", CameraZone), p => Place(p, 37.25f, 16f, 20.5f, 15f));
    }

    private void Level03()
    {
        map.overviewZoom = 6f;
        var sensor = Find("头部感应 A", Square);
        var safety = Find("身体保险 B", PressurePlate);
        TimedGate(sensor, 3.6f, 7.60f);
        Put("Mechanisms", Gate, "反相气闸", 10.20f, 2.70f, .36f, 5.40f, p =>
        {
            p.latch = false;
            p.invertInput = true;
            p.inputs = new[] { sensor };
        });
        TimedGate(Find("头部升降感应", Square), 6f, 13.40f);
        var checkpoint = Find("Checkpoint 01", Checkpoint);
        Edit(checkpoint, p => p.inputs = new[] { safety });
        Edit(Find("接头篮", MovingPlatform), p =>
        {
            p.keepUntil = checkpoint;
            // Align top surface ~2 cm above 接头站 (Y=0) to avoid snagging the player on the right seam while keeping the step-up minimal.
            p.travel = new Vector2(0f, 2.62f);
        });
        Edit(Find("下身持续供电", SplitPad), p => p.inputs = new[] { safety });

        var rail = Put("Mechanisms", MovingPlatform, "天车轨道", 39f, 6.20f, 2.40f, .22f, p =>
        {
            p.inputs = Array.Empty<LinkMapItem>();
            p.travel = new Vector2(4f, 0f);
            p.speed = 1.8f;
        });
        var ring = Find("摆荡环", Circle);
        var upper = Find("上身保险", SplitPad);
        Edit(ring, p =>
        {
            p.transform.position = new Vector3(39f, 4.33f, p.transform.position.z);
            p.followPlatform = rail;
            p.reusable = true;
        });
        Edit(Find("拱廊", Floor), p => Place(p, 49.55f, -1.42f, 8.90f, 2.20f));
        // Exit completion also requires mainGate.active. The original X=7.6 gate expires before the airlock opens.
        map.mainGate = Find("信号闸", Gate, p => p.Pos.x > 40f && p.inputs.Contains(ring));
        Edit(map.mainGate, p => p.transform.position = new Vector3(49f, p.Pos.y, p.transform.position.z));
        Edit(map.exit, p =>
        {
            p.transform.position = new Vector3(52f, p.Pos.y, p.transform.position.z);
            p.inputs = new[] { safety, upper, ring };
        });
        Edit(Find("瞄准区", CameraZone), p =>
        {
            Place(p, 42.50f, 1.50f, 18f, 9f);
            p.zoom = 2f;
        });
    }
}
