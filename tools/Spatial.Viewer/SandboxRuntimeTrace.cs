using System.Diagnostics.Tracing;
using SpatialLab;

// Runtime events carried by the in-process EventPipe listener. Call stacks are not exposed here.
internal sealed class SandboxRuntimeTrace : EventListener
{
    private readonly object _gate = new();
    private readonly bool _allocation, _jit;
    private readonly uint? _writer = SandboxWindowsTiming.ThreadId();
    private readonly Dictionary<(bool Writer, int Kind, string Type), Allocation> _allocations = new(128);
    private readonly List<RuntimeEvent> _events = new(4096);
    private DateTime _start, _end = DateTime.MaxValue;
    private int _otherTypes, _droppedEvents, _version, _sizeSamples;
    public bool Available { get; }

    public SandboxRuntimeTrace(bool allocation, bool jit)
    {
        _allocation = allocation;
        _jit = jit;
        var source = EventSource.GetSources().FirstOrDefault(s => s.Name == "Microsoft-Windows-DotNETRuntime");
        if (source is null) return;
        EnableEvents(source, EventLevel.Verbose, (EventKeywords)((allocation ? 1 : 0) | (jit ? 0x10 : 0)));
        Available = true;
    }

    private sealed class Allocation
    {
        public long Count, IntervalBytes, ObjectBytes, LargestObject;
    }

    private readonly record struct RuntimeEvent(double AtMs, long Thread, string Event, long Id, int Depth, int Reason, int Kind, string Method);

    public void Begin(DateTime at) { lock (_gate) _start = at; }
    public void End(DateTime at) { lock (_gate) _end = at; }

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventSource.Name != "Microsoft-Windows-DotNETRuntime") return;
        lock (_gate)
        {
            if (_start == default || e.TimeStamp < _start || e.TimeStamp >= _end) return;
            if (_allocation && e.EventId == 10)
            {
                _version = e.Version;
                bool writer = e.OSThreadId == _writer;
                int kind = (int)Number(e, "AllocationKind");
                string type = Value(e, "TypeName") as string ?? "(unavailable)";
                var key = (writer, kind, type);
                if (!_allocations.TryGetValue(key, out var sample))
                {
                    if (_allocations.Count >= 512) { _otherTypes++; return; }
                    _allocations.Add(key, sample = new());
                }
                long bytes = Number(e, "ObjectSize");
                if (bytes > 0) _sizeSamples++;
                sample.Count++;
                sample.IntervalBytes += Number(e, "AllocationAmount64", "AllocationAmount");
                sample.ObjectBytes += bytes;
                sample.LargestObject = Math.Max(sample.LargestObject, bytes);
            }
            else if (_allocation && e.EventId == 1)
                Append(new((e.TimeStamp - _start).TotalMilliseconds, e.OSThreadId, "GCStart", Number(e, "Count"),
                    (int)Number(e, "Depth"), (int)Number(e, "Reason"), (int)Number(e, "Type"), ""));
            else if (_jit && e.EventId is 143 or 145)
                Append(new((e.TimeStamp - _start).TotalMilliseconds, e.OSThreadId, e.EventId == 145 ? "JitStart" : "MethodLoad",
                    Number(e, "MethodID"), 0, 0, (int)Number(e, "MethodFlags"), $"{Value(e, "MethodNamespace")}.{Value(e, "MethodName")}"));
        }
    }

    private void Append(RuntimeEvent sample)
    {
        if (_events.Count < 8192) _events.Add(sample);
        else _droppedEvents++;
    }

    private static object? Value(EventWrittenEventArgs e, string name)
    {
        if (e.PayloadNames is not null && e.Payload is not null)
            for (int i = 0; i < e.PayloadNames.Count; i++)
                if (string.Equals(e.PayloadNames[i], name, StringComparison.OrdinalIgnoreCase)) return e.Payload[i];
        return null;
    }

    private static long Number(EventWrittenEventArgs e, string name, string? alternative = null)
    {
        var value = Value(e, name) ?? (alternative is null ? null : Value(e, alternative));
        return value is ulong bits ? unchecked((long)bits) : Convert.ToInt64(value);
    }

    public object Summary()
    {
        lock (_gate)
            return new
            {
                Available, WriterOsThreadId = _writer, AllocationEventVersion = _version, SizeSamples = _sizeSamples,
                DroppedTypeSamples = _otherTypes, DroppedEvents = _droppedEvents,
                Allocations = _allocations.Select(p => new { p.Key.Writer, p.Key.Kind, p.Key.Type,
                    p.Value.Count, p.Value.IntervalBytes, p.Value.ObjectBytes, p.Value.LargestObject }).ToArray(),
                Events = _events.ToArray()
            };
    }
}
