namespace SpatialLab.Thermal;

/// <summary>SI units. The workshop supplies gross volumes, conductances and the power split.</summary>
public sealed record AirParameters(double LowerM3, double UpperM3, double AmbientK = 283.15,
    double Density = 1.2, double SpecificHeat = 1005, double Between = 160,
    double LowerLoss = 105, double UpperLoss = 135, double UpperFraction = .78)
{
    public double LowerCapacity => LowerM3 * Density * SpecificHeat;
    public double UpperCapacity => UpperM3 * Density * SpecificHeat;
}

public readonly record struct AirState(double LowerK, double UpperK, long Milliseconds = 0,
    long Steps = 0, double SuppliedJ = 0, double AmbientJ = 0, double ToLowerJ = 0);

/// <summary>Serialized owner. Snapshot values have no references to subsequent evolution.</summary>
public sealed class LayeredAir
{
    public AirParameters Parameters { get; }
    public AirState State { get; private set; }
    public long Revision { get; private set; }
    public AirState Published { get; private set; }
    public double InitialJ { get; }
    public double StoredJ => Parameters.LowerCapacity * State.LowerK + Parameters.UpperCapacity * State.UpperK;
    public double ResidualJ => StoredJ - InitialJ - State.SuppliedJ - State.AmbientJ;

    public LayeredAir(AirParameters config, AirState state, long revision = 0, double? initialJ = null)
    {
        Parameters = config;
        State = Published = state;
        Revision = revision;
        InitialJ = initialJ ?? StoredJ;
        static bool Valid(double v) => double.IsFinite(v) && v >= 0;
        if (!(config.LowerM3 > 0 && config.UpperM3 > 0 && config.Density > 0 && config.SpecificHeat > 0 &&
              config.LowerCapacity >= 1 && config.UpperCapacity >= 1 && Valid(config.AmbientK) &&
              Valid(config.Between) && Valid(config.LowerLoss) && Valid(config.UpperLoss) &&
              config.UpperFraction is >= 0 and <= 1 && Valid(state.LowerK) && Valid(state.UpperK) &&
              Valid(state.SuppliedJ) && Valid(InitialJ) && double.IsFinite(StoredJ) &&
              double.IsFinite(state.ToLowerJ) && double.IsFinite(state.AmbientJ) &&
              revision >= 0 && state.Milliseconds >= 0 && state.Steps >= 0 &&
              (config.Between + config.LowerLoss) <= config.LowerCapacity &&
              (config.Between + config.UpperLoss) <= config.UpperCapacity))
            throw new ArgumentException("Unsupported thermal state or exchange rate");
    }

    public AirState Publish()
    {
        Revision = checked(Revision + 1);
        return Published = State;
    }

    // Explicit midpoint. Supported removal rates <= 1/s and internal dt <= 0.2 s.
    public void Advance(int milliseconds, double watts)
    {
        if (milliseconds is < 0 or > 3600000 || !(watts is >= 0 and <= 10000))
            throw new ArgumentOutOfRangeException();
        var c = Parameters;
        while (milliseconds > 0)
        {
            int ms = Math.Min(milliseconds, 200);
            milliseconds -= ms;
            var s = State;
            double dt = ms * .001, up = watts * c.UpperFraction, low = watts - up;
            double flow = c.Between * (s.UpperK - s.LowerK);
            double l = s.LowerK + .5 * dt * (low + flow + c.LowerLoss * (c.AmbientK - s.LowerK)) / c.LowerCapacity;
            double u = s.UpperK + .5 * dt * (up - flow + c.UpperLoss * (c.AmbientK - s.UpperK)) / c.UpperCapacity;
            double exchange = dt * c.Between * (u - l);
            double a = dt * c.LowerLoss * (c.AmbientK - l), b = dt * c.UpperLoss * (c.AmbientK - u);
            State = new(s.LowerK + (dt * low + exchange + a) / c.LowerCapacity,
                s.UpperK + (dt * up - exchange + b) / c.UpperCapacity,
                checked(s.Milliseconds + ms), checked(s.Steps + 1), s.SuppliedJ + dt * watts,
                s.AmbientJ + a + b, s.ToLowerJ + exchange);
        }
    }
}
