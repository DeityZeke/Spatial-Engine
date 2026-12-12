namespace SpatialLab.Wind;

public readonly record struct WindSampleTime(double RequestedTime, double SampleTime, bool Refreshed)
{
    public double Age => RequestedTime - SampleTime;
    public bool IsHeld => Age > 0;
}

/// <summary>Single-consumer sample selection on a caller-supplied simulation clock. An interval of zero selects exact time.</summary>
public struct WindRefreshCadence
{
    private double _lastRequest, _sample;
    private bool _started;
    public double IntervalSeconds { get; private set; }
    public long RefreshCount { get; private set; }

    public WindRefreshCadence(double intervalSeconds) => SetInterval(intervalSeconds);

    public void SetInterval(double intervalSeconds)
    {
        if (!double.IsFinite(intervalSeconds) || intervalSeconds < 0)
            throw new ArgumentOutOfRangeException(nameof(intervalSeconds));
        if (IntervalSeconds != intervalSeconds) _started = false;
        IntervalSeconds = intervalSeconds;
    }

    public WindSampleTime Select(double time, bool contextChanged = false)
    {
        WindSource.ValidateTime(time);
        bool elapsed = IntervalSeconds == 0
            ? BitConverter.DoubleToInt64Bits(time) != BitConverter.DoubleToInt64Bits(_sample)
            : time > _sample && (time - _sample >= IntervalSeconds || time >= Math.BitDecrement(_sample + IntervalSeconds));
        bool refresh = !_started || contextChanged || time < _lastRequest || elapsed;
        if (refresh)
        {
            _started = true;
            _sample = time;
            RefreshCount++;
        }
        _lastRequest = time;
        return new(time, _sample, refresh);
    }
}
