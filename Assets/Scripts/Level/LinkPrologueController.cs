using UnityEngine;

internal sealed class LinkPrologueController
{
    private const int AssembleStep = 4;
    private static readonly string[] Lines =
    {
        "一觉醒来，我怎么在 cos 商鞅？",
        "等等，地上那只冲我比耶的手……好像是我自己的。",
        "头、两手、两脚——五件套全齐，幸好还拿线拴着。",
        "谁这么缺德，把我拆成拼装盲盒还不给说明书？",
        "先把脑袋和四肢扯回来，没脑子我想不出骂谁。",
        "拼上了！……一握拳手腕又开了，好家伙，夕夕九块九品控？",
        "脚边贴了张红字便签，署名叫“热心好人”：",
        "“散架别慌！沿线跑遍五个宇宙，尽头免费彻底复原，包售后！”",
        "落款连个名都不敢留，怎么看怎么像跨宇宙电信诈骗……",
        "算了，总比一辈子当逍遥散人强。走，先去撕开第一个纸洞！"
    };

    private int lineIndex;

    public string CurrentLine => Lines[lineIndex];
    public bool IsAssembling => lineIndex == AssembleStep;
    public bool HasAssembled => lineIndex > AssembleStep;

    public void Reset(LinkTethers2D tethers, float headRopeLength, float limbRopeLength)
    {
        lineIndex = 0;
        tethers.Scatter(headRopeLength, limbRopeLength);
        Physics2D.SyncTransforms();
    }

    // Returns true when all lines are finished and gameplay should advance to the next level.
    public bool TryAdvanceLine()
    {
        if (IsAssembling)
            return false;
        if (lineIndex + 1 < Lines.Length)
        {
            lineIndex++;
            return false;
        }
        return true;
    }

    public void StepAssembly(int joinedParts, ref bool reelActive)
    {
        if (IsAssembling && joinedParts == LinkTethers2D.Count)
        {
            lineIndex++;
            reelActive = false;
        }
    }
}
