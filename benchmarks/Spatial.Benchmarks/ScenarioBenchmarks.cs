using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using SpatialLab;

internal static class ScenarioBenchmarks
{
    private const int Operations = 4096;
    private static readonly ComparedBackend[] Backends = Enum.GetValues<ComparedBackend>();

    public static void Run()
    {
        var timings = new List<object>();
        var scenarios = new List<object>();
        var profiles = Enum.GetValues<LabScene>().Select(scene => (scene.ToString(), new LabOptions(scene))).ToList();
        profiles.Add(("Extent", new LabOptions(LabScene.Sparse, Spacing: 64)));
        profiles.Add(("Resident", new LabOptions(LabScene.Sparse, RemoteBricks: 8)));
        profiles.Add(("Complexity", new LabOptions(LabScene.Sparse, Detail: 8)));

        foreach (var (profile, options) in profiles)
        {
            var scenario = LabScenario.Generate(options);
            var session = new LabSession(scenario);
            var initial = Compare(session, scenario.ExpectedInitial);
            foreach (var backend in Backends)
            {
                var snap = session.Snapshot(backend);
                timings.Add(PrimitiveRayBenchmarks.Measure($"{backend}/{profile}/default", Operations, null,
                    () => Trace(snap, scenario.Ray)));
                if (options.Scene == LabScene.Sparse)
                {
                    var local = scenario.Ray with { Origin = new DomainPoint(-2, 2.5, 0.5), MaxParameter = 4 };
                    Verify(snap, local, session.Reference.Query(local, RayQuery.Closest));
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{backend}/{profile}/local-control", Operations, null,
                        () => Trace(snap, local)));
                }
            }

            session.Stage();
            var staged = Compare(session, scenario.ExpectedInitial);
            session.Publish();
            var edited = Compare(session, scenario.Frames[0].Expected);
            scenarios.Add(new
            {
                profile, options, fingerprint = scenario.Fingerprint(), scenario.Visible, scenario.Ray,
                initialEdits = scenario.Initial.Length, initial, staged, edited
            });
        }

        using var process = Process.GetCurrentProcess();
        Write(new
        {
            schemaVersion = 1, utc = DateTimeOffset.UtcNow,
            cpu = Environment.GetEnvironmentVariable("SPATIALLAB_CPU")?.Trim(), runtime = RuntimeInformation.FrameworkDescription,
            sdk = Environment.GetEnvironmentVariable("SPATIALLAB_SDK"), os = RuntimeInformation.OSDescription,
            tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            configuration = typeof(ScenarioBenchmarks).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
                .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration,
            warmups = 3, samples = 7, processPeakWorkingSetBytes = process.PeakWorkingSet64, scenarios, cases = timings
        });
    }

    public static void Replay(string[] args)
    {
        var options = new LabOptions(LabScene.Building);
        foreach (string arg in args)
        {
            string[] pair = arg.Split('=', 2);
            if (pair.Length != 2)
                throw new ArgumentException("Replay options use --name=value.");

            string value = pair[1];
            options = pair[0] switch
            {
                "--scene" => options with { Scene = Enum.Parse<LabScene>(value, ignoreCase: true) },
                "--width" => options with { Width = Int(value) },
                "--height" => options with { Height = Int(value) },
                "--finest" => options with { FinestDepth = Int(value) },
                "--density" => options with { Density = Int(value) },
                "--spacing" => options with { Spacing = Int(value) },
                "--resident" => options with { RemoteBricks = Int(value) },
                "--detail" => options with { Detail = Int(value) },
                "--seed" => options with { Seed = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                    ? uint.Parse(value.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                    : uint.Parse(value, CultureInfo.InvariantCulture) },
                _ => throw new ArgumentException($"Unknown replay option {pair[0]}.")
            };
        }

        var scenario = LabScenario.Generate(options);
        var session = new LabSession(scenario);
        var phases = new List<object> { new { name = "Initial", backends = Compare(session, scenario.ExpectedInitial) } };
        var before = scenario.ExpectedInitial;
        foreach (var frame in scenario.Frames)
        {
            session.Stage();
            var staged = Compare(session, before);
            session.Publish();
            var after = Compare(session, frame.Expected);
            phases.Add(new { frame.Name, frame.Edits, staged, published = after });
            before = frame.Expected;
        }
        Write(new { schemaVersion = 1, options, fingerprint = scenario.Fingerprint(), scenario.Visible, scenario.Ray,
            initialEdits = scenario.Initial.Length, phases });
    }

    private static object[] Compare(LabSession session, BrickRayResult expected)
    {
        var scenario = session.Scenario;
        if (session.Reference.Query(scenario.Ray, RayQuery.Closest) != expected)
            throw new InvalidOperationException("The independent oracle disagrees with the manifest expectation.");
        var any = session.Reference.Query(scenario.Ray, RayQuery.Any);
        var target = scenario.Lattice.ResolveFinest(scenario.Sample, scenario.Lattice.MaxDepth - 1);
        var occupied = session.Reference.Classify(scenario.Lattice.GetFinestBounds(target));
        return Backends.Select(backend =>
        {
            var snap = session.Snapshot(backend);
            var closest = Verify(snap, scenario.Ray, expected);
            var anyHit = snap.Query(scenario.Ray, RayQuery.Any);
            var region = snap.Classify(target);
            if (any != anyHit || region.Occupancy != occupied)
                throw new InvalidOperationException("The scenario oracle disagrees with the backend.");
            return (object)new { backend, snap.Revision, closest, anyHit, region, snap.OccupiedVoxels, snap.ResidentBricks,
                directory = snap.Flat?.Memory, hierarchy = snap.Tree?.Memory };
        }).ToArray();
    }

    private static BrickRayResult Verify(ComparedSnapshot snap, VoxelRay ray, BrickRayResult expected)
    {
        var actual = snap.Query(ray, RayQuery.Closest);
        if (actual != expected)
            throw new InvalidOperationException($"Scenario ray parity mismatch: {actual}, expected {expected}.");
        return actual;
    }

    private static long Trace(ComparedSnapshot snap, VoxelRay ray)
    {
        long checksum = 0;
        for (int i = 0; i < Operations; i++)
        {
            var result = snap.Query(ray, RayQuery.Closest);
            checksum = unchecked(checksum + (int)result.Proof + (result.Candidate is { } hit
                ? BitConverter.DoubleToInt64Bits(hit.Interval.Enter) + hit.Cell.X * 17 : 0));
        }
        return checksum;
    }

    private static int Int(string value) => int.Parse(value, CultureInfo.InvariantCulture);

    private static void Write(object value)
    {
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        Console.WriteLine(JsonSerializer.Serialize(value, options));
    }
}
