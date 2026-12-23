using UnityEngine;

// Handles Hexagon cable extender state, rope scaling, and activation.
internal sealed class LinkCableExtender2D
{
    private static Color ActiveColor => (LinkStylePlate.Current ?? LinkStylePlate.Print).MechanismLive;

    internal bool Activated { get; private set; }

    internal void Reset(bool saved = false)
    {
        Activated = saved;
    }

    internal float Length(bool head, float normal) => Activated ? (head ? 9f : 14f) : normal;
    internal float Limit(float normal) => Activated ? 7f : normal;
    // Move the onset of tension with the extra cable; keep spring stiffness unchanged.
    internal float Slack(float normal) => Activated ? normal + 3.2f : normal;

    internal bool TryActivate(LinkBody2D bodies, LinkTethers2D tethers, Collider2D zone, SpriteRenderer face,
        System.Func<LinkPart, bool> accepts, bool allowWhileSplit)
    {
        if (Activated) return false;
        if (bodies.IsSplit && !allowWhileSplit) return false;

        for (int i = 0; i < LinkTethers2D.Count; i++)
        {
            var part = (LinkPart)i;
            if (!accepts(part) || !tethers.IsOut(part) ||
                !tethers.ProjectileCollider(part).Distance(zone).isOverlapped) continue;

            Activated = true;
            if (face) face.color = ActiveColor;
            for (int n = 0; n < LinkTethers2D.Count; n++)
            {
                var activePart = (LinkPart)n;
                if (tethers.IsOut(activePart))
                    tethers.SetRopeLength(activePart, Length(activePart == LinkPart.Head, 0f));
            }
            return true;
        }
        return false;
    }

    internal string Hint(LinkForm form, bool missing, bool gate, bool past)
    {
        bool split = form != LinkForm.Whole;
        if (!Activated && missing && !split) return "扔偏了？按住右键收回，收头先按 1。再试试六边形！";
        if (Activated && form == LinkForm.Waist) return "切反啦！靠拢按 E 合体，再按 Q 左右分裂";
        if (!Activated) return split ? "先合体，再挑个部件撞六边形" : "谁去续线？1–5 任选头、手或脚，左键砸中六边形";
        if (missing) return "长线接通！按住右键收回，收头先按 1";
        if (!gate) return split
            ? "D 和 → 一起走。左身留守紫板，右身去蓝板出差"
            : "异地合作！按 Q 左右分裂，用长绳同时踩住两板";
        if (split) return "出差结束！两半靠拢，按 Q 合体";
        return past ? "往右进绿门，记得带上自己" : "收好手脚，按住 D 助跑，橙线按 Space 起跳";
    }
}
