using UnityEngine;

// Renders Title, Level Select, and Pause menus and provides hit-testing for menu buttons.
internal sealed class LinkMenuRenderer
{
    internal const int PauseButtonCount = 4;
    private static readonly string[] TitleChars = { "五", "体", "投", "地" };
    private readonly LinkUIStyle style;
    private readonly LinkOnomatopoeia sfx;
    private LinkPage lastPage = LinkPage.Play;
    private int lastCursor = -1;
    private float cursorChangedAt;

    internal LinkMenuRenderer(LinkUIStyle style, LinkOnomatopoeia sfx)
    {
        this.style = style;
        this.sfx = sfx;
    }

    internal static Rect ButtonArea(LinkPage page, int i)
    {
        if (page == LinkPage.Select)
        {
            if (i >= LinkUI.PrevPageSlot) return new Rect(i == LinkUI.PrevPageSlot ? 110 : 870, 531, 300, 70);
            if (i == LinkUI.BackSlot) return new Rect(468, 527, 344, 78);
            return new Rect(69 + i % 5 * 231, 194 + i / 5 * 138, 213, 104);
        }
        if (page == LinkPage.Pause) return new Rect(410 + i * 14, 218 + i * 82, 444, 68);
        return new Rect(116 + i * 30, 383 + i * 112, 438, 88);
    }

    internal static int HitMenu(LinkPage page, Vector2 mouse)
    {
        var p = new Vector2(mouse.x - Screen.width * .5f, Screen.height * .5f - mouse.y) / LinkUIStyle.MenuScale + new Vector2(640, 360);
        int limit = page == LinkPage.Select ? (LinkUI.Sheets > 1 ? LinkUI.NextPageSlot + 1 : LinkUI.BackSlot + 1) : page == LinkPage.Pause ? PauseButtonCount : 2;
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
        Matrix4x4 saved = GUI.matrix;
        Color savedColor = GUI.color;
        Font oldFont = label.font;
        FontStyle oldStyle = label.fontStyle;
        int oldSize = label.fontSize;
        try
        {
            DrawCore(page, cursor, level, label);
        }
        finally
        {
            label.font = oldFont;
            label.fontStyle = oldStyle;
            label.fontSize = oldSize;
            GUI.matrix = saved;
            GUI.color = savedColor;
        }
    }

    private void DrawCore(LinkPage page, int cursor, LinkDemoLevel2D level, GUIStyle label)
    {
        var plate = page == LinkPage.Pause ? LinkStylePlate.Current ?? LinkStylePlate.Print : LinkStylePlate.Print;
        Texture2D dot = style.Dot;
        Texture2D grain = style.Grain;
        Texture2D shard = style.Shard;
        Matrix4x4 original = GUI.matrix;
        Color tint = GUI.color;
        bool pause = page == LinkPage.Pause;
        float now = Time.unscaledTime;
        if (page != lastPage)
        {
            lastPage = page;
            lastCursor = cursor;
            cursorChangedAt = now - 0.14f;
        }
        else if (cursor != lastCursor)
        {
            lastCursor = cursor;
            cursorChangedAt = now;
        }
        float cursorAnim = Mathf.Clamp01((now - cursorChangedAt) / 0.14f);
        float cursorEase = 1f - Mathf.Pow(1f - cursorAnim, 3f);

        GUI.color = pause ? LinkPalette.WithAlpha(plate.Ink, .78f) : plate.Paper;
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
            label.font = size >= 29 ? style.TitleFont(plate.Kind) : style.BodyFont(plate.Kind);
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            GUI.Label(r, str, label);
            GUI.matrix = canvas;
        }
        void OutlinedWord(Rect r, string str, int size, Color fill, Color outline, float thickness, float angle = 0)
        {
            Word(new Rect(r.x - thickness, r.y, r.width, r.height), str, size, outline, angle);
            Word(new Rect(r.x + thickness, r.y, r.width, r.height), str, size, outline, angle);
            Word(new Rect(r.x, r.y - thickness, r.width, r.height), str, size, outline, angle);
            Word(new Rect(r.x, r.y + thickness, r.width, r.height), str, size, outline, angle);
            Word(r, str, size, fill, angle);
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
            Shape(new Rect(716, -310, 1080, 1420), plate.Ink, 17);
            Shape(new Rect(748, -310, 1080, 1420), plate.Accent, 17);
            GUI.color = new Color(0, 0, 0, .15f);
            GUI.DrawTextureWithTexCoords(new Rect(928, 0, 352, 720), grain, new Rect(0, 0, 22, 45));
        }

        if (page == LinkPage.Title)
        {
            // Five separated pieces floating at 12fps (on twos) with ghost silhouettes and motion arcs.
            float step = Mathf.Floor(now * 12f) / 12f;
            Vector2 Bob(float phase, float ampX, float ampY) =>
                new Vector2(Mathf.Sin(step * 1.9f + phase) * ampX, Mathf.Sin(step * 2.6f + phase * 1.3f) * ampY);

            Vector2 torso = new Vector2(956f, 369f) + Bob(0.0f, 3.5f, 5.5f);
            Vector2 head = new Vector2(1034.5f, 122.5f) + Bob(0.9f, 4.5f, 7.0f);
            Vector2 leftArm = new Vector2(798f, 222f) + Bob(1.8f, 5.5f, 6.5f);
            Vector2 rightArm = new Vector2(1183f, 253f) + Bob(2.6f, 5.0f, 6.0f);
            Vector2 leftLeg = new Vector2(750f, 568f) + Bob(3.5f, 4.5f, 7.0f);
            Vector2 rightLeg = new Vector2(1065f, 581f) + Bob(4.4f, 5.0f, 6.5f);

            float torsoA = 16f + Mathf.Sin(step * 1.8f) * 2.2f;
            float leftArmA = -37f + Mathf.Sin(step * 2.1f + 1.2f) * 3.5f;
            float rightArmA = 28f + Mathf.Sin(step * 2.0f + 2.1f) * 3.5f;
            float leftLegA = 42f + Mathf.Sin(step * 1.9f + 3.0f) * 3.0f;
            float rightLegA = -24f + Mathf.Sin(step * 2.2f + 4.0f) * 3.0f;

            Line(torso.x + 12f, torso.y - 37f, head.x, head.y, 6, plate.Ink);
            Line(torso.x - 8f, torso.y - 23f, leftArm.x, leftArm.y, 6, plate.Ink);
            Line(torso.x + 17f, torso.y - 5f, rightArm.x, rightArm.y, 6, plate.Ink);
            Line(torso.x - 25f, torso.y + 43f, leftLeg.x, leftLeg.y, 6, plate.Ink);
            Line(torso.x - 6f, torso.y + 51f, rightLeg.x, rightLeg.y, 6, plate.Ink);

            // Offset paper-white ghost silhouettes behind floating limbs
            void Part(Vector2 p, float w, float h, float a, bool ghost)
            {
                if (ghost)
                    Shape(new Rect(p.x - w / 2f + 9f, p.y - h / 2f + 7f, w, h), LinkPalette.WithAlpha(plate.Paper, 0.85f), a);
                Shape(new Rect(p.x - w / 2f - 7, p.y - h / 2f - 7, w + 14, h + 14), plate.Paper, a);
                Shape(new Rect(p.x - w / 2f, p.y - h / 2f, w, h), plate.Ink, a);
            }

            // Motion arcs around floating head & limbs
            void MotionArc(float cx, float cy, float len, float a)
            {
                Shape(new Rect(cx - len * 0.5f, cy - 3.5f, len, 7f), plate.Ink, a);
                Shape(new Rect(cx - len * 0.44f, cy - 1.5f, len * 0.88f, 3f), plate.Paper, a);
            }

            Shape(new Rect(head.x - 79.5f, head.y - 79.5f, 159, 159), plate.Paper, 0, dot);
            Shape(new Rect(head.x - 68.5f, head.y - 68.5f, 137, 137), plate.Ink, 0, dot);
            MotionArc(head.x - 66f, head.y - 68f, 38f, -44f);
            MotionArc(head.x + 68f, head.y + 62f, 36f, -44f);

            Part(torso, 102, 147, torsoA, ghost: true);
            Part(leftArm, 43, 130, leftArmA, ghost: true);
            Part(rightArm, 43, 130, rightArmA, ghost: true);
            Part(leftLeg, 49, 149, leftLegA, ghost: true);
            Part(rightLeg, 49, 149, rightLegA, ghost: true);

            MotionArc(leftArm.x - 24f, leftArm.y + 64f, 32f, 46f);
            MotionArc(rightLeg.x + 36f, rightLeg.y - 68f, 30f, 34f);

            // Cut-paper title frame + outlined & scarlet-offset print heading
            Shape(new Rect(70, 75, 612, 228), plate.Ink, -6, shard);
            Shape(new Rect(85, 86, 579, 200), plate.Paper, -6, shard);
            for (int i = 0; i < TitleChars.Length; i++)
            {
                Rect r = new Rect(107 + i * 127, 116 - i * 17, 157, 180);
                float a = i % 2 == 0 ? -11 : 4;
                string ch = TitleChars[i];
                if (i == 2)
                {
                    Shape(new Rect(r.x + 12, r.y + 18, 137, 152), plate.Ink, a);
                    Shape(new Rect(r.x + 8, r.y + 14, 137, 152), plate.Accent, a);
                    OutlinedWord(r, ch, 116, plate.Paper, plate.Ink, 5f, a);
                }
                else
                {
                    Word(new Rect(r.x + 6, r.y + 7, r.width, r.height), ch, 116, plate.Accent, a);
                    Word(r, ch, 116, plate.Ink, a);
                }
            }
            Shape(new Rect(219, 278, 383, 49), plate.Ink, -4, shard);
            Word(new Rect(219, 278, 383, 49), LinkTextCatalog.TitleTagline, 23, plate.Paper, -4);
        }
        else if (pause)
        {
            Shape(new Rect(347, 68, 570, 126), plate.Paper, -5, shard);
            Word(new Rect(352, 73, 570, 126), LinkTextCatalog.PauseHeading, 64, plate.Accent, -5);
            Word(new Rect(347, 68, 570, 126), LinkTextCatalog.PauseHeading, 64, plate.Ink, -5);
            Word(new Rect(395, 558, 490, 44), level.NumberText + "   /   " + level.Title, 25, plate.Paper);
        }
        else
        {
            Shape(new Rect(65, 29, 445, 107), plate.Ink, -4, shard);
            OutlinedWord(new Rect(65, 29, 445, 107), LinkTextCatalog.SelectHeading, 55, plate.Paper, plate.Ink, 3f, -4);
            if (LinkUI.Sheets > 1)
                Word(new Rect(840, 52, 338, 68), $"第 {LinkUI.Sheet + 1} / {LinkUI.Sheets} 页", 30, plate.Paper);
        }

        int menuLimit = page == LinkPage.Select ? (LinkUI.Sheets > 1 ? LinkUI.NextPageSlot + 1 : LinkUI.BackSlot + 1) : page == LinkPage.Pause ? PauseButtonCount : 2;
        for (int i = 0; i < menuLimit; i++)
        {
            if (page == LinkPage.Select && i < LinkUI.BackSlot && i >= LinkUI.Slots) continue;
            Rect baseRect = ButtonArea(page, i);
            bool active = cursor == i;
            float shiftX = active ? Mathf.Lerp(-18f, 0f, cursorEase) : 0f;
            float a = active ? Mathf.Lerp(-6.5f, -4f, cursorEase) : -1f;
            Rect r = new Rect(baseRect.x + shiftX, baseRect.y, baseRect.width, baseRect.height);
            Color fg = active ? plate.Ink : plate.Paper;

            if (active)
            {
                // Jagged scarlet cut-paper brush-in wedge slashing in from the left edge!
                float sweep = Mathf.Lerp(0.15f, 1f, cursorEase);
                float wedgeW = (page == LinkPage.Select && i < LinkUI.BackSlot ? 68f : 118f) * sweep;
                float wx = r.x - wedgeW * 0.72f;
                Shape(new Rect(wx - 4f, r.y + 8f, wedgeW + 12f, r.height - 14f), plate.Ink, a - 1f, shard);
                Shape(new Rect(wx, r.y + 10f, wedgeW + 6f, r.height - 18f), plate.Accent, a - 1f, shard);
                // Crisp tapered brush speed tails trailing left
                Shape(new Rect(wx - 26f * sweep, r.y + 22f, 44f * sweep, 7f), plate.Accent, a - 4f);
                Shape(new Rect(wx - 36f * sweep, r.y + r.height * 0.50f, 52f * sweep, 9f), plate.Ink, a + 2f);
                Shape(new Rect(wx - 32f * sweep, r.y + r.height * 0.50f, 48f * sweep, 6f), plate.Accent, a + 2f);
                Shape(new Rect(wx - 18f * sweep, r.y + r.height - 26f, 34f * sweep, 6f), plate.Accent, a - 6f);
            }

            Shape(new Rect(r.x - 6, r.y - 5, r.width + 12, r.height + 12), plate.Ink, a, shard);
            Shape(r, active ? plate.Paper : plate.Ink, a, shard);
            if (active)
                Shape(new Rect(r.x + r.width - 74f, r.y + r.height - 16f, 70f, 9f), plate.Accent, a - 2f);

            if (page == LinkPage.Select && i < LinkUI.BackSlot)
            {
                LinkLevelSpec spec = LinkLevelCatalog.GetSelectable(i + 10 * LinkUI.Sheet);
                Word(new Rect(r.x + 10, r.y, 50, r.height), spec.NumberText, 34, active ? plate.Accent : plate.Paper, a);
                Word(new Rect(r.x + 59, r.y, 144, r.height), spec.Title, 29, fg, a);
            }
            else
            {
                string name = LinkTextCatalog.MenuButtonLabel(page, i);
                Word(r, name, pause && (i == 1 || i == 2) ? 31 : pause ? 36 : i >= LinkUI.BackSlot ? 30 : 38, fg, a);
            }
        }

        if (!pause)
        {
            Shape(new Rect(0, 681, 1280, 45), plate.Ink);
            Word(new Rect(20, 681, 1240, 39),
                LinkTextCatalog.MenuFooterBase + (page == LinkPage.Title ? "游戏中暂停" : "返回"), 18, plate.Paper);
        }
        else
        {
            Word(new Rect(340, 616, 600, 42), LinkTextCatalog.PauseFooter, 21, plate.Paper);
        }

        GUI.color = tint;
        GUI.matrix = original;

        // Floating SFX near the floating title head (drawn in screen pixels).
        if (page == LinkPage.Title && sfx != null)
        {
            Vector2 canvasOrigin = new Vector2((Screen.width - 1280f * s) * 0.5f, (Screen.height - 720f * s) * 0.5f);
            Vector2 fuwaPos = canvasOrigin + new Vector2(892f * s, 136f * s);
            sfx.DrawFloatingTitleWord(style, fuwaPos, s, now, plate.Kind);
        }
    }
}
