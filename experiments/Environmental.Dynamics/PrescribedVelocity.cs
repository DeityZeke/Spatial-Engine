using System.Numerics;

namespace Dynamics.Motion;

/// <summary>Immutable prescribed world velocity. Construct with Constant or Procedural.</summary>
public readonly struct PrescribedVelocity
{
    private readonly Velocity? field;
    private PrescribedVelocity(Velocity field) => this.field = field;

    public static PrescribedVelocity Constant(Vector3 metresPerSecond) =>
        new(Velocity.Constant(metresPerSecond));

    /// <summary>World vectors in m/s, frequencies in cycles/m and cycles/s.</summary>
    public static PrescribedVelocity Procedural(Vector3 mean, Vector3 amplitude,
        double spatialFrequency, double temporalFrequency, int seed) =>
        new(Velocity.Procedural(new(mean, amplitude, spatialFrequency, temporalFrequency, seed)));

    /// <summary>World metres and seconds to world m/s. Does not advance state.</summary>
    public Vector3 Sample(double x, double y, double z, double seconds) =>
        (field ?? throw new InvalidOperationException("Initialize the prescribed field before sampling."))
            .Sample(new(x, y, z), seconds);
}

/// <summary>Coincident origins, +X east, +Y up and -Z north. Pure permutations and sign changes.</summary>
public static class Axes
{
    public static (double X, double Y, double Z) WorldPosition(double east, double north, double up)
    {
        var p = WindAxes.WorldPosition(east, north, up);
        return (p.X, p.Y, p.Z);
    }

    public static (double East, double North, double Up) DomainPosition(double x, double y, double z) =>
        WindAxes.DomainPosition(new(x, y, z));

    public static Vector3 WorldVelocity(float east, float north, float up) =>
        WindAxes.WorldVelocity(east, north, up);

    public static (float East, float North, float Up) DomainVelocity(Vector3 world) =>
        WindAxes.DomainVelocity(world);
}
