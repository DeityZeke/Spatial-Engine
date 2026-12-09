namespace SpatialLab;

internal sealed partial class Campaign
{
    private void PathReads()
    {
        foreach (int depth in new[] { 2, 3, 4, 5, 8, 12, 19, 30 })
        {
            long width = 1L << depth;
            Read("chain", depth, depth, [new(-width + 1, 1, 1), new(width / 2 + 1, 1, 1), new(width + 1, 9, 9)],
                new(width / 2 + 1, 1, 1));
        }

        foreach (int count in new[] { 4, 16, 64, 256 })
        foreach (bool spread in new[] { false, true })
        {
            GridPoint[] points = [.. Enumerable.Range(0, count).Select(i =>
                new GridPoint((i & 15) * (spread ? 224 : 4) + 1, (i >> 4) * (spread ? 224 : 4) + 1, 1)),
                new(-4095, 9, 9), new(4097, 9, 9)];
            Read(spread ? "dispersed" : "clustered", count, 12, points, new(1, 1, 1));
        }

        long last = DomainLattice.MaxFinestCoordinateExclusive - 3;
        Read("extreme", 30, 30, [new(last, 1, 1), new(last - (1L << 30), 9, 9)], new(last, 1, 1));

        void Read(string name, int axis, int depth, GridPoint[] points, GridPoint hit)
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var world = World(lattice);
            long baseline = GC.GetTotalMemory(true);
            var reference = new LabReference();
            var edits = points.Select(p => Occupy(p.X, p.Y, p.Z)).ToArray();
            Apply(world, edits);
            reference.Apply(edits);
            var snapshot = world.Publish();
            var hitRay = Ray(hit.X - 1.5, 1.5, 1.5, 6);
            var insideMiss = Ray(hit.X - 1.5, 2.5, 1.5, 6);
            var prefixMiss = Ray(hit.X - 1.5, 5.5, 1.5, 6);
            var missPoint = hit with { Y = 5 };
            Check(snapshot.GetCell(hit) == reference.GetCell(hit), name);
            Check(snapshot.GetCell(missPoint) == reference.GetCell(missPoint), name);
            Measure(name + "-hit-point", axis, 16_384, _ => (ulong)snapshot.GetCell(hit), memory: Memory(snapshot, baseline));
            Measure(name + "-miss-point", axis, 16_384, _ => (ulong)snapshot.GetCell(missPoint));
            foreach (var (label, ray) in new[] { ("hit", hitRay), ("inside-miss", insideMiss), ("prefix-miss", prefixMiss) })
            {
                var expected = reference.Query(ray, RayQuery.Closest);
                CheckRay(expected, snapshot.Query(ray, RayQuery.Closest), RayQuery.Closest, name + label);
                Measure(name + "-" + label, axis, 4096, _ => Hash(snapshot.Query(ray, RayQuery.Closest)),
                    Trace(snapshot, ray, RayQuery.Closest));
            }
            if (snapshot.Tree is not null)
            {
                int cap = Math.Max(0, depth - 3);
                int budget = Math.Max(1, (depth - 2) / 2);
                Measure(name + "-inspection-cap", axis, 4096, _ => Hash(snapshot.Query(hitRay, RayQuery.Closest, cap)),
                    Trace(snapshot, hitRay, RayQuery.Closest, cap));
                Measure(name + "-work-cap", axis, 4096, _ => Hash(snapshot.Query(hitRay, RayQuery.Closest, budget: budget)),
                    Trace(snapshot, hitRay, RayQuery.Closest, budget: budget));
            }
        }
    }

    private void PathMutations()
    {
        foreach (int depth in new[] { 5, 12, 19, 30 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            for (int bit = 0; bit < depth - 2; bit += Math.Max(1, (depth - 2) / 4))
                Split("split-L" + (depth - 2 - bit), depth, [(4L << bit, 0L)], lattice, 0);
        }

        foreach (int roots in new[] { 4, 16, 64 })
            Split("scattered-splits", roots, Enumerable.Range(0, roots).Select(i => (i * 4096L + 64, i * 4096L)).ToArray(), Lattice, 8);

        void Split(string name, int axis, (long Target, long Anchor)[] positions, DomainLattice lattice, int retain)
        {
            LabEdit[] add = positions.Select(p => Occupy(p.Target, 0, 0)).ToArray();
            LabEdit[] initial = [.. positions.Select(p => Occupy(p.Anchor, 0, 0)), .. add];
            var fixture = new EditFixture(initial, add.Select(e => e with { Kind = LabEditKind.Clear }).ToArray(), add,
                [Ray(-1, .5, .5, 6), Ray(positions[0].Target - 1, .5, .5, 6), Ray(0, 1.5, .5, 5), Ray(-2, .5, .5, 12)]);
            MeasureEdits(fixture, axis, 0, retain, 16, name, studyDirections: true, lattice: lattice);
        }
    }
}
