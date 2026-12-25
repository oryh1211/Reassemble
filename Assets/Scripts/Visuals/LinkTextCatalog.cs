using UnityEngine;

// Centralizes UI copy, key prompts, menu labels, and randomized quip pools.
internal static class LinkTextCatalog
{
    internal const string ClearPromptContinue = "按任意键或点击  继续";
    internal const string ClearPromptNext = "按任意键或点击  进入下一关";
    internal const string ClearPromptRestart = "按 R 重新开始     /     Esc 返回主页";

    internal static readonly string[] PartNames = { "头", "左手", "右手", "左腿", "右腿" };

    internal const string SplitNarration = "与此同时——";
    internal const string TitleHeading = "五体投地";
    internal const string TitleTagline = "手脚散了，线还没断。";
    internal const string PauseHeading = "游戏暂停";
    internal const string SelectHeading = "关卡选择";
    internal const string PauseHint = "Esc  /  暂停";
    internal const string SignalButtonOff = "开启提示";
    internal const string SignalButtonOn = "提示 · 开";

    internal const string KeysPrologueAssemble = "按住鼠标右键  依次收回头和四肢     /     R  重新开始";
    internal const string KeysPrologueAdvance = "Space 或鼠标左键  继续     /     Esc  暂停";
    internal const string KeysSplit = "WASD 控制上身或左身    方向键控制下身或右身    右键收回    R 重试";
    internal const string KeysWhole = "A / D 移动    Space 跳跃    滚轮或 1–5 切换    左键投出    右键收回    R 重试";

    internal const string MenuFooterBase = "方向键 / WASD  选择      Enter  确认      鼠标左键  选择并确认      Esc  ";
    internal const string PauseFooter = "Esc  继续游戏     /     Enter  确认";

    internal static string PartName(LinkPart part) => PartNames[(int)part];

    internal static string HudKeys(bool prologue, bool assembling, bool splitView, int checkpoint)
    {
        if (prologue)
            return assembling ? KeysPrologueAssemble : KeysPrologueAdvance;
        string keys = splitView ? KeysSplit : KeysWhole;
        return checkpoint > 0 ? keys.Replace("R 重试", "R 回旗点 " + checkpoint) : keys;
    }

    internal static string MenuButtonLabel(LinkPage page, int index)
    {
        if (page == LinkPage.Pause)
            return index == 0 ? "继续"
                : index == 1 ? LinkHintSettings.ToggleLabel
                : index == 2 ? LinkPrintPass.QualityLabel
                : "退出到标题";
        if (page == LinkPage.Select)
            return index == LinkUI.PrevPageSlot ? "上一页  PgUp"
                : index == LinkUI.NextPageSlot ? "下一页  PgDn"
                : "返回标题";
        return index == 0 ? "开始教程" : "关卡选择";
    }
}

internal sealed class LinkQuipController
{
    private sealed class QuipPool
    {
        private readonly string[] lines;
        private int last = -1;

        public QuipPool(params string[] lines) => this.lines = lines;

        public string Pick(System.Random random)
        {
            // Skip the previous index without rerolling.
            int index = random.Next(last < 0 ? lines.Length : lines.Length - 1);
            if (last >= 0 && index >= last) index++;
            last = index;
            return lines[index];
        }
    }

    private readonly System.Random random = new System.Random();
    private readonly QuipPool headQuips = new QuipPool(
        "真让人摸不着头脑！",
        "法式风情，cos 路易十六！",
        "开玩笑也得有个头啊！",
        "刑天同款，启动！",
        "有事冲我来，别冲我头来！",
        "脑子一热，先飞为敬！",
        "带头冲锋，字面意思！",
        "别急，我先把脑子寄过去！");
    private readonly QuipPool handQuips = new QuipPool(
        "阿一古！",
        "这事我非得插一手！",
        "手滑了，整只都滑了！",
        "cos 杨过，就差只雕了！",
        "限时皮肤：断臂维纳斯！",
        "真正意义上的“甩手掌柜”！",
        "搭把手——物理意义上的！",
        "放手一搏，我是真放手了！");
    private readonly QuipPool footQuips = new QuipPool(
        "少走几十年弯路！",
        "脚比我先到，算我迟到吗？",
        "佛山无影脚——真没影了！",
        "终于不用担心拖后腿了！",
        "这一步迈得有点扯着胯！",
        "大步流星，步子真成流星了！",
        "先溜为敬，腿替我溜了！",
        "什么叫脚底抹油？直接起飞！");
    private readonly QuipPool waistQuips = new QuipPool(
        "上层建筑脱离经济基础！",
        "下半辈子就靠你了！",
        "腰斩？我才刚开播啊！",
        "我感觉自己是五条悟，会赢吗？",
        "大变活人！魔术师锯完忘了拼！",
        "腰间盘都没我这么突出！",
        "上下级沟通暂时全靠喊！");
    private readonly QuipPool sideQuips = new QuipPool(
        "我感觉有点左右脑互搏！",
        "我裂开了，还是中分！",
        "我跟自己五五开！",
        "黑白熊看了都直呼内行！",
        "左右为难？那直接分家！",
        "单排变双排，自己带飞自己！",
        "别吵了，左脑右脑各走各的！",
        "一分为二看问题，先分我自己！");

    private string text;
    private float shownAt;
    private float until;

    internal string ActiveText => text != null && Time.time < until ? text : null;
    internal float ShownAt => shownAt;
    internal float Remaining => Mathf.Max(0f, until - Time.time);

    internal void OnThrown(LinkPart part)
    {
        switch (part)
        {
            case LinkPart.Head: Show(headQuips); break;
            case LinkPart.LeftArm:
            case LinkPart.RightArm: Show(handQuips); break;
            case LinkPart.LeftLeg:
            case LinkPart.RightLeg: Show(footQuips); break;
        }
    }

    internal void OnSplit(LinkForm form)
    {
        if (form == LinkForm.Waist) Show(waistQuips);
        if (form == LinkForm.Vertical) Show(sideQuips);
    }

    internal void Complain(string line)
    {
        text = line;
        shownAt = Time.time;
        until = shownAt + 3.1f;
    }

    internal void Clear() => text = null;

    private void Show(QuipPool pool)
    {
        text = pool.Pick(random);
        shownAt = Time.time;
        until = shownAt + 1.8f;
    }
}
