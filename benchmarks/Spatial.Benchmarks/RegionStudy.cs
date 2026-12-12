using System.Numerics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureRegionStudy(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var selection = profile switch
        {
            "present" => RegionSelection.PresentChildren,
            "mask" => RegionSelection.FootprintMask,
            _ => RegionSelection.ContainedSubtrees
        };
        var roots = profile switch { "resident" => RegionRoots.Resident, "nominal" => RegionRoots.Nominal, _ => RegionRoots.Adaptive };
        var backing = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels,
            directory: profile == "partitions" ? RootDirectoryMode.Hash256 : RootDirectoryMode.Flat);
        var authored = new List<GridPoint>();
        if (scene == "sparse")
        {
            for (int i = 0; i < size; i++)
            {
                var point = new GridPoint((i - 1) * 2048L, 1, -2);
                backing.SetCell(point, true);
                authored.Add(point);
            }
        }
        else
        {
            for (int z = 0; z < 32; z++)
            for (int y = 0; y < 32; y++)
            for (int x = -32; x < 0; x++)
            {
                if (x >= -16 && (x + y + z) % 3 == 0)
                    continue;
                var point = new GridPoint(x, y, z);
                backing.SetCell(point, true);
                authored.Add(point);
            }
        }
        var snapshot = backing.Publish();
        var storage = new GridPoint[authored.Count];
        var account = new SnapshotAccounting();
        snapshot.Account(account);
        var memory = new { StructuralBytes = account.ReservedBytes + account.GroupHeaderEstimateBytes, snapshot.Memory.Roots,
            snapshot.Memory.OccupiedVoxels, OutputStorageBytes = storage.LongLength * 24 };
        if (scene == "sparse")
        {
            Probe("fixed-local", new(new(-2, 0, -4), new(2, 4, 0)), 64, true);
            Probe("four-nominal-roots", new(new(-256, 0, -4), new(256, 4, 0)), 48, false);
            Probe("wide-root-scan", new(new(-2048, 0, -4), new(size * 2048L, 4, 0)), size >= 10000 ? 4 : 16, false);
        }
        else
        {
            Probe("one-cell", new(new(-32, 0, 0), new(-31, 1, 1)), 128, true);
            Probe("outside", new(default, new(32, 32, 32)), 128, true);
            Probe("partial-tile", new(new(-19, 3, 1), new(-1, 19, 14)), 48, true);
            Probe("whole-pattern", new(new(-32, 0, 0), new(0, 32, 32)), 24, true);
        }
        return;

        void Probe(string name, GridBounds query, int operations, bool enumerate)
        {
            var expected = authored.Where(point => WorkloadGeometry.Contains(query, point)).ToArray();
            var trace = new RegionReadTrace();
            var counted = new RegionCount();
            Check(snapshot.ReadRegion(query, ref counted, default(RegionBox), selection, roots, maxWork: 1_000_000, trace: trace).IsExact
                && counted.Cells == (UInt128)expected.Length, "regional independent count");
            var work = new { Results = expected.Length, OutputBytes = expected.LongLength * 24,
                trace.DirectoryProbes, trace.ResidentRoots, trace.RootsEntered, trace.ScannedResidents, trace.Branches, trace.Paths,
                trace.Terminals, trace.PresentChildren, trace.SelectedChildren, trace.GeometryTests, trace.Contained, trace.SolidTiles, trace.MaskedTerminals,
                NominalRoots = Nominal() };
            MeasureApp(rows, "R01", name + "-count", size, operations, _ =>
            {
                var count = new RegionCount();
                Check(snapshot.ReadRegion(query, ref count, default(RegionBox), selection, roots, maxWork: 1_000_000).IsExact, "count completion");
                return (ulong)count.Cells;
            }, _ => (ulong)expected.Length, work, memory);
            if (!enumerate)
                return;
            ulong hash = 0;
            foreach (var point in expected)
                hash ^= MixPoint(14695981039346656037UL, point);
            var materialized = new RegionCells(storage);
            Check(snapshot.ReadRegion(query, ref materialized, default(RegionBox), selection, roots, maxWork: 1_000_000).IsExact
                && expected.ToHashSet().SetEquals(storage.AsSpan(0, materialized.Written).ToArray())
                && materialized.Written == expected.Length, "regional independent cells");
            MeasureApp(rows, "R01", name + "-cells", size, operations, _ =>
            {
                var cells = new RegionCells(storage);
                Check(snapshot.ReadRegion(query, ref cells, default(RegionBox), selection, roots, maxWork: 1_000_000).IsExact, "cell completion");
                ulong proof = 0;
                foreach (var point in storage.AsSpan(0, cells.Written))
                    proof ^= MixPoint(14695981039346656037UL, point);
                return Mix(proof, (ulong)cells.Written);
            }, _ => Mix(hash, (ulong)expected.Length), work, memory);

            long Nominal()
            {
                var clip = RegionGeometry.Clip(query, snapshot.Bounds);
                if (RegionGeometry.Empty(clip))
                    return 0;
                var a = TreeCoordinates.RootOf(clip.Min, lattice.MaxDepth);
                var b = RegionGeometry.RootEnd(clip, lattice.MaxDepth);
                return (b.X - a.X + 1) * (b.Y - a.Y + 1) * (b.Z - a.Z + 1);
            }
        }
    }
}
