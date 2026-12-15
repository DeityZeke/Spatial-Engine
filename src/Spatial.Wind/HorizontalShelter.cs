using System.Numerics;

namespace SpatialLab;

// Shared source keeps both providers independently usable with Spatial.Core alone.
internal static class HorizontalShelter
{
    internal static bool TryUpstream(Vector3 velocity, double minimumSpeed, out DomainPoint upstream)
    {
        upstream = default;
        double x = velocity.X, z = velocity.Z;
        // Normalize a direction ratio so exact positive rescalings of the float components share one key.
        double scale = Math.Max(Math.Abs(x), Math.Abs(z));
        if (scale == 0) return false;
        x /= scale;
        z /= scale;
        double length = Math.Sqrt(x * x + z * z);
        if (scale * length <= minimumSpeed) return false;
        upstream = new(x == 0 ? 0 : -x / length, 0, z == 0 ? 0 : -z / length);
        return true;
    }

    internal static Vector3 Attenuate(Vector3 velocity, float multiplier) =>
        new(velocity.X * multiplier, velocity.Y, velocity.Z * multiplier);
}
