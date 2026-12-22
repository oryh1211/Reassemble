using UnityEngine;

// Renders Title, Level Select, and Pause menus and provides hit-testing for menu buttons.
internal sealed class LinkMenuRenderer
{
    private readonly LinkUIStyle style;

    internal LinkMenuRenderer(LinkUIStyle style) => this.style = style;

    internal static Rect ButtonArea(LinkPage page, int i)
    {
        if (page == LinkPage.Select)
        {
            if (i >= LinkUI.PrevPageSlot) return new Rect(i == LinkUI.PrevPageSlot ? 110 : 870, 531, 300, 70);
            if (i == LinkUI.BackSlot) return new Rect(468, 527, 344, 78);
            return new Rect(69 + i % 5 * 231, 194 + i / 5 * 138, 213, 104);
        }
        if (page == LinkPage.Pause) return new Rect(426 + i * 24, 310 + i * 112, 408, 88);
        return new Rect(116 + i * 30, 383 + i * 112, 438, 88);
    }

    internal static int HitMenu(LinkPage page, Vector2 mouse)
    {
        var p = new Vector2(mouse.x - Screen.width * .5f, Screen.height * .5f - mouse.y) / LinkUIStyle.MenuScale + new Vector2(640, 360);
        int limit = page == LinkPage.Select ? (LinkUI.Sheets > 1 ? LinkUI.NextPageSlot + 1 : LinkUI.BackSlot + 1) : 2;
        for (int i = 0; i < limit; i++)
            if ((page != LinkPage.Select || i >= LinkUI.BackSlot || i < LinkUI.Slots) && ButtonArea(page, i).Contains(p)) return i;
        return -1;
    }

    internal void Draw(LinkPage page, int cursor, LinkDemoLevel2D level)
    {
        if (Event.current.type != EventType.Repaint) return;
        style.InitLettering();
        style.EnsureMenuArt();

        GUIStyle label = style.Label;
        Texture2D dot = style.Dot;
        Texture2D grain = style.Grain;
        Texture2D shard = style.Shard;
        Matrix4x4 original = GUI.matrix;
        Color tint = GUI.color;
        bool pause = page == LinkPage.Pause;

        GUI.color = pause ? LinkPalette.WithAlpha(LinkPalette.Ink, .78f) : LinkUIStyle.PaperWhite;
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        float s = LinkUIStyle.MenuScale;
        Matrix4x4 canvas = Matrix4x4.TRS(
            new Vector3((Screen.width - 1280 * s) / 2f, (Screen.height - 720 * s) / 2f, 0),
            Quaternion.identity, new Vector3(s, s, 1));
        GUI.matrix = canvas;

        void Shape(Rect r, Color c, float angle = 0, Texture2D tex = null)
        {
            GUI.matrix = canvas * Matrix4x4.Translate(r.center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-r.center);
            GUI.color = c;
            GUI.DrawTexture(r, tex ? tex : Texture2D.whiteTexture);
            GUI.matrix = canvas;
        }
        void Word(Rect r, string str, int size, Color c, float angle = 0)
        {
            GUI.matrix = canvas * Matrix4x4.Translate(r.center) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-r.center);
            GUI.color = c;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            GUI.Label(r, str, label);
            GUI.matrix = canvas;
        }
        void Line(float x, float y, float u, float v, float w, Color c)
        {
            float len = Mathf.Sqrt((x - u) * (x - u) + (y - v) * (y - v));
            Shape(new Rect((x + u - len) / 2f, (y + v - w) / 2f, len, w), c, Mathf.Atan2(v - y, u - x) * Mathf.Rad2Deg);
        }

        if (!pause)
        {
            GUI.color = new Color(0, 0, 0, .085f);
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, 1280, 720), grain, new Rect(0, 0, 112, 63));
            Shape(new Rect(716, -310, 1080, 1420), LinkUIStyle.Black, 17);
            Shape(new Rect(748, -310, 1080, 1420), LinkUIStyle.Red, 17);
            GUI.color = new Color(0, 0, 0, .15f);
            GUI.DrawTextureWithTexCoords(new Rect(928, 0, 352, 720), grain, new Rect(0, 0, 22, 45));
        }

        if (page == LinkPage.Title)
        {
            // Five separated pieces on tethers, matching the opening tableau.
            Line(968, 332, 1036, 116, 6, LinkUIStyle.Black);
            Line(948, 346, 810, 246, 6, LinkUIStyle.Black);
            Line(973, 364, 1190, 281, 6, LinkUIStyle.Black);
            Line(931, 412, 754, 566, 6, LinkUIStyle.Black);
            Line(950, 420, 1064, 584, 6, LinkUIStyle.Black);
            Shape(new Rect(955, 43, 159, 159), LinkUIStyle.PaperWhite, 0, dot);
            Shape(new Rect(966, 54, 137, 137), LinkUIStyle.Black, 0, dot);
            void Part(float x, float y, float w, float h, float a)
            {
                Shape(new Rect(x - w / 2f - 7, y - h / 2f - 7, w + 14, h + 14), LinkUIStyle.PaperWhite, a);
                Shape(new Rect(x - w / 2f, y - h / 2f, w, h), LinkUIStyle.Black, a);
            }
            Part(956, 369, 102, 147, 16);
            Part(798, 222, 43, 130, -37);
            Part(1183, 253, 43, 130, 28);
            Part(750, 568, 49, 149, 42);
            Part(1065, 581, 49, 149, -24);
            Shape(new Rect(70, 75, 612, 228), LinkUIStyle.Black, -6, shard);
            Shape(new Rect(85, 86, 579, 200), LinkUIStyle.PaperWhite, -6, shard);
            for (int i = 0; i < LinkTextCatalog.TitleHeading.Length; i++)
            {
                Rect r = new Rect(107 + i * 127, 116 - i * 17, 157, 180);
                float a = i % 2 == 0 ? -11 : 4;
                if (i == 2) Shape(new Rect(r.x + 8, r.y + 14, 137, 152), LinkUIStyle.Red, a);
                Word(r, LinkTextCatalog.TitleHeading[i].ToString(), 116, i == 2 ? LinkUIStyle.PaperWhite : LinkUIStyle.Black, a);
            }
            Shape(new Rect(219, 278, 383, 49), LinkUIStyle.Black, -4, shard);
            Word(new Rect(219, 278, 383, 49), LinkTextCatalog.TitleTagline, 23, LinkUIStyle.PaperWhite, -4);
        }
        else if (pause)
        {
            Shape(new Rect(347, 119, 570, 150), LinkUIStyle.PaperWhite, -5, shard);
            Word(new Rect(347, 119, 570, 150), LinkTextCatalog.PauseHeading, 72, LinkUIStyle.Black, -5);
            Word(new Rect(395, 536, 490, 54), level.NumberText + "   /   " + level.Title, 26, LinkUIStyle.PaperWhite);
        }
        else
        {
            Shape(new Rect(65, 29, 445, 107), LinkUIStyle.Black, -4, shard);
            Word(new Rect(65, 29, 445, 107), LinkTextCatalog.SelectHeading, 55, LinkUIStyle.PaperWhite, -4);
            if (LinkUI.Sheets > 1)
                Word(new Rect(840, 52, 338, 68), $"第 {LinkUI.Sheet + 1} / {LinkUI.Sheets} 页", 30, LinkUIStyle.PaperWhite);
        }

        int menuLimit = page == LinkPage.Select ? (LinkUI.Sheets > 1 ? LinkUI.NextPageSlot + 1 : LinkUI.BackSlot + 1) : 2;
        for (int i = 0; i < menuLimit; i++)
        {
            if (page == LinkPage.Select && i < LinkUI.BackSlot && i >= LinkUI.Slots) continue;
            Rect r = ButtonArea(page, i);
            bool active = cursor == i;
            float a = active ? -4f : -1f;
            Color fg = active ? LinkUIStyle.Black : LinkUIStyle.PaperWhite;
            Shape(new Rect(r.x - 6, r.y - 5, r.width + 12, r.height + 12), LinkUIStyle.Black, a, shard);
            Shape(r, active ? LinkUIStyle.PaperWhite : LinkUIStyle.Black, a, shard);
            if (active) Shape(new Rect(r.x - 13, r.y + 16, 27, r.height - 29), LinkUIStyle.Red, 9, shard);
            if (page == LinkPage.Select && i < LinkUI.BackSlot)
            {
                LinkLevelSpec spec = LinkLevelCatalog.GetSelectable(i + 10 * LinkUI.Sheet);
                Word(new Rect(r.x + 10, r.y, 50, r.height), spec.NumberText, 34, active ? LinkUIStyle.Red : LinkUIStyle.PaperWhite, a);
                Word(new Rect(r.x + 59, r.y, 144, r.height), spec.Title, 29, fg, a);
            }
            else
            {
                string name = LinkTextCatalog.MenuButtonLabel(page, i);
                Word(r, name, i >= LinkUI.BackSlot ? 30 : 40, fg, a);
            }
        }

        if (!pause)
        {
            Shape(new Rect(0, 681, 1280, 45), LinkUIStyle.Black);
            Word(new Rect(20, 681, 1240, 39),
                LinkTextCatalog.MenuFooterBase + (page == LinkPage.Title ? "游戏中暂停" : "返回"), 18, LinkUIStyle.PaperWhite);
        }
        else
        {
            Word(new Rect(340, 610, 600, 42), LinkTextCatalog.PauseFooter, 21, LinkUIStyle.PaperWhite);
        }

        GUI.color = tint;
        GUI.matrix = original;
    }
}
