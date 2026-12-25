using UnityEngine;

internal sealed class LinkSplitCamera2D
{
    private static readonly Rect Full = new Rect(0f, 0f, 1f, 1f);
    private static readonly int SkyViewportId = Shader.PropertyToID("_LinkSkyViewport");
    private static readonly Vector4 FullViewport = new Vector4(0f, 0f, 1f, 1f);
    private readonly Camera primary;
    private readonly Camera secondary;
    private readonly LinkPrintPass primaryPass, secondaryPass;
    private readonly bool ownsPrimaryPass;
    private bool subscribedPreCull;
    private readonly bool follow;
    private readonly float duration;
    private readonly float viewSize;
    private readonly Rect initialRect;
    private readonly Vector3 initialPosition;
    private readonly Quaternion initialRotation;
    private readonly CameraClearFlags initialClear;
    private readonly Color initialBackground;
    private readonly float initialSize;
    private readonly float initialAspect;
    private readonly bool restoreAutoAspect;
    private readonly bool initialOrthographic;
    private readonly bool initialEnabled;
    private readonly bool ownsPrimary;

    private float progress;
    private LinkForm layout;
    private Vector2 lastSecondary;
    public bool SupportsSplitView => secondary != null;

    public LinkSplitCamera2D(Camera existing, Transform root, bool follow, float duration, float viewSize)
    {
        this.follow = follow;
        this.duration = duration;
        this.viewSize = viewSize;
        primary = existing != null ? existing : Camera.main;
        if (primary == null && follow)
        {
            primary = NewCamera("Link Camera A", root);
            ownsPrimary = true;
        }
        if (primary == null)
            return;

        Camera.onPreCull += OnCameraPreCull;
        subscribedPreCull = true;

        primaryPass = primary.GetComponent<LinkPrintPass>();
        if (!primaryPass)
        {
            primaryPass = primary.gameObject.AddComponent<LinkPrintPass>();
            ownsPrimaryPass = true;
        }
        if (!follow)
            return;

        initialRect = primary.rect;
        initialPosition = primary.transform.position;
        initialRotation = primary.transform.rotation;
        initialClear = primary.clearFlags;
        initialBackground = primary.backgroundColor;
        initialSize = primary.orthographicSize;
        initialAspect = primary.aspect;
        restoreAutoAspect = Mathf.Approximately(initialAspect, (float)Screen.width / Mathf.Max(1, Screen.height));
        initialOrthographic = primary.orthographic;
        initialEnabled = primary.enabled;

        primary.enabled = true;
        primary.orthographic = true;
        primary.transform.rotation = Quaternion.identity;
        if (ownsPrimary)
        {
            primary.clearFlags = CameraClearFlags.SolidColor;
            primary.backgroundColor = new Color32(64, 85, 130, 255);
        }

        secondary = NewCamera("Link Camera B", root);
        secondary.CopyFrom(primary);
        secondary.depth = primary.depth + 1f;
        secondary.enabled = false;
        secondaryPass = secondary.gameObject.AddComponent<LinkPrintPass>();
    }

    internal void TriggerImpact(Vector2 worldPos)
    {
        if (primary != null) LinkPrintPass.TriggerImpact(primary, worldPos);
    }

    internal void ClearImpact() => LinkPrintPass.ClearImpact();

    private static readonly Color[] skies = {
        new Color32(203,234,255,255), new Color32(195,244,227,255),
        new Color32(255,241,192,255), new Color32(255,215,205,255), new Color32(228,216,255,255),
        new Color32(193,239,244,255), new Color32(255,229,185,255), new Color32(213,227,255,255),
        new Color32(255,206,158,255), new Color32(174,238,229,255),
        new Color32(238,215,255,255),new Color32(255,232,149,255),new Color32(176,234,255,255),new Color32(255,194,175,255),
        new Color32(194,255,215,255),new Color32(217,207,255,255),new Color32(255,218,158,255),new Color32(255,192,211,255)
    };
    private Color sky;
    internal Color Sky => sky;
    private float wide;
    private bool fixedPrologueFocus;
    private const float Tilt = 2.6f;
    private const float NarrationDuration = 2.0f;
    private readonly GUIContent narration = new GUIContent(LinkTextCatalog.SplitNarration);
    private bool wasOpening, headView;
    private float openingAge;

    public void ResetLayout()
    {
        progress = wide = openingAge = overviewBlend = 0f;
        splitZoneShiftA = splitZoneShiftB = Vector2.zero;
        splitZoneZoomA = splitZoneZoomB = 0f;
        layout = LinkForm.Whole;
        wasOpening = headView = false;
        if (secondary) secondary.enabled = false;
    }

    public void SetSky(int artTheme, bool prologueFocus, float dt, float approach)
    {
        if (!secondary || !primary) return;
        wide = Mathf.MoveTowards(wide, Mathf.SmoothStep(0, 1, approach), dt * 2);
        fixedPrologueFocus = prologueFocus;
        Color target = artTheme <= 0 ? new Color32(250, 231, 212, 255) : skies[Mathf.Clamp(artTheme - 1, 0, skies.Length - 1)];
        sky = dt == 0 ? target : Color.Lerp(sky, target, 1f - Mathf.Exp(-3f * dt));
        primary.clearFlags = secondary.clearFlags = CameraClearFlags.SolidColor;
        primary.backgroundColor = secondary.backgroundColor = sky;
    }

    public Camera ForOwner(int owner, LinkForm form)
    {
        if (follow && owner == 1 && secondary != null && layout == form && secondary.enabled)
            return secondary;
        // While B's viewport is opening, let it use the shared view until B appears.
        return primary;
    }

    public int? VisibleOwnerAt(LinkForm form, Vector2 pointer)
    {
        if (layout != form || secondary == null || !secondary.enabled || primary == null || !primary.enabled)
            return null;
        return OwnerAtPoint(primary.pixelRect, secondary.pixelRect, pointer);
    }

    internal static int? OwnerAtPoint(Rect first, Rect second, Vector2 pointer)
    {
        if (second.Contains(pointer))
            return 1;
        return first.Contains(pointer) ? 0 : (int?)null;
    }

    private Vector2 lastA,lastB,leadA,leadB;
    private float cameraLift, cameraLead, zoom;
    private Vector2 splitZoneShiftA, splitZoneShiftB;
    private float splitZoneZoomA, splitZoneZoomB, overviewBlend;

#if UNITY_EDITOR
    internal float OverviewBlend => overviewBlend;
    internal Camera PrimaryCamera => primary;
    internal Camera SecondaryCamera => secondary;
#endif

    public void Update(LinkForm form, Vector2 a, Vector2 b, float deltaTime, LinkDemoLevel2D level, bool overviewHeld = false)
    {
        if (!follow || primary == null || secondary == null)
            return;

        headView = false;
        bool wantSplit = form != LinkForm.Whole;
        if (wantSplit && progress <= 0f)
            layout = form;

        bool opening = wantSplit && layout == form;
        openingAge = opening && wasOpening ? openingAge + deltaTime : 0f;
        wasOpening = opening;
        progress = Mathf.MoveTowards(progress, opening ? 1f : 0f, deltaTime / Mathf.Max(0.01f, duration));
        if (opening)
            lastSecondary = b;

        float eased = progress * progress * (3f - 2f * progress);
        CalculateViewports(layout, eased, out Rect first, out Rect second);
        primary.rect = first;
        secondary.enabled = progress > 0.001f &&
            second.width * Screen.width >= 2f && second.height * Screen.height >= 2f;

        overviewBlend = Mathf.Lerp(overviewBlend, overviewHeld ? 1f : 0f,
            deltaTime <= 0f ? 1f : 1f - Mathf.Exp(-7f * deltaTime));
        float extraOverview = overviewBlend * (level && level.Map && level.Map.overviewZoom > .01f
            ? level.Map.overviewZoom : 5.5f);
        Vector2 wholeFocus = a + new Vector2(1.45f, 0.65f);
        wholeFocus = Vector2.Lerp(wholeFocus,new Vector2(a.x+2.7f,2.55f),wide);
        if(level && level.Map)
        {
            float blend=deltaTime<=0 ? 1 : 1-Mathf.Exp(-8*deltaTime);

            level.Map.CameraAt(a,out Vector2 shift,out float extra);
            if(level.HeadRoute && a.x<13) shift.y-=.95f;
            cameraLead=Mathf.Lerp(cameraLead,2.65f+shift.x,blend);
            cameraLift=Mathf.Lerp(cameraLift,a.y+1.6f+shift.y,blend);
            zoom=Mathf.Lerp(zoom,extra,blend);
            wholeFocus = new Vector2(a.x + cameraLead * (1f - overviewBlend * .7f), cameraLift);
            if (opening)
            {
                level.Map.CameraAt(a, out var sA, out float zA, forSplit: true);
                level.Map.CameraAt(b, out var sB, out float zB, forSplit: true);
                splitZoneShiftA = Vector2.Lerp(splitZoneShiftA, sA, blend);
                splitZoneShiftB = Vector2.Lerp(splitZoneShiftB, sB, blend);
                splitZoneZoomA = Mathf.Lerp(splitZoneZoomA, zA, blend);
                splitZoneZoomB = Mathf.Lerp(splitZoneZoomB, zB, blend);
            }
        }
        else zoom=0;
        if (fixedPrologueFocus) wholeFocus = new Vector2(0, 1.55f);
        Vector2 firstFocus = a + Vector2.up * 0.38f;
        Vector2 secondFocus = lastSecondary + Vector2.up * (layout == LinkForm.Waist ? -0.45f : 0.38f);
        if(level && level.Map && level.Map.focusHalves && opening)
        {
            float d=Mathf.Max(.001f,deltaTime);
            if(eased<.035f) { lastA=a;lastB=b;leadA=leadB=Vector2.zero; }
            Vector2 Look(Vector2 dir) => new Vector2(Mathf.Clamp(dir.x*.42f,-1.85f,1.85f),Mathf.Clamp(dir.y*.25f,-.55f,1));
            float blend=1-Mathf.Exp(-6*d);
            leadA=Vector2.Lerp(leadA,Look((a-lastA)/d),blend);
            leadB=Vector2.Lerp(leadB,Look((b-lastB)/d),blend);
            lastA=a;lastB=b;
            firstFocus+=leadA;
            secondFocus+=leadB+Vector2.down*.46f;
        }
        if (eased < .035f)
        {
            splitZoneZoomA = splitZoneZoomB = zoom;
            splitZoneShiftA = splitZoneShiftB = Vector2.zero;
        }
        firstFocus += splitZoneShiftA;
        secondFocus += splitZoneShiftB;
        Place(primary, Vector2.Lerp(wholeFocus, firstFocus, eased),
            Mathf.Lerp(zoom, splitZoneZoomA, eased) + extraOverview);
        if (secondary.enabled)
        {
            secondary.rect = second;
            Place(secondary, Vector2.Lerp(wholeFocus, secondFocus, eased),
                Mathf.Lerp(zoom, splitZoneZoomB, eased) + extraOverview);
        }
    }

    internal void HeadView(Vector2 pos)
    {
        if(!follow || !secondary) return;
        // The previous split direction can still be stored while the cameras merge.
        headView = true;
        secondary.enabled=true;
        secondary.rect=new Rect(.68f,.604f,.305f,.305f);
        Place(secondary,pos+Vector2.right*.6f);
        secondary.orthographicSize=2.2f;
    }

    public static void CalculateViewports(LinkForm layout, float eased, out Rect first, out Rect second)
    {
        float slice = eased * 0.5f;
        if (layout == LinkForm.Waist)
        {
            first = new Rect(0f, slice, 1f, 1f - slice);
            second = new Rect(0f, 0f, 1f, slice);
        }
        else if (layout == LinkForm.Vertical)
        {
            first = new Rect(0f, 0f, 1f - slice, 1f);
            second = new Rect(1f - slice, 0f, slice, 1f);
        }
        else
        {
            first = Full;
            second = new Rect(1f, 0f, 0f, 1f);
        }
    }

    private void Place(Camera camera, Vector2 focus, float extraZoom = 0f)
    {
        camera.transform.position = new Vector3(focus.x, focus.y, -10f);
        Rect pixels = camera.pixelRect;
        camera.aspect = pixels.width / Mathf.Max(1f, pixels.height);
        camera.orthographicSize = Mathf.Max(0.6f, (viewSize + wide*1.15f + extraZoom) * Mathf.Max(0.001f, camera.rect.height));
    }

    public void DrawDivider(LinkUIStyle uiStyle = null)
    {
        if (Event.current.type != EventType.Repaint || secondary == null || !secondary.enabled)
            return;

        Color previousColor = GUI.color;
        Matrix4x4 previousMatrix = GUI.matrix;
        float scale = LinkUIStyle.HudScale;

        try
        {
            LinkStylePlate plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
            Color ink = plate.Ink;
            Color paper = plate.Paper;

            if (headView)
            {
                DrawInsetFrame(secondary.pixelRect, scale, ink, paper);
                return;
            }

            float openReveal = Mathf.Clamp01(progress * 4f);
            float bounce = wasOpening && openingAge < 0.22f
                ? 1f + 0.35f * Mathf.Sin(Mathf.Clamp01(openingAge / 0.22f) * Mathf.PI) * (1f - openingAge / 0.22f)
                : 1f;
            float outer = Mathf.Max(8f, 16f * scale * bounce * openReveal);
            float inner = Mathf.Max(4f, 9f * scale * bounce * openReveal);

            if (layout == LinkForm.Waist)
            {
                float splitY = (1f - primary.rect.yMin) * Screen.height;
                DrawGutterBar(new Vector2(Screen.width * 0.5f, splitY), Screen.width + 16f, outer, inner, 0f, horizontal: true, ink, paper);
                if (uiStyle != null && wasOpening && openingAge < NarrationDuration && progress > 0.25f)
                    DrawNarration(uiStyle, new Vector2(18f * scale, splitY + 14f * scale), scale, ink, paper);
            }
            else
            {
                float splitX = primary.rect.xMax * Screen.width;
                float span = Mathf.Sqrt(Screen.width * Screen.width + Screen.height * Screen.height) + outer * 2f;
                // Mask the straight viewport seam under the slanted ink frame so no sliver bleeds past the gutter.
                DrawVerticalSeamMask(splitX, outer, Tilt, ink);
                DrawGutterBar(new Vector2(splitX, Screen.height * 0.5f), span, outer, inner, Tilt, horizontal: false, ink, paper);
                if (uiStyle != null && wasOpening && openingAge < NarrationDuration && progress > 0.25f)
                {
                    float topY = 20f * scale;
                    float slantAtTop = (Screen.height * 0.5f - topY) * Mathf.Tan(Tilt * Mathf.Deg2Rad);
                    float maxRight = Screen.width - 172f * scale;
                    float boxW = 152f * scale;
                    float leftX = Mathf.Min(splitX + slantAtTop + outer * 0.5f + 12f * scale, maxRight - boxW);
                    DrawNarration(uiStyle, new Vector2(Mathf.Max(splitX + outer * 0.5f + 6f * scale, leftX), topY), scale, ink, paper);
                }
            }
        }
        finally
        {
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }
    }

    private static void DrawVerticalSeamMask(float splitX, float outer, float angle, Color ink)
    {
        float halfH = Screen.height * 0.5f;
        float tan = Mathf.Tan(angle * Mathf.Deg2Rad);
        float pad = outer * 0.35f;
        const int bands = 36;
        float bandH = Screen.height / (float)bands;
        GUI.color = ink;
        for (int i = 0; i < bands; i++)
        {
            float y0 = i * bandH;
            float yMid = y0 + bandH * 0.5f;
            float slantedX = splitX + (halfH - yMid) * tan;
            float minX = Mathf.Min(splitX - pad, slantedX - outer * 0.45f);
            float maxX = Mathf.Max(splitX + pad, slantedX + outer * 0.45f);
            GUI.DrawTexture(new Rect(minX, y0 - 0.5f, maxX - minX, bandH + 1f), Texture2D.whiteTexture);
        }
    }

    private static void DrawGutterBar(Vector2 pivot, float length, float outer, float inner, float angle, bool horizontal, Color ink, Color paper)
    {
        Matrix4x4 saved = GUI.matrix;
        if (Mathf.Abs(angle) > 0.01f)
            GUIUtility.RotateAroundPivot(angle, pivot);

        Rect outerRect = horizontal
            ? new Rect(pivot.x - length * 0.5f, pivot.y - outer * 0.5f, length, outer)
            : new Rect(pivot.x - outer * 0.5f, pivot.y - length * 0.5f, outer, length);
        Rect innerRect = horizontal
            ? new Rect(pivot.x - length * 0.5f, pivot.y - inner * 0.5f, length, inner)
            : new Rect(pivot.x - inner * 0.5f, pivot.y - length * 0.5f, inner, length);

        GUI.color = ink;
        GUI.DrawTexture(outerRect, Texture2D.whiteTexture);
        GUI.color = paper;
        GUI.DrawTexture(innerRect, Texture2D.whiteTexture);
        GUI.matrix = saved;
    }

    private static void DrawInsetFrame(Rect pixelRect, float scale, Color ink, Color paper)
    {
        Rect inset = new Rect(pixelRect.x, Screen.height - pixelRect.yMax, pixelRect.width, pixelRect.height);
        float outer = Mathf.Max(6f, 10f * scale);
        float mid = Mathf.Max(3f, 5f * scale);
        float edge = Mathf.Max(2f, 2.5f * scale);

        DrawBorder(inset, outer, ink);
        DrawBorder(inset, outer - edge, paper);
        DrawBorder(inset, Mathf.Max(1.5f, outer - edge - mid), ink);
    }

    private static void DrawBorder(Rect r, float thickness, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(r.x - thickness, r.y - thickness, r.width + thickness * 2f, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x - thickness, r.yMax, r.width + thickness * 2f, thickness), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.x - thickness, r.y, thickness, r.height), Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(r.xMax, r.y, thickness, r.height), Texture2D.whiteTexture);
    }

    private void DrawNarration(LinkUIStyle uiStyle, Vector2 topLeft, float scale, Color ink, Color paper)
    {
        uiStyle.InitLettering();
        uiStyle.EnsureMenuArt();

        float enter = Mathf.Clamp01(openingAge / 0.12f);
        float pop = enter < 0.7f
            ? Mathf.Lerp(0.78f, 1.07f, enter / 0.7f)
            : Mathf.Lerp(1.07f, 1f, (enter - 0.7f) / 0.3f);
        float fadeOut = openingAge > NarrationDuration - 0.25f
            ? Mathf.Clamp01((NarrationDuration - openingAge) / 0.25f)
            : 1f;
        if (fadeOut <= 0.01f)
            return;

        float w = 152f * scale;
        float h = 38f * scale;
        Rect rect = new Rect(topLeft.x, topLeft.y, w, h);
        Vector2 center = rect.center;

        Matrix4x4 saved = GUI.matrix;
        GUI.matrix = saved
            * Matrix4x4.Translate(new Vector3(center.x, center.y, 0f))
            * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -2.5f))
            * Matrix4x4.Scale(new Vector3(pop, pop, 1f))
            * Matrix4x4.Translate(new Vector3(-center.x, -center.y, 0f));

        float pad = 4f * scale;
        GUI.color = LinkPalette.WithAlpha(ink, fadeOut);
        GUI.DrawTexture(new Rect(rect.x - pad, rect.y - pad, rect.width + pad * 2f, rect.height + pad * 2f), uiStyle.Shard);
        GUI.color = LinkPalette.WithAlpha(paper, fadeOut);
        GUI.DrawTexture(rect, uiStyle.Shard);

        GUIStyle label = uiStyle.Label;
        FontStyle oldStyle = label.fontStyle;
        int oldSize = label.fontSize;
        label.fontStyle = FontStyle.Bold;
        label.fontSize = Mathf.Max(1, Mathf.RoundToInt(19f * scale));
        GUI.color = LinkPalette.WithAlpha(ink, fadeOut);
        GUI.Label(rect, narration, label);
        label.fontStyle = oldStyle;
        label.fontSize = oldSize;

        GUI.matrix = saved;
    }

    private void OnCameraPreCull(Camera cam)
    {
        if (primary == null)
        {
            Shader.SetGlobalVector(SkyViewportId, FullViewport);
            if (subscribedPreCull)
            {
                Camera.onPreCull -= OnCameraPreCull;
                subscribedPreCull = false;
            }
            return;
        }
        if (cam == null)
            return;
        if (cam == primary || (secondary != null && cam == secondary))
        {
            Rect r = cam.rect;
            Shader.SetGlobalVector(SkyViewportId, new Vector4(r.x, r.y, r.width, r.height));
        }
        else
        {
            Shader.SetGlobalVector(SkyViewportId, FullViewport);
        }
    }

    public void Restore()
    {
        if (subscribedPreCull)
        {
            Camera.onPreCull -= OnCameraPreCull;
            subscribedPreCull = false;
        }
        Shader.SetGlobalVector(SkyViewportId, FullViewport);
        LinkPrintPass.ClearImpact();
        if (ownsPrimaryPass && primaryPass != null) Object.Destroy(primaryPass);
        if (secondaryPass != null) Object.Destroy(secondaryPass);
        if (!follow || primary == null || ownsPrimary)
            return;
        primary.rect = initialRect;
        primary.transform.SetPositionAndRotation(initialPosition, initialRotation);
        primary.clearFlags = initialClear;
        primary.backgroundColor = initialBackground;
        primary.orthographicSize = initialSize;
        if (restoreAutoAspect)
            primary.ResetAspect();
        else
            primary.aspect = initialAspect;
        primary.orthographic = initialOrthographic;
        primary.enabled = initialEnabled;
    }

    private static Camera NewCamera(string label, Transform root)
    {
        GameObject camera = new GameObject(label);
        camera.transform.SetParent(root, false);
        return camera.AddComponent<Camera>();
    }
}
