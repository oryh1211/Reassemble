using UnityEngine;

internal static class LinkAim2D
{
    public static bool TryTarget(Camera camera, Vector2 pointer, out Vector2 target)
    {
        target = Vector2.zero;
        if (camera == null || !camera.enabled)
            return false;

        Rect pixels = camera.pixelRect;
        if (pixels.width < 2f || pixels.height < 2f || !pixels.Contains(pointer))
            return false;

        Vector2 viewport = Rect.PointToNormalized(pixels, pointer);
        Ray ray = camera.ViewportPointToRay(viewport);
        if (Mathf.Abs(ray.direction.z) < 0.0001f)
            return false;
        float distance = -ray.origin.z / ray.direction.z;
        if (distance < 0f)
            return false;

        target = ray.GetPoint(distance);
        return true;
    }

    public static Vector2 Direction(LinkPart part, Vector2 origin, Vector2 target,
        float facing, float minAngle, float maxAngle)
    {
        Vector2 delta = target - origin;
        if (delta.sqrMagnitude < 0.000001f)
            delta = new Vector2(facing, part == LinkPart.Head ? 0.25f : 0f);
        if (part != LinkPart.Head)
            return delta.normalized;

        float side = Mathf.Abs(delta.x) < 0.01f ? facing : Mathf.Sign(delta.x);
        float angle = Mathf.Atan2(delta.y, Mathf.Abs(delta.x)) * Mathf.Rad2Deg;
        angle = Mathf.Clamp(angle, minAngle, maxAngle) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle) * side, Mathf.Sin(angle));
    }
}
