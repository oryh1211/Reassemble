#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Editor utility for one-click synchronization of background style across floors, gates, hazards, and mechanisms.
internal static class LinkMapStyleTool
{
    private const string MaterialFolder = "Assets/LinkMaps/StyleMaterials";

    private static readonly LinkStyleOverride[] StyleButtons =
    {
        LinkStyleOverride.Auto,
        LinkStyleOverride.Print,
        LinkStyleOverride.Graffiti,
        LinkStyleOverride.Watercolor,
        LinkStyleOverride.Collage,
        LinkStyleOverride.Cyber
    };

    private static readonly string[] ShortLabels =
    {
        "跟随城市",
        "印刷",
        "涂鸦",
        "水彩",
        "拼贴",
        "未来"
    };

    private static readonly Color[] SwatchBuffer = new Color[7];
    private static readonly int KindId = Shader.PropertyToID("_Kind");
    private static readonly int StyleId = Shader.PropertyToID("_Style");
    private static readonly int InkId = Shader.PropertyToID("_Ink");
    private static readonly int PaperId = Shader.PropertyToID("_Paper");
    private static readonly int AccentId = Shader.PropertyToID("_Accent");
    private static readonly int Accent2Id = Shader.PropertyToID("_Accent2");
    private static readonly int DotScaleId = Shader.PropertyToID("_DotScale");

    internal static int InferArtTheme(LinkCampaignMap map)
    {
        if (!map) return LinkLevelCatalog.FirstCampaignIndex;
        if (map.theme > 0)
            return LinkLevelCatalog.FirstCampaignIndex - 1 + Mathf.Clamp(map.theme, 1, LinkLevelCatalog.CampaignCount);

        string mapName = map.name;
        if (!string.IsNullOrEmpty(mapName) && mapName.StartsWith("Level") && mapName.Length >= 7 &&
            int.TryParse(mapName.Substring(5, 2), out int levelNumber) &&
            levelNumber >= 1 && levelNumber <= LinkLevelCatalog.CampaignCount)
        {
            return LinkLevelCatalog.FirstCampaignIndex - 1 + levelNumber;
        }

        return LinkLevelCatalog.FirstCampaignIndex + LinkLevelCatalog.CampaignCount - 1;
    }

    internal static LinkStylePlate ResolvePlate(LinkCampaignMap map) =>
        map ? map.ResolveStylePlate(InferArtTheme(map)) : LinkStylePlate.Print;

    internal static Material EnsureStageMaterial(LinkStylePlate plate, float kind, string suffix)
    {
        plate ??= LinkStylePlate.Print;
        Shader shader = Resources.Load<Shader>("PrintedStage");
        if (!shader || !shader.isSupported) return null;

        if (!AssetDatabase.IsValidFolder("Assets/LinkMaps"))
            AssetDatabase.CreateFolder("Assets", "LinkMaps");
        if (!AssetDatabase.IsValidFolder(MaterialFolder))
            AssetDatabase.CreateFolder("Assets/LinkMaps", "StyleMaterials");

        string path = $"{MaterialFolder}/Style_{plate.Name}_{suffix}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool created = false;
        bool dirty = false;
        if (!mat)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
            created = true;
            dirty = true;
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
            dirty = true;
        }

        if (created || !MatchesPlate(mat, kind, plate))
        {
            mat.SetFloat(KindId, kind);
            LinkStageMaterials.ApplyPlate(mat, plate);
            dirty = true;
        }

        if (dirty)
            EditorUtility.SetDirty(mat);
        if (created)
            AssetDatabase.SaveAssets();
        return mat;
    }

    private static bool MatchesPlate(Material mat, float kind, LinkStylePlate plate)
    {
        return Mathf.Approximately(mat.GetFloat(KindId), kind)
            && Mathf.Approximately(mat.GetFloat(StyleId), plate.ShaderStyleId)
            && Mathf.Approximately(mat.GetFloat(DotScaleId), plate.DotScale)
            && VectorApprox(mat.GetVector(InkId), LinkPalette.ShaderGamma(plate.Ink))
            && VectorApprox(mat.GetVector(PaperId), LinkPalette.ShaderGamma(plate.Paper))
            && VectorApprox(mat.GetVector(AccentId), LinkPalette.ShaderGamma(plate.Accent))
            && VectorApprox(mat.GetVector(Accent2Id), LinkPalette.ShaderGamma(plate.Accent2));
    }

    private static bool VectorApprox(Vector4 a, Vector4 b) => (a - b).sqrMagnitude < 1e-6f;

    internal static void ApplyStyleToMap(LinkCampaignMap map, LinkStyleOverride? newOverride = null, int? newTheme = null)
    {
        if (!map) return;

        bool isPersistentAsset = EditorUtility.IsPersistent(map);
        if (Application.isPlaying)
        {
            if (isPersistentAsset) return;
            if (newOverride.HasValue) map.styleOverride = newOverride.Value;
            if (newTheme.HasValue) map.theme = Mathf.Clamp(newTheme.Value, 0, LinkLevelCatalog.CampaignCount);
            LinkStylePlate runtimePlate = ResolvePlate(map);
            LinkStylePlate.SetCurrent(runtimePlate);
            map.ApplyThemeStyle(runtimePlate);
            SceneView.RepaintAll();
            return;
        }

        bool standaloneUndo = newOverride.HasValue || newTheme.HasValue;
        if (standaloneUndo)
            Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("一键切换关卡背景风格");

        if (standaloneUndo)
        {
            Undo.RecordObject(map, "切换关卡背景风格");
            if (newOverride.HasValue) map.styleOverride = newOverride.Value;
            if (newTheme.HasValue) map.theme = Mathf.Clamp(newTheme.Value, 0, LinkLevelCatalog.CampaignCount);
            RecordModified(map);
        }

        LinkStylePlate plate = ResolvePlate(map);
        Material floorMat = EnsureStageMaterial(plate, 1f, "Floor");
        Material gateMat = EnsureStageMaterial(plate, 2f, "Gate");
        Material hazardMat = EnsureStageMaterial(plate, 3f, "Hazard");

        LinkMapItem[] items = map.GetComponentsInChildren<LinkMapItem>(true);
        for (int i = 0; i < items.Length; i++)
            ApplyStyleToMapItem(items[i], plate, floorMat, gateMat, hazardMat);

        SpriteRenderer[] decoSprites = map.CollectDecorationSprites();
        if (decoSprites.Length > 0)
        {
            for (int i = 0; i < decoSprites.Length; i++)
                if (decoSprites[i]) Undo.RecordObject(decoSprites[i], "同步装饰配色");
            map.ApplyDecorationStyle(plate);
            for (int i = 0; i < decoSprites.Length; i++)
                if (decoSprites[i]) RecordModified(decoSprites[i]);
        }

        RecordModified(map);
        Undo.CollapseUndoOperations(group);
        SceneView.RepaintAll();
    }

    internal static void ApplyStyleToItem(LinkCampaignMap map, GameObject placedRoot)
    {
        if (!map || !placedRoot || Application.isPlaying) return;
        LinkStylePlate plate = ResolvePlate(map);
        Material floorMat = EnsureStageMaterial(plate, 1f, "Floor");
        Material gateMat = EnsureStageMaterial(plate, 2f, "Gate");
        Material hazardMat = EnsureStageMaterial(plate, 3f, "Hazard");

        LinkMapItem[] items = placedRoot.GetComponentsInChildren<LinkMapItem>(true);
        for (int i = 0; i < items.Length; i++)
            ApplyStyleToMapItem(items[i], plate, floorMat, gateMat, hazardMat);
    }

    internal static void DrawStyleSwitcherGUI(LinkCampaignMap map)
    {
        if (!map) return;

        bool blockedInPlayMode = Application.isPlaying && EditorUtility.IsPersistent(map);
        LinkStylePlate plate = ResolvePlate(map);
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("背景风格一键切换（地板 + 门 + 危险区 + 全部机关）", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("当前生效风格", $"{LinkStylePlate.DisplayName(plate.Kind)}（模式：{LinkStylePlate.DisplayName(map.styleOverride)}）");

        DrawPalettePreviewRow(plate);

        using (new EditorGUI.DisabledScope(blockedInPlayMode))
        {
            int currentIndex = (int)map.styleOverride;
            for (int row = 0; row < 2; row++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int col = 0; col < 3; col++)
                {
                    int idx = row * 3 + col;
                    bool selected = currentIndex == idx;
                    Color prevBg = GUI.backgroundColor;
                    if (selected) GUI.backgroundColor = new Color(0.75f, 0.92f, 1f);
                    if (GUILayout.Button(selected ? "● " + ShortLabels[idx] : ShortLabels[idx], GUILayout.Height(24)))
                    {
                        ApplyStyleToMap(map, newOverride: StyleButtons[idx]);
                    }
                    GUI.backgroundColor = prevBg;
                }
                EditorGUILayout.EndHorizontal();
            }

            if (GUILayout.Button("一键同步本关地板与机关风格", GUILayout.Height(24)))
                ApplyStyleToMap(map);
        }

        if (blockedInPlayMode)
            EditorGUILayout.HelpBox("播放模式下请选中运行中的关卡实例进行实时切换，或停止播放后再修改 Prefab 资产。", MessageType.Info);

        EditorGUILayout.EndVertical();
    }

    private static void DrawPalettePreviewRow(LinkStylePlate plate)
    {
        Rect rect = GUILayoutUtility.GetRect(18, 16, GUILayout.ExpandWidth(true));
        SwatchBuffer[0] = plate.Paper;
        SwatchBuffer[1] = plate.Accent;
        SwatchBuffer[2] = plate.MechanismReady;
        SwatchBuffer[3] = plate.MechanismLive;
        SwatchBuffer[4] = plate.SplitPadA;
        SwatchBuffer[5] = plate.SplitPadB;
        SwatchBuffer[6] = plate.MechanismInk;
        float gap = 3f;
        float width = (rect.width - gap * (SwatchBuffer.Length - 1)) / SwatchBuffer.Length;
        for (int i = 0; i < SwatchBuffer.Length; i++)
        {
            Rect cell = new Rect(rect.x + i * (width + gap), rect.y + 1f, width, rect.height - 2f);
            EditorGUI.DrawRect(new Rect(cell.x - 1f, cell.y - 1f, cell.width + 2f, cell.height + 2f), Color.black);
            EditorGUI.DrawRect(cell, SwatchBuffer[i]);
        }
    }

    private static void ApplyStyleToMapItem(LinkMapItem item, LinkStylePlate plate, Material floorMat, Material gateMat, Material hazardMat)
    {
        if (!item) return;
        SpriteRenderer[] renderers = item.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i]) Undo.RecordObject(renderers[i], "同步机关风格配色");

        SpriteRenderer rootRenderer = item.GetComponent<SpriteRenderer>();
        if (rootRenderer)
        {
            switch (item.kind)
            {
                case LinkPiece.Floor:
                case LinkPiece.MovingPlatform:
                    if (floorMat) rootRenderer.sharedMaterial = floorMat;
                    break;
                case LinkPiece.Gate:
                    if (gateMat) rootRenderer.sharedMaterial = gateMat;
                    break;
                case LinkPiece.Hazard:
                    if (hazardMat) rootRenderer.sharedMaterial = hazardMat;
                    break;
            }
        }

        item.ApplyThemeStyle(plate);

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i]) RecordModified(renderers[i]);
    }

    private static void RecordModified(Object obj)
    {
        if (!obj) return;
        if (PrefabUtility.IsPartOfPrefabInstance(obj))
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        EditorUtility.SetDirty(obj);
    }
}
#endif
