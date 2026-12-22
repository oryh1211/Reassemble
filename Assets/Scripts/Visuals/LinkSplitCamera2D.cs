using UnityEngine;

internal sealed class LinkSplitCamera2D
{
    private static readonly Rect Full = new Rect(0f, 0f, 1f, 1f);
    private readonly Camera primary;
    private readonly Camera secondary;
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
        if (primary == null || !follow)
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
    }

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
    public void ResetLayout() { progress = wide = 0; layout = LinkForm.Whole; }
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
    public void Update(LinkForm form, Vector2 a, Vector2 b, float deltaTime, LinkDemoLevel2D level)
    {
        if (!follow || primary == null || secondary == null)
            return;

        bool wantSplit = form != LinkForm.Whole;
        if (wantSplit && progress <= 0f)
            layout = form;

        bool opening = wantSplit && layout == form;
        progress = Mathf.MoveTowards(progress, opening ? 1f : 0f, deltaTime / Mathf.Max(0.01f, duration));
        if (opening)
            lastSecondary = b;

        float eased = progress * progress * (3f - 2f * progress);
        CalculateViewports(layout, eased, out Rect first, out Rect second);
        primary.rect = first;
        secondary.enabled = progress > 0.001f &&
            second.width * Screen.width >= 2f && second.height * Screen.height >= 2f;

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
            wholeFocus=new Vector2(a.x+cameraLead,cameraLift);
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
        Place(primary, Vector2.Lerp(wholeFocus, firstFocus, eased));
        if (secondary.enabled)
        {
            secondary.rect = second;
            Place(secondary, Vector2.Lerp(wholeFocus, secondFocus, eased));
        }
    }

    internal void HeadView(Vector2 pos)
    {
        if(!follow || !secondary) return;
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

    private void Place(Camera camera, Vector2 focus)
    {
        camera.transform.position = new Vector3(focus.x, focus.y, -10f);
        Rect pixels = camera.pixelRect;
        camera.aspect = pixels.width / Mathf.Max(1f, pixels.height);
        camera.orthographicSize = Mathf.Max(0.6f, (viewSize + wide*1.15f + zoom) * Mathf.Max(0.001f, camera.rect.height));
    }

    public void DrawDivider()
    {
        if (secondary == null || !secondary.enabled)
            return;
        Rect edge = layout == LinkForm.Waist
            ? new Rect(0f, (1f - primary.rect.yMin) * Screen.height - 3f, Screen.width, 6f)
            : new Rect(primary.rect.xMax * Screen.width - 3f, 0f, 6f, Screen.height);
        Color previous = GUI.color;
        GUI.color = new Color(0.13f, 0.18f, 0.20f);
        GUI.DrawTexture(edge, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public void Restore()
    {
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
