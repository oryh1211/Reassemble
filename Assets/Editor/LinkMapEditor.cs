using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Collections.Generic;

public static class LinkMapEditor
{
    const string Parts="Assets/LinkMaps/Parts/";
    const string Root="Assets/Resources/Campaign/";
    [MenuItem("Tools/Link/Maps/01 各显神通")]
    public static void First()=>Open(1);
    [MenuItem("Tools/Link/Maps/02 力不从腰")]
    public static void Second()=>Open(2);
    [MenuItem("Tools/Link/Maps/03 身首异处")]
    public static void Edit3()=>Open(3);
    [MenuItem("Tools/Link/Maps/04 左右为难")]
    public static void Edit4()=>Open(4);
    [MenuItem("Tools/Link/Maps/05 断臂求生")]
    public static void Edit5()=>Open(5);
    [MenuItem("Tools/Link/Maps/06 一步登天")]
    public static void Edit6()=>Open(6);
    [MenuItem("Tools/Link/Maps/07 脚不沾地")]
    public static void Edit7()=>Open(7);
    [MenuItem("Tools/Link/Maps/08 进退两难")]
    public static void Edit8()=>Open(8);
    [MenuItem("Tools/Link/Maps/09 分身乏术")]
    public static void Edit9()=>Open(9);
    [MenuItem("Tools/Link/Maps/10 五体投地")]
    public static void Edit10()=>Open(10);
    [MenuItem("Tools/Link/Maps/机关预制体")]
    public static void Library()
    {
        EditorUtility.FocusProjectWindow();
        Selection.activeObject=AssetDatabase.LoadAssetAtPath<GameObject>(Parts+"PressurePlate.prefab");
        EditorGUIUtility.PingObject(Selection.activeObject);
    }
    static void Open(int index)
    {
        if(EditorApplication.isPlaying) {Debug.LogWarning("请先停止播放再编辑地图");return;}
        var stage=PrefabStageUtility.OpenPrefab(Root+"Level"+index.ToString("00")+".prefab");
        Selection.activeGameObject=stage.prefabContentsRoot;
        if(SceneView.lastActiveSceneView)
        {
            var view=SceneView.lastActiveSceneView;
            view.in2DMode=true;
            view.drawGizmos=true;
            view.FrameSelected();
        }
    }
    [MenuItem("Tools/Link/Maps/试玩当前地图")]
    public static void Preview()
    {
        var stage=PrefabStageUtility.GetCurrentPrefabStage();
        if(stage==null || EditorApplication.isPlayingOrWillChangePlaymode || stage.scene.isDirty)
        {
            Debug.LogWarning("请在编辑模式打开正式地图，并先按 Ctrl+S 保存。");
            return;
        }
        int index=Enumerable.Range(1,10).Where(i=>stage.assetPath==Root+"Level"+i.ToString("00")+".prefab").Select(i=>i+8).FirstOrDefault();
        if(index==0)
        {
            var current=stage.prefabContentsRoot.GetComponent<LinkCampaignMap>();
            if(current && current.workshop && !LinkWorkshop.Ready(current)){CheckMap(current);return;}
            LinkWorkshop.Refresh();
            index=LinkWorkshop.Index(AssetDatabase.LoadAssetAtPath<GameObject>(stage.assetPath).GetComponent<LinkCampaignMap>());
        }
        if(index==0 || !Object.FindFirstObjectByType<LinkPlayer2D>())
        {
            Debug.LogWarning("请先打开 LinkPlayground 场景，再从 Tools/Link/Maps 打开正式地图。");
            return;
        }
        if(!CheckMap(stage.prefabContentsRoot.GetComponent<LinkCampaignMap>())) return;
        SessionState.SetInt("Link.Preview",index);
        EditorApplication.EnterPlaymode();
    }
    [MenuItem("Tools/Link/Maps/检查十关")]
    public static void Check()
    {
        for(int i=1;i<=10;i++)
        {
            var map=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Level"+i.ToString("00")+".prefab").GetComponent<LinkCampaignMap>();
            CheckMap(map);
        }
    }
    public static bool CheckMap(LinkCampaignMap map)
    {
        var all=map.GetComponentsInChildren<LinkMapItem>();
        int errors=0;
        void Bad(string note,Object context){errors++;Debug.LogError(map.name+" / "+note,context);}
        if(map.workshop)
        {
            if(all.Count(p=>p.kind==LinkPiece.SpawnPoint)!=1 || !map.spawn || map.spawn.kind!=LinkPiece.SpawnPoint)Bad("需要唯一的出生点并绑定",map);
            if(all.Count(p=>p.kind==LinkPiece.Exit)!=1 || !map.exit || map.exit.kind!=LinkPiece.Exit)Bad("需要唯一的出口并绑定",map);
            if(!all.Any(p=>p.kind==LinkPiece.Floor || p.kind==LinkPiece.MovingPlatform))Bad("缺少地面",map);
            if(map.spawn && map.spawn.transform.position.y<=map.fallY)Bad("出生点低于复活线",map);
        }
        foreach(var item in map.workshop ? new[]{map.spawn,map.exit} : map.name=="Level01" || map.name=="Level02" ? new[]{map.spawn,map.exit,map.firstSwitch,map.mainGate,map.runway,map.island,map.anchor} : new[]{map.spawn,map.exit,map.runway,map.island,map.firstSwitch})
            if(!item || !all.Contains(item)) Bad("根节点引用缺失或对象已关闭",map);
        var orders=new HashSet<int>();
        foreach(var p in all)
        {
            if(!p.GetComponent<Collider2D>() || !p.GetComponent<SpriteRenderer>()) Bad("缺少碰撞器或渲染器",p);
            if(p.kind==LinkPiece.Checkpoint && (p.order<1 || !orders.Add(p.order))) Bad("检查点 Order 从 1 开始且不能重复",p);
            foreach(var source in new[]{p.keepUntil,p.reverseWhen,p.enableAfter})
                if(source && (source==p || !all.Contains(source)))Bad("附加信号无效",p);
            if(p.deployFrom && (!all.Contains(p.deployFrom) || p.deployFrom.kind!=LinkPiece.Circle || p.deployFrom.to!=p))Bad("展开平台的圆环或落点引用错误",p);
            if(p.followPlatform && (p.followPlatform==p || !all.Contains(p.followPlatform) || p.followPlatform.kind!=LinkPiece.MovingPlatform))
                Bad("随动目标必须是本关有效的 MovingPlatform",p);
            if(p.inputs.Any(s=>!s || s==p || !all.Contains(s))) Bad("Inputs 连接无效",p);
            if(p.kind==LinkPiece.Gate && p.inputs.Length==0)Bad("门没有信号源",p);
            if((p.kind==LinkPiece.Circle || p.kind==LinkPiece.Triangle) && (!p.from || !p.to))Bad("请设置 From 和 To 平台",p);
            if(map.workshop && (p.kind==LinkPiece.Circle || p.kind==LinkPiece.Triangle) && p.from && p.to)
            {
                bool Platform(LinkMapItem x)=>all.Contains(x) && (x.kind==LinkPiece.Floor || x.kind==LinkPiece.MovingPlatform);
                if(p.from==p.to || !Platform(p.from) || !Platform(p.to))Bad("起跳与落脚需绑定两个不同的有效平台",p);
            }
            if(map.workshop && p.kind==LinkPiece.SplitPad && p.form==LinkForm.Whole)Bad("分身板请选择 Waist 或 Vertical",p);
            if(p.kind==LinkPiece.MovingPlatform && !p.GetComponent<Rigidbody2D>())Bad("平台缺少刚体",p);
        }
        Debug.Log($"MAP {map.name}: {all.Length} 件，{orders.Count} 个检查点，{errors} 个问题",map);
        return errors==0;
    }
}

[CustomEditor(typeof(LinkCampaignMap))]
public class LinkMapInspector : Editor
{
    public override void OnInspectorGUI()
    {
        var map = (LinkCampaignMap)target;
        EditorGUILayout.HelpBox("拖入 Parts 预制体，用 W 移动、R 缩放。黄线表示信号或平台行程，青框表示镜头区。Ctrl+S 保存地图。",MessageType.Info);
        if(GUILayout.Button("打开关卡工坊")) LinkBuilder.ShowWindow();
        if(GUILayout.Button("试玩已保存的地图")) LinkMapEditor.Preview();
        if(GUILayout.Button("检查当前地图")) LinkMapEditor.CheckMap(map);
        if(GUILayout.Button("在 Project 中定位机关库")) LinkMapEditor.Library();
        LinkMapStyleTool.DrawStyleSwitcherGUI(map);
        int prevTheme = map.theme;
        LinkStyleOverride prevOverride = map.styleOverride;
        DrawDefaultInspector();
        if (map.theme != prevTheme || map.styleOverride != prevOverride)
            LinkMapStyleTool.ApplyStyleToMap(map);
    }
}

[CustomEditor(typeof(LinkMapItem)),CanEditMultipleObjects]
public class LinkPieceInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        void Field(string key,string label)
        {
            var p=serializedObject.FindProperty(key);
            EditorGUILayout.PropertyField(p,new GUIContent(label,p.tooltip),true);
        }
        var obj=(LinkMapItem)target;
        EditorGUILayout.LabelField("类型",obj.kind.ToString());
        if(obj.kind==LinkPiece.PressurePlate || obj.kind==LinkPiece.SplitPad)
        { Field("latch","锁存");Field("inputs","前置信号"); }
        if(obj.kind==LinkPiece.Diamond || obj.kind==LinkPiece.Square || obj.kind==LinkPiece.Circle || obj.kind==LinkPiece.Triangle || obj.kind==LinkPiece.Hexagon)
        { Field("inputs","前置信号"); }
        if(obj.kind==LinkPiece.Floor) Field("deployFrom","展开所需圆环");
        switch(obj.kind)
        {
            case LinkPiece.PressurePlate:
                Field("accepts","触发来源");Field("keepUntil","允许收回的信号");break;
            case LinkPiece.Square:case LinkPiece.Diamond:case LinkPiece.Hexagon:
                EditorGUILayout.HelpBox("头、手、脚均可触发。",MessageType.Info);break;
            case LinkPiece.Triangle:case LinkPiece.Circle:
                EditorGUILayout.HelpBox(obj.kind==LinkPiece.Circle ? "头、手、脚均可挂上圆环。" : "三角牵引仅接受抛出的手。",MessageType.Info);
                Field("lowerEntry","仅下层进入");Field("passOnRelease","空中交接");Field("from","起跳平台 From");Field("to","落脚平台 To");break;
            case LinkPiece.SplitPad:
                Field("form","分裂形态");Field("owner","上或左 0 / 下或右 1");break;
            case LinkPiece.CameraZone:
                Field("cameraOffset","镜头偏移");Field("zoom","视野增量");Field("affectSplitOffset","分屏偏移");break;
            case LinkPiece.Checkpoint:Field("order","顺序 Order");goto case LinkPiece.Exit;
            case LinkPiece.MovingPlatform:
                Field("keepUntil","保持升起信号");Field("reverseWhen","复位信号");Field("travel","行程");Field("arcWidth","弧线横向偏移");Field("speed","速度");goto case LinkPiece.Exit;
            case LinkPiece.Gate:Field("enableAfter","启用闸门信号");Field("keepUntil","旁路信号");Field("latch","常开锁存");goto case LinkPiece.Exit;
            case LinkPiece.Exit:Field("inputs","信号源 Inputs");break;
        }
        if(obj.kind is LinkPiece.Diamond or LinkPiece.Circle or LinkPiece.Triangle)
            Field("reusable","可重复使用");
        if(obj.kind is LinkPiece.Square or LinkPiece.PressurePlate or LinkPiece.SplitPad or LinkPiece.Gate)
            Field("holdSeconds","限时保持秒数");
        if(obj.kind is LinkPiece.Square or LinkPiece.Diamond or LinkPiece.Hexagon or LinkPiece.Circle or LinkPiece.Triangle
            or LinkPiece.PressurePlate or LinkPiece.SplitPad or LinkPiece.MovingPlatform or LinkPiece.Gate or LinkPiece.Exit)
        {
            Field("anyInput","任意输入 OR");
            Field("invertInput","信号反转 NOT");
        }
        if(obj.kind is not (LinkPiece.Floor or LinkPiece.SpawnPoint or LinkPiece.Exit or LinkPiece.CameraZone or LinkPiece.MovingPlatform))
            Field("followPlatform","随动平台");
        serializedObject.ApplyModifiedProperties();
    }
}