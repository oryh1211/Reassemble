using System;
using UnityEngine;

internal enum LinkSfxStyle
{
    SplitDiagonal,
    SplitHorizontal,
    Throw,
    HeadPop,
    Join,
    Electric,
    Heavy,
    Float
}

// Renders monochrome (Ink + Paper) Japanese manga kakimoji with 12fps on-twos animation:
// true two-half severed splitting for cuts, flowing lightning arcs for switches, and speed trails for throws.
internal sealed class LinkOnomatopoeia
{
    private const int Capacity = 6;
    private const float StepFps = 12f;
    private const int AtlasFontSize = 76;

    private struct Entry
    {
        public bool Active;
        public string Text;
        public LinkSfxStyle Style;
        public Vector2 WorldPos;
        public Vector2 Direction;
        public int Owner;
        public float StartedAt;
        public float Duration;
        public float BaseScale;
        public float Seed;
    }

    private readonly Entry[] pool = new Entry[Capacity];
    private readonly Vector2[] arcScratch = new Vector2[7];
    private Material kakimojiMat;
    private bool materialChecked;
    private int cursor;

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int CutNormalId = Shader.PropertyToID("_CutNormal");
    private static readonly int CutSideId = Shader.PropertyToID("_CutSide");
    private static readonly int HatchId = Shader.PropertyToID("_Hatch");
    private static readonly int HatchColorId = Shader.PropertyToID("_HatchColor");

    private static readonly Vector2[] Outline8 =
    {
        new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f),
        new Vector2(-0.72f, -0.72f), new Vector2(0.72f, -0.72f), new Vector2(-0.72f, 0.72f), new Vector2(0.72f, 0.72f)
    };

    internal void Clear()
    {
        for (int i = 0; i < Capacity; i++)
            pool[i].Active = false;
    }

    internal void SpawnSplit(Vector2 worldPos, LinkForm form)
    {
        if (form == LinkForm.Vertical)
            Spawn("ザクッ!!", LinkSfxStyle.SplitDiagonal, worldPos + new Vector2(0f, 1.05f), Vector2.right, 0, 1.15f, 1.02f);
        else if (form == LinkForm.Waist)
            Spawn("パカッ!", LinkSfxStyle.SplitHorizontal, worldPos + new Vector2(0f, 0.95f), Vector2.up, 0, 1.05f, 0.96f);
    }

    internal void SpawnJoin(Vector2 worldPos) =>
        Spawn("ガチッ!", LinkSfxStyle.Join, worldPos + new Vector2(0f, 0.95f), Vector2.right, 0, 0.82f, 0.88f);

    internal void SpawnThrow(LinkPart part, Vector2 origin, Vector2 direction, int owner)
    {
        Vector2 dir = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.right;
        if (part == LinkPart.Head)
            Spawn("ポーン!", LinkSfxStyle.HeadPop, origin + dir * 0.55f + Vector2.up * 0.35f, dir, owner, 0.85f, 0.84f);
        else
            Spawn("シュッ!!", LinkSfxStyle.Throw, origin + dir * 0.80f, dir, owner, 0.78f, 0.82f);
    }

    internal void SpawnSwitchHit(Vector2 worldPos) =>
        Spawn("バチィッ!!", LinkSfxStyle.Electric, worldPos + new Vector2(-0.75f, 0.45f), Vector2.right, -1, 1.10f, 0.94f);

    internal void SpawnGateOpen(Vector2 worldPos) =>
        Spawn("ガシャン!!", LinkSfxStyle.Heavy, worldPos + new Vector2(0f, 1.15f), Vector2.up, -1, 1.05f, 0.94f);

    internal void SpawnFall(Vector2 worldPos) =>
        Spawn("ドゴォン!!", LinkSfxStyle.Heavy, worldPos + new Vector2(0f, 0.9f), Vector2.down, 0, 0.92f, 0.90f);

    private void Spawn(string text, LinkSfxStyle style, Vector2 worldPos, Vector2 dir, int owner, float duration, float baseScale)
    {
        int slot = -1;
        for (int i = 0; i < Capacity; i++)
        {
            if (!pool[i].Active || Time.time - pool[i].StartedAt >= pool[i].Duration)
            {
                slot = i;
                break;
            }
        }
        if (slot < 0)
        {
            slot = cursor % Capacity;
            cursor++;
        }

        pool[slot] = new Entry
        {
            Active = true,
            Text = text,
            Style = style,
            WorldPos = worldPos,
            Direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right,
            Owner = owner,
            StartedAt = Time.time,
            Duration = duration,
            BaseScale = baseScale,
            Seed = (slot + 1) * 17.31f + Mathf.Repeat(Time.time * 13.7f, 97f)
        };
    }

    internal void Draw(LinkUIStyle uiStyle, LinkSplitCamera2D rig, LinkBody2D body)
    {
        if (Event.current.type != EventType.Repaint || uiStyle == null || rig == null || body == null)
            return;

        uiStyle.InitLettering();
        Font font = uiStyle.Font;
        if (!font || !EnsureMaterial())
            return;

        float now = Time.time;
        float hudScale = LinkUIStyle.HudScale;
        Color oldColor = GUI.color;
        Matrix4x4 oldMatrix = GUI.matrix;

        try
        {
            Camera camA = rig.ForOwner(0, body.Form);
            Camera camB = rig.ForOwner(1, body.Form);
            bool hasSecond = camB != null && camB != camA && body.IsSplit;

            for (int i = 0; i < Capacity; i++)
            {
                ref Entry e = ref pool[i];
                if (!e.Active) continue;
                float age = now - e.StartedAt;
                if (age < 0f || age >= e.Duration)
                {
                    e.Active = false;
                    continue;
                }

                if (e.Owner == 1 && hasSecond)
                    DrawInCamera(font, camB, ref e, age, hudScale);
                else if (e.Owner == 0 || !hasSecond)
                    DrawInCamera(font, camA, ref e, age, hudScale);
                else
                {
                    // World event (switch/gate): draw in whichever camera sees it.
                    if (!DrawInCamera(font, camB, ref e, age, hudScale))
                        DrawInCamera(font, camA, ref e, age, hudScale);
                }
            }
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }
    }

    internal void DrawFloatingTitleWord(LinkUIStyle uiStyle, Vector2 screenPos, float scale, float unscaledTime)
    {
        if (Event.current.type != EventType.Repaint || uiStyle == null)
            return;

        uiStyle.InitLettering();
        Font font = uiStyle.Font;
        if (!font || !EnsureMaterial())
            return;

        float step = Mathf.Floor(unscaledTime * StepFps) / StepFps;
        float bob = Mathf.Sin(step * 2.8f) * 6f * scale;
        float sway = Mathf.Sin(step * 1.9f + 0.6f) * 3.5f;
        Vector2 pos = new Vector2(screenPos.x, screenPos.y + bob);

        Color oldColor = GUI.color;
        Matrix4x4 oldMatrix = GUI.matrix;
        try
        {
            DrawStyledWord(font, "フワッ", LinkSfxStyle.Float, pos, 36f * scale, -11f + sway, 1f, 0f, 0f, 1f, 0f);
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }
    }

    internal void DrawSpreadWord(LinkUIStyle uiStyle, Vector2 center, float sizePx, float alpha)
    {
        if (Event.current.type != EventType.Repaint || uiStyle == null || alpha <= 0.01f)
            return;

        uiStyle.InitLettering();
        Font font = uiStyle.Font;
        if (!font || !EnsureMaterial())
            return;

        Color oldColor = GUI.color;
        Matrix4x4 oldMatrix = GUI.matrix;
        try
        {
            DrawStyledWord(font, "ドンッ!!", LinkSfxStyle.Heavy, center, sizePx, -6.5f, alpha, 0f, 0f, 0f, 0.36f);
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }
    }

    private bool DrawInCamera(Font font, Camera cam, ref Entry e, float age, float hudScale)
    {
        if (!cam || cam.pixelHeight < 32) return false;
        Vector3 vp = cam.WorldToViewportPoint(e.WorldPos);
        if (vp.z < 0f || vp.x < -0.12f || vp.x > 1.12f || vp.y < -0.12f || vp.y > 1.12f)
            return false;

        Rect area = cam.pixelRect;
        float screenX = area.x + vp.x * area.width;
        float screenY = Screen.height - area.yMax + (1f - vp.y) * area.height;
        screenX = Mathf.Clamp(screenX, area.x + 56f * hudScale, area.xMax - 56f * hudScale);
        screenY = Mathf.Clamp(screenY, Screen.height - area.yMax + 46f * hudScale, Screen.height - area.yMin - 96f * hudScale);

        // Quantize animation to authentic 12fps (on 2s)
        int stepIndex = Mathf.FloorToInt(age * StepFps);
        float qAge = stepIndex / StepFps;
        float u = Mathf.Clamp01(qAge / e.Duration);

        // Pop-in overshoot -> hold -> fast snap out
        float popScale = qAge < 0.08f
            ? Mathf.Lerp(0.58f, 1.24f, qAge / 0.08f)
            : qAge < 0.16f
                ? Mathf.Lerp(1.24f, 1.0f, (qAge - 0.08f) / 0.08f)
                : 1.0f;
        float alpha = u > 0.78f ? Mathf.Clamp01((1f - u) / 0.22f) : 1f;
        if (u > 0.78f) popScale *= Mathf.Lerp(1f, 0.84f, (u - 0.78f) / 0.22f);

        // Subtle 12fps manga boil jitter
        float jx = (Hash(stepIndex * 3.17f + e.Seed) - 0.5f) * 3.2f * hudScale;
        float jy = (Hash(stepIndex * 7.43f + e.Seed) - 0.5f) * 3.2f * hudScale;

        Vector2 pos = new Vector2(screenX + jx, screenY + jy);
        float sizePx = 56f * hudScale * e.BaseScale * popScale;

        switch (e.Style)
        {
            case LinkSfxStyle.SplitDiagonal:
                DrawSplitEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale, cutAngleDeg: -26f, tiltDeg: -11f);
                break;

            case LinkSfxStyle.SplitHorizontal:
                DrawSplitEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale, cutAngleDeg: 0f, tiltDeg: -4f);
                break;

            case LinkSfxStyle.Throw:
                DrawThrowEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale);
                break;

            case LinkSfxStyle.HeadPop:
                DrawHeadPopEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale);
                break;

            case LinkSfxStyle.Join:
                DrawJoinEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale);
                break;

            case LinkSfxStyle.Electric:
                DrawElectricEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale);
                break;

            case LinkSfxStyle.Heavy:
                DrawHeavyEffect(font, ref e, pos, sizePx, qAge, stepIndex, alpha, hudScale);
                break;
        }
        return true;
    }

    private void DrawSplitEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale, float cutAngleDeg, float tiltDeg)
    {
        float splitT = qAge < 0.08f ? 0f : Mathf.Clamp01((qAge - 0.08f) / 0.34f);
        float ease = 1f - Mathf.Pow(1f - splitT, 3f);
        float slide = ease * 19f * hudScale;
        float gap = ease * 7.5f * hudScale;
        float cutRad = cutAngleDeg * Mathf.Deg2Rad;
        Vector2 localBladeNorm = new Vector2(-Mathf.Sin(cutRad), Mathf.Cos(cutRad));
        float worldCutRad = (cutAngleDeg + tiltDeg) * Mathf.Deg2Rad;
        Vector2 worldBladeDir = new Vector2(Mathf.Cos(worldCutRad), Mathf.Sin(worldCutRad));
        Vector2 worldBladeNorm = new Vector2(-worldBladeDir.y, worldBladeDir.x);

        if (splitT <= 0.001f)
        {
            DrawStyledWord(font, e.Text, e.Style, pos, sizePx, tiltDeg, alpha, 0f, 0f, 0f, 0.36f);
        }
        else
        {
            // Physically severed upper & lower halves sliding cleanly along the tilted blade seam!
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 offset = side * (worldBladeDir * slide + worldBladeNorm * gap);
                float halfTilt = tiltDeg + side * ease * 3.2f;
                DrawStyledWord(font, e.Text, e.Style, pos + offset, sizePx, halfTilt, alpha,
                    localBladeNorm.x, localBladeNorm.y, side, 0.36f);
            }
        }

        // Crisp B&W razor slash beam right across the cut seam
        if (qAge >= 0.03f && qAge <= 0.25f)
        {
            float beamLife = 1f - Mathf.Abs((qAge - 0.10f) / 0.15f);
            float beamAlpha = Mathf.Clamp01(beamLife) * alpha;
            float beamLen = sizePx * 3.4f * Mathf.Clamp01((qAge - 0.02f) / 0.06f);
            float beamThick = Mathf.Max(1.8f, 7.5f * hudScale * beamAlpha);
            DrawSlashBeam(pos, cutAngleDeg + tiltDeg, beamLen, beamThick, beamAlpha);
        }

        // Flying pure B&W cut-debris shards along the seam
        if (splitT > 0.01f && splitT < 0.94f)
        {
            float totalAngle = (cutAngleDeg + tiltDeg) * Mathf.Deg2Rad;
            Vector2 wDir = new Vector2(Mathf.Cos(totalAngle), Mathf.Sin(totalAngle));
            Vector2 wNorm = new Vector2(-wDir.y, wDir.x);
            for (int k = 0; k < 5; k++)
            {
                float seed = e.Seed + k * 19.7f;
                float along = (Hash(seed) - 0.5f) * sizePx * 2.6f;
                int s = k % 2 == 0 ? 1 : -1;
                float dist = (0.35f + Hash(seed + 2f) * 0.85f) * ease * 42f * hudScale;
                Vector2 sp = pos + wDir * (along + s * dist * 0.38f) + wNorm * (s * dist * 0.55f);
                float sz = (1f - splitT) * 9.5f * hudScale;
                DrawShardTick(sp, cutAngleDeg + tiltDeg + s * 18f, sz * 2.2f, sz * 0.65f, k % 2 == 0, alpha);
            }
        }
    }

    private void DrawThrowEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale)
    {
        Vector2 screenDir = new Vector2(e.Direction.x, -e.Direction.y);
        if (screenDir.sqrMagnitude < 0.001f) screenDir = Vector2.right;
        screenDir.Normalize();
        float travel = (1f - Mathf.Pow(1f - Mathf.Clamp01(qAge / 0.20f), 3f)) * 42f * hudScale;
        Vector2 at = pos + screenDir * travel;

        float rawAngle = Mathf.Atan2(screenDir.y, screenDir.x) * Mathf.Rad2Deg;
        if (rawAngle > 90f) rawAngle -= 180f;
        else if (rawAngle < -90f) rawAngle += 180f;
        float angle = Mathf.Clamp(rawAngle, -32f, 32f);

        // Pure B&W trailing speed lines streaming behind the throw
        float rad = angle * Mathf.Deg2Rad;
        Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        Vector2 perp = new Vector2(-dir.y, dir.x);
        float sign = screenDir.x >= 0f ? -1f : 1f;
        for (int i = 0; i < 4; i++)
        {
            float spread = (i - 1.5f) * sizePx * 0.28f;
            float len = sizePx * (1.2f + Hash(stepIndex * 5f + i * 11f + e.Seed) * 1.1f);
            Vector2 p0 = at + perp * spread + dir * (sign * sizePx * 0.55f);
            Vector2 p1 = p0 + dir * (sign * len);
            DrawLine(p0, p1, (i == 1 ? 3.2f : 1.9f) * hudScale, LinkPalette.WithAlpha(LinkPalette.Ink, alpha));
        }

        DrawStyledWord(font, e.Text, e.Style, at, sizePx * 0.88f, angle, alpha, 0f, 0f, 0f, 0.24f);
    }

    private void DrawHeadPopEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale)
    {
        float arc = Mathf.Sin(Mathf.Clamp01(qAge / e.Duration) * Mathf.PI) * 26f * hudScale;
        Vector2 at = pos + new Vector2(e.Direction.x * qAge * 36f * hudScale, -arc);
        DrawStyledWord(font, e.Text, e.Style, at, sizePx * 0.86f, -9f, alpha, 0f, 0f, 0f, 0.15f);

        // Two crisp B&W comic pop arcs above
        for (int k = -1; k <= 1; k += 2)
        {
            Vector2 p = at + new Vector2(k * sizePx * 0.95f, -sizePx * 0.52f);
            DrawShardTick(p, k * 34f, 14f * hudScale, 3.2f * hudScale, true, alpha);
        }
    }

    private void DrawJoinEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale)
    {
        float pinch = qAge < 0.10f ? Mathf.Lerp(1.22f, 0.94f, qAge / 0.10f) : 1f;
        DrawStyledWord(font, e.Text, e.Style, pos, sizePx * 0.90f * pinch, -5f, alpha, 0f, 0f, 0f, 0.25f);

        // Crisp 4-point B&W metallic lock glint at center
        if (qAge < 0.28f)
        {
            float g = (1f - qAge / 0.28f) * alpha;
            float r = sizePx * 0.95f * g;
            DrawSlashBeam(pos + new Vector2(0f, -sizePx * 0.15f), 0f, r * 2f, 5f * hudScale * g, g);
            DrawSlashBeam(pos + new Vector2(0f, -sizePx * 0.15f), 90f, r * 1.5f, 4.5f * hudScale * g, g);
        }
    }

    private void DrawElectricEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale)
    {
        // Steady pure monochrome B&W lettering (no per-character highlighting, per user sign-off).
        DrawStyledWord(font, e.Text, e.Style, pos, sizePx * 0.92f, -7f, alpha, 0f, 0f, 0f, 0.28f);

        // Animated 12fps B&W jagged lightning arcs flowing directly OVER the lettering strokes!
        float halfW = sizePx * 1.65f;
        float halfH = sizePx * 0.56f;
        const int arcCount = 3;
        for (int a = 0; a < arcCount; a++)
        {
            float yBand = (a - 1) * halfH * 0.58f;
            float phaseOffset = ((stepIndex * 0.28f + a * 0.37f) % 1f) * 0.18f;
            int segs = arcScratch.Length - 1;
            for (int s = 0; s <= segs; s++)
            {
                float u = (float)s / segs;
                float lx = Mathf.Lerp(-halfW * 1.08f, halfW * 1.15f, Mathf.Clamp01(u + phaseOffset - 0.08f));
                float amp = (s == 0 || s == segs) ? 0.2f : 1f;
                float jag = (Hash(stepIndex * 17.3f + a * 31.1f + s * 7.9f + e.Seed) - 0.5f) * halfH * 0.95f * amp;
                float ly = yBand + jag - lx * 0.12f;
                arcScratch[s] = pos + new Vector2(lx, ly);
            }

            // Bold ink casing + crisp flowing white lightning core
            float outerW = Mathf.Max(2.6f, 3.6f * hudScale);
            float innerW = Mathf.Max(1.2f, 1.7f * hudScale);
            for (int s = 0; s < segs; s++)
                DrawLine(arcScratch[s], arcScratch[s + 1], outerW, LinkPalette.WithAlpha(LinkPalette.Ink, alpha));
            for (int s = 0; s < segs; s++)
                DrawLine(arcScratch[s], arcScratch[s + 1], innerW, LinkPalette.WithAlpha(LinkPalette.Paper, alpha));
        }

        // Crisp B&W radial burst spikes around the edges
        for (int k = 0; k < 6; k++)
        {
            float ang = k * 60f + (stepIndex % 2) * 14f;
            float rad = ang * Mathf.Deg2Rad;
            float r0 = halfW * 0.95f;
            float r1 = r0 + (12f + Hash(stepIndex * 5f + k * 13f + e.Seed) * 18f) * hudScale;
            Vector2 p0 = pos + new Vector2(Mathf.Cos(rad) * r0, Mathf.Sin(rad) * halfH * 1.15f);
            Vector2 p1 = pos + new Vector2(Mathf.Cos(rad) * r1, Mathf.Sin(rad) * (halfH * 1.15f + (r1 - r0) * 0.7f));
            DrawLine(p0, p1, 3.6f * hudScale, LinkPalette.WithAlpha(LinkPalette.Ink, alpha));
            DrawLine(p0, p1, 1.5f * hudScale, LinkPalette.WithAlpha(LinkPalette.Paper, alpha));
        }
    }

    private void DrawHeavyEffect(Font font, ref Entry e, Vector2 pos, float sizePx, float qAge, int stepIndex,
        float alpha, float hudScale)
    {
        float drop = qAge < 0.09f ? Mathf.Lerp(-24f * hudScale, 4f * hudScale, qAge / 0.09f) : 0f;
        Vector2 at = pos + new Vector2(0f, drop);
        DrawStyledWord(font, e.Text, e.Style, at, sizePx * 0.96f, -4f, alpha, 0f, 0f, 0f, 0.42f);

        if (qAge < 0.34f)
        {
            float spread = Mathf.Clamp01(qAge / 0.34f);
            for (int k = 0; k < 4; k++)
            {
                float dir = k < 2 ? -1f : 1f;
                float dist = (0.4f + (k % 2) * 0.5f) * spread * 46f * hudScale;
                Vector2 sp = at + new Vector2(dir * (sizePx * 0.9f + dist), sizePx * 0.35f - spread * 14f * hudScale);
                DrawShardTick(sp, dir * 25f, (1f - spread) * 12f * hudScale, (1f - spread) * 5f * hudScale, k % 2 == 0, alpha);
            }
        }
    }

    private void DrawStyledWord(Font font, string text, LinkSfxStyle style, Vector2 center, float sizePx,
        float angleDeg, float alpha, float cutNx, float cutNy, float cutSide, float hatchStrength)
    {
        if (string.IsNullOrEmpty(text) || alpha <= 0.01f) return;

        FontStyle fs = style == LinkSfxStyle.Float ? FontStyle.Bold : FontStyle.BoldAndItalic;
        font.RequestCharactersInTexture(text, AtlasFontSize, fs);
        Texture atlas = font.material ? font.material.mainTexture : null;
        if (!atlas) return;

        float ratio = sizePx / AtlasFontSize;
        float shear = style == LinkSfxStyle.Throw ? -0.40f
            : style == LinkSfxStyle.Float ? -0.10f
            : -0.25f;
        float kerning = style == LinkSfxStyle.Float ? 0.94f : 0.85f;

        // Measure total word width with per-glyph manga scale rhythm
        float totalW = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            if (!font.GetCharacterInfo(text[i], out CharacterInfo info, AtlasFontSize, fs)) continue;
            totalW += info.advance * ratio * GlyphScale(text[i], i, text.Length, style) * kerning;
        }
        if (totalW <= 1f) return;

        float rad = angleDeg * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        float outline = Mathf.Max(2.2f, sizePx * 0.082f);
        Vector2 extrude = style == LinkSfxStyle.Float
            ? new Vector2(sizePx * 0.05f, sizePx * 0.06f)
            : new Vector2(sizePx * 0.09f, sizePx * 0.12f);

        bool darkCore = style == LinkSfxStyle.Electric || style == LinkSfxStyle.Heavy || style == LinkSfxStyle.Join;
        Color ink = LinkPalette.WithAlpha(LinkPalette.Ink, alpha);
        Color paper = LinkPalette.WithAlpha(LinkPalette.Paper, alpha);

        kakimojiMat.mainTexture = atlas;
        kakimojiMat.SetVector(CutNormalId, new Vector4(cutNx, cutNy, 0f, 0f));
        kakimojiMat.SetFloat(CutSideId, cutSide);
        kakimojiMat.SetColor(HatchColorId, ink);

        GL.PushMatrix();
        GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
        try
        {
            // Pass 1: 3D extruded ink block depth
            int steps = style == LinkSfxStyle.Float ? 2 : 5;
            kakimojiMat.SetFloat(HatchId, 0f);
            kakimojiMat.SetColor(ColorId, ink);
            if (!kakimojiMat.SetPass(0)) return;
            for (int s = steps; s >= 1; s--)
            {
                float f = (float)s / steps;
                EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW,
                    extrude.x * f, extrude.y * f);
            }

            // Pass 2: Outer crisp paper-white knockout halo
            kakimojiMat.SetColor(ColorId, paper);
            kakimojiMat.SetPass(0);
            for (int k = 0; k < Outline8.Length; k++)
            {
                EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW,
                    Outline8[k].x * outline * 1.45f, Outline8[k].y * outline * 1.45f);
            }

            // Pass 3: Bold ink border
            kakimojiMat.SetColor(ColorId, ink);
            kakimojiMat.SetPass(0);
            for (int k = 0; k < Outline8.Length; k++)
            {
                EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW,
                    Outline8[k].x * outline * 0.82f, Outline8[k].y * outline * 0.82f);
            }

            // Pass 4: Pure monochrome core fill (with pixel-clipped manga hatching on white-core words)
            kakimojiMat.SetFloat(HatchId, darkCore ? 0f : hatchStrength);
            kakimojiMat.SetColor(ColorId, darkCore ? ink : paper);
            kakimojiMat.SetPass(0);
            EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW, 0f, 0f);

            // Dark-core words get a sharp offset inner white rim highlight for readability
            if (darkCore)
            {
                kakimojiMat.SetFloat(HatchId, 0f);
                kakimojiMat.SetColor(ColorId, paper);
                kakimojiMat.SetPass(0);
                EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW,
                    -outline * 0.24f, -outline * 0.26f);
                kakimojiMat.SetColor(ColorId, ink);
                kakimojiMat.SetPass(0);
                EmitWordQuads(font, text, fs, style, center, cos, sin, ratio, shear, kerning, totalW,
                    outline * 0.10f, outline * 0.12f);
            }
        }
        finally
        {
            GL.PopMatrix();
        }
    }

    private static void EmitWordQuads(Font font, string text, FontStyle fs, LinkSfxStyle style,
        Vector2 center, float cos, float sin, float ratio, float shear, float kerning, float totalW,
        float passOffsetX, float passOffsetY)
    {
        float penX = -totalW * 0.5f;
        float baselineY = AtlasFontSize * ratio * 0.28f;

        GL.Begin(GL.QUADS);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (!font.GetCharacterInfo(c, out CharacterInfo info, AtlasFontSize, fs)) continue;

            float gs = GlyphScale(c, i, text.Length, style);
            float r = ratio * gs;
            float yWave = GlyphOffsetY(i, text.Length, style, ratio * AtlasFontSize);

            // Glyph corners in word-local space (Y downward)
            float x0 = penX + info.minX * r;
            float x1 = penX + info.maxX * r;
            float yTop = baselineY - info.maxY * r + yWave;
            float yBot = baselineY - info.minY * r + yWave;

            // Apply horizontal manga shear around baseline
            float sTop = (yTop - baselineY) * shear;
            float sBot = (yBot - baselineY) * shear;

            EmitVertex(x0 + sTop, yTop, info.uvTopLeft, center, cos, sin, passOffsetX, passOffsetY);
            EmitVertex(x1 + sTop, yTop, info.uvTopRight, center, cos, sin, passOffsetX, passOffsetY);
            EmitVertex(x1 + sBot, yBot, info.uvBottomRight, center, cos, sin, passOffsetX, passOffsetY);
            EmitVertex(x0 + sBot, yBot, info.uvBottomLeft, center, cos, sin, passOffsetX, passOffsetY);

            penX += info.advance * r * kerning;
        }
        GL.End();
    }

    private static void EmitVertex(float lx, float ly, Vector2 uv, Vector2 center, float cos, float sin,
        float passOffsetX, float passOffsetY)
    {
        // TEXCOORD1 carries word-local coordinates so diagonal cut & hatching stay locked to the word.
        GL.MultiTexCoord2(0, uv.x, uv.y);
        GL.MultiTexCoord2(1, lx, ly);
        float rx = lx * cos - ly * sin;
        float ry = lx * sin + ly * cos;
        GL.Vertex3(center.x + rx + passOffsetX, center.y + ry + passOffsetY, 0f);
    }

    private static float GlyphScale(char c, int index, int length, LinkSfxStyle style)
    {
        if (c == '!') return index == length - 1 ? 1.14f : 1.24f;
        if (c == 'ッ') return 1.12f;
        if (style == LinkSfxStyle.Throw) return Mathf.Lerp(0.84f, 1.18f, length > 1 ? (float)index / (length - 1) : 1f);
        if (style == LinkSfxStyle.SplitDiagonal) return index == 0 ? 1.14f : index == 1 ? 1.02f : 1.08f;
        if (style == LinkSfxStyle.HeadPop) return index == 0 ? 1.12f : 0.96f;
        return 1f;
    }

    private static float GlyphOffsetY(int index, int length, LinkSfxStyle style, float sizePx)
    {
        if (style == LinkSfxStyle.HeadPop && length > 1)
        {
            float u = (float)index / (length - 1);
            return -Mathf.Sin(u * Mathf.PI) * sizePx * 0.22f;
        }
        if (style == LinkSfxStyle.Float)
            return (index % 2 == 0 ? -1f : 1f) * sizePx * 0.08f;
        return (index % 2 == 0 ? -1f : 1f) * sizePx * 0.045f;
    }

    private static void DrawSlashBeam(Vector2 center, float angleDeg, float length, float thickness, float alpha)
    {
        if (length <= 1f || thickness <= 0.5f) return;
        Matrix4x4 saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(angleDeg, center);
        GUI.color = LinkPalette.WithAlpha(LinkPalette.Ink, alpha);
        GUI.DrawTexture(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f - 1.5f, length, thickness + 3f),
            Texture2D.whiteTexture);
        GUI.color = LinkPalette.WithAlpha(LinkPalette.Paper, alpha);
        GUI.DrawTexture(new Rect(center.x - length * 0.48f, center.y - thickness * 0.34f, length * 0.96f, thickness * 0.68f),
            Texture2D.whiteTexture);
        GUI.matrix = saved;
    }

    private static void DrawShardTick(Vector2 center, float angleDeg, float length, float thickness, bool inkFill, float alpha)
    {
        if (length <= 0.5f || thickness <= 0.5f) return;
        Matrix4x4 saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(angleDeg, center);
        GUI.color = LinkPalette.WithAlpha(LinkPalette.Ink, alpha);
        GUI.DrawTexture(new Rect(center.x - length * 0.5f - 1f, center.y - thickness * 0.5f - 1f, length + 2f, thickness + 2f),
            Texture2D.whiteTexture);
        if (!inkFill)
        {
            GUI.color = LinkPalette.WithAlpha(LinkPalette.Paper, alpha);
            GUI.DrawTexture(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f, length, thickness),
                Texture2D.whiteTexture);
        }
        GUI.matrix = saved;
    }

    private static void DrawLine(Vector2 a, Vector2 b, float width, Color color)
    {
        Vector2 d = b - a;
        float len = d.magnitude;
        if (len < 0.5f) return;
        Matrix4x4 saved = GUI.matrix;
        Vector2 mid = (a + b) * 0.5f;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        GUIUtility.RotateAroundPivot(angle, mid);
        GUI.color = color;
        GUI.DrawTexture(new Rect(mid.x - len * 0.5f, mid.y - width * 0.5f, len, width), Texture2D.whiteTexture);
        GUI.matrix = saved;
    }

    private bool EnsureMaterial()
    {
        if (kakimojiMat) return true;
        if (materialChecked) return false;
        materialChecked = true;
        Shader shader = Resources.Load<Shader>("Kakimoji") ?? Shader.Find("Hidden/Link/Kakimoji");
        if (!shader) return false;
        kakimojiMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    private static float Hash(float n)
    {
        float s = Mathf.Sin(n * 127.1f + 311.7f) * 43758.5453f;
        return s - Mathf.Floor(s);
    }

    internal void Dispose()
    {
        if (kakimojiMat)
        {
            UnityEngine.Object.Destroy(kakimojiMat);
            kakimojiMat = null;
        }
    }
}
