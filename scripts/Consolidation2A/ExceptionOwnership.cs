using N = Spatial.Next;

namespace Baseline;

static partial class Program
{
    // One lifecycle observation, outside timing. Hold all five states through the final check.
    static void ExceptionOwnership()
    {
        foreach (int depth in new[] { 4, 6, 8, 20 })
        {
            int edge = 1 << depth;
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var root = lattice.ResolveFinest(default, 0);
            var source = new OccupancyWorld(lattice, OccupancyProfile.Uniform);
            GridPoint far = new(edge - 1, edge - 1, edge - 1);
            long start = Bytes();
            source.StageCell(far, true);
            var island = source.Publish();
            source.StageRegion(root, OccupancyAuthority.Occupied);
            var full = source.Publish();
            source.StageCell(default, false);
            var cavity = source.Publish();
            source.StageCell(far, false);
            var two = source.Publish();
            source.StageRegion(root, OccupancyAuthority.Occupied);
            var restored = source.Publish();
            long uniformTraffic = Bytes() - start;
            Check(island.GetCell(far) == Occupied && island.GetCell(default) == Empty &&
                  full.Classify(root).Occupancy == RegionOccupancy.Full &&
                  cavity.GetCell(default) == Empty && cavity.GetCell(far) == Occupied &&
                  two.GetCell(default) == Empty && two.GetCell(far) == Empty &&
                  restored.Classify(root).Occupancy == RegionOccupancy.Full, "uniform exceptions");
            Log(new { kind = "uniformHistory", edge, uniformTraffic });
            if (depth > 8) continue;

            var next = new N.OccupancyWorld();
            N.GridPoint end = new(edge - 1, edge - 1, edge - 1);
            start = Bytes();
            next.Set(end, N.PointOccupancy.Occupied);
            var a = next.Publish();
            void Fill()
            {
                for (int z = 0; z < edge; z += 16)
                    for (int y = 0; y < edge; y += 16)
                        for (int x = 0; x < edge; x += 16)
                            next.Replace(new(x, y, z), 16, N.PointOccupancy.Occupied);
            }
            Fill();
            var b = next.Publish();
            next.Set(default, N.PointOccupancy.Empty);
            var c = next.Publish();
            next.Set(end, N.PointOccupancy.Empty);
            var d = next.Publish();
            Fill();
            var e = next.Publish();
            long traffic = Bytes() - start;
            long volume = (long)edge * edge * edge;
            foreach (var (view, expected) in new[] { (a, 1L), (b, volume), (c, volume - 1), (d, volume - 2), (e, volume) })
            {
                long cells = 0;
                for (int z = 0; z < edge; z += 16)
                    for (int y = 0; y < edge; y += 16)
                        for (int x = 0; x < edge; x += 16)
                        {
                            var (count, gap) = view.Count(new(x, y, z), 16);
                            Check(!gap, "exception coverage");
                            cells += count;
                        }
                Check(cells == expected, "exception count");
                var state = view.Measure();
                Log(new { kind = "tileHistory", edge, view.Revision, cells, state.Regions, state.Payload, state.DirectoryBytes });
            }
            Check(a.GetCell(end) == N.PointOccupancy.Occupied && c.GetCell(default) == N.PointOccupancy.Empty &&
                  c.GetCell(end) == N.PointOccupancy.Occupied && d.GetCell(end) == N.PointOccupancy.Empty, "held exceptions");
            Log(new { kind = "tileTraffic", edge, traffic });
        }
    }
}
