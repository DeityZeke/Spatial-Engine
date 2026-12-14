using System.Diagnostics.Tracing;

// Same runtime GC suspension/restart pairs used by the console evidence campaign.
internal sealed class SandboxPauseTrace : EventListener
{
    public readonly record struct Pause(DateTime Start, DateTime End, int Reason);
    private readonly object _gate = new();
    private readonly Pause[] _pauses = new Pause[4096];
    private DateTime _start;
    private int _reason, _count, _dropped, _unpaired;
    public bool Available { get; }

    public SandboxPauseTrace()
    {
        var source = EventSource.GetSources().FirstOrDefault(s => s.Name == "Microsoft-Windows-DotNETRuntime");
        if (source is null) return;
        EnableEvents(source, EventLevel.Informational, (EventKeywords)1);
        Available = true;
    }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventSource.Name != "Microsoft-Windows-DotNETRuntime" || e.EventId is not (9 or 3)) return;
        lock (_gate)
        {
            if (e.EventId == 9)
            {
                if (_start != default && _reason is 1 or 6) _unpaired++;
                _start = e.TimeStamp;
                _reason = -1;
                if (e.PayloadNames is not null && e.Payload is not null)
                    for (int i = 0; i < e.PayloadNames.Count; i++)
                        if (e.PayloadNames[i] == "Reason") _reason = Convert.ToInt32(e.Payload[i]);
            }
            else
            {
                if (_start != default && _reason is 1 or 6)
                {
                    if (_count == _pauses.Length) _dropped++;
                    else _pauses[_count++] = new(_start, e.TimeStamp, _reason);
                }
                _start = default;
            }
        }
    }

    public object Summary(DateTime start, DateTime end)
    {
        lock (_gate)
        {
            var events = _pauses.AsSpan(0, _count).ToArray().Where(p => p.End > start && p.Start < end).Select(p =>
            {
                var from = p.Start < start ? start : p.Start;
                var to = p.End > end ? end : p.End;
                return new { StartMs = (from - start).TotalMilliseconds, DurationMs = (to - from).TotalMilliseconds,
                    p.Reason, Clipped = from != p.Start || to != p.End };
            }).ToArray();
            return new { Available, _dropped, _unpaired, MaximumMs = events.Select(e => e.DurationMs).DefaultIfEmpty().Max(), Events = events };
        }
    }
}
