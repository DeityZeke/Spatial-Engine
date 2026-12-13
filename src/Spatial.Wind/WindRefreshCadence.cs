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
        bool elapsed;
        if (IntervalSeconds == 0)
            elapsed = BitConverter.DoubleToInt64Bits(time) != BitConverter.DoubleToInt64Bits(_sample);
        else
        {
            double age = time - _sample;
            double deadline = _sample + IntervalSeconds;
            double previous = Math.BitDecrement(deadline);
            // Preserve ordinary scheduling boundaries without treating a coarse clock ULP as elapsed time.
            elapsed = age > 0 && (age >= IntervalSeconds || time >= previous &&
                deadline - previous <= IntervalSeconds * 1e-9);
        }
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
