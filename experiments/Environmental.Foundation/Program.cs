using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

namespace EF;

static partial class Study
{
    static int rotation;
    static string directory = "";
    static StreamWriter times = null!;
    static bool measure;
    static double sink;
    static int checks;

    static StreamWriter Table(string name, string header)
    {
        StreamWriter writer = new(Path.Combine(directory, name + ".csv"));
        writer.WriteLine(header);
        return writer;
    }

    static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidDataException(label);
        checks++;
    }

    static void Near(double actual, double expected, string label, double tol = 1e-8) =>
        Check(Math.Abs(actual - expected) <= tol * Math.Max(1, Math.Abs(expected)),
            $"{label} {actual:R} vs {expected:R}");

    static IEnumerable<int> Order(int n) => Enumerable.Range(0, n).Select(i => (i + rotation) % n);

    // Allocation and elapsed time cover the operation only. Setup and correctness are separate.
    static void Bench(string name, Func<double> run, int batch = 1, int samples = 21)
    {
        if (!measure) return;
        double[] us = new double[samples];
        using var proc = Process.GetCurrentProcess();
        long bytes = 0;
        double first = 0;
        TimeSpan cpu = default;
        for (int i = -2; i < samples; i++)
        {
            if (i == 0) cpu = proc.TotalProcessorTime;
            int count = i == -2 ? 1 : batch;
            long b = GC.GetAllocatedBytesForCurrentThread(), t = GetTimestamp();
            double sum = 0;
            for (int j = 0; j < count; j++) sum += run();
            double elapsed = GetElapsedTime(t).TotalMicroseconds / count;
            long alloc = GC.GetAllocatedBytesForCurrentThread() - b;
            sink += sum;
            if (i == -2) first = elapsed;
            if (i < 0) continue;
            bytes += alloc;
            us[i] = elapsed;
        }
        cpu = proc.TotalProcessorTime - cpu;
        Array.Sort(us);
        times.WriteLine($"{name},{batch},{samples},{first:G8},{us[samples/2]:G8},{us[(int)Math.Ceiling(.95*samples)-1]:G8},{(double)bytes/(batch*samples):G8},{cpu.TotalMilliseconds},{us.Sum()*batch/1000:G8}");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length != 2) throw new ArgumentException("EF <output-folder> <check|0|1|2>");
        directory = args[0];
        Directory.CreateDirectory(directory);
        measure = args[1] != "check";
        rotation = measure ? int.Parse(args[1]) : 0;
        using var timer = times = Table("cost","case,batch,samples,firstUs,medianUs,p95Us,allocatedB,processCpuMs,elapsedMs");
        Tanks();
        Doors();
        Cadence();
        Circulation();
        Obstacle();
        Activity();
        Storage();
        Check(double.IsFinite(sink), "work checksum");
        File.WriteAllText(Path.Combine(directory,"run.txt"),
            $"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} processors {Environment.ProcessorCount} rotation {rotation} checks {checks} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO") ?? "default"}\n");
        Console.WriteLine($"{directory} passed {checks} checks");
    }
}
