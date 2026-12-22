public enum LinkRestriction { None, NoSide, NoRight, NoFeet, NoWaist, NoJump, NoHands, NoHead, NoLeft }

internal static class LinkRestrictionRules
{
    internal static string Complaint(LinkRestriction penalty) => penalty switch
    {
        LinkRestriction.NoSide => "左右脑签了连带协议，Q 分不开！",
        LinkRestriction.NoRight => "右肩冻住了，右手今天不外派。",
        LinkRestriction.NoFeet => "鞋带打了死结，两只脚都扔不了！",
        LinkRestriction.NoWaist => "腰贴了膏药，按 E 也掰不开。",
        LinkRestriction.NoJump => "膝盖欠费，今天跳不起来了！",
        LinkRestriction.NoHands => "双手罢工，拒绝飞行。",
        LinkRestriction.NoHead => "头刚缝好，谢绝外借。",
        LinkRestriction.NoLeft => "左手忙着给自己点赞，扔不出去！",
        _ => null
    };

    internal static bool IsPartBlocked(LinkRestriction penalty, LinkPart part) => penalty switch
    {
        LinkRestriction.NoRight => part == LinkPart.RightArm,
        LinkRestriction.NoFeet => part == LinkPart.LeftLeg || part == LinkPart.RightLeg,
        LinkRestriction.NoHands => part == LinkPart.LeftArm || part == LinkPart.RightArm,
        LinkRestriction.NoHead => part == LinkPart.Head,
        LinkRestriction.NoLeft => part == LinkPart.LeftArm,
        _ => false
    };
}
