using UnityEngine;

internal sealed class LinkPortalVisuals : System.IDisposable
{
    private static readonly int Open = Shader.PropertyToID("_Open");
    private static readonly int Ready = Shader.PropertyToID("_Ready");
    private static readonly int Burst = Shader.PropertyToID("_Burst");
    private readonly Sprite quad;
    private readonly Texture2D promptCut;
    private readonly SpriteRenderer spawnPortal, exitPortal;
    private readonly Material spawnMat, exitMat;
    private float spawnAge = .9f, readiness, warpBurst;
    private LinkStylePlate outer;
    private readonly GUIContent key = new GUIContent("F");
    private readonly GUIContent next = new GUIContent("撕开下一界");
    private readonly GUIContent cyberNext = new GUIContent("ENTER // NEXT");
    private readonly GUIStyle lettering = new GUIStyle { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
    private readonly GUIStyleState normal;

    internal LinkPortalVisuals(Transform root)
    {
        normal = lettering.normal;
        promptCut = MakePromptCut();
        var white = Texture2D.whiteTexture;
        quad = Sprite.Create(white, new Rect(0, 0, white.width, white.height),
            Vector2.one * .5f, white.width, 0, SpriteMeshType.FullRect);
        var shader = Resources.Load<Shader>("TornPortal");
        if (!shader || !shader.isSupported) return;
        spawnMat = new Material(shader);
        exitMat = new Material(shader);
        spawnPortal = Create("Spawn Portal", 2.45f, spawnMat);
        exitPortal = Create("Exit Portal", 2.75f, exitMat);

        SpriteRenderer Create(string name, float size, Material mat)
        {
            var face = new GameObject(name).AddComponent<SpriteRenderer>();
            face.transform.SetParent(root, false);
            face.transform.localScale = new Vector3(size, size, 1);
            face.sprite = quad;
            face.sharedMaterial = mat;
            face.sortingOrder = -2;
            face.enabled = false;
            return face;
        }
    }

    private static Texture2D MakePromptCut()
    {
        const int w = 224, h = 48;
        var mask = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[w*h];
        for (int y = 0; y < h; y++)
        {
            int left = Mathf.Abs(y % 12 - 6) * 2 + (h-y)/8;
            int right = Mathf.Abs((y+3) % 12 - 6) * 2 + y/8;
            for (int x = left; x < w-right; x++)
                pixels[y*w+x] = new Color32(255, 255, 255, 255);
        }
        mask.SetPixels32(pixels);
        mask.Apply(false, true);
        return mask;
    }

    private static void Palette(Material mat, LinkStylePlate page, LinkStylePlate window, float seed)
    {
        mat.SetFloat("_Seed", seed);
        mat.SetFloat("_Style", page.ShaderStyleId);
        mat.SetFloat("_NextStyle", window.ShaderStyleId);
        mat.SetVector("_Ink", page.Ink);
        mat.SetVector("_Paper", page.Paper);
        mat.SetVector("_Accent", page.Accent);
        mat.SetVector("_NextInk", window.Ink);
        mat.SetVector("_NextPaper", window.Paper);
        mat.SetVector("_NextAccent", window.Accent);
        mat.SetVector("_NextAccent2", window.Accent2);
    }

    internal void TriggerSpawn(Vector2 feetPos, LinkStylePlate prevPlate, LinkStylePlate curPlate)
    {
        spawnAge = readiness = warpBurst = 0f;
        outer = null;
        if (!spawnPortal || !spawnMat) return;
        spawnPortal.transform.position = feetPos + Vector2.up * .95f;
        spawnPortal.enabled = true;
        Palette(spawnMat, curPlate, prevPlate, 1f);
        spawnMat.SetFloat(Ready, 1f);
        spawnMat.SetFloat(Open, 0f);
        spawnMat.SetFloat(Burst, 0f);
    }

    internal void TriggerExitWarp()
    {
        readiness = warpBurst = 1f;
        LinkPrintPass.TriggerTear();
    }

    internal void UpdateAndRender(LinkDemoLevel2D level, LinkBody2D body, Transform artwork, int joined, float dt)
    {
        if (!spawnPortal || !exitPortal) return;
        if (!level || level.IsPrologue)
        {
            spawnPortal.enabled = exitPortal.enabled = false;
            return;
        }

        bool whole = !body.IsSplit && joined == 5;
        if (spawnPortal.enabled)
        {
            spawnAge = Mathf.Min(.9f, spawnAge + dt);
            float x = Mathf.Clamp01(spawnAge / .2f) - 1f;
            float open = 1f + x * x * (2.45f * x + 1.45f);
            if (spawnAge > .55f) open = Mathf.SmoothStep(1, 0, (spawnAge - .55f) / .35f);
            spawnMat.SetFloat(Open, open);
            spawnMat.SetFloat(Burst, .32f * Mathf.Clamp01(1f - spawnAge / .21f));
            spawnPortal.enabled = spawnAge < .9f;

            if (whole && spawnAge < .35f)
            {
                float phase = spawnAge / .35f;
                float hop = Mathf.Sin(Mathf.PI * phase);
                float scale = 1f - .32f * Mathf.Pow(1f - phase, 3f) + .066f * hop;
                Vector3 feet = body.Body(0).transform.position - Vector3.up * LinkBody2D.LegHeight;
                artwork.localScale = new Vector3(scale, scale, 1);
                artwork.position = feet * (1f - scale) + Vector3.up * (.15f * hop);
            }
        }

        // Catalog lookups for campaign stages construct specs. Cache until the next reset.
        if (outer != level.StylePlate)
        {
            outer = level.StylePlate;
            Palette(exitMat, outer, level.NextStylePlate, 4f);
        }
        exitPortal.enabled = !level.UsesPrefabMap || (level.Map && level.Map.exit);
        exitPortal.transform.position = level.ExitWorldPos;
        readiness = Mathf.MoveTowards(readiness, level.Complete || (whole && level.ExitReadyForPortal) ? 1f : 0f, dt * 6f);
        exitMat.SetFloat(Open, Mathf.Lerp(.48f, 1f, readiness));
        exitMat.SetFloat(Ready, readiness);
        exitMat.SetFloat(Burst, warpBurst);
        warpBurst = Mathf.MoveTowards(warpBurst, level.Complete ? .34f : 0f, dt * 1.45f);
    }

    internal void DrawPrompt(LinkUIStyle ui, LinkSplitCamera2D rig, LinkBody2D body, LinkDemoLevel2D level)
    {
        if (Event.current.type != EventType.Repaint || !exitPortal || !exitPortal.enabled || !level || level.IsPrologue ||
            level.Complete || !level.AtExitReady || body.IsSplit) return;
        Camera camera = rig.ForOwner(0, body.Form);
        if (!camera) return;
        Vector3 screen = camera.WorldToScreenPoint(exitPortal.transform.position + Vector3.up * 1.48f);
        if (screen.z <= 0) return;
        ui.InitLettering();
        var plate = LinkStylePlate.Current ?? LinkStylePlate.Print;
        bool cyber = plate.Kind == LinkStyleKind.Cyber;
        float t = cyber ? Time.unscaledTime : Mathf.Floor(Time.unscaledTime * 12) / 12;
        float s = LinkUIStyle.HudScale;
        float width = (cyber ? 232 : 188) * s;
        float minX = 22f * s;
        float maxX = Screen.width - width - 26f * s;
        float x = minX <= maxX ? Mathf.Clamp(screen.x - width / 2, minX, maxX) : (Screen.width - width) * 0.5f;
        float y = Mathf.Max(6*s, Screen.height - screen.y - (44 + 3*Mathf.Sin(t*4))*s);
        Color saved = GUI.color;
        GUI.color = plate.Accent;
        GUI.DrawTexture(new Rect(x-14*s, y+4*s, width+36*s, 44*s), promptCut);
        GUI.color = plate.Ink;
        GUI.DrawTexture(new Rect(x-18*s, y, width+36*s, 44*s), promptCut);
        GUI.color = plate.Paper;
        GUI.DrawTexture(new Rect(x-10*s, y+3*s, width+20*s, 38*s), promptCut);
        var cap = new Rect(x+6*s, y+6*s, 32*s, 32*s);
        GUI.color = plate.Ink;
        GUI.DrawTexture(cap, Texture2D.whiteTexture);
        GUI.color = Color.white;
        lettering.font = ui.TitleFont(plate.Kind);
        lettering.fontSize = Mathf.Max(1, Mathf.RoundToInt(24*s));
        normal.textColor = plate.Paper;
        lettering.Draw(cap, key, false, false, false, false);
        normal.textColor = plate.Ink;
        lettering.fontSize = Mathf.Max(1, Mathf.RoundToInt((cyber ? 20 : 23)*s));
        lettering.Draw(new Rect(x+39*s, y, width-43*s, 44*s), cyber ? cyberNext : next, false, false, false, false);
        GUI.color = saved;
    }

    public void Dispose()
    {
        if (spawnPortal) Object.Destroy(spawnPortal.gameObject);
        if (exitPortal) Object.Destroy(exitPortal.gameObject);
        if (spawnMat) Object.Destroy(spawnMat);
        if (exitMat) Object.Destroy(exitMat);
        if (quad) Object.Destroy(quad);
        if (promptCut) Object.Destroy(promptCut);
    }
}
