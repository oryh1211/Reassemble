using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.Linq;
using static LinkPiece;

public sealed class LinkBuilder : EditorWindow
{
    static readonly string[] labels={"地面","方块开关","弹簧菱形","延绳六边形","摆荡圆环","牵引三角","持续压力板","信号门","移动平台","检查点","镜头区域","危险区","出生点","出口","分身踏板","起跳标记"};
    static readonly string[] penalties={"无限制","禁左右分裂","禁扔右手","禁扔双脚","禁上下分裂","禁跳跃","禁扔双手","禁扔头","禁扔左手"};
    static readonly string[] themes={"默认","01 各显神通","02 力不从腰","03 身首异处","04 左右为难","05 断臂求生","06 一步登天","07 脚不沾地","08 进退两难","09 分身乏术","10 五体投地"};
    string titleText="新的冒险";
    Vector2 scroll,point;
    bool centered=true,draw,left,extended;
    int tab,arms=2;
    static LinkCampaignMap Current => PrefabStageUtility.GetCurrentPrefabStage()?.prefabContentsRoot?.GetComponent<LinkCampaignMap>();
    [MenuItem("Tools/Link/关卡工坊")]
    public static void ShowWindow()
    {
        var w=GetWindow<LinkBuilder>("关卡工坊");w.minSize=new Vector2(330,350);w.Show();
    }
    void OnEnable(){if(!EditorApplication.isPlayingOrWillChangePlaymode)LinkWorkshop.Refresh();SceneView.duringSceneGui+=Draw;Selection.selectionChanged+=Redraw;EditorApplication.projectChanged+=Redraw;}
    void OnDisable(){SceneView.duringSceneGui-=Draw;Selection.selectionChanged-=Redraw;EditorApplication.projectChanged-=Redraw;SceneView.RepaintAll();}
    void Redraw(){if(!EditorApplication.isPlayingOrWillChangePlaymode)LinkWorkshop.Refresh();Repaint();SceneView.RepaintAll();}
    public static string NewMap(string title)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || string.IsNullOrWhiteSpace(title))return null;
        if(!AssetDatabase.IsValidFolder(LinkWorkshop.Folder))AssetDatabase.CreateFolder("Assets/Resources","Workshop");
        LinkWorkshop.Refresh();
        int order=LinkWorkshop.Last==18?10:LinkWorkshop.Asset(LinkWorkshop.Last).sortKey+10;
        string path=AssetDatabase.GenerateUniqueAssetPath(LinkWorkshop.Folder+"/User"+order.ToString("D4")+".prefab");
        LinkKitFactory.Create(path,-1,title.Trim(),order);
        LinkWorkshop.Refresh();
        Open(path);
        return path;
    }
    static void Open(string path)
    {
        var stage=PrefabStageUtility.OpenPrefab(path);
        if(!stage)return;
        Selection.activeGameObject=stage.prefabContentsRoot;
        var v=SceneView.lastActiveSceneView;
        if(v){v.in2DMode=true;v.drawGizmos=true;v.FrameSelected();}
    }
    void OnGUI()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode){EditorGUILayout.HelpBox("停止播放后可继续搭建。",MessageType.Info);return;}
        var map=Current;
        EditorGUILayout.LabelField(map ? map.name+"   /   "+(map.workshop?map.displayName:"原版关卡"):"五体投地   /   关卡工坊",EditorStyles.boldLabel);
        int next=GUILayout.Toolbar(tab,new[]{"地图","零件","组合","配置","测距"});
        if(next!=tab){tab=next;scroll=Vector2.zero;}
        if(map)
        {
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button("检查连线"))LinkMapEditor.CheckMap(map);
            if(GUILayout.Button("试玩已保存地图")){LinkMapEditor.Preview();GUIUtility.ExitGUI();}
            EditorGUILayout.EndHorizontal();
            if(map.workshop && !LinkWorkshop.Ready(map))EditorGUILayout.HelpBox("草稿未进选关，请补齐地面、出生点与出口，检查复活线。",MessageType.Warning);
            if(!map.workshop)EditorGUILayout.HelpBox("当前是原版地图，保存会修改原件。建议从「地图」新建独立关卡。",MessageType.Warning);
        }
        scroll=EditorGUILayout.BeginScrollView(scroll);
        if(tab==0)
        {
            titleText=EditorGUILayout.TextField("新关名称",titleText);
            using(new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(titleText)||titleText.Trim().Length>4))
                if(GUILayout.Button("新建独立关卡",GUILayout.Height(32))){NewMap(titleText);tab=1;GUIUtility.ExitGUI();}
            EditorGUILayout.HelpBox("名称建议 2～4 字。新关从 11 开始，自动进入关卡选择下一页。Ctrl+S 保存后试玩。",MessageType.Info);
            if(GUILayout.Button("刷新列表"))LinkWorkshop.Refresh();
            int number=10;
            for(int i=19;i<=LinkWorkshop.Last;i++)
            {
                var p=LinkWorkshop.Asset(i);
                if(p && GUILayout.Button((LinkWorkshop.Ready(p)?(++number).ToString("00"):"草稿")+$"   {p.displayName}    /    {p.name}")){Open(AssetDatabase.GetAssetPath(p));GUIUtility.ExitGUI();}
            }
            EditorGUILayout.LabelField("原版关卡",EditorStyles.boldLabel);
            for(int i=1;i<=10;i++)if(GUILayout.Button(themes[i])){Open($"Assets/Resources/Campaign/Level{i:00}.prefab");GUIUtility.ExitGUI();}
        }
        else if(!map)EditorGUILayout.HelpBox("请从「地图」打开或新建关卡。",MessageType.Info);
        else if(tab==3)Config(map);
        else if(tab==4)
        {
            EditorGUI.BeginChangeCheck();
            draw=EditorGUILayout.Toggle("显示能力范围",draw);
            left=EditorGUILayout.Toggle("从左边缘向左",left);
            extended=EditorGUILayout.Toggle("延绳已激活",extended);
            arms=EditorGUILayout.IntSlider("丢手数量",arms,1,2);
            if(EditorGUI.EndChangeCheck())SceneView.RepaintAll();
            EditorGUILayout.HelpBox("在层级中选择地面或移动平台。绿为普通跳，黄为丢手加速，红为弹簧跳，蓝为手部投掷与绳长，紫为分身间距。\n按满速、直立、无碰撞估算，未扣除能力限制。",MessageType.Info);
        }
        else
        {
            centered=EditorGUILayout.Toggle("放在场景视图中心",centered);
            if(!centered)point=EditorGUILayout.Vector2Field("世界坐标",point);
            EditorGUILayout.HelpBox("点击放置，W 移动，Ctrl+Z 撤销。组合自带地形，避免与原地面重叠。",MessageType.None);
            if(tab==1)
            {
                Group("地形与路线",Floor,MovingPlatform,Hazard,Takeoff,SpawnPoint,Exit,Checkpoint,CameraZone);
                Group("机关与信号",Square,Diamond,Hexagon,Circle,Triangle,PressurePlate,SplitPad,Gate);
            }
            else for(int i=0;i<LinkKitFactory.Names.Length;i++)
                if(GUILayout.Button(LinkKitFactory.Names[i],GUILayout.Height(31)))Place(map,Position(),i);
        }
        EditorGUILayout.EndScrollView();
    }
    Vector2 Position()
    {
        if(!centered || !SceneView.lastActiveSceneView)return point;
        Vector3 v=SceneView.lastActiveSceneView.pivot;
        return new Vector2(Mathf.Round(v.x*2),Mathf.Round(v.y*2))*.5f;
    }
    void Group(string title,params LinkPiece[] types)
    {
        EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
        for(int i=0;i<types.Length;i+=2)
        {
            EditorGUILayout.BeginHorizontal();
            for(int j=i;j<i+2;j++)
            {
                var type=types[j];
                var rect=GUILayoutUtility.GetRect(120,38,GUILayout.ExpandWidth(true));
                if(GUI.Button(rect,"    "+labels[(int)type]))Place(Current,Position(),-1,type);
                if(Event.current.type!=EventType.Repaint)continue;
                Vector3 c=new Vector3(rect.x+19,rect.center.y);
                Color ink=type switch{Exit=>new Color(.2f,.9f,.55f), Hazard or Gate=>new Color(1,.29f,.25f),
                    CameraZone or SpawnPoint=>Color.cyan, Floor or MovingPlatform=>Color.white,
                    SplitPad=>new Color(.76f,.45f,1),_=>new Color(1,.63f,.1f)};
                using var scope=new Handles.DrawingScope(ink);
                if(type is Circle or Triangle or Hexagon or Diamond)
                {
                    int sides=type==Triangle?3:type==Hexagon?6:type==Diamond?4:24;
                    var pts=new Vector3[sides+1];
                    for(int k=0;k<=sides;k++)pts[k]=c+Quaternion.Euler(0,0,360f*k/sides)*Vector3.down*10;
                    Handles.DrawAAPolyLine(3,pts);
                }
                else
                {
                    float h=type is Floor or Takeoff or PressurePlate or SplitPad or MovingPlatform?5:16;
                    float w=type is Checkpoint or Gate?5:18;
                    EditorGUI.DrawRect(new Rect(c.x-w/2,c.y-h/2,w,h),ink);
                    if(type==Checkpoint)EditorGUI.DrawRect(new Rect(c.x,c.y-8,11,7),ink);
                }
            }
            EditorGUILayout.EndHorizontal();
        }
    }
    public static GameObject Place(LinkCampaignMap m,Vector2 at,int kit,LinkPiece type=Floor)
    {
        if(!m || EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(m))return null;
        Undo.IncrementCurrentGroup();int group=Undo.GetCurrentGroup();
        string path=kit>=0?LinkKitFactory.Kits+LinkKitFactory.Names[kit]+".prefab":"Assets/LinkMaps/Parts/"+type+".prefab";
        var asset=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(!asset){Debug.LogError("找不到 "+path+"。可用 Maps / 补齐组合预制体。");return null;}
        LinkMapItem old=kit>=0?null:type==SpawnPoint?m.spawn:type==Exit?m.exit:null;
        GameObject go;
        if(old)go=old.gameObject;
        else
        {
            var folder=kit>=0?null:type switch{Floor or Hazard=>"Terrain",Checkpoint=>"Checkpoints",CameraZone=>"CameraZones",Takeoff=>"Decorations",SpawnPoint or Exit=>null,_=>"Mechanisms"};
            var parent=folder==null?m.transform:m.transform.Find(folder)??m.transform;
            go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);
            Undo.RegisterCreatedObjectUndo(go,"放置机关");
            go.name=kit>=0?asset.name:labels[(int)type];
        }
        Undo.RecordObject(go.transform,"定位");
        go.transform.position=at;
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        Undo.RecordObject(m,"配置关卡");
        if(kit<0)
        {
            var p=go.GetComponent<LinkMapItem>();
            if(type==Exit)m.exit=p;
            if(type==SpawnPoint)m.spawn=p;
            if(type==Checkpoint)p.order=m.GetComponentsInChildren<LinkMapItem>().Where(x=>x!=p && x.kind==Checkpoint).Select(x=>x.order).DefaultIfEmpty().Max()+1;
            PrefabUtility.RecordPrefabInstancePropertyModifications(p);
        }
        if(kit==5)m.rollHead=true;
        if(kit==0 || kit==4)m.focusHalves=true;
        LinkMapStyleTool.ApplyStyleToItem(m, go);
        Undo.CollapseUndoOperations(group);
        Selection.activeGameObject=go;
        return go;
    }
    void Config(LinkCampaignMap m)
    {
        var so=new SerializedObject(m);
        void Field(string key,string name)=>EditorGUILayout.PropertyField(so.FindProperty(key),new GUIContent(name),true);
        if(m.workshop)
        {
            Field("displayName","显示名称");
            Field("sortKey","排序值（小号在前）");
            if(m.displayName?.Length>4)EditorGUILayout.HelpBox("建议四字以内，避免文字溢出。",MessageType.Warning);
        }
        int prevTheme=m.theme;
        var theme=so.FindProperty("theme");
        theme.intValue=EditorGUILayout.Popup("城市背景",theme.intValue,themes);
        var penalty=so.FindProperty("restriction");
        penalty.enumValueIndex=EditorGUILayout.Popup("能力限制",penalty.enumValueIndex,penalties);
        Field("rollHead","方向键滚头");Field("focusHalves","分身独立跟随");
        Field("overviewZoom","Tab 览图缩放");
        Field("fallY","坠落复活线 Y");Field("spawn","出生点");Field("exit","出口");
        so.ApplyModifiedProperties();
        if(m.theme!=prevTheme)LinkMapStyleTool.ApplyStyleToMap(m);
        LinkMapStyleTool.DrawStyleSwitcherGUI(m);
        if(m.spawn)
        {
            EditorGUI.BeginChangeCheck();
            var pos=EditorGUILayout.Vector2Field("出生坐标（脚底）",m.spawn.transform.position);
            if(EditorGUI.EndChangeCheck())Place(m,pos,-1,SpawnPoint);
        }
        if(m.exit)
        {
            var e=new SerializedObject(m.exit);
            EditorGUILayout.PropertyField(e.FindProperty("inputs"),new GUIContent("出口必需信号"),true);
            e.ApplyModifiedProperties();
        }
        EditorGUILayout.HelpBox("出口要求五件归位，且这里的信号全部点亮。局部镜头请在「零件」添加镜头区域。",MessageType.Info);
    }
    void Draw(SceneView view)
    {
        if(!draw || EditorApplication.isPlaying || !Current || !Selection.activeGameObject || Event.current.type!=EventType.Repaint)return;
        var p=Selection.activeGameObject.GetComponent<LinkMapItem>();
        if(!p || !p.transform.IsChildOf(Current.transform) || (p.kind!=Floor && p.kind!=MovingPlatform))return;
        var player=Object.FindFirstObjectByType<LinkPlayer2D>();
        var level=Object.FindFirstObjectByType<LinkDemoLevel2D>(FindObjectsInactive.Include);
        if(!player || !level){Handles.Label(p.transform.position,"请加载 LinkPlayground 场景");return;}
        using var obj=new SerializedObject(player);
        using var scene=new SerializedObject(level);
        float Get(string key)=>obj.FindProperty(key).floatValue;
        float speed=Get("walkSpeed"),jump=Get("jumpSpeed"),spring=scene.FindProperty("springJumpBonus").floatValue;
        float dt=Time.fixedDeltaTime,g=Physics2D.gravity.y,sign=left?-1:1;
        var bounds=p.GetComponent<Collider2D>().bounds;
        Vector3 start=new Vector3(left?bounds.min.x:bounds.max.x,bounds.max.y);
        var center=start+Vector3.up*LinkWorkshop.LegHeight;
        using var scope=new Handles.DrawingScope(Color.white);
        void Arc(string name,float vx,float vy,Color color)
        {
            var pts=new System.Collections.Generic.List<Vector3>{start};
            Vector3 v=start;
            for(int i=0;i<600;i++)
            {
                vy+=g*dt;
                v+=new Vector3(sign*vx,vy)*dt;
                pts.Add(v);
                if(v.y<=start.y)break;
            }
            Handles.color=color;Handles.DrawAAPolyLine(3,pts.ToArray());
            Handles.Label(pts[pts.Count/2],$"{name}  {Mathf.Abs(v.x-start.x):0.0} m",new GUIStyle(EditorStyles.whiteBoldLabel){normal={textColor=color}});
        }
        Arc("普通",speed,jump,Color.green);
        Arc("丢手",speed*(1+arms*Get("speedBonusPerMissingArm")),jump,Color.yellow);
        Arc("弹簧",speed,jump+spring,new Color(1,.26f,.22f));
        float radius=extended?14:Get("limbRopeLength"),split=extended?7:Get("bodyRopeLimit");
        Handles.color=new Color(.28f,.72f,1);
        Handles.DrawWireDisc(center,Vector3.forward,radius);
        Handles.Label(center+Vector3.up*radius,$"投手绳长 {radius:0.0} m");
        float toss=Get("limbThrowSpeed");
        for(int angle=15;angle<90;angle+=15)
        {
            float rad=angle*Mathf.Deg2Rad;
            Vector3 v=center,vel=new Vector3(sign*Mathf.Cos(rad),Mathf.Sin(rad))*toss;
            for(int i=0;i<300;i++)
            {
                vel.y+=g*dt;var dest=v+vel*dt;
                if((dest-center).magnitude>radius || dest.y<start.y)break;
                Handles.DrawLine(v,dest);v=dest;
            }
        }
        Handles.color=new Color(.86f,.38f,1);
        Handles.DrawWireDisc(center,Vector3.forward,split);
        Handles.Label(center-Vector3.up*split,$"分身间距 {split:0.0} m");
    }
}