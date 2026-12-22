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
            Texture2D shard = style.Shard;
            if (quiet) y += 40 * scale;
            float w = 66 + activeQuip.Length * 24;
            float left = 460 - w / 2f;
            GUI.color = LinkUIStyle.Black;
            GUI.DrawTexture(new Rect(x + (left - 5) * scale, y - 19 * scale, (w + 10) * scale, 55 * scale), shard);
            GUI.color = LinkUIStyle.Red;
            GUI.DrawTexture(new Rect(x + left * scale, y - 15 * scale, w * scale, 46 * scale), shard);
            label.fontStyle = FontStyle.Bold;
            Text(new Rect(left, -14, w, 44), 24, activeQuip, Color.white, -2);
        }

        // Top-left chapter badge.
        x = 13 * scale;
        y = 10 * scale;
        GUI.DrawTexture(new Rect(x, y, 190 * scale, 104 * scale), style.Badge);
        label.fontStyle = FontStyle.Bold;
        Text(new Rect(28, 16, 126, 60), 39, level.Title, Color.white, -7);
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
}
