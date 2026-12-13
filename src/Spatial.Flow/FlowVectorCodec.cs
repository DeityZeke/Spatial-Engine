using System.Numerics;

namespace SpatialLab.Flow;

public enum FlowEncoding { Float3, Weighted18, Signed18, Signs6, PackedVelocity }

/// <summary>Direction and scalar speed. The direction bit convention is selected separately.</summary>
public readonly record struct FlowDirectionSpeed(uint DirectionBits, float Speed);

/// <summary>PackedVelocity uses the given positive component limit in domain velocity units.</summary>
public readonly record struct FlowFormat(FlowEncoding Encoding, float VelocityLimit = 0)
{
    internal void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)Encoding, (uint)FlowEncoding.PackedVelocity);
        if (Encoding == FlowEncoding.PackedVelocity ? !float.IsFinite(VelocityLimit) || VelocityLimit <= 0 : VelocityLimit != 0)
            throw new ArgumentOutOfRangeException(nameof(VelocityLimit));
    }
}

/// <summary>Explicit approximate encodings. Sampled records decode deterministically in their selected format.</summary>
public static class FlowVectorCodec
{
    public static FlowDirectionSpeed EncodeDirection(Vector3 velocity, FlowEncoding encoding)
    {
        CheckDirectionFormat(encoding);
        ValidateVector(velocity);
        double x = velocity.X, y = velocity.Y, z = velocity.Z;
        double largest = Math.Max(Math.Abs(x), Math.Max(Math.Abs(y), Math.Abs(z)));
        if (largest == 0) return default;
        double speed = Math.Sqrt(x * x + y * y + z * z);
        if (speed > float.MaxValue) throw new ArgumentOutOfRangeException(nameof(velocity), "Speed must fit Float32.");
        int peak = encoding == FlowEncoding.Signed18 ? 31 : encoding == FlowEncoding.Weighted18 ? 7 : 1;
        int a = Quantize(x, largest, peak), b = Quantize(y, largest, peak), c = Quantize(z, largest, peak);
        uint code = encoding switch
        {
            FlowEncoding.Weighted18 => Weighted(a) | (Weighted(b) << 6) | (Weighted(c) << 12),
            FlowEncoding.Signed18 => ((uint)a & 63) | (((uint)b & 63) << 6) | (((uint)c & 63) << 12),
            _ => Pair(a) | (Pair(b) << 2) | (Pair(c) << 4)
        };
        return new(code, (float)speed);
    }

    /// <summary>Rejects reserved bit patterns. Calm has only the zero code.</summary>
    public static bool TryDecodeDirection(FlowDirectionSpeed packed, FlowEncoding encoding, out Vector3 velocity)
    {
        CheckDirectionFormat(encoding);
        velocity = default;
        uint raw = packed.DirectionBits;
        if (!float.IsFinite(packed.Speed) || packed.Speed < 0) return false;
        if (packed.Speed == 0) return raw == 0;
        if (raw >= (encoding == FlowEncoding.Signs6 ? 1u << 6 : 1u << 18)) return false;
        if (encoding == FlowEncoding.Signed18)
        {
            if ((raw & 63) == 32 || ((raw >> 6) & 63) == 32 || (raw >> 12) == 32) return false;
        }
        else
        {
            const uint lowPairs = 0x15555;
            if ((raw & (raw >> 1) & lowPairs) != 0) return false;
        }
        var (x, y, z) = DecodeAxes(raw, encoding);
        if ((x | y | z) == 0) return false;
        velocity = ScaleToSpeed(x, y, z, packed.Speed);
        return true;
    }

    /// <summary>Three signed ten-bit velocity components, with two reserved high bits.</summary>
    public static uint EncodeVelocity(Vector3 velocity, float componentLimit)
    {
        ValidateLimit(componentLimit);
        ValidateVector(velocity);
        if (Math.Abs(velocity.X) > componentLimit || Math.Abs(velocity.Y) > componentLimit || Math.Abs(velocity.Z) > componentLimit)
            throw new ArgumentOutOfRangeException(nameof(velocity), "Components must fit the declared limit.");
        return ((uint)Quantize(velocity.X, componentLimit, 511) & 1023) |
            (((uint)Quantize(velocity.Y, componentLimit, 511) & 1023) << 10) |
            (((uint)Quantize(velocity.Z, componentLimit, 511) & 1023) << 20);
    }

    public static bool TryDecodeVelocity(uint packed, float componentLimit, out Vector3 velocity)
    {
        ValidateLimit(componentLimit);
        velocity = default;
        if (packed >= (1u << 30) || (packed & 1023) == 512 || ((packed >> 10) & 1023) == 512 || (packed >> 20) == 512)
            return false;
        velocity = DecodeVelocity(packed, componentLimit / 511d);
        return true;
    }

    internal static Vector3 DecodeDirection(FlowDirectionSpeed packed, FlowEncoding encoding)
    {
        if (packed.Speed == 0) return default;
        var (x, y, z) = DecodeAxes(packed.DirectionBits, encoding);
        return ScaleToSpeed(x, y, z, packed.Speed);
    }

    internal static Vector3 DecodeVelocity(uint packed, double scale) => new((float)(Signed10(packed) * scale),
        (float)(Signed10(packed >> 10) * scale), (float)(Signed10(packed >> 20) * scale));

    internal static void ValidateVector(Vector3 value)
    {
        if (!(float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z)))
            throw new ArgumentOutOfRangeException(nameof(value), "Components must be finite.");
    }

    private static Vector3 ScaleToSpeed(int x, int y, int z, float speed)
    {
        double scale = speed / Math.Sqrt(x * x + y * y + z * z);
        return new((float)(x * scale), (float)(y * scale), (float)(z * scale));
    }

    private static (int X, int Y, int Z) DecodeAxes(uint packed, FlowEncoding encoding) => encoding switch
    {
        FlowEncoding.Weighted18 => (DecodeWeighted(packed), DecodeWeighted(packed >> 6), DecodeWeighted(packed >> 12)),
        FlowEncoding.Signed18 => (Signed6(packed), Signed6(packed >> 6), Signed6(packed >> 12)),
        _ => (DecodePair(packed), DecodePair(packed >> 2), DecodePair(packed >> 4))
    };

    private static int Quantize(double component, double largest, int peak) =>
        (int)Math.Round(component / largest * peak, MidpointRounding.AwayFromZero);

    private static uint Weighted(int value)
    {
        uint magnitude = (uint)Math.Abs(value);
        uint sign = Pair(value);
        return sign * (((magnitude & 4) >> 2) | ((magnitude & 2) << 1) | ((magnitude & 1) << 4));
    }

    private static uint Pair(int value) => value > 0 ? 1u : value < 0 ? 2u : 0u;
    private static int DecodeWeighted(uint value) => 4 * DecodePair(value) + 2 * DecodePair(value >> 2) + DecodePair(value >> 4);
    private static int DecodePair(uint value) => (int)(value & 1) - (int)((value >> 1) & 1);
    private static int Signed6(uint value) => ((int)(value & 63) ^ 32) - 32;
    private static int Signed10(uint value) => ((int)(value & 1023) ^ 512) - 512;

    private static void CheckDirectionFormat(FlowEncoding encoding)
    {
        if (encoding is not (FlowEncoding.Weighted18 or FlowEncoding.Signed18 or FlowEncoding.Signs6))
            throw new ArgumentOutOfRangeException(nameof(encoding));
    }

    private static void ValidateLimit(float componentLimit)
    {
        if (!float.IsFinite(componentLimit) || componentLimit <= 0) throw new ArgumentOutOfRangeException(nameof(componentLimit));
    }
}
