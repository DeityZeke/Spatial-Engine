namespace SpatialLab;

internal static class CampaignDiagnosticsTests
{
    public static void SnapshotAccounting()
    {
        foreach (var backend in Enum.GetValues<ComparedBackend>())
        {
            var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
            world.SetCell(default, true);
            world.SetCell(new GridPoint(4096, 0, 0), true);
            var initial = world.Publish();
            world.SetCell(new GridPoint(1, 0, 0), true);
            var next = world.Publish();

            var history = new SnapshotAccounting();
            var older = new SnapshotAccounting();
            Account(next, history);
            long current = history.ReservedBytes;
            Account(next, history);
            Check.Equal(current, history.ReservedBytes);

            Account(initial, older);
            Account(initial, history);
            Check.Equal(true, history.ReservedBytes > current);
            if (backend != ComparedBackend.BrickGrid)
                Check.Equal(true, history.ReservedBytes < current + older.ReservedBytes);

            Check.Equal(PointOccupancy.Empty, initial.GetCell(new GridPoint(1, 0, 0)));
            Check.Equal(PointOccupancy.Occupied, next.GetCell(new GridPoint(1, 0, 0)));
        }

        static void Account(ComparedSnapshot snapshot, SnapshotAccounting accounting)
        {
            if (snapshot.Flat is { } flat)
                flat.Account(accounting);
            else
                snapshot.Tree!.Account(accounting);
        }
    }

    public static void UniformAnyTrace()
    {
        foreach (var backend in new[] { ComparedBackend.Octree, ComparedBackend.Wide64 })
        {
            var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
            world.SetBrick(default, new SpatialBlock64(ulong.MaxValue));
            var snapshot = world.Publish();
            var ray = new VoxelRay(new DomainPoint(-1, 0.5, 0.5), new DomainPoint(1, 0, 0), 6);
            var timingTrace = new TreeRayTrace(16, 0, expandUniformAny: false);
            var visualTrace = new TreeRayTrace(16, 16);
            var result = snapshot.Query(ray, RayQuery.Any);
            Check.Equal(result, TreeRayTraversal.Query(snapshot.Tree!, ray, RayQuery.Any, trace: timingTrace));
            Check.Equal(result, TreeRayTraversal.Query(snapshot.Tree!, ray, RayQuery.Any, trace: visualTrace));
            Check.Equal(0, timingTrace.TerminalLoads);
            Check.Equal(1, visualTrace.TerminalLoads);
            Check.Equal(true, visualTrace.LocalSteps > 0);
        }
    }
}
