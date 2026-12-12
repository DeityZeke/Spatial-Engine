using SpatialLab;

internal static class ConventionalWorkloadTests
{
    public static void Occupancy()
    {
        var random = new Random(0x17A2026);
        foreach (var pruned in new[] { false, true })
        {
            var lattice = new DomainLattice(7, 7, 7, 7);
            var tree = new ConventionalOccupancy(lattice, pruned);
            var reference = new LabReference();
            VoxelPatch[] seed = [new(new(-16, 0, 0), 4), new(new(0, 0, 0), 4), new(new(-20, 0, 0), 2, PointOccupancy.Nonresident),
                new(new(128, 0, 0), 2)];
            Apply(seed);
            for (int round = 0; round < 24; round++)
            {
                var point = new GridPoint((round & 1) == 0 ? -16 : 0, 4 * random.Next(4), 4 * random.Next(4));
                Apply([new(point, 2, round % 3 == 0 ? PointOccupancy.Empty : PointOccupancy.Occupied)]);
                for (int i = 0; i < 20; i++)
                {
                    var p = new GridPoint(random.Next(-22, 140), random.Next(16), random.Next(16));
                    Check.Equal(reference.GetCell(p), tree.GetCell(p));
                    var address = lattice.ResolveFinest(p, random.Next(5, 8));
                    Check.Equal(reference.Classify(lattice.GetFinestBounds(address)), tree.Classify(address));
                    var ray = new VoxelRay(new(-30, p.Y + .5, p.Z + .5), new(1, i % 5 == 1 ? .25 : 0, 0), 168);
                    foreach (var query in Enum.GetValues<RayQuery>())
                        Check.Equal(reference.Query(ray, query), tree.Query(ray, query));
                }
            }
            Apply([new(new(128, 0, 0), 2, PointOccupancy.Empty)]);
            Check.Equal(PointOccupancy.Empty, tree.GetCell(new(128, 0, 0)));

            void Apply(VoxelPatch[] patches)
            {
                VoxelWorkload.ApplyOracle(reference, patches);
                foreach (var patch in patches)
                    tree.SetRegion(lattice.ResolveFinest(patch.Min, lattice.MaxDepth - patch.Shift), patch.State);
            }
        }
    }

    public static void Items()
    {
        var items = ItemWorkload.Scene(350, "objects");
        var world = new IWorkloadItemIndex[] { new LooseWorkloadOctree(items), new PublishedItemBins(items, false), new PublishedItemBins(items, true) };
        var labs = world.Select(index => new ItemWorkload(items, index)).ToArray();
        foreach (var index in world)
        {
            for (int i = 0; i < items.Length; i++) index.Add(i);
            index.Finish();
        }
        var random = new Random(0x71818);
        for (int round = 0; round < 8; round++)
        {
            int id = round;
            foreach (var index in world) index.Remove(id);
            items[id] = new(new(-8, 0, 0), id % 3 == 0 ? 40 : 0);
            foreach (var index in world) { index.Add(id); index.Finish(); }
            for (int i = 0; i < 12; i++)
            {
                var center = i % 3 == 0 ? default : i % 3 == 1 ? new(-8, 0, 0) : items[random.Next(items.Length)].Center;
                var box = WorkloadGeometry.Around(center, 40 + 8 * i);
                int[] expected = Enumerable.Range(0, items.Length).Where(id => WorkloadGeometry.Intersects(box, items[id].Bounds)).ToArray();
                int[] nearest = Enumerable.Range(0, items.Length).OrderBy(id => WorkloadGeometry.Distance(center, items[id].Center)).ThenBy(id => id).Take(16).ToArray();
                foreach (var lab in labs)
                {
                    lab.Range(box);
                    Check.Equal(true, expected.SequenceEqual(lab.Results));
                    lab.Nearest(center, 16);
                    Check.Equal(true, nearest.SequenceEqual(lab.Results));
                }
            }
        }
        foreach (var lab in labs) lab.OverlappingPairs(items.Length);
        Check.Equal(true, labs.All(lab => lab.Pairs.SequenceEqual(labs[0].Pairs) && lab.CandidatePairs >= lab.Pairs.Count));
    }
}
