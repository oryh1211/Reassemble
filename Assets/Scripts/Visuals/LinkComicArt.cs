using UnityEngine;
using System.Collections.Generic;

// Visuals only. Owns the centralized stage material palette, skyline backdrop, and cut-paper sprite contours.
internal sealed class LinkComicArt
{
    private readonly List<Contour> contours = new List<Contour>();
    private readonly Transform level;
    private bool lateIcon;
    private static readonly Color Ink = new Color32(15, 15, 21, 255);
    private static readonly Color Cream = new Color32(255, 250, 232, 255);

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
            if (obj) contours.Add(new Contour(obj.GetComponent<SpriteRenderer>(), name == "Tether Switch" ? .062f : .035f, true));
        }
    }

    internal void Sync(int artTheme, Color color)
    {
        if (!Materials.Supported) return;
        Materials.Sync(artTheme, color);
        if (!lateIcon)
        {
            var icon = level.Find("Tutorial mechanism");
            if (icon)
            {
                contours.Add(new Contour(icon.GetComponent<SpriteRenderer>(), .065f, true));
                lateIcon = true;
            }
        }
        foreach (var c in contours) c.Sync();
    }

    internal void Dispose() => Materials.Dispose();

    // Reuse the actual atlas frame to make a cut-paper edge without importing duplicate art.
    // Note: an outline shader would bleed across tightly packed 112x112 atlas cells, so cached 9-sprite contours are kept.
    private sealed class Contour
    {
        private readonly SpriteRenderer source;
        private readonly SpriteRenderer[] edges = new SpriteRenderer[9];
        private readonly float size;
        private Sprite frame;
        private bool flip, visible;
        private Vector3 scale;
        private Quaternion rotation;
        private readonly bool dark;

        internal Contour(SpriteRenderer sr, float width, bool darkEdge)
        {
            source = sr;
            size = width;
            dark = darkEdge;
            for (int i = 0; i < edges.Length; i++)
            {
                var r = new GameObject("Print edge").AddComponent<SpriteRenderer>();
                r.transform.SetParent(sr.transform, false);
                r.sortingOrder = dark ? -4 : 1;
                r.color = dark ? Ink : Cream;
                if (i == 8)
                {
                    r.sortingOrder = dark ? -5 : 0;
                    r.color = dark ? Cream : Ink;
                }
                edges[i] = r;
            }
        }

        internal void Sync()
        {
            if (!source || !source.gameObject.activeInHierarchy) return;
            var tr = source.transform;
            if (frame == source.sprite && flip == source.flipX && visible == source.enabled &&
                scale == tr.lossyScale && rotation == tr.rotation) return;
            frame = source.sprite;
            flip = source.flipX;
            visible = source.enabled;
            scale = tr.lossyScale;
            rotation = tr.rotation;
            for (int i = 0; i < edges.Length; i++)
            {
                var r = edges[i];
                r.enabled = source.enabled;
                if (!source.enabled) continue;
                if (r.sprite != source.sprite) r.sprite = source.sprite;
                r.flipX = source.flipX;
                float a = i * Mathf.PI * .25f;
                Vector3 offset = i == 8 ? new Vector3(1.6f, -1.6f) : new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                r.transform.localPosition = source.transform.InverseTransformVector(offset * size);
            }
        }
    }
}
