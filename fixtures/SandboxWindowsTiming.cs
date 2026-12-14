using System.Runtime.InteropServices;

namespace SpatialLab;

// These probes are called only by the opt-in diagnostic harnesses.
internal static class SandboxWindowsTiming
{
    public readonly record struct ThreadSample(long? Cpu100Ns, ulong? Cycles);
    public readonly record struct TimerSample(uint Minimum100Ns, uint Maximum100Ns, uint Current100Ns);

    public static uint? ThreadId() => OperatingSystem.IsWindows() ? GetCurrentThreadId() : null;

    public static ThreadSample ReadThread()
    {
        if (!OperatingSystem.IsWindows()) return default;
        nint thread = GetCurrentThread();
        bool available = GetThreadTimes(thread, out _, out _, out long kernel, out long user);
        bool counted = QueryThreadCycleTime(thread, out ulong cycles);
        return new(available ? kernel + user : null, counted ? cycles : null);
    }

    public static TimerSample? ReadTimer() => OperatingSystem.IsWindows() &&
        NtQueryTimerResolution(out uint min, out uint max, out uint current) == 0 ? new(min, max, current) : null;

    public sealed class TimerPeriod : IDisposable
    {
        private readonly uint _period;
        private bool _active;
        public TimerSample? Before { get; }
        public TimerSample? During { get; }
        public TimerSample? After { get; private set; }

        public TimerPeriod(uint milliseconds)
        {
            Before = ReadTimer();
            _period = milliseconds;
            if (milliseconds != 0)
            {
                if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Scoped timer resolution requires Windows.");
                if (timeBeginPeriod(milliseconds) != 0) throw new InvalidOperationException("timeBeginPeriod rejected the diagnostic request.");
                _active = true;
            }
            During = ReadTimer();
        }

        public void Dispose()
        {
            if (_active)
            {
                _active = false;
                if (timeEndPeriod(_period) != 0) throw new InvalidOperationException("timeEndPeriod failed to release the diagnostic request.");
            }
            After ??= ReadTimer();
        }
    }

    public static MemorySample Memory()
    {
        var gc = GC.GetGCMemoryInfo();
        var generations = gc.GenerationInfo;
        return new(GC.GetTotalMemory(false), gc.HeapSizeBytes, gc.FragmentedBytes, gc.TotalCommittedBytes, gc.Index,
            generations.Length > 3 ? generations[3].SizeAfterBytes : null,
            generations.Length > 3 ? generations[3].FragmentationAfterBytes : null,
            GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
    }

    public readonly record struct MemorySample(long LiveBytes, long HeapBytes, long FragmentedBytes, long CommittedBytes,
        long GcIndex, long? LohBytes, long? LohFragmentation, int Gen0, int Gen1, int Gen2);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentThread();
    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadTimes(nint thread, out long created, out long exited, out long kernel, out long user);
    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryThreadCycleTime(nint thread, out ulong cpuCycles);
    [DllImport("ntdll.dll")]
    private static extern int NtQueryTimerResolution(out uint minimum, out uint maximum, out uint current);
    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint period);
}
