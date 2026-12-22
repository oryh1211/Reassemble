using UnityEngine;

// Renders the in-game HUD: chapter badge, speech/quiet bar, key hints, spring meter, and quip popup.
internal sealed class LinkHudRenderer
{
    private readonly LinkUIStyle style;
    private readonly LinkQuipController quips;
    private readonly GUIContent textContent = new GUIContent();

    internal LinkHudRenderer(LinkUIStyle style, LinkQuipController quips)
    {
        this.style = style;
        this.quips = quips;
    }

    internal static Rect SignalButtonRect()
    {
        float scale = LinkUIStyle.HudScale;
        return new Rect(Screen.width - 156 * scale, 56 * scale, 145 * scale, 38 * scale);
    }

    internal void Draw(LinkPart selected, bool outNow, bool splitView, LinkDemoLevel2D level, int joinedCount,
        float signalFade, bool signalsActive, bool signalHovered)
    {
        if (Event.current.type != EventType.Repaint || !level) return;
        style.InitLettering();
        GUIStyle label = style.Label;
        Color old = GUI.color;
        Matrix4x4 previous = GUI.matrix;

        float scale = LinkUIStyle.HudScale;
        float x = (Screen.width - 896 * scale) / 2f;
        float y = Screen.height - 157 * scale;

        void Text(Rect r, int size, string value, Color color, float angle)
        {
            var rect = new Rect(x + r.x * scale, y + r.y * scale, r.width * scale, r.height * scale);
            GUIUtility.RotateAroundPivot(angle, rect.center);
            GUI.color = color;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
            textContent.text = value;
            float measured = label.CalcSize(textContent).x;
            if (measured > rect.width)
                label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * rect.width / measured));
            GUI.Label(rect, textContent, label);
            GUI.matrix = previous;
        }

        GUI.color = Color.white;
        bool prologue = level.IsPrologue;
        string message = level.Hint(splitView);
        bool quiet = level.UsesPrefabMap && string.IsNullOrEmpty(message);
        string partName = LinkTextCatalog.PartName(selected);

        if (quiet)
        {
            Texture2D shard = style.Shard;
            GUI.color = LinkUIStyle.Black;
            GUI.DrawTexture(new Rect(x + 55 * scale, y + 89 * scale, 786 * scale, 56 * scale), shard);
            GUI.color = LinkUIStyle.Red;
            GUI.DrawTexture(new Rect(x + 54 * scale, y + 88 * scale, 114 * scale, 53 * scale), shard);
            label.fontStyle = FontStyle.Bold;
            Text(new Rect(65, 94, 93, 36), 19, partName + (outNow ? " · 外" : ""), Color.white, -3);
        }
        else
        {
            GUI.DrawTexture(new Rect(x, y, 896 * scale, 152 * scale), style.Bubble);
            label.fontStyle = FontStyle.Bold;
            string statusTag = prologue
                ? "拼合  " + joinedCount + " / 5"
                : partName + (outNow ? "  /  在外" : "  /  就绪");
            Text(new Rect(78, 8, 154, 41), 22, statusTag, Color.black, -6);
            Text(new Rect(84, 56, 716, 43), 27, message, Color.white, -0.8f);
        }

        label.fontStyle = FontStyle.Normal;
        string keys = LinkTextCatalog.HudKeys(prologue, level.Prologue.IsAssembling, splitView, level.Checkpoint);
        Text(quiet ? new Rect(177, 96, 636, 36) : new Rect(120, 94, 650, 30), 20, keys, Color.white, 0.6f);

        string activeQuip = quips.ActiveText;
        if (activeQuip != null && !level.Complete && !prologue)
        {
            float quipAge = Mathf.Max(0f, Time.time - quips.ShownAt);
            float enter = Mathf.Clamp01(quipAge / 0.13f);
            float ease = 1f - Mathf.Pow(1f - enter, 3f);
            float fade = quips.Remaining < 0.20f ? Mathf.Clamp01(quips.Remaining / 0.20f) : 1f;

            float qy = quiet ? y + 40 * scale : y;
            float w = 68 + activeQuip.Length * 24;
            float left = (quiet ? 515f : 565f) - w * 0.5f;
            left = Mathf.Clamp(left, 220f, 830f - w);
            float slideX = (1f - ease) * 140f * scale;
            float angle = Mathf.Lerp(-8f, -3.5f, ease);

            Rect banner = new Rect(x + left * scale + slideX, qy - 16 * scale, w * scale, 46 * scale);
            Vector2 center = banner.center;
            float pad = 4.5f * scale;

            GUI.matrix = previous
                * Matrix4x4.Translate(new Vector3(center.x, center.y, 0f))
                * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle))
                * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));

            // Thick black border + scarlet cut-paper banner + two crisp black comic corner brackets (⌜ ⌝)
            GUI.color = LinkPalette.WithAlpha(LinkPalette.Ink, fade);
            GUI.DrawTexture(new Rect(banner.x - pad, banner.y - pad, banner.width + pad * 2f, banner.height + pad * 2f), style.Shard);
            GUI.color = LinkPalette.WithAlpha(LinkPalette.Scarlet, fade);
            GUI.DrawTexture(banner, style.Shard);
            DrawCornerBrackets(banner, scale, fade);

            label.fontStyle = FontStyle.Bold;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(23 * scale));
            textContent.text = activeQuip;
            float measured = label.CalcSize(textContent).x;
            if (measured > banner.width - 18f * scale)
                label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * (banner.width - 18f * scale) / measured));
            GUI.color = LinkPalette.WithAlpha(LinkPalette.Paper, fade);
            GUI.Label(banner, textContent, label);
            GUI.matrix = previous;
        }

        // Top-left chapter badge with outlined big title.
        x = 13 * scale;
        y = 10 * scale;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, 190 * scale, 104 * scale), style.Badge);
        label.fontStyle = FontStyle.Bold;
        float outOff = 2.4f;
        Text(new Rect(28 - outOff, 16, 126, 60), 39, level.Title, LinkPalette.InkDeep, -7);
        Text(new Rect(28 + outOff, 16, 126, 60), 39, level.Title, LinkPalette.InkDeep, -7);
        Text(new Rect(28, 16 - outOff, 126, 60), 39, level.Title, LinkPalette.InkDeep, -7);
        Text(new Rect(28, 16 + outOff, 126, 60), 39, level.Title, LinkPalette.InkDeep, -7);
        Text(new Rect(28, 16, 126, 60), 39, level.Title, LinkPalette.Paper, -7);
        GUI.color = LinkUIStyle.Red;
        GUI.DrawTexture(new Rect(x + 114 * scale, y + 76 * scale, 68 * scale, 29 * scale), style.Shard);
        Text(new Rect(116, 75, 62, 30), 18, level.BadgeText, LinkUIStyle.PaperWhite, -3);

        if (level.SpringActive && !level.Complete)
        {
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(x + 184 * scale, y + 29 * scale, 160 * scale, 40 * scale), Texture2D.whiteTexture);
            Text(new Rect(189, 29, 150, 39), 20, level.SpringLabel, Color.white, 0);
        }

        if (!prologue)
        {
            x = Screen.width - 156 * scale;
            GUI.color = LinkUIStyle.Black;
            GUI.DrawTexture(new Rect(x, y, 145 * scale, 38 * scale), style.Shard);
            Text(new Rect(0, 0, 144, 38), 19, LinkTextCatalog.PauseHint, LinkUIStyle.PaperWhite, 0);
        }

        if (signalFade > 0f)
        {
            Rect button = SignalButtonRect();
            x = button.x;
            y = button.y;
            float idle = .33f + .07f * Mathf.Sin(Time.time * 2f);
            float alpha = signalsActive ? 1f : signalFade * (signalHovered ? .88f : idle);
            Color paper = LinkUIStyle.PaperWhite;
            Color ink = LinkUIStyle.Black;
            paper.a = ink.a = alpha;
            GUI.color = signalsActive ? paper : ink;
            GUI.DrawTexture(button, style.Shard);
            if (signalsActive)
            {
                GUI.color = LinkPalette.WithAlpha(LinkPalette.Live, alpha);
                GUI.DrawTexture(new Rect(x + 12 * scale, y + 7 * scale, 5 * scale, 24 * scale), Texture2D.whiteTexture);
            }
            Text(new Rect(0, 0, 145, 38), 19, signalsActive ? LinkTextCatalog.SignalButtonOn : LinkTextCatalog.SignalButtonOff,
                signalsActive ? ink : paper, 0);
        }

        GUI.color = old;
    }

    private static void DrawCornerBrackets(Rect banner, float scale, float alpha)
    {
        float t = Mathf.Max(2f, 2.8f * scale);
        float leg = 14f * scale;
        float gap = 9f * scale;
        GUI.color = LinkPalette.WithAlpha(LinkPalette.Ink, alpha);

        // Top-left comic accent bracket (⌜)
        float lx = banner.x - gap;
        float ly = banner.y - gap * 0.7f;
        GUI.DrawTexture(new Rect(lx, ly, leg, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(lx, ly, t, leg), Texture2D.whiteTexture);

        // Top-right comic accent bracket (⌝)
        float rx = banner.xMax + gap;
        float ry = banner.y - gap * 0.7f;
        GUI.DrawTexture(new Rect(rx - leg, ry, leg, t), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(rx - t, ry, t, leg), Texture2D.whiteTexture);
    }
}
