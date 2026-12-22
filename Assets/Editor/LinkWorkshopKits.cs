#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static LinkPiece;

public static class LinkKitFactory
{
    public const string Kits = "Assets/LinkMaps/Kits/";
    private const string Parts = "Assets/LinkMaps/Parts/";
    public static readonly string[] Names = {
        "双人交叉升降梯", "摩天轮吊舱", "三角牵引高台", "连续摆荡",
        "下半身持续供电", "头身分离管道", "双人同步压力门", "弹簧蓄力跳台"
    };

    public static void Create(string path, int kit = -1, string title = "", int order = 0)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || System.IO.File.Exists(path) || kit >= 0) return;
        CreateBlankMap(path, title, order);
    }

    [MenuItem("Tools/Link/Maps/补齐组合预制体")]
    public static void Ensure()
    {
        int missing = 0;
        foreach (string name in Names)
        {
            string file = Kits + name + ".prefab";
            if (!System.IO.File.Exists(file))
            {
                missing++;
                Debug.LogWarning("缺少组合预制体：" + file);
            }
        }
        if (missing == 0) Debug.Log("组合预制体完整（" + Names.Length + " 个）。");
    }

    private static void CreateBlankMap(string path, string title, int order)
    {
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var map = root.AddComponent<LinkCampaignMap>();
            foreach (var group in new[] { "Terrain", "Mechanisms", "Checkpoints", "CameraZones", "Decorations" })
                new GameObject(group).transform.SetParent(root.transform, false);

            map.workshop = true;
            map.displayName = title;
            map.sortKey = order;
            map.theme = 1;
            map.spawn = AddPart(root.transform, SpawnPoint, "出生点", 0, 0);
            AddPart(root.transform, Floor, "初始地面", 5, -0.45f, 18, 0.9f);
            map.exit = AddPart(root.transform, Exit, "出口", 10, 1.1f);

            foreach (var c in root.GetComponentsInChildren<Component>())
                if (PrefabUtility.IsPartOfPrefabInstance(c)) PrefabUtility.RecordPrefabInstancePropertyModifications(c);
            if (!PrefabUtility.SaveAsPrefabAsset(root, path))
                throw new System.Exception("保存失败 " + path);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    private static LinkMapItem AddPart(Transform root, LinkPiece kind, string name, float x, float y, float w = 0, float h = 0)
    {
        string group = kind switch
        {
            Floor or Hazard => "Terrain",
            Checkpoint => "Checkpoints",
            CameraZone => "CameraZones",
            Takeoff => "Decorations",
            SpawnPoint or Exit => null,
            _ => "Mechanisms"
        };
        var parent = group == null ? root : root.Find(group);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Parts + kind + ".prefab");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.name = name;
        go.transform.localPosition = new Vector3(x, y);
        if (w > 0) go.transform.localScale = new Vector3(w, h, 1);
        return go.GetComponent<LinkMapItem>();
    }
}
#endif
