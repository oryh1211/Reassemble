using UnityEngine;

// Persists the campaign/workshop hint toggle across retries, checkpoints, and sessions.
internal static class LinkHintSettings
{
    private const string PrefKey = "Link.HintsEnabled";
    private static bool? enabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => enabled = null;

    internal static bool Enabled
    {
        get => enabled ??= PlayerPrefs.GetInt(PrefKey, 0) != 0;
        set
        {
            if (Enabled == value) return;
            enabled = value;
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    internal static void Toggle() => Enabled = !Enabled;

    internal static string ToggleLabel => Enabled ? "关卡提示：开启" : "关卡提示：关闭";
}

internal readonly struct LinkMapHintState
{
    public readonly LinkForm Form;
    public readonly bool Split;
    public readonly bool Airborne;
    public readonly bool Missing;
    public readonly bool HeadSeated;
    public readonly int AttachedArms;
    public readonly int AttachedLegs;
    public readonly bool TunnelDone;
    public readonly int Checkpoint;
    public readonly bool GateOpen;
    public readonly Vector2 PrimaryPos;
    public readonly Vector2 SecondaryPos;
    public readonly LinkSpringBonus2D Spring;
    public readonly LinkMechanisms2D ActiveAnchor;
    public readonly LinkMechanisms2D ReleasedAnchor;

    public LinkMapHintState(
        LinkForm form,
        bool split,
        bool airborne,
        bool missing,
        bool headSeated,
        int attachedArms,
        int attachedLegs,
        bool tunnelDone,
        int checkpoint,
        bool gateOpen,
        Vector2 primaryPos,
        Vector2 secondaryPos,
        LinkSpringBonus2D spring,
        LinkMechanisms2D activeAnchor,
        LinkMechanisms2D releasedAnchor)
    {
        Form = form;
        Split = split;
        Airborne = airborne;
        Missing = missing;
        HeadSeated = headSeated;
        AttachedArms = attachedArms;
        AttachedLegs = attachedLegs;
        TunnelDone = tunnelDone;
        Checkpoint = checkpoint;
        GateOpen = gateOpen;
        PrimaryPos = primaryPos;
        SecondaryPos = secondaryPos;
        Spring = spring;
        ActiveAnchor = activeAnchor;
        ReleasedAnchor = releasedAnchor;
    }
}

// Evaluates tutorial-grade, state-aware Chinese hints for Campaign 01-10 and Workshop maps
// with zero per-frame heap allocations during OnGUI Repaint.
internal sealed class LinkCampaignHints
{
    private LinkCampaignMap map;
    private int campaignNumber;

    // Cached references resolved once in Bind() to avoid per-frame searches.
    private LinkMapItem a0, a1, a2, a3, a4, a5, a6, a7, a8, a9, a11, a12;
    private LinkRestriction cachedThrowRestriction;
    private string cachedThrowAction;
    private string cachedThrowText;

    internal void Bind(LinkCampaignMap targetMap, LinkLevelSpec spec)
    {
        map = targetMap;
        campaignNumber = spec != null && spec.Kind == LinkLevelKind.Campaign
            ? spec.Index - LinkLevelCatalog.FirstCampaignIndex + 1
            : 0;
        a0 = a1 = a2 = a3 = a4 = a5 = a6 = a7 = a8 = a9 = a11 = a12 = null;
        cachedThrowAction = null;
        cachedThrowText = null;
        if (!map || map.items == null) return;

        switch (campaignNumber)
        {
            case 1:
                a0 = Find("天线电源", LinkPiece.Square);
                break;
            case 2:
                a0 = Find("Cable extender", LinkPiece.Hexagon);
                a1 = Find("摆渡电源", LinkPiece.Square);
                a2 = Find("左腿压板", LinkPiece.PressurePlate);
                a3 = Find("右腿压板", LinkPiece.PressurePlate);
                a4 = Find("越梁保险", LinkPiece.PressurePlate);
                a5 = Find("吊机手控", LinkPiece.PressurePlate);
                a6 = Find("装卸保险", LinkPiece.PressurePlate);
                a7 = Find("摆荡环", LinkPiece.Circle);
                break;
            case 3:
                a0 = Find("反相气闸", LinkPiece.Gate);
                a1 = Find("头部升降感应", LinkPiece.Square);
                a2 = Find("上身保险", LinkPiece.SplitPad);
                break;
            case 4:
                a0 = FindAtX("信号闸", LinkPiece.Gate, 17f);
                a1 = Find("上身保险", LinkPiece.SplitPad);
                a2 = Find("配重压板", LinkPiece.PressurePlate);
                a3 = Find("顶廊开关", LinkPiece.Square);
                break;
            case 5:
                a0 = Find("保险", LinkPiece.PressurePlate);
                a1 = Find("登舱", LinkPiece.PressurePlate);
                a2 = Find("摩天轮挂环", LinkPiece.Circle);
                a3 = InputAt(map.exit, 2);
                break;
            case 6:
                a0 = Find("二段弹簧", LinkPiece.Diamond);
                a1 = Find("二段起跳闸", LinkPiece.Gate);
                a2 = FindOther(LinkPiece.Triangle, map.anchor);
                a4 = Find("发射器", LinkPiece.Square);
                a3 = InputAt(a4, 0);
                break;
            case 7:
                a0 = Find("空中接力锚", LinkPiece.Triangle);
                a1 = Find("下身腿环", LinkPiece.Circle);
                a2 = Find("上身保险", LinkPiece.SplitPad);
                a3 = InputAt(map.exit, 0);
                break;
            case 8:
                a0 = Find("跷跷板开关", LinkPiece.Square);
                a1 = Find("寻星镜", LinkPiece.Square);
                a2 = InputAt(map.exit, 1);
                break;
            case 9:
                a0 = Find("上身保险", LinkPiece.SplitPad);
                a1 = Find("北翼同步", LinkPiece.Gate);
                a2 = Find("北锁", LinkPiece.Gate);
                a3 = InputAt(a2, 0);
                a4 = Find("东翼延绳", LinkPiece.Hexagon);
                a5 = Find("东下压板", LinkPiece.PressurePlate);
                a6 = Find("东中压板", LinkPiece.PressurePlate);
                a7 = Find("东顶锁", LinkPiece.PressurePlate);
                a8 = Find("中庭落桥板", LinkPiece.PressurePlate);
                break;
            case 10:
                a0 = Find("五体延绳", LinkPiece.Hexagon);
                a1 = Find("中桥板", LinkPiece.PressurePlate);
                a2 = Find("底阶反相气闸", LinkPiece.Gate);
                a3 = Find("底阶升梯开关", LinkPiece.Square);
                a4 = Find("脚踏开关", LinkPiece.Square);
                a5 = Find("中层保险", LinkPiece.PressurePlate);
                a6 = Find("反向弹射", LinkPiece.Diamond);
                a7 = Find("金顶腿环", LinkPiece.Circle);
                a8 = Find("顶缝头感", LinkPiece.Square);
                a9 = Find("上身保险", LinkPiece.SplitPad);
                a11 = Find("终闸开关", LinkPiece.Square);
                a12 = Find("云端天车环", LinkPiece.Circle);
                break;
        }
    }

    internal string Evaluate(in LinkMapHintState s)
    {
        if (!map) return "";
        if (s.ActiveAnchor != null && s.ActiveAnchor.Attached)
            return s.ActiveAnchor.Hint(s.Form, s.Missing, s.GateOpen, false);
        if (s.ReleasedAnchor != null && s.ReleasedAnchor.IsReleased && !s.ReleasedAnchor.Traversed)
            return s.ReleasedAnchor.Hint(s.Form, s.Missing, s.GateOpen, false);

        string specific = campaignNumber switch
        {
            1 => Level01(in s),
            2 => Level02(in s),
            3 => Level03(in s),
            4 => Level04(in s),
            5 => Level05(in s),
            6 => Level06(in s),
            7 => Level07(in s),
            8 => Level08(in s),
            9 => Level09(in s),
            10 => Level10(in s),
            _ => null
        };
        return string.IsNullOrEmpty(specific) ? EvaluateGeneric(in s) : specific;
    }

    private string Level01(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return s.Missing
                ? "扔偏了？按住右键收回，收头先按 1，再砸弹簧菱形"
                : "弹簧欠拍！1–5 任选头、手或脚，左键砸中弹簧菱形";

        if (!s.TunnelDone)
        {
            if (s.Missing) return "谁还在外面？按住右键收回，收头先按 1";
            return s.Form == LinkForm.Waist
                ? "钻过矮道，上身踩紫板，下身踩蓝板。别串岗！"
                : "腰借我折一下。按 E 上下分裂，钻过矮道";
        }

        if (!Active(map.mainGate))
        {
            if (s.Missing) return "谁还在外面？按住右键收回，收头先按 1";
            if (s.Form == LinkForm.Waist) return "换个切法！矮道右侧靠拢按 E 合体，再按 Q 左右分裂";
            if (s.Form == LinkForm.Vertical)
                return s.Spring.Ready ? "绷住了！左身踩紫板，右身踩蓝板" : "左紫右蓝，往两边拉满弹力！";
            return "按 Q 左右分裂，拉开弹力并踩住左紫右蓝";
        }

        if (s.PrimaryPos.x < 35f && s.PrimaryPos.y < 5f && s.Checkpoint < 1)
        {
            if (s.Split) return "破镜重圆！两半靠拢按 Q 合体，保留弹力";
            if (s.Airborne && s.PrimaryPos.x > 23f)
                return "人在天上，手别乱收！按住 D，落地再说";
            if (s.Spring.Ready)
                return s.AttachedArms == 2
                    ? "甩一只手提速！按 2 或 3 往右前方扔，起跳线按 Space 弹射过崖"
                    : "趁手还在外面！按住 D 助跑，起跳线按 Space 弹射过崖";
            if (s.Spring.Used && s.PrimaryPos.x < 26f)
                return "弹簧只管一跳！按 R 重来，这次踩准起跳线起飞";
            return "往右过崖踩检查点，落地再按住右键收回手";
        }

        if (!Active(map.anchor))
        {
            if (s.PrimaryPos.y < 5.5f)
            {
                if (!Active(map.pressure))
                    return "站上右侧升降台，按 2 或 3 左键把一只手扔到左侧压板上";
                return "稳住别收手！等升降台把你送到高台";
            }
            if (s.PrimaryPos.y < 8.6f)
                return "往右跳上顶层，再收手往左去荡环";
            return s.Missing
                ? "先按住右键收齐手脚，准备向左侧圆环摆荡"
                : "投掷线前停下，1–5 任选部件，左键瞄准左侧圆环上沿";
        }

        if (!Active(map.returnAnchor))
        {
            if (s.PrimaryPos.x > 16f && s.PrimaryPos.x < 23f && s.PrimaryPos.y > 6.5f)
                return s.AttachedArms == 2
                    ? "屋顶大沟！按 2 或 3 往左前方甩手提速，起跳线按 Space 跳过"
                    : "按住 A 助跑，起跳线按 Space 跳过大沟，落地再收手";
            if (s.PrimaryPos.x > 2f)
                return "一路向左跳过屋顶，大沟前可甩手提速，落地再收";
            return s.Missing
                ? "按住右键收齐手脚，准备抓左上角三角形"
                : "投掷线停下，按 2 或 3，左键瞄准左上角三角尖牵引过去";
        }

        if (!Active(a0))
            return s.Missing
                ? "先按住右键收齐部件，再砸中限时方块「天线电源」"
                : "1–5 任选部件砸中限时方块「天线电源」，趁 4.5 秒内冲进绿门";
        return s.Missing
            ? "限时闸已开！按住右键收齐部件，快向左冲进绿门！"
            : "限时闸已开！快向左冲进绿门！";
    }

    private string Level02(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return s.Missing
                ? "扔偏了？按住右键收回，收头先按 1"
                : "本关禁上下分裂！1–5 任选部件，左键砸中方块开关";

        if (!Active(a0))
            return s.Missing
                ? "先按住右键收回部件，再砸中六边形延绳"
                : "谁去续线？1–5 任选部件，左键砸中六边形延长绳索";

        if (!Active(map.mainGate))
        {
            if (s.Missing) return "长线接通！按住右键收回，收头先按 1";
            return s.Form == LinkForm.Vertical
                ? "左身（A/D）踩紫板，右身（←/→）踩蓝板开门"
                : "按 Q 左右分裂，用长绳同时踩住紫板和蓝板";
        }

        if (!Active(map.anchor))
        {
            if (s.Split) return "两半靠拢按 Q 合体，向右去牵引锚";
            return s.Missing
                ? "先按住右键收齐手脚，去投掷线前抓三角"
                : "投掷线停下，按 2 或 3，左键瞄准右上角三角尖牵引上去";
        }

        if (!Active(map.returnAnchor))
        {
            if (s.PrimaryPos.y < 9.5f)
                return s.Missing
                    ? "按住右键收齐部件，跳上左侧高层去找摆渡平台"
                    : "向左跳上高层平台，准备启动空中摆渡";
            if (!Active(a1))
                return "等摆渡平台靠近，1–5 任选部件砸中平台上的方块开关通电";
            if (s.PrimaryPos.x > 25.5f)
                return s.Missing
                    ? "摆渡已通电！先按住右键收齐部件，再站上摆渡平台"
                    : "站上移动摆渡平台，随它向左靠拢左上角三角尖";
            return "趁摆渡接近，按 2 或 3 瞄准左上角三角尖，按住右键拉过去";
        }

        if (!Active(a4))
        {
            if (s.PrimaryPos.y < 13f || s.PrimaryPos.x < 25.5f)
                return s.Missing
                    ? "按住右键收齐部件，向右过天桥去检修闸"
                    : "向右过天桥，去前方低矮钢梁前的检修闸";
            if (!Active(a2) || !Active(a3))
                return "低矮钢梁禁弯腰！按 4、5 把左腿和右腿分别扔到两块压板上开门";
            return "检修闸开了！先往右穿过踩亮「越梁保险」，再收回双腿";
        }

        if (!Active(a7))
        {
            if (s.PrimaryPos.y < 18.5f)
            {
                if (!Active(a5))
                    return s.Missing
                        ? "按住右键收齐双腿，站上右侧吊运货箱"
                        : "站上吊运货箱，按 2 或 3 往左扔一只手压住「吊机手控」升上去";
                return "稳住别收手！等吊运货箱升到顶层再往右跳";
            }
            if (!Active(a6))
                return "往右踩亮「装卸保险」，再按住右键收回手";
            return s.Missing
                ? "按住右键收齐手脚，准备向右侧圆环摆荡"
                : "投掷线停下，1–5 任选部件，左键瞄准右侧圆环上沿荡过去";
        }

        return s.Missing ? "绿门要查缺勤！按住右键收齐部件再进门" : "全员齐活！往右进绿门";
    }

    private string Level03(in LinkMapHintState s)
    {
        if (!Active(map.pressure))
        {
            if (s.HeadSeated)
                return "本关禁左右分裂！按 1 左键把头扔进下方暗道，←/→ 滚头撞方块开关";
            if (!Active(map.firstSwitch))
                return "A / D 移身体，← / → 滚头去撞下层方块开关（3.6 秒限时开门）";
            return "头已开门！趁限时按 D 跳进中层，踩亮「身体保险 B」";
        }

        if (s.Checkpoint < 1)
        {
            if (!Active(a0))
                return "等左侧限时方块熄灭，「反相气闸」会自动打开！";
            if (!Active(a1))
                return "反相气闸开了！按 ← / → 继续把头向右滚，撞亮升降方块";
            if (!s.HeadSeated)
                return "接头篮升上来了！身体走到篮边，按 1 + 右键把头收回来";
            return "头回来了！往右踩亮检查点 01";
        }

        if (!Active(a2))
        {
            if (!s.Split)
                return "按 E 上下分裂：上身站进配重电梯，下身去踩左侧蓝板供电";
            if (s.PrimaryPos.y < 4.5f)
                return "下身（←/→）稳踩蓝板升电梯，上身（A/D）坐电梯到高台";
            return "上身往右踩亮紫板「上身保险」，下身先别离开蓝板";
        }

        if (!Active(map.anchor))
        {
            if (s.Split) return "上身已锁门！两半靠拢按 E 合体";
            return s.Missing
                ? "按住右键收齐部件，走到右侧投掷点"
                : "在投掷点等移动圆环靠近，1–5 任选部件瞄准圆环上沿摆荡";
        }

        return s.Missing ? "按住右键收齐部件再进绿门" : "全员到齐！往右进绿门";
    }

    private string Level04(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return s.Missing
                ? "扔偏了？按住右键收回，收头先按 1"
                : "本关禁扔右手！用头、左手或脚（1/2/4/5）砸中六边形延绳";

        if (!Active(a0))
        {
            if (s.Missing) return "长线接通！按住右键收回，收头先按 1";
            if (!s.Split)
                return "按 Q 左右分裂：先合力坐升降台把右半送上高台，再同时踩亮上下两块限时板";
            if (!Active(map.mainGate))
                return "左右配合踩板！先左紫右蓝坐升降台，把右半送上高台打开下路门";
            return "分头踩限时板！右半（←/→）踩高台蓝板，左半（A/D）踩下层紫板同时亮灯";
        }

        if (!Active(map.anchor))
        {
            if (s.Form == LinkForm.Waist && !Active(a1))
                return "腰斩路线：下身踩蓝板升起上身井，上身向右踩亮「上身保险」";
            if (s.Split)
                return "两半靠拢合体，再向右去反相配重塔";
            if (s.PrimaryPos.y < 4.5f)
            {
                if (!Active(a2))
                    return "站上「反相配重梯」，按 4 或 5 往左扔一只脚压住配重压板升上去";
                return "保持压板别收脚！配重梯升顶后向右跳上断廊";
            }
            if (!Active(a2) && !Active(a1))
                return "往右踩亮「上身保险」，或扔脚压住下层配重压板给牵引锚供电";
            return "右手冻结！按 2 选左手，左键瞄准右上角三角尖牵引上顶廊";
        }

        if (!Active(a3))
            return s.Missing
                ? "先按住右键收齐手脚，再砸中顶廊限时方块"
                : "用头、左手或脚砸中「顶廊开关」（4.5 秒限时），趁门开冲进绿门";
        return s.Missing
            ? "终闸已限时打开！按住右键收齐部件，快向右进绿门！"
            : "终闸已开！快向右冲进绿门！";
    }

    private string Level05(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return s.Missing
                ? "扔偏了？按住右键收回，收头先按 1"
                : "本关禁扔双脚！用头或双手（1/2/3）砸中六边形延长绳索";

        if (!Active(map.anchor))
        {
            if (!Active(map.pressure) && !Active(a0))
                return "按 2 或 3 把一只手扔到「留手」压板上开门，人往右站进东井";
            if (s.PrimaryPos.y < 5.5f)
                return "保持留手别收回！站进右侧东井踩亮「保险」升上二层";
            if (s.PrimaryPos.x > 10.2f)
                return "先走到左侧投掷点，准备收回留手趁 4 秒余电荡过去";
            if (s.AttachedArms < 2)
                return "留手有 4 秒余电！按住右键收回手，趁电路还亮瞄准左侧圆环荡过去";
            return "趁余电还没灭！按 1–3 用头或手瞄准左侧圆环上沿荡向西岸";
        }

        if (!Active(a2))
        {
            if (!Active(a1))
                return s.Missing
                    ? "按住右键收齐部件，向左跳过缺口站上「观景吊舱」"
                    : "向左跳过缺口站上「观景吊舱」，踩亮「登舱」";
            if (s.PrimaryPos.y < 9.2f)
                return "观景吊舱上升中！升到最高点时准备向右侧圆环摆荡";
            return "吊舱到顶！用头或手（1/2/3）瞄准右侧「摩天轮挂环」上沿荡上灯廊";
        }

        if (!Active(a3))
        {
            if (s.Missing) return "先按住右键收齐部件";
            return s.Form == LinkForm.Vertical
                ? "左身（A/D）踩紫板，右身（←/→）踩蓝板打开终闸"
                : "按 Q 左右分裂，分别踩住灯廊上的紫板和蓝板开门";
        }

        if (s.Split) return "两半靠拢按 Q 合体，准备双臂冲刺飞跃！";
        if (s.PrimaryPos.x < 14f)
        {
            if (s.AttachedArms == 2)
                return "大沟需双臂提速！向右助跑，连按 2、3 甩出双手，起跳线按 Space 起飞";
            if (s.AttachedArms == 1)
                return "再甩另一只手！双手都甩出速度拉满，起跳线按 Space 起跳";
            return "全速冲刺中！按住 D，起跳线按 Space 飞向花车，落地再收手";
        }
        return s.Missing ? "着陆成功！按住右键收齐双手进绿门" : "全员齐活！往右进绿门";
    }

    private string Level06(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return s.Missing
                ? "扔偏了？按住右键收回，收头先按 1"
                : "本关禁上下分裂！1–5 任选部件砸中弹簧菱形激活弹跳";

        if (!Active(map.mainGate))
        {
            if (s.Missing) return "先按住右键收齐部件";
            if (s.Form != LinkForm.Vertical)
                return "按 Q 左右分裂，拉满弹力并同时踩住紫板和蓝板";
            return s.Spring.Ready ? "弹力已满！左身踩紫板，右身踩蓝板开门" : "左紫右蓝，往两边拉满弹力！";
        }

        if (!Active(map.anchor))
        {
            if (s.Split) return "两半靠拢按 Q 合体，保留弹跳增强";
            if (s.PrimaryPos.x < 12f && s.PrimaryPos.y < 2.5f)
                return s.Spring.Ready
                    ? "按住 D 助跑，在弹射起跳线按 Space 跳上高台"
                    : "弹力用掉了！按 R 重来，这次踩准起跳线起跳";
            return "在左侧投掷点等垂直吊架降下来，按 2 或 3 瞄准移动三角尖牵引过去";
        }

        if (!Active(map.returnAnchor))
            return s.Missing
                ? "先按住右键收齐部件，再去右侧投掷点"
                : "到右侧投掷点避开吊架，1–5 任选部件瞄准右上圆环荡上塔顶";

        if (!Active(a1))
        {
            if (!Active(a0))
                return s.Missing
                    ? "先按住右键收齐部件，再砸中「二段弹簧」"
                    : "塔顶第二段！任选部件砸中可重充菱形「二段弹簧」";
            if (s.Missing) return "按住右键收齐部件，准备二次蓄力";
            if (s.Form != LinkForm.Vertical)
                return "按 Q 左右分裂，拉满弹力并同时踩住二段左紫右蓝板";
            return s.Spring.Ready
                ? "弹力拉满！左紫右蓝同时踩亮打开「二段起跳闸」"
                : "往两边拉满弹力，再踩亮两块板";
        }

        if (s.Checkpoint < 3 && s.PrimaryPos.x < 31f)
        {
            if (s.Split)
            {
                if (s.Spring.Active && !s.Spring.Ready)
                    return "往两边拉满弹力，蓄满后再靠拢按 Q 合体";
                return "两半靠拢按 Q 合体，保留弹力！";
            }
            if (s.Airborne && s.PrimaryPos.x > 23.5f)
                return "人在天上，手别乱收！按住 D 飞上中继塔，落地再收";
            if (s.Spring.Active && !s.Spring.Ready)
                return "二段弹簧已重充！按 Q 左右分裂拉满弹力再合体";
            if (!s.Spring.Ready)
                return "弹力消耗了！可以再砸一次「二段弹簧」重充，或按 R 回旗点";
            return s.AttachedArms == 2
                ? "冲天飞跃！助跑同时甩一只手提速，起跳线按 Space 弹射上中继塔"
                : "按住 D 冲刺！在「冲天起跳」线按 Space 飞上中继塔";
        }

        if (!Active(a2))
            return s.Missing
                ? "按住右键收齐部件，走到右侧投掷点"
                : "站在投掷点，按 2 或 3 瞄准右上方高空三角尖，按住右键拉上发射塔";

        if (!Active(a3))
        {
            if (s.Missing) return "先按住右键收齐部件";
            return s.Form == LinkForm.Vertical
                ? "左身踩紫板，右身踩蓝板打开塔顶闸"
                : "按 Q 左右分裂，踩住紫板和蓝板打开塔顶闸";
        }

        if (s.Split) return "两半靠拢按 Q 合体";
        if (!Active(a4))
            return "任选部件砸中限时方块「发射器」（4.5 秒），趁门开冲进绿门";
        return s.Missing ? "限时门开了！按住右键收齐部件冲进绿门！" : "快向右冲进绿门！";
    }

    private string Level07(in LinkMapHintState s)
    {
        if (!Active(map.anchor))
            return "本关禁跳跃！站在投掷线前，按 2 或 3 瞄准右侧圆环荡过去（空中按 Space 脱钩）";

        if (!Active(a0))
            return "空中别落地！用另一只手瞄准前方三角形「空中接力锚」，按住右键拉过去";

        if (!Active(map.returnAnchor))
            return "脱手趁滞空再瞄准前方移动圆环，荡过缺口落上展开平台";

        if (!Active(a1))
        {
            if (s.Missing && !s.Split) return "先按住右键收齐部件，走到「上行左舱」";
            if (!s.Split)
                return "停在左侧电梯上按 E 上下分裂：上身留守电梯，下身往右去腿荡！";
            return "下身（←/→）走到腿荡起跳线，按 4 或 5 扔腿抓圆环，荡上东塔下台";
        }

        if (!Active(a2))
        {
            if (s.PrimaryPos.y < 7.5f)
                return "先收回下身的腿，让下身稳踩蓝板，把上身坐电梯送上逆行天桥";
            return "上身（A/D）向左踩亮紫板「上身保险」，下身先别离开蓝板";
        }

        if (s.Form == LinkForm.Waist)
        {
            if (s.SecondaryPos.y < 7.5f)
                return "上身安全了！下身（←/→）向右站上「下身接驳板」，坐接驳舱升到顶层";
            return "两半都在顶层啦！靠拢按 E 合体";
        }

        if (!Active(a3))
        {
            if (s.Missing) return "先按住右键收齐部件";
            return s.Form == LinkForm.Vertical
                ? "左身踩紫板，右身踩蓝板，趁 4 秒限时同时踩亮开终闸"
                : "向左去终闸前，按 Q 左右分裂踩亮两块限时分身板";
        }

        if (s.Split) return "两半靠拢按 Q 合体";
        return s.Missing ? "按住右键收齐部件，向左进绿门" : "全员齐活！向左进绿门";
    }

    private string Level08(in LinkMapHintState s)
    {
        if (!Active(map.firstSwitch))
            return "双手罢工！向右跳过折叠桥，用头或脚（1/4/5）砸中方块开关";

        if (!Active(map.anchor))
        {
            if (s.PrimaryPos.y < 5.5f)
                return s.Missing
                    ? "先按住右键收齐部件，再站上右侧回程电梯"
                    : "往右站上回程电梯踩亮「上行」，升到二层";
            if (!Active(a0))
                return "向左跳上中台，用头或脚（1/4/5）砸中「跷跷板开关」（8 秒），翻起折叠桥 A";
            if (s.PrimaryPos.x > 8.5f)
                return s.Missing
                    ? "按住右键收齐部件，趁桥面升起快向左跳上折叠桥 A"
                    : "趁 8 秒内桥面升起！快向左跳上折叠桥 A";
            return "双手不能用！按 1/4/5 用头或脚瞄准左侧移动圆环，向左荡到归途";
        }

        if (s.PrimaryPos.y < 13.5f)
            return s.Missing
                ? "按住右键收齐部件，往左站上轨道仪「登舱」"
                : "往左站上轨道仪，踩亮「登舱」升向顶层";

        if (s.PrimaryPos.x < 0.2f)
        {
            if (!Active(a1))
                return "用头或脚（1/4/5）砸中「寻星镜」（5.5 秒限时开门），趁门开向右通过";
            return s.Missing
                ? "寻星镜限时门开了！按住右键收齐部件快向右穿过"
                : "寻星镜限时门开了！快向右穿过";
        }

        if (!Active(a2))
        {
            if (s.Missing) return "先按住右键收齐部件";
            return s.Form == LinkForm.Vertical
                ? "左身踩紫板，右身踩蓝板，趁 3.5 秒限时同时踩亮开终闸"
                : "按 Q 左右分裂，同时踩住两块限时分身板打开终闸";
        }

        if (s.Split) return "终闸开了！两半靠拢按 Q 合体";
        return s.Missing ? "按住右键收齐部件再进绿门" : "全员到齐！往右进绿门";
    }

    private string Level09(in LinkMapHintState s)
    {
        if (!Active(a0))
        {
            if (!Active(map.firstSwitch))
                return "本关禁扔头！向左跳，用左手或右手压住「西手」开门，踩亮「西锁」";
            if (!s.Split)
                return s.Missing
                    ? "按住右键收回手，站进「西翼暗井」准备按 E 上下分裂"
                    : "站进「西翼暗井」按 E 上下分裂，下身回踩蓝板升起上身";
            if (s.PrimaryPos.y < 4f)
                return "下身（←/→）稳踩蓝板供电，上身（A/D）坐西翼暗井升上高台";
            return "上身向左踩亮「上身保险」锁住西翼，下身先稳住蓝板";
        }

        if (s.Form == LinkForm.Waist)
        {
            if (s.SecondaryPos.y < 4.5f)
                return "上身就位！下身走上「西翼下身接驳板」，坐电梯上来和上身汇合";
            return "两半靠拢按 E 合体，向右过西北连廊去北翼";
        }

        if (!Active(a2))
        {
            if (!Active(a1))
                return s.Form == LinkForm.Vertical
                    ? "左紫右蓝同时踩住两块限时板（3 秒），打开「北翼同步」"
                    : "过连廊到北翼！按 Q 左右分裂，同时踩亮两块限时板开「北翼同步」";
            if (!Active(a3))
                return s.Form == LinkForm.Vertical
                    ? "先让左身去踩最左侧锁存紫板，准备再开右侧北锁"
                    : "按 Q 左右分裂，去最左侧踩亮锁存紫板";
            return s.Form == LinkForm.Vertical
                ? "让右身（←/→）踩亮最右侧蓝板，打开「北锁」放下北东天桥"
                : "最后一块蓝板！靠右些按 Q 左右分裂，用右身踩亮右侧蓝板开北锁";
        }

        if (!Active(a7))
        {
            if (s.Split) return "北锁已开！两半靠拢按 Q 合体，向右过北东天桥去东岸";
            if (!Active(a4))
                return "到东岸先用手或脚砸中六边形「东翼延绳」，获得 14 米长绳！";
            if (s.PrimaryPos.y < 4f)
            {
                if (!Active(a5))
                    return "站进「东中电梯」，用手或脚压住左侧「东下压板」（4.5 秒余电）升上去";
                return "保持压板别收回！坐东中电梯升到东中台";
            }
            if (!Active(map.anchor))
            {
                if (!Active(a6))
                    return "下层压板别收！再用另一只脚或手压住「东中压板」，给牵引锚双路供电";
                return "双路压板已亮！按 2 或 3 用剩下的手瞄准右上三角尖牵引上东台";
            }
            return "按住右键收回部件，向右踩亮「东顶锁」，解锁中庭地门！";
        }

        if (s.Missing) return "按住右键收齐手脚，向左跳过平台回中庭";
        if (!Active(a8)) return "三翼全通！向左一路回到中庭，踩亮「中庭落桥板」降下地桥";
        if (s.PrimaryPos.y > -2f) return "地桥降下去了！等桥落底跳进地下出口";
        return "全员归位，走进地下绿门！";
    }

    private string Level10(in LinkMapHintState s)
    {
        // Movement 1: Head chute + inverse airlock
        if (!Active(a3) || (!s.HeadSeated && s.Checkpoint < 1 && s.PrimaryPos.x < 19f && s.PrimaryPos.y < 3f))
        {
            if (!Active(a0))
                return "终章禁扔左手！先用头、右手或脚（1/3/4/5）砸中六边形「五体延绳」";
            if (s.HeadSeated && !Active(a1))
                return s.Missing
                    ? "先按住右键收齐部件，再按 1 把头扔进中阶暗道"
                    : "按 1 左键把头扔进中阶暗道，←/→ 滚头撞限时方块";
            if (!Active(a1))
                return Active(map.firstSwitch)
                    ? "中桥护闸开了！趁 3.2 秒内身体跳上中桥踩亮「中桥板」"
                    : "A/D 移身体，←/→ 滚头撞亮「中阶限时开关」（3.2 秒），趁开门踩中桥板";
            if (!Active(a2))
                return "中桥板亮了！等中阶限时方块熄灭，「底阶反相气闸」会自动打开";
            if (!Active(a3))
                return "反相气闸开了！继续按 ←/→ 把头向右滚到底，撞亮通道感应与升梯开关";
            return "暗管接驳梯升上来了！身体走过去，按 1 + 右键收回头部，踩亮检查点 01";
        }

        // Movement 2: Moving triangle pull, timed reverse gate, westward spring jump, eastward swing
        if (!Active(map.returnAnchor))
        {
            if (!Active(a4))
                return "踩检查点 01，用头、右手或脚砸中「脚踏开关」打开东闸";
            if (!Active(map.anchor))
                return s.Missing
                    ? "先按住右键收齐部件，再去东站投掷点"
                    : "站在东站投掷点，按 3 选右手瞄准升降三角尖，按住右键拉上东侧接台";
            if (!Active(a5))
            {
                if (!Active(map.pressure))
                    return "按 3 把右手压在「中层压板」上开反关闸（4 秒余电），等回廊桥升到位";
                if (s.PrimaryPos.x > 29.5f)
                    return "中层回廊桥已就位！按住右键收回右手，趁 4 秒余电向左冲过反关闸";
                return "快向左踩亮「中层保险」与检查点 02，按住右键收齐部件！";
            }
            if (!Active(map.mainGate))
            {
                if (!Active(a6) && !s.Spring.Active)
                    return "先砸中「反向弹射」菱形激活弹簧，再准备分裂蓄力";
                if (s.Missing) return "按住右键收齐部件";
                if (s.Form != LinkForm.Vertical)
                    return "按 Q 左右分裂，拉满弹力并同时踩亮西廊左紫右蓝限时板";
                return s.Spring.Ready
                    ? "弹力拉满！同时踩亮两块限时板打开「塔顶同步闸」"
                    : "左紫右蓝，拉满弹力并同时踩亮开门";
            }
            if (s.Split)
            {
                if (s.Spring.Active && !s.Spring.Ready)
                    return "往两边拉满弹力，蓄满后再靠拢按 Q 合体";
                return "两半靠拢按 Q 合体，保留弹力！";
            }
            if (s.PrimaryPos.x > 11f && s.PrimaryPos.y < 7.5f)
            {
                if (s.Airborne && s.PrimaryPos.x < 15.5f)
                    return "人在天上，手别乱收！按住 A 飞上塔顶，落地再收";
                if (s.Spring.Active && !s.Spring.Ready)
                    return "弹力重充中！按 Q 左右分裂拉满弹力再合体";
                if (!s.Spring.Ready)
                    return "弹力已用完，可以再砸一次「反向弹射」重充蓄力！";
                return s.AttachedArms == 2
                    ? "向西弹射！按住 A 助跑并按 3 甩出右手提速，起跳线按 Space 飞上塔顶"
                    : "按住 A 冲刺，在弹射边缘起跳线按 Space 飞上塔顶起跳台！";
            }
            return s.Missing
                ? "着陆塔顶！先按住右键收齐右手"
                : "站在东向起荡点，用右手或脚（3/4/5）瞄准右上圆环荡向金顶底座";
        }

        // Movement 3: Golden dome waist-split leg swing + high-arc head toss + lower lift rejoin
        if (!Active(a9) || s.Form == LinkForm.Waist)
        {
            if (!Active(a7))
            {
                if (s.Missing && !s.Split) return "先收齐部件，站上「金顶升降机」";
                if (!s.Split)
                    return "站上「金顶升降机」按 E 上下分裂：上身留守电梯，下身去右侧腿荡！";
                return "下身（←/→）走到金顶腿荡点，按 4 或 5 扔腿抓圆环，荡上东翼接驳台";
            }
            if (!Active(a8))
            {
                if (s.PrimaryPos.y < 14.5f)
                    return "下身稳踩蓝板「下身持续供电」，把上身坐金顶升降机送上华盖";
                return "上身到顶啦！保持下身踩蓝板，按 1 高抛把头甩过顶缝砸中「顶缝头感」";
            }
            if (!Active(a9))
            {
                return !s.HeadSeated
                    ? "顶缝已开！按 1 + 右键收回头部，上身向右踩亮「上身保险」"
                    : "金顶护闸开了！上身向右踩亮「上身保险」，下身继续稳住";
            }
            if (s.SecondaryPos.y < 15.5f)
                return "上身已锁！下身（←/→）站上「下身接驳板」，坐接驳舱升上华盖";
            return "两半在华盖汇合！靠拢按 E 合体，踩亮检查点 04";
        }

        // Movement 4: Cloud dome spring jump + timed final gate + moving cloud ring
        if (!Active(a12))
        {
            if (s.PrimaryPos.x <= 25f || (s.Airborne && s.PrimaryPos.y > 17.5f))
                return "高空抓环！按 3/4/5 瞄准移动的「云端天车环」，向左荡上云端祭坛";
            if (!s.Spring.Ready && !s.Spring.Active)
                return "最终乐章！先砸中「穹顶弹簧」菱形，准备向左云端飞跃";
            if (s.Spring.Active && !s.Spring.Ready)
                return s.Form == LinkForm.Vertical
                    ? "往两边拉满弹力！蓄满后靠拢按 Q 合体"
                    : "按 Q 左右分裂，拉开弹力到满格后再合体！";
            if (s.Split) return "弹力蓄满！两半靠拢按 Q 合体";
            if (!Active(a11))
                return "等穹顶天车靠近西端时，按 3 用右手先砸中「终闸开关」（6.5 秒），立刻收回";
            return s.Missing
                ? "终闸已通电！快收回右手，向左助跑在云端起跳点按 Space 起跳！"
                : "按住 A 助跑，在云端起跳点按 Space 跃向高空，空中抓云端天车环！";
        }

        if (!Active(a11))
            return "终闸限时熄灭了！在祭坛右端再扔部件砸一次「终闸开关」开门";
        return s.Missing
            ? "云端终闸已开！按住右键收齐全部部件，向左冲进绿门！"
            : "五体归位！向左冲进云端绿门通关！";
    }

    private string EvaluateGeneric(in LinkMapHintState s)
    {
        if (map.rollHead && !s.HeadSeated)
            return "A / D 移身体，← / → 滚头探路；按 1 + 右键收头";

        if (s.Spring.Active && !s.Spring.Ready)
        {
            if (map.restriction == LinkRestriction.NoSide)
                return "弹簧已激活！准备蓄力起跳";
            return s.Form == LinkForm.Vertical
                ? "往两边拉满弹力！蓄满后靠拢按 Q 合体"
                : "弹簧已激活！按 Q 左右分裂并往两边拉满弹力";
        }

        if (s.Spring.Ready)
        {
            if (s.Split) return "弹力已满！两半靠拢合体，保留弹跳增强";
            return "弹跳增强就绪！助跑并在起跳线按 Space 起飞";
        }

        if (map.exit && map.exit.Powered && s.GateOpen)
            return s.Missing
                ? "绿门要查缺勤！按住右键收齐部件再进门"
                : "出口已通电！前往绿门通关";

        LinkMapItem nearest = FindNearestObjective(s.PrimaryPos);
        if (!nearest)
            return s.Missing ? "按住右键收齐部件，继续沿电路前进" : "按住 Tab 可拉远观察全局电路与机关";

        switch (nearest.kind)
        {
            case LinkPiece.Hexagon:
                return ThrowText(nearest, "砸中六边形延长绳索");
            case LinkPiece.Diamond:
                return ThrowText(nearest, "砸中弹簧菱形激活弹跳");
            case LinkPiece.Square:
                return nearest.holdSeconds > 0f
                    ? ThrowText(nearest, "砸中限时方块开关，趁开门迅速通过")
                    : ThrowText(nearest, "砸中方块开关通电");
            case LinkPiece.PressurePlate:
                return nearest.accepts == LinkWeight.Body
                    ? "走过去用身体踩住压力板通电"
                    : ThrowText(nearest, "压住压力板持续通电");
            case LinkPiece.SplitPad:
                if (nearest.form == LinkForm.Waist && map.restriction != LinkRestriction.NoWaist)
                    return s.Form == LinkForm.Waist
                        ? "上身（A/D）踩紫板，下身（←/→）踩蓝板"
                        : "按 E 上下分裂，分别踩住紫板和蓝板";
                if (nearest.form == LinkForm.Vertical && map.restriction != LinkRestriction.NoSide)
                    return s.Form == LinkForm.Vertical
                        ? "左身（A/D）踩紫板，右身（←/→）踩蓝板"
                        : "按 Q 左右分裂，分别踩住紫板和蓝板";
                return "分裂后分别踩亮紫板和蓝板";
            case LinkPiece.Circle:
                return ThrowText(nearest, "瞄准圆环上沿，摆荡过崖");
            case LinkPiece.Triangle:
                return PullText();
            default:
                return "沿绿色信号电路推进，按住 Tab 可览全图";
        }
    }

    private string ThrowText(LinkMapItem target, string action)
    {
        if (target.kind == LinkPiece.Triangle) return PullText();
        LinkRestriction r = map.restriction;
        if (cachedThrowText != null && cachedThrowRestriction == r && ReferenceEquals(cachedThrowAction, action))
            return cachedThrowText;
        cachedThrowRestriction = r;
        cachedThrowAction = action;
        cachedThrowText = r switch
        {
            LinkRestriction.NoHands => "按 1/4/5 用头或脚，左键" + action,
            LinkRestriction.NoFeet => "按 1/2/3 用头或手，左键" + action,
            LinkRestriction.NoHead => "按 2–5 用手或脚，左键" + action,
            LinkRestriction.NoLeft => "按 1/3/4/5（禁左手），左键" + action,
            LinkRestriction.NoRight => "按 1/2/4/5（禁右手），左键" + action,
            _ => "1–5 任选部件，左键" + action
        };
        return cachedThrowText;
    }

    private string PullText() => map.restriction switch
    {
        LinkRestriction.NoLeft => "按 3 选右手，左键瞄准三角尖并按住右键牵引",
        LinkRestriction.NoRight => "按 2 选左手，左键瞄准三角尖并按住右键牵引",
        _ => "按 2 或 3 用手，左键瞄准三角尖并按住右键牵引"
    };

    private LinkMapItem FindNearestObjective(Vector2 pos)
    {
        var items = map.items;
        if (items == null) return null;
        LinkMapItem best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            if (!item || !item.isActiveAndEnabled || item.active || !item.Powered) continue;
            switch (item.kind)
            {
                case LinkPiece.Hexagon:
                case LinkPiece.Diamond:
                case LinkPiece.Square:
                case LinkPiece.PressurePlate:
                case LinkPiece.SplitPad:
                case LinkPiece.Circle:
                case LinkPiece.Triangle:
                    float d = (item.Pos - pos).sqrMagnitude;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = item;
                    }
                    break;
            }
        }
        return best;
    }

    private static bool Active(LinkMapItem item) => item && item.active;

    private static LinkMapItem InputAt(LinkMapItem item, int index) =>
        item && item.inputs != null && index >= 0 && index < item.inputs.Length ? item.inputs[index] : null;

    private LinkMapItem Find(string label, LinkPiece kind)
    {
        var items = map.items;
        for (int i = 0; i < items.Length; i++)
        {
            var p = items[i];
            if (p && p.kind == kind && p.name == label) return p;
        }
        return null;
    }

    private LinkMapItem FindAtX(string label, LinkPiece kind, float x)
    {
        var items = map.items;
        for (int i = 0; i < items.Length; i++)
        {
            var p = items[i];
            if (p && p.kind == kind && p.name == label && Mathf.Abs(p.Pos.x - x) < 1f) return p;
        }
        return null;
    }

    private LinkMapItem FindOther(LinkPiece kind, LinkMapItem exclude)
    {
        var items = map.items;
        for (int i = 0; i < items.Length; i++)
        {
            var p = items[i];
            if (p && p.kind == kind && p != exclude) return p;
        }
        return null;
    }
}
