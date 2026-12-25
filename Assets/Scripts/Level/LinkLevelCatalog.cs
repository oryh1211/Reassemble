using UnityEngine;

public enum LinkLevelKind
{
    Prologue,
    Tutorial,
    Campaign,
    Workshop
}

public enum LinkMechanismKind
{
    None,
    Extender,
    Swing,
    Pull
}

public enum LinkSwitchMode
{
    Standard,
    Spring
}

internal sealed class LinkTutorialSpec
{
    public readonly float Edge;
    public readonly float Gap;
    public readonly float GateX;
    public readonly bool HasLowPassage;
    public readonly bool HasWaistRelay;
    public readonly bool RequiresSprint;
    public readonly LinkSwitchMode SwitchMode;
    public readonly LinkForm PadForm;
    public readonly float Pad0X;
    public readonly float Pad1X;
    public readonly LinkMechanismKind Mechanism;

    public LinkTutorialSpec(
        float edge, float gap, float gateX,
        bool hasLowPassage = false,
        bool hasWaistRelay = false,
        bool requiresSprint = false,
        LinkSwitchMode switchMode = LinkSwitchMode.Standard,
        LinkForm padForm = LinkForm.Whole,
        float pad0X = 0f, float pad1X = 0f,
        LinkMechanismKind mechanism = LinkMechanismKind.None)
    {
        Edge = edge;
        Gap = gap;
        GateX = gateX;
        HasLowPassage = hasLowPassage;
        HasWaistRelay = hasWaistRelay;
        RequiresSprint = requiresSprint;
        SwitchMode = switchMode;
        PadForm = padForm;
        Pad0X = pad0X;
        Pad1X = pad1X;
        Mechanism = mechanism;
    }

    public bool HasPads => PadForm != LinkForm.Whole;
    public bool UsesMechanism => Mechanism != LinkMechanismKind.None;
}

public sealed class LinkLevelSpec
{
    public readonly int Index;
    public readonly LinkLevelKind Kind;
    public readonly string Title;
    public readonly string NumberText;
    public readonly string BadgePrefix;
    public readonly int DefaultArtTheme;
    public readonly bool WideCameraApproach;
    public readonly bool AlwaysWideCamera;
    public readonly bool AutoAdvance;
    public readonly int NextIndex;
    public readonly string CompleteMessage;
    public readonly string[] CompleteMessages;
    public readonly string ResourcePath;
    public readonly LinkCampaignMap PrefabAsset;
    internal readonly LinkTutorialSpec Tutorial;

    public bool IsPrologue => Kind == LinkLevelKind.Prologue;
    public bool UsesPrefabMap => Kind == LinkLevelKind.Campaign || Kind == LinkLevelKind.Workshop;
    public string BadgeText => BadgePrefix + NumberText;

    internal LinkLevelSpec(
        int index,
        LinkLevelKind kind,
        string title,
        string numberText,
        string badgePrefix,
        int defaultArtTheme,
        bool wideCameraApproach,
        bool alwaysWideCamera,
        bool autoAdvance,
        int nextIndex,
        string completeMessage,
        string resourcePath = null,
        LinkCampaignMap prefabAsset = null,
        LinkTutorialSpec tutorial = null,
        string[] completeMessages = null)
    {
        Index = index;
        Kind = kind;
        Title = title;
        NumberText = numberText;
        BadgePrefix = badgePrefix;
        DefaultArtTheme = defaultArtTheme;
        WideCameraApproach = wideCameraApproach;
        AlwaysWideCamera = alwaysWideCamera;
        AutoAdvance = autoAdvance;
        NextIndex = nextIndex;
        CompleteMessages = completeMessages != null && completeMessages.Length > 0
            ? completeMessages
            : string.IsNullOrEmpty(completeMessage) ? System.Array.Empty<string>() : new[] { completeMessage };
        CompleteMessage = CompleteMessages.Length > 0 ? CompleteMessages[0] : completeMessage;
        ResourcePath = resourcePath;
        PrefabAsset = prefabAsset;
        Tutorial = tutorial;
    }

    public LinkCampaignMap LoadPrefab()
    {
        if (PrefabAsset) return PrefabAsset;
        return string.IsNullOrEmpty(ResourcePath) ? null : Resources.Load<LinkCampaignMap>(ResourcePath);
    }
}

public static class LinkLevelCatalog
{
    public const int PrologueIndex = 0;
    public const int FirstTutorialIndex = 1;
    public const int TutorialCount = 8;
    public const int FirstCampaignIndex = 9;
    public const int CampaignCount = 10;
    public const int FirstWorkshopIndex = FirstCampaignIndex + CampaignCount;

    private static readonly string[][] CampaignCompleteMessages =
    {
        new[] { "热心便签：“欢迎正式上岗！第一宇宙进度 1/2，继续冲鸭~”" },
        new[] { "第一宇宙通关！复原进度未知，但我已经熟练掌握自我折叠了。" },
        new[] { "画风突变！便签狂喜：“第二宇宙穿线——啊不，复原超顺利！”" },
        new[] { "等会儿！上次说“串”，这次说“穿线”，你这客服怕不是搞传销的？" },
        new[] { "画风这么小清新，怎么一进门就让我断臂求生？诈骗加倍！" },
        new[] { "便签催得像房东收租：“少废话，快撕纸洞进第四宇宙！”" },
        new[] { "这宇宙全是剪碎再糊的……等等，切口怎么跟我脖子同款？！" },
        new[] { "实锤了！拆我跟拆世界的是同一把剪刀！就剩第五宇宙，我去蹲他！" },
        new[] { "便签彻底不装了：“五界坐标校准完毕，请携全套零件前来验收。”" },
        new[]
        {
            "“谢啦，五宇宙的线全穿齐了，收网！”——合着我给你当免费缝纫机？！",
            "终局算账待续，按 R 再热身！"
        }
    };

    private static readonly string[] CampaignTitles =
    {
        "各显神通", "力不从腰", "身首异处", "左右为难", "断臂求生",
        "一步登天", "脚不沾地", "进退两难", "分身乏术", "五体投地"
    };

    private static readonly LinkLevelSpec[] BuiltIn =
    {
        // 0: Prologue
        new LinkLevelSpec(
            0, LinkLevelKind.Prologue, "初醒", "00", "#", 0,
            wideCameraApproach: false, alwaysWideCamera: false,
            autoAdvance: false, nextIndex: 1, completeMessage: ""),

        // 1..8: Tutorials
        new LinkLevelSpec(
            1, LinkLevelKind.Tutorial, "联结", "01", "#", 1,
            wideCameraApproach: false, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 2, completeMessage: "科目一过关！便签夸我：“脑壳真硬，记得给五星好评哦~”",
            tutorial: new LinkTutorialSpec(edge: 8f, gap: 1.5f, gateX: 5.3f)),

        new LinkLevelSpec(
            2, LinkLevelKind.Tutorial, "协作", "02", "#", 2,
            wideCameraApproach: false, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 3, completeMessage: "为了过门把自己腰斩，这售后是不是多少有点大病？",
            tutorial: new LinkTutorialSpec(edge: 14f, gap: 3.6f, gateX: 11f,
                hasLowPassage: true, padForm: LinkForm.Waist, pad0X: 5.4f, pad1X: 9f)),

        new LinkLevelSpec(
            3, LinkLevelKind.Tutorial, "飞跃", "03", "#", 3,
            wideCameraApproach: false, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 4, completeMessage: "甩手就能提速，牛顿棺材板我先用左脚帮他按住了！",
            tutorial: new LinkTutorialSpec(edge: 15f, gap: 7.35f, gateX: 11f,
                requiresSprint: true, padForm: LinkForm.Vertical, pad0X: 6f, pad1X: 8.25f)),

        new LinkLevelSpec(
            4, LinkLevelKind.Tutorial, "蓄力", "04", "#", 4,
            wideCameraApproach: true, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 5, completeMessage: "把自己当弹弓使，便签却只问一句：“线没断吧？”……怪怪的。",
            tutorial: new LinkTutorialSpec(edge: 15f, gap: 8.45f, gateX: 11f,
                switchMode: LinkSwitchMode.Spring, padForm: LinkForm.Vertical, pad0X: 6f, pad1X: 9f)),

        new LinkLevelSpec(
            5, LinkLevelKind.Tutorial, "合流", "05", "#", 5,
            wideCameraApproach: true, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 6, completeMessage: "又是腰斩又是中分，我这造型师怕不是个连环切片狂魔！",
            tutorial: new LinkTutorialSpec(edge: 22f, gap: 10.15f, gateX: 17f,
                hasLowPassage: true, hasWaistRelay: true, requiresSprint: true,
                switchMode: LinkSwitchMode.Spring, padForm: LinkForm.Vertical, pad0X: 12f, pad1X: 15f)),

        new LinkLevelSpec(
            6, LinkLevelKind.Tutorial, "延伸", "06", "#", 6,
            wideCameraApproach: true, alwaysWideCamera: false,
            autoAdvance: true, nextIndex: 7, completeMessage: "加长版五体投地！便签：“太好了，线够长就能串——我是说够着门！”",
            tutorial: new LinkTutorialSpec(edge: 16f, gap: 4f, gateX: 13.3f,
                padForm: LinkForm.Vertical, pad0X: 5f, pad1X: 11f, mechanism: LinkMechanismKind.Extender)),

        new LinkLevelSpec(
            7, LinkLevelKind.Tutorial, "摆荡", "07", "#", 7,
            wideCameraApproach: true, alwaysWideCamera: true,
            autoAdvance: true, nextIndex: 8, completeMessage: "拿自己当蜘蛛侠荡过去，好消息：帅呆了；坏消息：我不会射蛛丝。",
            tutorial: new LinkTutorialSpec(edge: 5f, gap: 5.1f, gateX: 12.9f,
                mechanism: LinkMechanismKind.Swing)),

        new LinkLevelSpec(
            8, LinkLevelKind.Tutorial, "牵引", "08", "#", 8,
            wideCameraApproach: true, alwaysWideCamera: true,
            autoAdvance: false, nextIndex: 1, completeMessage: "驾考全通，五体健在！便签：“热身结束，去五个宇宙打卡吧！”按 R 重练",
            tutorial: new LinkTutorialSpec(edge: 5f, gap: 6.1f, gateX: 13.9f,
                mechanism: LinkMechanismKind.Pull))
    };

    public static int LastIndex => LinkWorkshop.Last;
    public static int SelectableCount => LastIndex - FirstCampaignIndex + 1;

    public static LinkLevelSpec Get(int index)
    {
        if (index <= PrologueIndex)
            return BuiltIn[PrologueIndex];
        if (index < BuiltIn.Length)
            return BuiltIn[index];

        int clamped = Mathf.Min(index, LastIndex);
        if (clamped < FirstWorkshopIndex)
        {
            int campaignNumber = clamped - FirstCampaignIndex + 1;
            bool isFinalCampaign = campaignNumber == CampaignCount;
            return new LinkLevelSpec(
                clamped,
                LinkLevelKind.Campaign,
                CampaignTitles[campaignNumber - 1],
                campaignNumber.ToString("00"),
                "关 ",
                clamped,
                wideCameraApproach: true,
                alwaysWideCamera: true,
                autoAdvance: !isFinalCampaign,
                nextIndex: isFinalCampaign ? FirstCampaignIndex : clamped + 1,
                completeMessage: null,
                completeMessages: CampaignCompleteMessages[campaignNumber - 1],
                resourcePath: "Campaign/Level" + campaignNumber.ToString("00"));
        }

        LinkCampaignMap asset = LinkWorkshop.Asset(clamped);
        int displayNumber = clamped - FirstCampaignIndex + 1;
        bool isLastWorkshop = clamped == LastIndex;
        string title = asset && !string.IsNullOrWhiteSpace(asset.displayName) ? asset.displayName : "自制关卡";
        return new LinkLevelSpec(
            clamped,
            LinkLevelKind.Workshop,
            title,
            displayNumber.ToString("00"),
            "关 ",
            FirstCampaignIndex + CampaignCount - 1,
            wideCameraApproach: true,
            alwaysWideCamera: true,
            autoAdvance: !isLastWorkshop,
            nextIndex: isLastWorkshop ? FirstWorkshopIndex : clamped + 1,
            completeMessage: isLastWorkshop
                ? "自制关卡全通！R 从自制第一关再来"
                : "五件齐活，下班！……还有下一关？",
            prefabAsset: asset);
    }

    public static LinkLevelSpec GetSelectable(int slot) => Get(FirstCampaignIndex + slot);
}
