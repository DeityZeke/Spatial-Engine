using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureCollisionPhases(List<AppMeasurement> rows, string profile, int size)
    {
        var items = ItemWorkload.Scene(size, "objects");
        var index = ItemIndex(profile, items);
        BuildIndex(index, size);
        int sourceCount = Math.Min(size, 1024);
        var expected = new List<long>();
        for (int source = 0; source < sourceCount; source++)
        for (int target = source + 1; target < size; target++)
            if (WorkloadGeometry.Intersects(items[source].Bounds, items[target].Bounds))
                expected.Add(Pair(source, target));

        var candidates = new List<int>();
        var pairs = new List<long>();
        var reference = new ItemWorkload(items, index);
        reference.OverlappingPairs(sourceCount);
        Check(reference.Pairs.SequenceEqual(expected), "collision diagnostic reference");
        var broad = new double[5];
        var narrow = new double[5];
        long broadTicks = 0, narrowTicks = 0;
        for (int repeat = 0; repeat < broad.Length; repeat++)
        {
            Run();
            broad[repeat] = ToNs(broadTicks);
            narrow[repeat] = ToNs(narrowTicks);
        }

        MeasureApp(rows, "H07", "collision-phase-replay", size, 2, _ => Run(), _ => HashItems(expected),
            new { CandidateGenerationNs = Median(broad), ExactFilterNs = Median(narrow), reference.Work.Regions, reference.Work.PayloadReads,
                reference.CandidatePairs, Results = expected.Count, FalsePositives = reference.CandidatePairs - expected.Count,
                FalseNegatives = 0, PairSources = sourceCount });

        ulong Run()
        {
            var work = new ItemQueryWork();
            long tested = 0;
            broadTicks = 0;
            narrowTicks = 0;
            pairs.Clear();
            for (int source = 0; source < sourceCount; source++)
            {
                long start = Stopwatch.GetTimestamp();
                var bounds = items[source].Bounds;
                var query = index is PublishedItemBins ? WorkloadGeometry.Expand(bounds, ItemWorkload.LargestHalf) : bounds;
                candidates.Clear();
                index.Range(query, candidates, ref work);
                long filtered = Stopwatch.GetTimestamp();
                broadTicks += filtered - start;
                foreach (int target in candidates)
                {
                    if (target <= source)
                        continue;
                    tested++;
                    if (WorkloadGeometry.Intersects(bounds, items[target].Bounds))
                        pairs.Add(Pair(source, target));
                }
                narrowTicks += Stopwatch.GetTimestamp() - filtered;
            }
            long sortStart = Stopwatch.GetTimestamp();
            pairs.Sort();
            narrowTicks += Stopwatch.GetTimestamp() - sortStart;
            Check(tested == reference.CandidatePairs && work.Regions == reference.Work.Regions, "collision diagnostic candidate parity");
            return HashItems(pairs);
        }

        static long Pair(int source, int target) => ((long)source << 32) | (uint)target;
        static double Median(double[] values) => values.Order().ElementAt(values.Length / 2);
    }
}
