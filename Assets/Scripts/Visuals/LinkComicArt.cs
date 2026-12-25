using UnityEngine;
using System.Collections.Generic;

// Visuals only. Owns the centralized stage material palette, skyline backdrop, and cut-paper sprite contours.
internal sealed class LinkComicArt
{
    private readonly List<Contour> contours = new List<Contour>();
    private readonly Transform level;
    private readonly Contour tutorialContour;
    private bool lateIcon;
    private static readonly Color Ink = LinkPalette.Ink;
    private static readonly Color Cream = LinkPalette.Paper;

    internal LinkStageMaterials Materials { get; } = new LinkStageMaterials();

    internal LinkComicArt(Transform root, Transform stage)
    {
        level = stage;
        if (!Materials.Supported) return;

        SpriteRenderer Paint(string name, Material mat)
        {
            var obj = stage.Find(name);
            if (!obj) return null;
            var r = obj.GetComponent<SpriteRenderer>();
            if (r) r.sharedMaterial = mat;
            return r;
        }

        var floor = Paint("Black Floor - Entry", Materials.Floor);
        Paint("Black Floor - Exit", Materials.Floor);
        Paint("Black Low Passage", Materials.Floor);
        Paint("Black Gate", Materials.Gate);
        Paint("Gap - Reset Zone", Materials.Hazard);

        var panel = new GameObject("Printed skyline").AddComponent<SpriteRenderer>();
        panel.transform.SetParent(root, false);
        if (floor) panel.sprite = floor.sprite;
        panel.transform.localScale = new Vector3(300, 140, 1);
        panel.sharedMaterial = Materials.Sky;
        panel.sortingOrder = -100;

        foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.name.StartsWith("Sprite atlas body") || r.name == "HEAD" ||
                r.name.EndsWith(" ARM") || r.name.EndsWith(" LEG"))
                contours.Add(new Contour(r, .047f, false));
        }

        foreach (string name in new[]
        {
            "Tether Switch", "Pad WASD", "Pad arrows", "Takeoff",
            "Exit Marker Left", "Exit Marker Right", "Exit Marker Top"
        })
        {
            var obj = stage.Find(name);
            if (!obj) continue;
            var face = obj.GetComponent<SpriteRenderer>();
            if (Materials.Mechanism && face && (name is "Tether Switch" or "Pad WASD" or "Pad arrows" or "Takeoff"))
                face.sharedMaterial = Materials.Mechanism;
            contours.Add(new Contour(face, name == "Tether Switch" ? .062f : .035f, true));
        }

        // The tutorial marker is created later. Reserve its edges before the first Sync.
        tutorialContour = new Contour(stage, .065f, true);
        contours.Add(tutorialContour);
    }

    internal void Sync(int artTheme, Color color, LinkStylePlate plate = null)
    {
        plate ??= LinkStylePlate.ForTheme(artTheme);
        LinkStylePlate.SetCurrent(plate);
        if (!Materials.Supported) return;
        Materials.Sync(artTheme, color, plate);
        if (!lateIcon)
        {
            var icon = level.Find("Tutorial mechanism");
            if (icon)
            {
                var face = icon.GetComponent<SpriteRenderer>();
                if (Materials.Mechanism && face) face.sharedMaterial = Materials.Mechanism;
                tutorialContour.Attach(face);
                lateIcon = true;
            }
        }
        foreach (var c in contours) c.Sync(plate);
    }

    internal void SetTension(float tension, LinkPrintQuality quality = LinkPrintQuality.Full)
    {
        if (Materials.Supported)
            Materials.SetTension(tension, quality);
    }

    internal void Dispose()
    {
        LinkPrintPass.SetTension(0f);
        LinkPrintPass.ClearTear();
        LinkStylePlate.SetCurrent(LinkStylePlate.Print);
        Materials.Dispose();
    }

    internal static float InkNoise(int seed, int tick, int sample)
    {
        unchecked
        {
            uint h = (uint)seed ^ (uint)tick * 0x9e3779b9u ^ (uint)sample * 0x85ebca6bu;
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;
            return (h & 0xffffffu) * (2f / 16777215f) - 1f;
        }
    }

    // Reuse the actual atlas frame to make a cut-paper edge without importing duplicate art.
    // Note: an outline shader would bleed across tightly packed 112x112 atlas cells, so cached 9-sprite contours are kept.
    private sealed class Contour
    {
        private SpriteRenderer source;
        private readonly SpriteRenderer[] edges = new SpriteRenderer[9];
        private readonly float size;
        private Sprite frame;
        private bool flip, visible;
        private Vector3 scale;
        private Quaternion rotation;
        private readonly bool dark;
        private readonly int seed;
        private int boilTick = -1;
        private LinkStylePlate lastPlate;

        internal Contour(SpriteRenderer sr, float width, bool darkEdge)
            : this(sr.transform, width, darkEdge)
        {
            source = sr;
        }

        internal Contour(Transform parent, float width, bool darkEdge)
        {
            size = width;
            dark = darkEdge;
            for (int i = 0; i < edges.Length; i++)
            {
                var r = new GameObject("Print edge").AddComponent<SpriteRenderer>();
                r.transform.SetParent(parent, false);
                r.enabled = false;
                r.sortingOrder = dark ? -4 : 1;
                r.color = dark ? Ink : Cream;
                if (i == 8)
                {
                    r.sortingOrder = dark ? -5 : 0;
                    r.color = dark ? Cream : Ink;
                }
                edges[i] = r;
            }
            seed = edges[0].GetInstanceID();
        }

        internal void Attach(SpriteRenderer sr)
        {
            source = sr;
            foreach (var edge in edges) edge.transform.SetParent(sr.transform, false);
        }

        internal void Sync(LinkStylePlate plate)
        {
            if (!source || !source.gameObject.activeInHierarchy) return;
            plate ??= LinkStylePlate.Print;
            var tr = source.transform;
            int tick = plate.LineBoilHz > 0.01f ? Mathf.FloorToInt(Time.time * plate.LineBoilHz) : 0;
            if (frame == source.sprite && flip == source.flipX && visible == source.enabled &&
                scale == tr.lossyScale && rotation == tr.rotation && tick == boilTick && lastPlate == plate) return;
            boilTick = tick;
            lastPlate = plate;
            frame = source.sprite;
            flip = source.flipX;
            visible = source.enabled;
            scale = tr.lossyScale;
            rotation = tr.rotation;
            float jitterMul = plate.JitterScale;
            float widthMul = plate.ContourWidthScale;
            Color edgeColor = dark ? plate.Ink : plate.Paper;
            Color dropColor = dark ? plate.Paper : plate.Ink;
            for (int i = 0; i < edges.Length; i++)
            {
                var r = edges[i];
                r.enabled = source.enabled;
                if (!source.enabled) continue;
                if (r.sprite != source.sprite) r.sprite = source.sprite;
                r.flipX = source.flipX;
                r.color = i == 8 ? dropColor : edgeColor;
                float x = jitterMul > 0f ? InkNoise(seed, tick, i * 2) * jitterMul : 0f;
                float y = jitterMul > 0f ? InkNoise(seed, tick, i * 2 + 1) * jitterMul : 0f;
                Vector3 offset;
                if (i == 8)
                {
                    float jitter = dark ? 0.06f : 0.14f;
                    offset = new Vector3(1.6f + x * jitter, -1.6f + y * jitter, 0f) * (size * widthMul);
                }
                else
                {
                    float a = i * Mathf.PI * 0.25f + x * (dark ? 0.04f : 0.08f);
                    Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    float shadowBias = Mathf.Clamp01(dir.x * 0.55f - dir.y * 0.85f);
                    float weight = Mathf.Lerp(0.88f, 1.28f, shadowBias);
                    float boil = 1f + y * (dark ? 0.08f : 0.15f);
                    offset = dir * (size * widthMul * weight * boil);
                }
                r.transform.localPosition = tr.InverseTransformVector(offset);
            }
        }
    }
}
