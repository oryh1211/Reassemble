using System;
using UnityEngine;

internal enum LinkPage { Title, Select, Play, Pause }

internal sealed class LinkGameFlow
{
    private readonly Action<int> onEnterLevel;
    private readonly Action onPageChanged;
    private readonly Action onExitToTitle;
    private readonly Func<LinkMenuInputFrame, bool> onPlayMenuInput;

    private float resumeScale = 1f;
    private Vector2 lastMouse;
    private bool mouseReady;

    public LinkPage Page { get; private set; }
    public int Cursor { get; private set; }
    public bool IsPlaying => Page == LinkPage.Play;

    public LinkGameFlow(
        Action<int> onEnterLevel,
        Action onPageChanged,
        Action onExitToTitle,
        Func<LinkMenuInputFrame, bool> onPlayMenuInput = null)
    {
        this.onEnterLevel = onEnterLevel;
        this.onPageChanged = onPageChanged;
        this.onExitToTitle = onExitToTitle;
        this.onPlayMenuInput = onPlayMenuInput;
    }

    public void StartDirectPlay()
    {
        Page = LinkPage.Play;
    }

    public void ChangePage(LinkPage next)
    {
        if (Page == LinkPage.Play && next != LinkPage.Play)
            resumeScale = Time.timeScale;
        Page = next;
        if (next == LinkPage.Select)
            LinkUI.Sheet = 0;
        Cursor = 0;
        mouseReady = false;
        onPageChanged?.Invoke();
        Time.timeScale = Page == LinkPage.Play ? resumeScale : 0f;
    }

    public void EscapeMenu()
    {
        switch (Page)
        {
            case LinkPage.Play: ChangePage(LinkPage.Pause); break;
            case LinkPage.Pause: ChangePage(LinkPage.Play); break;
            case LinkPage.Select: ChangePage(LinkPage.Title); break;
        }
    }

    public void ConfirmMenu()
    {
        if (Page == LinkPage.Title)
        {
            if (Cursor == 0) onEnterLevel?.Invoke(LinkLevelCatalog.PrologueIndex);
            else ChangePage(LinkPage.Select);
        }
        else if (Page == LinkPage.Select)
        {
            if (Cursor == LinkUI.BackSlot) ChangePage(LinkPage.Title);
            else if (Cursor == LinkUI.PrevPageSlot) Flip(-1);
            else if (Cursor == LinkUI.NextPageSlot) Flip(1);
            else
            {
                LinkLevelSpec spec = LinkLevelCatalog.GetSelectable(Cursor + LinkUI.Sheet * 10);
                onEnterLevel?.Invoke(spec.Index);
            }
        }
        else if (Page == LinkPage.Pause)
        {
            if (Cursor == 0) ChangePage(LinkPage.Play);
            else if (Cursor == 1) LinkHintSettings.Toggle();
            else if (Cursor == 2) LinkPrintPass.CycleQuality();
            else ExitToTitle();
        }
    }

    public void ExitToTitle()
    {
        onExitToTitle?.Invoke();
        ChangePage(LinkPage.Title);
    }

    public bool ReadMenus(LinkMenuInputFrame menu)
    {
        if (Page == LinkPage.Play && onPlayMenuInput != null && onPlayMenuInput(menu))
            return true;
        if (menu.Escape) { EscapeMenu(); return true; }
        if (Page == LinkPage.Play)
            return false;

        bool grid = Page == LinkPage.Select;
        int count = grid ? LinkUI.Slots + 1 : Page == LinkPage.Pause ? LinkMenuRenderer.PauseButtonCount : 2;
        if (grid && menu.PageDelta != 0)
        {
            Flip(menu.PageDelta);
            return true;
        }
        Vector2 mouse = menu.Pointer;
        if (!mouseReady || mouse != lastMouse || menu.Click)
        {
            mouseReady = true;
            lastMouse = mouse;
            int over = LinkUI.HitMenu(Page, mouse);
            if (over >= 0)
            {
                Cursor = over;
                if (menu.Click)
                {
                    ConfirmMenu();
                    return true;
                }
            }
        }
        int dx = menu.MoveX;
        int dy = menu.MoveY;
        if (grid)
        {
            if (Cursor > LinkUI.BackSlot && (dx != 0 || dy != 0)) Cursor = 0;
            int n = count - 1;
            int k = Cursor == LinkUI.BackSlot ? n : Cursor;
            if (dy != 0)
            {
                if (k == n) k = dy > 0 ? Mathf.Min(2, n - 1) : Mathf.Min(7, n - 1);
                else if (k < 5) k = dy > 0 && k + 5 < n ? k + 5 : n;
                else k = dy < 0 ? k - 5 : n;
            }
            else if (dx != 0) k = (k + count + dx) % count;
            if (dx != 0 || dy != 0) Cursor = k == n ? LinkUI.BackSlot : k;
        }
        else Cursor = (Cursor + count + dx + dy) % count;
        if (menu.Confirm) ConfirmMenu();
        return true;
    }

#if UNITY_EDITOR
    // A pause during a test may have cached the accelerated scale.
    internal void RestoreRouteScale(float scale)
    {
        resumeScale = scale;
        Time.timeScale = IsPlaying ? scale : 0f;
    }
#endif

    public void RestoreTimeScale()
    {
        if (Page != LinkPage.Play)
            Time.timeScale = resumeScale;
    }

    private void Flip(int direction)
    {
        LinkUI.Sheet = (LinkUI.Sheet + direction + LinkUI.Sheets) % LinkUI.Sheets;
        Cursor = 0;
    }
}
