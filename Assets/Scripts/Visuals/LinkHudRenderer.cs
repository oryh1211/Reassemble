using UnityEngine;

// Renders the in-game HUD: chapter badge, speech/quiet bar, key hints, spring meter, and quip popup.
internal sealed class LinkHudRenderer
{
    private readonly LinkUIStyle style;
    private readonly LinkQuipController quips;
    private readonly GUIContent textContent = new GUIContent();
    private string cachedSpreadTitle;
    private string[] cachedSpreadChars = System.Array.Empty<string>();
    private string cachedClearHint;
    private string cachedClearMessage;
    private int cachedClearBadgeIndex = int.MinValue;
    private string cachedClearBadgeLabel;

    private static readonly float[] SpreadTileAngles = { -5.5f, 3.2f, -2.8f, 4.4f, -4.0f, 2.6f };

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

        Font oldFont = label.font;
        FontStyle oldStyle = label.fontStyle;
        int oldSize = label.fontSize;
        try
        {
            DrawCore(selected, outNow, splitView, level, joinedCount, signalFade, signalsActive, signalHovered, label, previous);
        }
        finally
        {
            label.font = oldFont;
            label.fontStyle = oldStyle;
            label.fontSize = oldSize;
            GUI.color = old;
            GUI.matrix = previous;
        }
    }

    private void DrawCore(LinkPart selected, bool outNow, bool splitView, LinkDemoLevel2D level, int joinedCount,
        float signalFade, bool signalsActive, bool signalHovered, GUIStyle label, Matrix4x4 previous)
    {
        var plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
        var kind = plate.Kind;
        bool cyber = kind == LinkStyleKind.Cyber;
        bool wash = kind == LinkStyleKind.Watercolor;
        bool print = kind == LinkStyleKind.Print;
        label.font = style.BodyFont(kind);
        float scale = LinkUIStyle.HudScale;
        float x = (Screen.width - 896 * scale) / 2f;
        float y = Screen.height - 138 * scale;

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
            y = Screen.height - 157 * scale;
            Texture2D shard = style.Shard;
            GUI.color = plate.Ink;
            GUI.DrawTexture(new Rect(x + 55 * scale, y + 89 * scale, 786 * scale, 56 * scale), shard);
            GUI.color = plate.Accent;
            GUI.DrawTexture(new Rect(x + 54 * scale, y + 88 * scale, 114 * scale, 53 * scale), shard);
            label.fontStyle = FontStyle.Bold;
            Text(new Rect(65, 94, 93, 36), 19, partName + (outNow ? " · 外" : ""), print ? Color.white : plate.Paper, -3);
        }
        else
        {
            GUI.DrawTexture(new Rect(x, y, 896 * scale, 134 * scale), style.Bubble);
            label.fontStyle = FontStyle.Bold;
            string statusTag = prologue
                ? "拼合  " + joinedCount + " / 5"
                : partName + (outNow ? "  /  在外" : "  /  就绪");
            Text(new Rect(78, 5, 154, 37), 22, statusTag, print ? Color.black : plate.Ink, -6);
            Text(new Rect(84, 49, 716, 37), 27, message, print ? Color.white : plate.Paper, -0.8f);
        }

        label.fontStyle = FontStyle.Normal;
        string keys = LinkTextCatalog.HudKeys(prologue, level.Prologue.IsAssembling, splitView, level.Checkpoint);
        bool subtle = !prologue && (level.UsesPrefabMap || level.CurrentIndex >= 4);
        Text(quiet ? new Rect(177, 96, 636, 36) : new Rect(120, 82, 650, 28),
            subtle ? 16 : 20, keys, LinkPalette.WithAlpha(print ? Color.white : plate.Paper, subtle ? .72f : 1f), .6f);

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
            float angle = cyber ? 0f : Mathf.Lerp(-8f, -3.5f, ease);

            Rect banner = new Rect(x + left * scale + slideX, qy - 16 * scale, w * scale, 46 * scale);
            Vector2 center = banner.center;
            float pad = 4.5f * scale;

            GUI.matrix = previous
                * Matrix4x4.Translate(new Vector3(center.x, center.y, 0f))
                * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle))
                * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));

            label.font = style.TitleFont(kind);
            if (wash) WashBehind(banner, plate, fade);
            GUI.color = LinkPalette.WithAlpha(plate.Ink, fade);
            GUI.DrawTexture(new Rect(banner.x - pad, banner.y - pad, banner.width + pad * 2f, banner.height + pad * 2f), style.Shard);
            GUI.color = LinkPalette.WithAlpha(plate.Accent, fade);
            GUI.DrawTexture(banner, style.Shard);
            DrawCornerBrackets(banner, scale, fade, plate);

            label.fontStyle = FontStyle.Bold;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(23 * scale));
            textContent.text = activeQuip;
            float measured = label.CalcSize(textContent).x;
            if (measured > banner.width - 18f * scale)
                label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * (banner.width - 18f * scale) / measured));
            GUI.color = LinkPalette.WithAlpha(cyber ? plate.Ink : plate.Paper, fade);
            GUI.Label(banner, textContent, label);
            GUI.matrix = previous;
        }

        // Top-left chapter badge with outlined big title.
        x = 13 * scale;
        y = 10 * scale;
        label.font = style.TitleFont(kind);
        label.fontStyle = FontStyle.Bold;
        if (cyber || wash)
        {
            Rect badge = new Rect(x, y + 6 * scale, 176 * scale, 76 * scale);
            if (wash) WashBehind(badge, plate, 1);
            Panel(badge, cyber ? plate.Accent : plate.Ink, plate.Paper, 1.8f * scale);
            Text(new Rect(12, 13, 152, 60), 39, level.Title, plate.Ink, cyber ? 0 : -3);
        }
        else
        {
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x, y, 190 * scale, 104 * scale), style.Badge);
            if (kind == LinkStyleKind.Collage)
            {
                for (int i = 0; i < 4; i++)
                {
                    GUI.color = i % 2 == 0 ? plate.Ink : plate.Accent;
                    GUI.DrawTexture(new Rect(x + (26 + i * 32) * scale, y + (25 - i * 4) * scale,
                        35 * scale, 51 * scale), style.Shard);
                }
            }
            else
            {
                Color shadow = print ? LinkPalette.InkDeep : plate.Ink;
                const float off = 2.4f;
                Text(new Rect(28 - off, 16, 126, 60), 39, level.Title, shadow, -7);
                Text(new Rect(28 + off, 16, 126, 60), 39, level.Title, shadow, -7);
                Text(new Rect(28, 16 - off, 126, 60), 39, level.Title, shadow, -7);
                Text(new Rect(28, 16 + off, 126, 60), 39, level.Title, shadow, -7);
            }
            Text(new Rect(28, 16, 126, 60), 39, level.Title, plate.Paper, -7);
        }
        label.font = style.BodyFont(kind);
        GUI.color = plate.Accent;
        GUI.DrawTexture(new Rect(x + 114 * scale, y + 76 * scale, 68 * scale, 29 * scale),
            cyber ? Texture2D.whiteTexture : style.Shard);
        Text(new Rect(116, 75, 62, 30), 18, level.BadgeText, cyber ? plate.Ink : plate.Paper, cyber ? 0 : -3);
        DrawParts(plate, scale, level, joinedCount, selected, outNow);

        if (level.SpringActive && !level.Complete)
        {
            GUI.color = print ? Color.black : plate.Ink;
            GUI.DrawTexture(new Rect(x + 184 * scale, y + 29 * scale, 160 * scale, 40 * scale), Texture2D.whiteTexture);
            Text(new Rect(189, 29, 150, 39), 20, level.SpringLabel, print ? Color.white : plate.Paper, 0);
        }

        if (!prologue)
        {
            x = Screen.width - 156 * scale;
            GUI.color = plate.Ink;
            GUI.DrawTexture(new Rect(x, y, 145 * scale, 38 * scale), style.Shard);
            Text(new Rect(0, 0, 144, 38), 19, LinkTextCatalog.PauseHint, plate.Paper, 0);
        }

        if (signalFade > 0f)
        {
            Rect button = SignalButtonRect();
            x = button.x;
            y = button.y;
            float idle = .33f + .07f * Mathf.Sin(Time.time * 2f);
            float alpha = signalsActive ? 1f : signalFade * (signalHovered ? .88f : idle);
            Color paper = plate.Paper;
            Color ink = plate.Ink;
            paper.a = ink.a = alpha;
            GUI.color = signalsActive ? paper : ink;
            GUI.DrawTexture(button, style.Shard);
            if (signalsActive)
            {
                GUI.color = LinkPalette.WithAlpha(plate.MechanismLive, alpha);
                GUI.DrawTexture(new Rect(x + 12 * scale, y + 7 * scale, 5 * scale, 24 * scale), Texture2D.whiteTexture);
            }
            Text(new Rect(0, 0, 145, 38), 19, signalsActive ? LinkTextCatalog.SignalButtonOn : LinkTextCatalog.SignalButtonOff,
                signalsActive ? ink : paper, 0);
        }

    }

    private void WashBehind(Rect r, LinkStylePlate plate, float fade)
    {
        var delta = new Vector2(r.width * .23f, -r.height * .1f);
        style.Wash(r.center - delta, r.width * .97f, r.height * 1.65f, LinkPalette.WithAlpha(plate.Accent, fade));
        style.Wash(r.center + delta, r.width * .93f, r.height * 1.6f, LinkPalette.WithAlpha(plate.Accent2, fade));
    }

    private static void Panel(Rect r, Color edge, Color fill, float border)
    {
        GUI.color = edge;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = fill;
        GUI.DrawTexture(new Rect(r.x + border, r.y + border, r.width - border * 2, r.height - border * 2), Texture2D.whiteTexture);
    }

    private void DrawParts(LinkStylePlate plate, float s, LinkDemoLevel2D level, int joined, LinkPart selected, bool outNow)
    {
        bool prologue = level.IsPrologue;
        bool cyber = plate.Kind == LinkStyleKind.Cyber;
        Panel(new Rect(18*s, 118*s, 54*s, 62*s), cyber ? plate.Accent : plate.Ink, plate.Paper, (cyber ? 1.4f : 2f)*s);
        GUI.color = plate.Ink;
        GUI.DrawTexture(new Rect(43*s, 140*s, 4*s, 17*s), Texture2D.whiteTexture);
        void Part(LinkPart part, int x, int y, int w, int h)
        {
            bool active = !prologue && selected == part;
            Color fill = prologue ? LinkPalette.WithAlpha(plate.Ink, level.PrologueJoined(part, joined) ? 1f : .22f)
                : active ? plate.Accent : LinkPalette.WithAlpha(plate.Ink, .82f);
            Texture2D tex = part == LinkPart.Head ? style.Dot : Texture2D.whiteTexture;
            GUI.color = fill;
            GUI.DrawTexture(new Rect(x*s, y*s, w*s, h*s), tex);
            if (active && outNow)
            {
                GUI.color = LinkPalette.WithAlpha(Color.white, .55f + .45f * Mathf.Sin(Time.time * 8f));
                GUI.DrawTexture(new Rect((x+2)*s, (y+2)*s, (w-4)*s, (h-4)*s), tex);
            }
        }
        Part(LinkPart.Head, 38, 124, 14, 14);
        Part(LinkPart.LeftArm, 29, 141, 9, 15);
        Part(LinkPart.RightArm, 52, 141, 9, 15);
        Part(LinkPart.LeftLeg, 35, 159, 8, 15);
        Part(LinkPart.RightLeg, 47, 159, 8, 15);
    }

    private static void DrawCornerBrackets(Rect banner, float scale, float alpha, LinkStylePlate plate)
    {
        float t = Mathf.Max(2f, 2.8f * scale);
        float leg = 14f * scale;
        float gap = 9f * scale;
        GUI.color = LinkPalette.WithAlpha(plate.Ink, alpha);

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

    internal void DrawClearSpread(LinkDemoLevel2D level, LinkOnomatopoeia sfx, float completeAge)
    {
        if (Event.current.type != EventType.Repaint || !level || level.IsPrologue || !level.Complete)
            return;

        style.InitLettering();
        GUIStyle label = style.Label;
        Color oldColor = GUI.color;
        Matrix4x4 oldMatrix = GUI.matrix;
        Font oldFont = label.font;
        FontStyle oldFontStyle = label.fontStyle;
        int oldFontSize = label.fontSize;

        try
        {
            float scale = LinkUIStyle.HudScale;
            float sw = Screen.width;
            float sh = Screen.height;
            var kind = LinkStylePlate.Current?.Kind ?? LinkStyleKind.Print;
            label.font = style.BodyFont(kind);
            float qAge = LinkOnomatopoeia.SampleAge(kind, Mathf.Max(0f, completeAge));
            int stepIndex = Mathf.FloorToInt(Mathf.Max(0f, completeAge) * 12f);

            LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
            Color ink = plate.Ink;
            Color paper = plate.Paper;
            Color accent = plate.Accent;

            float frameT = Mathf.Clamp01((qAge + 0.045f) / 0.17f);
            float frameAlpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((qAge + 0.06f) / 0.12f));

            // 1. Subtle radial manga speed-lines along screen edges (skipped in Safe / Off modes).
            if (LinkPrintPass.Quality == LinkPrintQuality.Full)
                DrawSpreadSpeedLines(sw, sh, scale, stepIndex, ink, frameAlpha * 0.24f);

            // 2. Center book-spine crease shadow for authentic double-page manga spread feel.
            DrawBookSpineCrease(sw, sh, scale, ink, paper, frameAlpha);

            // 3. Thickened 3-layer Ink — Paper — Ink outer comic spread border slamming in.
            float slamOvershoot = frameT < 0.72f
                ? Mathf.Lerp(1.65f, 0.90f, frameT / 0.72f)
                : Mathf.Lerp(0.90f, 1.0f, (frameT - 0.72f) / 0.28f);
            float outerW = Mathf.Max(6f, 13f * scale * slamOvershoot);
            float gutterW = Mathf.Max(3f, 6f * scale);
            float innerW = Mathf.Max(2f, 3.8f * scale);
            DrawFrameBand(sw, sh, 0f, outerW, LinkPalette.WithAlpha(ink, frameAlpha));
            DrawFrameBand(sw, sh, outerW, gutterW, LinkPalette.WithAlpha(paper, frameAlpha));
            DrawFrameBand(sw, sh, outerW + gutterW, innerW, LinkPalette.WithAlpha(ink, frameAlpha));

            // Top-left spread issue tab (accent cut-paper tag).
            float inset = outerW + gutterW + innerW + 10f * scale;
            Rect tagRect = new Rect(inset, inset, 146f * scale, 34f * scale);
            GUI.color = LinkPalette.WithAlpha(ink, frameAlpha);
            GUI.DrawTexture(new Rect(tagRect.x + 4f * scale, tagRect.y + 4f * scale, tagRect.width, tagRect.height), style.Shard);
            GUI.color = LinkPalette.WithAlpha(accent, frameAlpha);
            GUI.DrawTexture(tagRect, style.Shard);
            label.fontStyle = FontStyle.Bold;
            label.fontSize = Mathf.Max(1, Mathf.RoundToInt(17f * scale));
            Color accentText = kind == LinkStyleKind.Cyber ? ink : paper;
            GUI.color = LinkPalette.WithAlpha(accentText, frameAlpha);
            textContent.text = ResolveClearBadge(level);
            float tagMeasured = label.CalcSize(textContent).x;
            if (tagMeasured > tagRect.width - 14f * scale)
                label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * (tagRect.width - 14f * scale) / tagMeasured));
            GUI.Label(tagRect, textContent, label);

            // 4. Universe-specific kakimoji punch at upper-center.
            if (sfx != null && qAge >= 0.06f)
            {
                float wordAge = qAge - 0.06f;
                float pop = wordAge < 0.08f
                    ? Mathf.Lerp(0.55f, 1.24f, wordAge / 0.08f)
                    : wordAge < 0.16f
                        ? Mathf.Lerp(1.24f, 1.0f, (wordAge - 0.08f) / 0.08f)
                        : 1.0f;
                Vector2 wordPos = new Vector2(sw * 0.50f, sh * 0.19f);
                sfx.DrawSpreadWord(style, wordPos, 74f * scale * pop, 1f);
            }

            // 5. Staggered cut-paper chapter title character tiles slapping in at 12fps.
            if (qAge >= 0.14f)
            {
                EnsureSpreadTitleCache(level.Title);
                int count = cachedSpreadChars.Length;
                if (count > 0)
                {
                    float tileSize = 62f * scale;
                    float gap = 10f * scale;
                    float rowW = count * tileSize + (count - 1) * gap;
                    float maxRowW = sw - (inset * 2f + 36f * scale);
                    if (rowW > maxRowW && rowW > 1f)
                    {
                        float fit = maxRowW / rowW;
                        tileSize *= fit;
                        gap *= fit;
                        rowW = maxRowW;
                    }
                    float startX = (sw - rowW) * 0.5f;
                    float rowY = sh * 0.34f - tileSize * 0.5f;
                    float border = Mathf.Max(2.5f, 4f * scale);

                    for (int i = 0; i < count; i++)
                    {
                        float tileAge = qAge - (0.14f + i * 0.07f);
                        if (tileAge < 0f) continue;

                        float pop = tileAge < 0.08f
                            ? Mathf.Lerp(1.38f, 0.94f, tileAge / 0.08f)
                            : tileAge < 0.15f
                                ? Mathf.Lerp(0.94f, 1.0f, (tileAge - 0.08f) / 0.07f)
                                : 1.0f;
                        float dropY = tileAge < 0.08f ? Mathf.Lerp(-24f * scale, 0f, tileAge / 0.08f) : 0f;
                        float tileAlpha = Mathf.Clamp01(tileAge / 0.06f);
                        float angle = SpreadTileAngles[i % SpreadTileAngles.Length];

                        Rect tile = new Rect(startX + i * (tileSize + gap), rowY + dropY, tileSize, tileSize);
                        Vector2 center = tile.center;

                        GUI.matrix = oldMatrix
                            * Matrix4x4.Translate(new Vector3(center.x, center.y, 0f))
                            * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle))
                            * Matrix4x4.Scale(new Vector3(pop, pop, 1f))
                            * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));

                        bool isLast = i == count - 1;
                        bool darkTile = !isLast && (i % 2 == 1);
                        Color fill = isLast ? accent : (darkTile ? ink : paper);
                        Color glyph = isLast ? accentText : (darkTile ? paper : ink);

                        // Hard cut-paper drop shadow
                        GUI.color = LinkPalette.WithAlpha(ink, tileAlpha * 0.92f);
                        GUI.DrawTexture(new Rect(tile.x + 5f * scale, tile.y + 6f * scale, tile.width, tile.height), Texture2D.whiteTexture);
                        // Outer ink border
                        GUI.color = LinkPalette.WithAlpha(ink, tileAlpha);
                        GUI.DrawTexture(new Rect(tile.x - border, tile.y - border, tile.width + border * 2f, tile.height + border * 2f), Texture2D.whiteTexture);
                        // Tile face
                        GUI.color = LinkPalette.WithAlpha(fill, tileAlpha);
                        GUI.DrawTexture(tile, Texture2D.whiteTexture);

                        label.font = style.TitleFont(kind);
                        label.fontStyle = FontStyle.Bold;
                        label.fontSize = Mathf.Max(1, Mathf.RoundToInt(tileSize * 0.62f));
                        GUI.color = LinkPalette.WithAlpha(glyph, tileAlpha);
                        textContent.text = cachedSpreadChars[i];
                        GUI.Label(tile, textContent, label);
                        GUI.matrix = oldMatrix;
                    }
                }
            }

            // 6. Clean bottom cut-paper completion ribbon with stage clear message.
            if (qAge >= 0.34f)
            {
                float ribAge = qAge - 0.34f;
                float ribT = Mathf.Clamp01(ribAge / 0.12f);
                float ribEase = 1f - Mathf.Pow(1f - ribT, 3f);
                float slideY = (1f - ribEase) * 34f * scale;

                float ribW = Mathf.Min(sw - (inset * 2f + 24f * scale), 760f * scale);
                float ribH = 52f * scale;
                Rect ribbon = new Rect((sw - ribW) * 0.5f, sh - inset - ribH - 34f * scale + slideY, ribW, ribH);
                Vector2 center = ribbon.center;
                float border = Mathf.Max(2.5f, 4f * scale);

                GUI.matrix = oldMatrix
                    * Matrix4x4.Translate(new Vector3(center.x, center.y, 0f))
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -1.1f))
                    * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));

                GUI.color = LinkPalette.WithAlpha(ink, ribEase * 0.92f);
                GUI.DrawTexture(new Rect(ribbon.x + 6f * scale, ribbon.y + 6f * scale, ribbon.width, ribbon.height), style.Shard);
                GUI.color = LinkPalette.WithAlpha(ink, ribEase);
                GUI.DrawTexture(new Rect(ribbon.x - border, ribbon.y - border, ribbon.width + border * 2f, ribbon.height + border * 2f), style.Shard);
                GUI.color = LinkPalette.WithAlpha(paper, ribEase);
                GUI.DrawTexture(ribbon, style.Shard);

                // Left accent spine bar (inset past the slanted left edge of style.Shard)
                GUI.color = LinkPalette.WithAlpha(accent, ribEase);
                GUI.DrawTexture(new Rect(ribbon.x + 26f * scale, ribbon.y + 10f * scale, 7f * scale, ribbon.height - 20f * scale), Texture2D.whiteTexture);

                label.font = style.BodyFont(kind);
                string clearMessage = ResolveClearMessage(level.Hint(false));
                Rect textRect = new Rect(ribbon.x + 42f * scale, ribbon.y, ribbon.width - 68f * scale, ribbon.height);
                label.fontStyle = FontStyle.Bold;
                label.fontSize = Mathf.Max(1, Mathf.RoundToInt(23f * scale));
                textContent.text = clearMessage;
                float measured = label.CalcSize(textContent).x;
                if (textRect.width > 1f && measured > textRect.width)
                    label.fontSize = Mathf.Max(1, Mathf.FloorToInt(label.fontSize * textRect.width / measured));
                GUI.color = LinkPalette.WithAlpha(ink, ribEase);
                GUI.Label(textRect, textContent, label);
                GUI.matrix = oldMatrix;
            }

            if (completeAge >= 0.35f)
            {
                float age = completeAge - 0.35f;
                float alpha = Mathf.Clamp01(age / 0.16f) * (0.78f + 0.22f * Mathf.Sin(age * 4.5f));
                label.font = style.BodyFont(kind);
                textContent.text = level.HasMoreCompleteLines ? LinkTextCatalog.ClearPromptContinue
                    : level.CanAdvanceOnAnyKey ? LinkTextCatalog.ClearPromptNext : LinkTextCatalog.ClearPromptRestart;
                label.fontStyle = FontStyle.Bold;
                label.fontSize = Mathf.Max(1, Mathf.RoundToInt(16f * scale));
                float width = label.CalcSize(textContent).x + 24f * scale;
                Rect prompt = new Rect((sw - width) * 0.5f, sh - inset - 24f * scale, width, 24f * scale);
                GUI.color = LinkPalette.WithAlpha(paper, alpha);
                GUI.DrawTexture(prompt, Texture2D.whiteTexture);
                GUI.color = LinkPalette.WithAlpha(ink, alpha);
                GUI.Label(prompt, textContent, label);
            }
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            label.font = oldFont;
            label.fontStyle = oldFontStyle;
            label.fontSize = oldFontSize;
        }
    }

    private void EnsureSpreadTitleCache(string title)
    {
        if (cachedSpreadTitle == title) return;
        cachedSpreadTitle = title;
        if (string.IsNullOrEmpty(title))
        {
            cachedSpreadChars = System.Array.Empty<string>();
            return;
        }
        int nonSpace = 0;
        for (int i = 0; i < title.Length; i++)
            if (!char.IsWhiteSpace(title[i])) nonSpace++;
        cachedSpreadChars = new string[nonSpace];
        int dst = 0;
        for (int i = 0; i < title.Length; i++)
            if (!char.IsWhiteSpace(title[i])) cachedSpreadChars[dst++] = title[i].ToString();
    }

    private string ResolveClearMessage(string hint)
    {
        if (cachedClearHint == hint && cachedClearMessage != null)
            return cachedClearMessage;
        cachedClearHint = hint;
        cachedClearMessage = string.IsNullOrWhiteSpace(hint) ? "过关！按 R 进入下一关" : hint;
        return cachedClearMessage;
    }

    private string ResolveClearBadge(LinkDemoLevel2D level)
    {
        int index = level.CurrentIndex;
        if (cachedClearBadgeIndex == index && cachedClearBadgeLabel != null)
            return cachedClearBadgeLabel;
        cachedClearBadgeIndex = index;
        string badge = level.BadgeText;
        cachedClearBadgeLabel = string.IsNullOrWhiteSpace(badge) ? "STAGE CLEAR" : "STAGE CLEAR · " + badge;
        return cachedClearBadgeLabel;
    }

    private static void DrawFrameBand(float sw, float sh, float offset, float thickness, Color color)
    {
        if (thickness <= 0.5f || color.a <= 0.005f) return;
        float innerW = Mathf.Max(0f, sw - offset * 2f);
        float innerH = Mathf.Max(0f, sh - (offset + thickness) * 2f);
        GUI.color = color;
        GUI.DrawTexture(new Rect(offset, offset, innerW, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(offset, sh - offset - thickness, innerW, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(offset, offset + thickness, thickness, innerH), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(sw - offset - thickness, offset + thickness, thickness, innerH), Texture2D.whiteTexture);
    }

    private static void DrawBookSpineCrease(float sw, float sh, float scale, Color ink, Color paper, float alpha)
    {
        if (alpha <= 0.01f) return;
        float cx = sw * 0.5f;
        float wOuter = 38f * scale;
        float wMid = 16f * scale;
        float wCore = 3.5f * scale;
        GUI.color = LinkPalette.WithAlpha(ink, 0.055f * alpha);
        GUI.DrawTexture(new Rect(cx - wOuter * 0.5f, 0f, wOuter, sh), Texture2D.whiteTexture);
        GUI.color = LinkPalette.WithAlpha(ink, 0.11f * alpha);
        GUI.DrawTexture(new Rect(cx - wMid * 0.5f, 0f, wMid, sh), Texture2D.whiteTexture);
        GUI.color = LinkPalette.WithAlpha(ink, 0.26f * alpha);
        GUI.DrawTexture(new Rect(cx - wCore * 0.5f, 0f, wCore, sh), Texture2D.whiteTexture);
        GUI.color = LinkPalette.WithAlpha(paper, 0.16f * alpha);
        GUI.DrawTexture(new Rect(cx + wCore * 0.5f, 0f, 2f * scale, sh), Texture2D.whiteTexture);
    }

    private static void DrawSpreadSpeedLines(float sw, float sh, float scale, int stepIndex, Color ink, float alpha)
    {
        if (alpha <= 0.01f) return;
        Matrix4x4 saved = GUI.matrix;
        Vector2 center = new Vector2(sw * 0.5f, sh * 0.52f);
        float diag = Mathf.Sqrt(sw * sw + sh * sh) * 0.55f;
        const int rayCount = 28;
        float phase = (stepIndex % 2) * 0.9f;
        GUI.color = LinkPalette.WithAlpha(ink, alpha);

        for (int i = 0; i < rayCount; i++)
        {
            float angleDeg = i * (360f / rayCount) + phase;
            float rad = angleDeg * Mathf.Deg2Rad;
            // Keep center clear so gameplay + character + lettering pop cleanly.
            float edgeScale = 0.72f + (i % 3) * 0.06f;
            float startR = diag * edgeScale;
            float len = diag * 0.42f;
            float thick = (i % 3 == 0 ? 4.4f : 2.2f) * scale;
            Vector2 p = center + new Vector2(Mathf.Cos(rad) * (startR + len * 0.5f), Mathf.Sin(rad) * (startR + len * 0.5f));
            GUI.matrix = saved;
            GUIUtility.RotateAroundPivot(angleDeg, p);
            GUI.DrawTexture(new Rect(p.x - len * 0.5f, p.y - thick * 0.5f, len, thick), Texture2D.whiteTexture);
        }
        GUI.matrix = saved;
    }
}
