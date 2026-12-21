using System.Numerics;

// Adapted from archived Spatial.Wind/WindSource.cs. World metres, Y up, velocity m/s.
// Horizontal phase support is all finite X,Z with representable phase products.
// Observation only. Conversion to conservative closed face motion requires separate validation.
readonly record struct Position(double X,double Y,double Z);

// Right-handed Y-up bridge with coincident origins. +X east, -Z north.
// Positions keep double precision. Samples are velocities, never face fluxes.
static class WindAxes
{
    public static Position WorldPosition(double east,double north,double up)=>new(east,up,-north);
    public static (double East,double North,double Up) DomainPosition(Position p)=>(p.X,-p.Z,p.Y);
    public static Vector3 WorldVelocity(float east,float north,float up)=>new(east,up,-north);
    public static (float East,float North,float Up) DomainVelocity(Vector3 v)=>(v.X,-v.Z,v.Y);
}

readonly record struct Waves(Vector3 Mean,Vector3 Amplitude,double SpatialFrequency,double TemporalFrequency,int Seed);

sealed class Velocity
{
    readonly Waves _waves;
    readonly bool constant;
    readonly double _phase;
    Velocity(Waves waves,bool constant=false)
    {
        _waves=waves;this.constant=constant;
        _phase=unchecked((uint)waves.Seed * 2654435761u)*(1.0/4294967296.0);
    }
    public static Velocity Constant(Vector3 velocity)
    {
        ValidateVector(velocity,nameof(velocity));
        return new(new(velocity,default,0,0,0),true);
    }
    public static Velocity Procedural(Waves waves)
    {
        ValidateVector(waves.Mean, nameof(waves));
        ValidateVector(waves.Amplitude, nameof(waves));
        if (!double.IsFinite(waves.SpatialFrequency) || waves.SpatialFrequency < 0 ||
            !double.IsFinite(waves.TemporalFrequency) || waves.TemporalFrequency < 0 ||
            !Fits(waves.Mean.X, waves.Amplitude.X) || !Fits(waves.Mean.Y, waves.Amplitude.Y) || !Fits(waves.Mean.Z, waves.Amplitude.Z))
            throw new ArgumentOutOfRangeException(nameof(waves), "Frequencies and the complete velocity range must be finite.");
        return new(waves);

        static bool Fits(float mean, float amplitude) => Math.Abs((double)mean) + Math.Abs((double)amplitude) <= float.MaxValue;
    }


    public Vector3 Sample(Position position,double time)
    {
        ValidateTime(time);
        if (!(double.IsFinite(position.X) && double.IsFinite(position.Y) && double.IsFinite(position.Z)))
            throw new ArgumentOutOfRangeException(nameof(position));
        return constant ? _waves.Mean : ReadWaves(position,time);
    }
    private Vector3 ReadWaves(Position position, double time)
    {
        double x = Cycle(position.X * _waves.SpatialFrequency);
        double z = Cycle(position.Z * _waves.SpatialFrequency);
        double t = Cycle(time * _waves.TemporalFrequency);
        double first = Math.Sin(Math.Tau * (x + z - t + _phase));
        double second = Math.Cos(Math.Tau * (z - x + t + _phase));
        return new((float)(_waves.Mean.X + _waves.Amplitude.X * first),
            (float)(_waves.Mean.Y + _waves.Amplitude.Y * second),
            (float)(_waves.Mean.Z + _waves.Amplitude.Z * second));
    }

    private static double Cycle(double value)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), "Spatial or temporal phase exceeds the finite numerical range.");
        return value % 1;
    }

    internal static void ValidateTime(double time)
    {
        if (!double.IsFinite(time))
            throw new ArgumentOutOfRangeException(nameof(time));
    }

    private static void ValidateVector(Vector3 velocity, string parameter)
    {
        if (!(float.IsFinite(velocity.X) && float.IsFinite(velocity.Y) && float.IsFinite(velocity.Z)))
            throw new ArgumentOutOfRangeException(parameter, "Velocity components must be finite.");
    }
}
