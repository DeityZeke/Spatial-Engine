namespace SpatialLab;

internal sealed partial class Campaign
{
    private void CompressionDistribution()
    {
        const int depth = SubtreeFixture.Depth + 2;
        var lattice = new DomainLattice(depth, depth, depth, depth);
        var anchor = SubtreeFixture.Head(15);
        var payload = new LabEdit(LabEditKind.Occupy, anchor with { X = anchor.X + 1 });
        foreach (var distribution in Enum.GetValues<PrefixDistribution>())
        {
            int axis = (int)distribution;
            string shape = distribution.ToString().ToLowerInvariant();
            LabEdit[] edits = [.. SubtreeFixture.Edits(distribution), payload];
            long before = GC.GetTotalMemory(true);
            var world = World(lattice);
            Apply(world, edits);
            var snapshot = world.Publish();
            var memory = Memory(snapshot, before);
            if (pages == TreePageMode.UpperCompressedPages)
            {
                int expected = distribution switch
                {
                    PrefixDistribution.None => 0,
                    PrefixDistribution.Single => 1,
                    PrefixDistribution.MostlySparse => 15,
                    _ => 4
                };
                Check(snapshot.Tree!.Memory.CompressedPaths == expected, $"subtree {shape} authored prefixes");
            }
            var reference = new LabReference();
            reference.Apply(edits);
            var points = edits.SelectMany(edit => new[] { edit.Position, edit.Position with { Z = 1 } }).ToArray();
            var order = Enumerable.Range(0, points.Length).ToArray();
            uint random = KickoffFixture.Seed;
            for (int i = order.Length - 1; i > 0; i--)
            {
                random = KickoffFixture.Next(random);
                int j = (int)(random % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }
            foreach (var point in points)
                Check(snapshot.GetCell(point) == reference.GetCell(point), $"subtree {shape} point");
            Measure($"{shape}-coherent-point", axis, 32768, i => (ulong)snapshot.GetCell(points[i % points.Length]), memory: memory);
            Measure($"{shape}-shuffled-point", axis, 32768, i => (ulong)snapshot.GetCell(points[order[i % order.Length]]), memory: memory);
            var addresses = points.Select(p => lattice.ResolveFinest(p, lattice.MaxDepth)).ToArray();
            for (int i = 0; i < points.Length; i++)
                Check(snapshot.Classify(addresses[i]).Occupancy == (reference.GetCell(points[i]) == PointOccupancy.Occupied
                    ? RegionOccupancy.Full : RegionOccupancy.Empty), $"subtree {shape} classification");
            Measure($"{shape}-classification", axis, 8192, i => (ulong)snapshot.Classify(addresses[i % addresses.Length]).Occupancy);

            var gap = SubtreeFixture.Exception(0);
            var rayCases = new (string Name, VoxelRay Ray)[]
            {
                ("ordinary-short", Ray(anchor.X - .5, anchor.Y + .5, .5, 5)),
                ("ordinary-row-miss", Ray(-.5, .5, 1.5, 4096)),
                ("localized-prefix", Ray(gap.X - 7, gap.Y + .5, gap.Z + .5, 12)),
                ("diagonal", new(new(-.5, -.5, .5), new(1, 1, 0), 4096))
            };
            foreach (var (name, ray) in rayCases)
            {
                CheckRay(reference.Query(ray, RayQuery.Closest), snapshot.Query(ray, RayQuery.Closest, rayOptions),
                    RayQuery.Closest, $"subtree {shape} {name}");
                Measure($"{shape}-{name}", axis, 2048, _ => Hash(snapshot.Query(ray, RayQuery.Closest, rayOptions)),
                    Trace(snapshot, ray, RayQuery.Closest), memory);
            }
            foreach (int retained in new[] { 2, 8 })
                MeasureEdits(new(edits, [payload with { Kind = LabEditKind.Clear }], [payload], rayCases.Select(r => r.Ray).ToArray()),
                    axis, 16, retained, 16, $"{shape}-payload-held{retained}", studyDirections: true, lattice: lattice, studyHandoffs: true);
        }

        LabEdit[] original = SubtreeFixture.Edits(PrefixDistribution.Single);
        var exception = original[^1];
        var exceptionRay = Ray(exception.Position.X - 2, exception.Position.Y + .5, exception.Position.Z + .5, 4);
        foreach (int retained in new[] { 2, 8 })
            MeasureEdits(new(original, [exception with { Kind = LabEditKind.Clear }], [exception],
                [exceptionRay, Ray(-.5, .5, 1.5, 4096), Ray(-.5, .5, .5, 4), exceptionRay]),
                retained, 0, retained, 16, "last-prefix", studyDirections: true, lattice: lattice, studyHandoffs: true);
    }
}
