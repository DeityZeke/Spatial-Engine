using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;

if (args is ["sandbox.3c", ..])
{
    RefinementWorker.Run(args);
    return;
}

if (args is ["sandbox.3b", ..])
{
    MaterialWorker.Run(args);
    return;
}

if (args is ["sandbox.3a", ..])
{
    ThermalWorker.Run(args);
    return;
}

if (args is ["sandbox.2", ..])
{
    ResponseWorker.Run(args);
    return;
}

if (args is ["sandbox.1b-m", ..])
{
    StorageWorker.Run(args);
    return;
}

if (args is ["sandbox.1b", var experiment, var backend1B, var level1B, var repeat1B, var output1B])
{
    ExpandedWorker.Run(experiment,backend1B,level1B,repeat1B,output1B);
    return;
}

if (args is ["sandbox.0-d-timer", var diagnosticManifest, var diagnosticOwnership, var diagnosticPacing])
{
    SandboxRuntimeDiagnostic.Timer(diagnosticManifest, int.Parse(diagnosticOwnership), diagnosticPacing);
    return;
}

if (args is ["sandbox.0-d-recovery", var recoveryManifest, var recoveryOwnership])
{
    SandboxRuntimeDiagnostic.Recovery(recoveryManifest, int.Parse(recoveryOwnership));
    return;
}

if (args is ["wsvt-worker", var wsvtManifest, var wsvtJob, var wsvtProfile, var wsvtOwnership])
{
    WsvtEvidence.Run(wsvtManifest, wsvtJob, wsvtProfile, int.Parse(wsvtOwnership));
    return;
}

if (args is ["ahff.3a-e-sustained", var sustainManifest, var sustainCase, var sustainSeconds])
{
    ActiveFlowEvidence.RunSustained(sustainManifest, sustainCase, int.Parse(sustainSeconds));
    return;
}

if (args is ["ahff.3a-e-cross", var crossManifest, var crossCase, var crossProfile])
{
    ActiveFlowEvidence.RunCross(crossManifest, crossCase, crossProfile);
    return;
}

if (args is ["r1.7h-worker", var trackH, var profileH, var sizeH, var sceneH])
{
    Campaign.RunApplication(trackH, profileH, int.Parse(sizeH), sceneH);
    return;
}

if (args is ["r1.7h1-diagnostics", var diagnosticProfile, var diagnosticSize])
{
    Campaign.RunRegionDiagnostics(diagnosticProfile, int.Parse(diagnosticSize));
    return;
}

if (args is ["r1.7h2-diagnostics", var distanceProfile, var distanceSize, var distanceScene])
{
    Campaign.RunDistanceDiagnostics(distanceProfile, int.Parse(distanceSize), distanceScene);
    return;
}

if (args is ["r1.7h4-baseline", var nativeRoots])
{
    Campaign.RunNativeDirectoryBaseline(int.Parse(nativeRoots));
    return;
}

if (args is ["r1.7h3-baseline", var associationSize, var associationScene])
{
    Campaign.RunAssociationBaseline(int.Parse(associationSize), associationScene);
    return;
}

if (args is ["r1.7g3b-integrated", var profileVariant, var profile, var readers, var batches, var roots, var demand, var held, var hz])
{
    var settings = new KernelSettings(Enum.Parse<KernelProfile>(profile), int.Parse(readers), int.Parse(batches),
        int.Parse(roots), int.Parse(demand), int.Parse(held), int.Parse(hz));
    if (profileVariant.StartsWith("NativePacked+", StringComparison.Ordinal))
        Campaign.RunNativeKernel(profileVariant, settings);
    else
        Campaign.RunComposition("integrated", profileVariant, 1280, 4194304, settings);
    return;
}

if (args is ["r1.7g3a-size", var frozenCore])
{
    CompressionFootprint.Run(frozenCore);
    return;
}

if (args is ["r1.2"])
{
    PrimitiveRayBenchmarks.Run();
    return;
}
if (args is ["r1.3"])
{
    BrickGridBenchmarks.Run();
    return;
}
if (args is ["r1.4"])
{
    TreeComparisonBenchmarks.Run();
    return;
}
if (args is ["r1.5"])
{
    ScenarioBenchmarks.Run();
    return;
}
if (args is ["r1.6-worker", var group, var backend, var memoryMiB, var maxResident])
{
    Campaign.Run(group, Enum.Parse<ComparedBackend>(backend), int.Parse(memoryMiB), int.Parse(maxResident));
    return;
}
if (args is ["r1.7a-worker", var phase, var implementation, var memoryBudget, var maximumResident])
{
    const string suffix = "Incremental";
    bool incremental = implementation.EndsWith(suffix, StringComparison.Ordinal);
    string name = incremental ? implementation[..^suffix.Length] : implementation;
    Campaign.Run(phase, Enum.Parse<ComparedBackend>(name), int.Parse(memoryBudget), int.Parse(maximumResident),
        incremental, publicationStudy: true);
    return;
}
if (args is ["r1.7e-worker", var phaseE, var uniformVariant, var memoryE, var residentE])
{
    UniformLayout? layout = uniformVariant switch
    {
        "UniformSplit" => UniformLayout.Split,
        "UniformOverlay" => UniformLayout.Overlay,
        "OctreeIncremental" => null,
        _ => throw new ArgumentException("Unknown uniform coverage variant.")
    };
    Campaign.Run(phaseE, ComparedBackend.Octree, int.Parse(memoryE), int.Parse(residentE), incremental: true, uniform: layout);
    return;
}
if (args is ["r1.7f2-worker", var phaseF2, var aggregationVariant, _, var residentF2])
{
    CampaignAggregate.Run(phaseF2, aggregationVariant, int.Parse(residentF2));
    return;
}
if (args is ["r1.7e2-worker", var phaseE2, var mutationVariant, _, _])
{
    CampaignUniformBatch.Run(phaseE2, mutationVariant);
    return;
}
if (args is ["r1.7g2-worker", var phaseG2, var nativeVariant, _, _])
{
    CampaignUniformBatch.Run(phaseG2, nativeVariant);
    return;
}
if (args is ["r1.7b3-worker", var phaseB3, var columnVariant, var memoryB3, var residentB3])
{
    var parts = columnVariant.Split('+');
    var selected = parts[0] == "Consumer" ? ComparedBackend.Octree : Enum.Parse<ComparedBackend>(parts[0]);
    var storage = parts.Length > 1 && Enum.TryParse<TreePageMode>(parts[1], out var pageMode) ? pageMode : TreePageMode.None;
    Campaign.Run(phaseB3, selected, int.Parse(memoryB3), int.Parse(residentB3),
        incremental: parts.Length > 1 && parts[1] != "Packed", publicationStudy: true, pages: storage,
        compress: parts.Length > 1 && parts[1] == "Compressed");
    return;
}
if (args is ["r1.7g1-worker", var phaseG1, var combination, var memoryG1, var residentG1])
{
    Campaign.RunComposition(phaseG1, combination, int.Parse(memoryG1), int.Parse(residentG1));
    return;
}
if (args is ["r1.7f-worker", var phaseF, var traversalVariant, var memoryF, var residentF])
{
    var policy = traversalVariant.Split('+');
    var mode = policy is [_, var code] ? code : "Scalar";
    var options = Campaign.ParseTraversal(mode);
    string layout = policy[0];
    Campaign.Run(phaseF, layout switch { "BrickGrid" => ComparedBackend.BrickGrid, "OctreeIncremental" => ComparedBackend.Octree, _ => ComparedBackend.Wide64 },
        int.Parse(memoryF), int.Parse(residentF), incremental: true, publicationStudy: true,
        pages: layout == "Wide64PageHash256" ? TreePageMode.TwoLevels : TreePageMode.None,
        directory: layout == "Wide64PageHash256" ? RootDirectoryMode.Hash256 : RootDirectoryMode.Flat,
        compress: layout == "Wide64CompressedUpper", acceleration: layout == "Wide64CompressedUpper" ? RootAccelerationMode.SpatialMidpoint : RootAccelerationMode.None,
        uniform: layout == "UniformOverlay" ? UniformLayout.Overlay : null, rayOptions: options);
    return;
}
if (args is ["r1.7b-worker" or "r1.7b2-worker" or "r1.7c-worker" or "r1.7d-worker", var phaseB, var variant, var memoryB, var residentB])
{
    RootAccelerationMode acceleration = RootAccelerationMode.None;
    if (variant.EndsWith("Bvh", StringComparison.Ordinal))
    {
        acceleration = RootAccelerationMode.Median;
        variant = variant[..^"Bvh".Length];
    }
    else if (variant.EndsWith("Upper", StringComparison.Ordinal))
    {
        acceleration = RootAccelerationMode.SpatialMidpoint;
        variant = variant[..^"Upper".Length];
    }
    RootDirectoryMode directory = RootDirectoryMode.Flat;
    foreach (var mode in Enum.GetValues<RootDirectoryMode>())
    {
        if (mode == RootDirectoryMode.Flat || !variant.EndsWith(mode.ToString(), StringComparison.Ordinal))
            continue;
        directory = mode;
        variant = variant[..^mode.ToString().Length];
        break;
    }
    bool compress = variant.EndsWith("Compressed", StringComparison.Ordinal);
    if (compress)
        variant = variant[..^"Compressed".Length];
    TreePageMode pages = TreePageMode.None;
    var backendB = variant switch
    {
        "Wide64Page1" => Page(ComparedBackend.Wide64, TreePageMode.OneLevel),
        "Wide64Page2" => Page(ComparedBackend.Wide64, TreePageMode.TwoLevels),
        "Wide64Page2Entries" => Page(ComparedBackend.Wide64, TreePageMode.TwoLevelsEntries),
        _ => Enum.Parse<ComparedBackend>(variant.Replace("Incremental", "", StringComparison.Ordinal))
    };
    Campaign.Run(phaseB, backendB, int.Parse(memoryB), int.Parse(residentB),
        variant.EndsWith("Incremental", StringComparison.Ordinal) || pages != TreePageMode.None,
        publicationStudy: true, pages: pages, directory: directory, directoryStudy: args[0] == "r1.7b2-worker",
        compress: compress, pathStudy: args[0] == "r1.7c-worker", acceleration: acceleration, rootStudy: args[0] == "r1.7d-worker");
    return;

    ComparedBackend Page(ComparedBackend backend, TreePageMode mode)
    {
        pages = mode;
        return backend;
    }
}
if (args is ["replay", .. var replayOptions])
{
    ScenarioBenchmarks.Replay(replayOptions);
    return;
}
if (args.Length != 0)
    throw new ArgumentException("Use no arguments for R1.1, r1.2 for local rays, or r1.3 through r1.5 for world benchmarks, or replay for deterministic scenarios.");

const int iterations = 250_000;
const int repetitions = 7;
const int blockCount = 131_072;

var lattice = KickoffFixture.CreateLattice();
var fixtureBlock = KickoffFixture.CreateBlock();
if (fixtureBlock.Mask != 0x4CBD1164F5BCAE0EUL)
    throw new InvalidOperationException("The kickoff fixture differs from the checked reference.");

var blocks = new SpatialBlock64[blockCount];
uint dataState = KickoffFixture.Seed;
for (int i = 0; i < blocks.Length; i++)
{
    dataState = KickoffFixture.Next(dataState);
    ulong high = dataState;
    dataState = KickoffFixture.Next(dataState);
    blocks[i] = new SpatialBlock64((high << 32) | dataState);
}

var cases = new[]
{
    Measure("resolve-finest-and-read-local-x", MeasureAddress),
    Measure("sequential-block-bit-test", MeasureBlocksSequentially),
    Measure("seeded-block-bit-test", MeasureBlocksRandomly)
};

using var process = Process.GetCurrentProcess();
string configuration = typeof(Program).Assembly
    .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
    .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration;
var report = new
{
    schemaVersion = 1,
    utc = DateTimeOffset.UtcNow,
    fixture = new { seed = $"0x{KickoffFixture.Seed:X8}", occupancyMask = $"0x{fixtureBlock.Mask:X16}" },
    hardware = new
    {
        cpu = Environment.GetEnvironmentVariable("SPATIALLAB_CPU") ?? Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
        logicalProcessors = Environment.ProcessorCount,
        architecture = RuntimeInformation.ProcessArchitecture.ToString()
    },
    runtime = RuntimeInformation.FrameworkDescription,
    os = RuntimeInformation.OSDescription,
    sdk = Environment.GetEnvironmentVariable("SPATIALLAB_SDK"),
    buildConfiguration = configuration,
    workload = new { iterationsPerSample = iterations, repetitions, warmupPasses = 3, blocks = blockCount },
    correctness = "Known fixture mask and repeated result checksums verified. Run Spatial.Tests for independent correctness checks.",
    memory = new
    {
        blockBytes = Unsafe.SizeOf<SpatialBlock64>(),
        blockArrayPayloadBytes = blocks.Length * (long)Unsafe.SizeOf<SpatialBlock64>(),
        processWorkingSetBytes = process.WorkingSet64,
        processPeakWorkingSetBytes = process.PeakWorkingSet64
    },
    cases
};

Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));

object Measure(string name, Func<long> run)
{
    long checksum = run();
    for (int i = 1; i < 3; i++)
        Verify(run(), checksum, name);

    var milliseconds = new double[repetitions];
    var allocatedBytes = new long[repetitions];
    for (int i = 0; i < repetitions; i++)
    {
        long startBytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        long actual = run();
        long end = Stopwatch.GetTimestamp();
        allocatedBytes[i] = GC.GetAllocatedBytesForCurrentThread() - startBytes;
        milliseconds[i] = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
        Verify(actual, checksum, name);
    }

    return new
    {
        name,
        checksum,
        milliseconds,
        allocatedBytes,
        medianMilliseconds = milliseconds.Order().ElementAt(repetitions / 2)
    };
}

static void Verify(long actual, long expected, string name)
{
    if (actual != expected)
        throw new InvalidOperationException($"Checksum changed for {name}.");
}

long MeasureAddress()
{
    long sum = 0;
    for (int i = 0; i < iterations; i++)
    {
        long x = i - iterations / 2;
        sum += lattice.ResolveFinest(new GridPoint(x, x / 3, -x), 12).Local.X;
    }

    return sum;
}

long MeasureBlocksSequentially()
{
    long sum = 0;
    for (int i = 0; i < iterations; i++)
    {
        if (blocks[i & (blockCount - 1)].IsOccupied((i >> 5) & 63))
            sum++;
    }

    return sum;
}

long MeasureBlocksRandomly()
{
    long sum = 0;
    uint state = KickoffFixture.Seed;
    for (int i = 0; i < iterations; i++)
    {
        state = KickoffFixture.Next(state);
        int index = (int)(state >> 15);
        if (blocks[index].IsOccupied((int)(state & 63)))
            sum++;
    }

    return sum;
}
