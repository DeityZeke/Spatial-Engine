global using System.Numerics;
global using Spatial.Objects;
global using Spatial.Volumes;
global using Spatial.Observations;
global using static Check;
using SpatialLab;
using SpatialLab.Flow;

internal static class Measures
{
    public static readonly Quantity<Vector3> Wind = new(new(1), "Velocity", "m/s");
    public static readonly Quantity<double> Heat = new(new(2), "Local temperature", "K");
    public static readonly Quantity<double> Depth = new(new(3), "Depth", "m");
    public static readonly Quantity<Material> Surface = new(new(4), "Material", "category");
}

internal sealed record Constant<T>(T Value) : IField<T> where T : unmanaged
{
    public Reading<T> Read(Point p) => new(Value);
}

// Endpoints at floor and ceiling, clamped outside. A mean alone does not resolve exposure.
internal sealed record Layers(double FloorK, double CeilingK) : IField<double>
{
    public Reading<double> Read(Point p) => new(FloorK + (CeilingK - FloorK) * Math.Clamp(p.Y / 4000d, 0, 1));
}

internal enum Material : byte { Air, Wood, Stone }

internal sealed record Flue(bool Verified, Material Wall) : IField<Material>
{
    public Reading<Material> Read(Point p) => !Verified ? Reading<Material>.Absent(Status.Unverified) :
        new(p.X >= -6280 && p.X < -5720 && p.Z >= -11280 && p.Z < -10720 ? Material.Air : Wall);

    // Conservative cell occupancy requires the entire cell to fit the bore.
    public bool Clear(Point p, int mm)
    {
        long x = (long)Math.Floor(p.X / (double)mm) * mm, z = (long)Math.Floor(p.Z / (double)mm) * mm;
        return Verified && x >= -6280 && x + mm <= -5720 && z >= -11280 && z + mm <= -10720;
    }
}

// Two by two metres within a larger registration. Bottom is at world y = 0.
internal sealed record Tank : IField<double>
{
    public double Litres { get; }
    public double SurfaceM => Litres / 4000;
    public Tank(double litres) => Litres = double.IsFinite(litres) && litres is >= 0 and <= 8000
        ? litres : throw new ArgumentOutOfRangeException(nameof(litres));
    public Reading<double> Read(Point p) => p.In(Workshop.Basin) ? new(SurfaceM) : Reading<double>.Absent(Status.Outside);
    public Reading<bool> Submerged(Point p) => p.In(Workshop.Basin) ? new(p.Y < SurfaceM * 1000) : Reading<bool>.Absent(Status.Outside);
}

// Real AHFF axis backing. Convert mm to local metres before calling the lattice.
internal sealed class Breeze : IField<Vector3>
{
    public static readonly Box Domain = new(-12000, 0, -14000, -4000, 8000, -6000);
    public static readonly Box Calm = new(-8000, 1000, -10000, -7750, 1250, -9750);
    public static readonly Box Local = new(-9000, 0, -11000, -7000, 4000, -9000);
    public readonly FlowSource Flow;
    public readonly float Speed, Boost;

    public Breeze(float speed, float boost = 1)
    {
        Speed = speed;
        Boost = boost;
        Vector3[] shear = Enumerable.Range(0, 32).Select(i => new Vector3(0, 0, i / 16f)).ToArray();
        Flow = FlowSource.Factorized(new DomainLattice(5, 3, 3, 3), new(default, default, 0),
            new(speed, 0, 0), default, new(5, shear), default);
    }

    public Reading<Vector3> Read(Point p)
    {
        if (!p.In(Domain)) return Reading<Vector3>.Absent(Status.Outside);
        if (p.In(Calm)) return new(Vector3.Zero);
        var v = Flow.Sample(new((p.X - Domain.X) * .001, p.Y * .001, (p.Z - Domain.Z) * .001));
        return new(p.In(Local) ? v + new Vector3(Boost, 0, 0) : v);
    }
}
