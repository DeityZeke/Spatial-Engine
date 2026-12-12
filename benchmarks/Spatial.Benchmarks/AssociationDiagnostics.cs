using System.Diagnostics;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class Campaign
{
    public static void RunAssociationBaseline(int size, string scene)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 1_000_000);
        var items = AssociationItems(size, scene);
        var bins = (PublishedItemBins)ItemIndex("distance-mask", items);
        BuildIndex(bins, size);
        var population = bins.DescribeAssociations();
        var movement = new AssociationMutationTrace();
        var center = items[0].Center;
        var trace = new OrderedItemTrace();
        var work = new ItemQueryWork();
        var output = new List<int>();
        var centers = DistanceCenters(items);
        foreach (var point in centers)
        {
            output.Clear();
            bins.Nearest(point, 8, output, ref work);
        }
        foreach (var point in centers)
        {
            output.Clear();
            Check(bins.NearestOrdered(point, 8, output, ref work, bins.DefaultDistanceOrder!.Value, trace).IsExact, "baseline nearest evidence");
        }
        var warm = new AssociationMutationTrace();
        var seed = items[0];
        bins.TraceMovement(0, seed with { Center = AssociationTarget(center, "cross-root") }, warm);
        bins.TraceMovement(0, seed, warm);
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int round = 0; round < 32; round++)
        {
            int id = round % Math.Min(8, size);
            var original = items[id];
            var next = original with { Center = AssociationTarget(original.Center, round % 2 == 0 ? "same" : "cross-root") };
            bins.TraceMovement(id, next, movement);
            bins.TraceMovement(id, original, movement);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(items[0].Center == center, "baseline restored its payload");
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Size = size, Scene = scene, StopwatchFrequency = Stopwatch.Frequency, Population = population, Movement = movement, Allocation = allocated, Moves = 64,
            Nearest = new { trace.Associations, trace.ExactDistances, trace.TraversalTicks, trace.SidecarTicks, trace.RankTicks, trace.OutputTicks }
        }, new JsonSerializerOptions { IncludeFields = true }));
    }

    private static WorkloadItem[] AssociationItems(int size, string scene) => scene switch
    {
        "coincident" => Enumerable.Range(0, size).Select(id => new WorkloadItem(
            id < size / 2 ? new(-8, 0, 0) : new(-7 + id % 2, id % 3, id % 5), 0)).ToArray(),
        "sparse" => Enumerable.Range(0, size).Select(id => new WorkloadItem(new((id - size / 2) * 128L, 0, 0), 0)).ToArray(),
        _ => ItemWorkload.Scene(size, scene)
    };

    private static GridPoint AssociationTarget(GridPoint point, string movement) => movement switch
    {
        "noop" => point,
        "same" => point with { X = point.X ^ 1L },
        "adjacent" => point with { X = point.X + 8 },
        "cross-terminal" => point with { X = point.X + 32 },
        "cross-parent" => point with { X = point.X + 128 },
        "cross-root" => point with { X = point.X + 8192 },
        _ => throw new ArgumentException("Unknown movement fixture.", nameof(movement))
    };
}
