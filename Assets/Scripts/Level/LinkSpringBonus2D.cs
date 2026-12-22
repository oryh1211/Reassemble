using UnityEngine;

// Owned by a single level. Body-to-body tension remains in LinkBody2D.
internal sealed class LinkSpringBonus2D
{
    internal bool Active { get; private set; }
    internal bool Used { get; private set; }
    internal float Progress { get; private set; }
    internal bool Ready => Active && Progress >= 1f;

    internal void Reset()
    {
        Active = Used = false;
        Progress = 0f;
    }

    // Only called after the existing switch accepts its projectile.
    internal void Activate(bool allowReuse = false)
    {
        if (Active || (Used && !allowReuse)) return;
        Active = true;
        Progress = 0f;
    }

    internal void Sample(float extension, float threshold)
    {
        if (!Active || Ready) return;
        Progress = Mathf.Clamp01(extension / Mathf.Max(0.01f,threshold));
    }

    internal float Speed(float normal, float bonus, bool eligible)
        => Ready && eligible ? normal + bonus : normal;

    internal void Consume()
    {
        if (!Ready) return;
        Active = false;
        Progress = 0f;
        Used = true;
    }
}
