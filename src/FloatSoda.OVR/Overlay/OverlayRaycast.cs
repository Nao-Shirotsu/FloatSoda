using System.Numerics;

namespace FloatSoda.OVR.Overlay;

/// <summary>Describes where a ray hit the front face of an overlay.</summary>
/// <param name="Position">The hit position from the top-left corner, where each axis ranges from 0 to 1.</param>
/// <param name="Distance">The distance from the ray origin to the hit point, in meters.</param>
public readonly record struct OverlayRaycastHit(Vector2 Position, float Distance);

/// <summary>Computes ray hits on a flat overlay without calling OpenVR.</summary>
/// <remarks>
/// The position is derived from the overlay pose, so it does not depend on the vertical direction of
/// texture coordinates reported by OpenVR. Curved overlays are treated as flat.
/// </remarks>
public static class OverlayRaycast
{
    /// <summary>Intersects a ray with the front face (+Z side) of an overlay.</summary>
    /// <param name="origin">The ray origin in tracking space.</param>
    /// <param name="direction">The ray direction in tracking space. It does not have to be normalized.</param>
    /// <param name="overlayToWorld">The overlay pose in tracking space. It must not contain scale.</param>
    /// <param name="width">The overlay width in meters.</param>
    /// <param name="height">The overlay height in meters.</param>
    /// <returns>The hit, or <see langword="null"/> when the ray misses or comes from behind.</returns>
    public static OverlayRaycastHit? Intersect(
        Vector3 origin,
        Vector3 direction,
        Matrix4x4 overlayToWorld,
        float width,
        float height
    )
    {
        if (
            !(width > 0)
            || !(height > 0)
            || direction.LengthSquared() == 0
            || !Matrix4x4.Invert(overlayToWorld, out var worldToOverlay)
        )
            return null;

        var localOrigin = Vector3.Transform(origin, worldToOverlay);
        var localDirection = Vector3.TransformNormal(
            Vector3.Normalize(direction),
            worldToOverlay
        );

        // 表面(+Z側)から裏へ向かうレイだけを当たりとする。
        if (localOrigin.Z < 0 || localDirection.Z >= -1e-6f)
            return null;

        var distance = -localOrigin.Z / localDirection.Z;
        var point = localOrigin + localDirection * distance;
        var position = new Vector2(point.X / width + 0.5f, 0.5f - point.Y / height);

        return position is { X: >= 0 and <= 1, Y: >= 0 and <= 1 }
            ? new OverlayRaycastHit(position, distance)
            : null;
    }
}
