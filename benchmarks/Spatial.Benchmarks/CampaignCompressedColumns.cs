namespace SpatialLab;

internal sealed partial class Campaign
{
    private void CompressedColumnDepths()
    {
        foreach (int depth in new[] { 5, 12, 19, 24, 30 })
        foreach (string shape in new[] { "resident", "unavailable", "branch" })
        {
            long width = 1L << depth;
            long x = -(width / 2);
            var point = new GridPoint(x, 0, 0);
            var anchor = Occupy(x + width, 4, 0);
            LabEdit[] edits = shape switch
            {
                "resident" => [Occupy(x, 0, 0), anchor],
                "unavailable" => [new(LabEditKind.NonresidentBrick, BrickCoordinates.OfCell(point)), anchor],
                _ => [Occupy(x, 0, 0), Occupy(x + 4, 0, 0), Occupy(x, 0, 4), Occupy(x + 4, 0, 4), anchor]
            };
            var lattice = new DomainLattice(depth, depth, depth, depth);
            long baseline = GC.GetTotalMemory(true);
            var writer = World(lattice);
            Apply(writer, edits);
            var snapshot = writer.Publish();
            var memory = Memory(snapshot, baseline);
            var oracle = new LabReference();
            oracle.Apply(edits);
            var missPoint = new GridPoint(x, 4, 0);
            Check(snapshot.GetCell(point) == oracle.GetCell(point), "prefix point");
            Check(snapshot.GetCell(missPoint) == oracle.GetCell(missPoint), "prefix point miss");
            Measure($"{shape}-point", depth, 16_384, _ => (ulong)snapshot.GetCell(point), memory: memory);
            Measure($"{shape}-point-miss", depth, 16_384, _ => (ulong)snapshot.GetCell(missPoint));
            var address = lattice.ResolveFinest(point, depth);
            Check(snapshot.Classify(address).Occupancy == oracle.Classify(lattice.GetFinestBounds(address)), "prefix classification");
            Measure($"{shape}-classify", depth, 8192, _ => HashRegion(snapshot.Classify(address)));
            var ray = Ray(-width + .5, .5, .5, width);
            var miss = Ray(-width + .5, 4.5, .5, width);
            RayCase("late-hit", ray, RayQuery.Closest);
            RayCase("any", ray, RayQuery.Any);
            RayCase("prefix-miss", miss, RayQuery.Closest);
            int steps = (depth - 1) / 2;
            for (int offset = 0; offset <= 2; offset++)
                RayCase($"budget-{offset}", ray, RayQuery.Closest, budget: steps + offset);
            RayCase("cap", ray, RayQuery.Closest, cap: depth - 3);

            void RayCase(string phase, VoxelRay probe, RayQuery query, int? cap = null, int budget = int.MaxValue)
            {
                if (cap is null && budget == int.MaxValue)
                    CheckRay(oracle.Query(probe, query), snapshot.Query(probe, query, rayOptions), query, $"{shape}/{depth}/{phase}");
                Measure($"{shape}-{phase}", depth, 4096, _ => Hash(snapshot.Query(probe, query, rayOptions, cap, budget)),
                    Trace(snapshot, probe, query, cap, budget));
            }
        }
    }

    private static ulong HashRegion(RegionResult result) => ((ulong)result.Occupancy << 8) | (ulong)result.Stop;

    private void CompressedColumnFanout()
    {
        var lattice = new DomainLattice(12, 12, 12, 12);
        foreach (int count in new[] { 4, 16, 32, 64 })
        foreach (bool mixed in new[] { false, true })
        {
            string name = mixed ? "mixed" : "sparse";
            long baseline = GC.GetTotalMemory(true);
            var writer = World(lattice);
            var probes = new GridPoint[count];
            var authored = new List<LabEdit>();
            for (int rank = 0; rank < count; rank++)
            {
                var brick = TreeCoordinates.ChildMin(default, rank, 8);
                probes[rank] = BrickCoordinates.MinCell(brick);
                int terminals = mixed && rank % 2 == 0 ? 64 : 1;
                for (int i = 0; i < terminals; i++)
                {
                    var cell = BrickCoordinates.MinCell(TreeCoordinates.ChildMin(brick, i, 0));
                    authored.Add(Occupy(cell.X, cell.Y, cell.Z));
                }
            }
            Apply(writer, authored.ToArray());
            var view = writer.Publish();
            Check(view.Tree!.TryGetSibling(default, out var root), "fanout root");
            var children = root.Cursor.Branch(0).Children;
            var backing = new MaskGroup(children, 0);
            var memory = Memory(view, baseline);
            Check(Scan() == count, "fanout immediate masks");
            Check(view.OccupiedVoxels == authored.Count, "fanout authority");
            foreach (var probe in probes)
                Check(view.GetCell(probe) == PointOccupancy.Occupied, "fanout exact point");
            Measure(name + "-scan", count, 8192, _ => (ulong)Scan(), memory: memory);
            Measure(name + "-shuffled-point", count, 32768,
                i => (ulong)view.GetCell(probes[(int)((uint)i * 2654435761u >> 16) & (count - 1)]));
            var fork = Occupy(512, 0, 0);
            VoxelRay[] rays = [Ray(-.25, .5, .5, 6), Ray(511.75, .5, .5, 6), Ray(0, 1.5, .5, 4), Ray(0, .5, 1.5, 4)];
            var fixture = new EditFixture([.. authored, fork], [fork with { Kind = LabEditKind.Clear }], [fork], rays);
            MeasureEdits(fixture, count, 16, 8, 16, name + "-fork-complete", studyDirections: true, lattice: lattice);

            int Scan()
            {
                if (!compress && pages != TreePageMode.UpperCompressedPages)
                    return backing.Scan(count, true);
                int total = 0;
                foreach (var slot in (SiblingNode[])children)
                    total += PathPrefix.IsEncoded(slot) ? 1
                        : System.Numerics.BitOperations.PopCount(slot.Presence) + System.Numerics.BitOperations.PopCount(slot.Full);
                return total;
            }
        }
    }
}
