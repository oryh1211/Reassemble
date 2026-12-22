using UnityEngine;

internal sealed class LinkPrologueController
{
    private const int AssembleStep = 4;
    private static readonly string[] Lines =
    {
        "我怎么在cos商鞅？",
        "等会儿，地上怎么有只手在跟我打招呼？",
        "我也想挥个手。哦，我的手在那边挥着呢。",
        "头、两只手、两只脚……五件套，幸好还连着线。",
        "先把脑袋捡回来。没它我想不出下一步。",
        "拼好了！……一握拳，手腕又开线了。",
        "地上有行小字，像是我自己的笔迹。",
        "“想彻底复原，就沿着线走。别再把自己弄丢了。”",
        "这次，我要带着每一块自己，走到线的尽头。"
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
