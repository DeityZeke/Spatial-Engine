using SpatialLab;

internal static class RecordingTests
{
    public static void Profiles()
    {
        // The copy visitor's bit order belongs to the wrapped backing.
        var wideGrid = new DomainLattice(6, 6, 6, 6);
        var wide = new WsvtWorld(wideGrid, WsvtLayout.Paged);
        GridPoint target = new(2, 0, 0);
        wide.StageCell(target, true);
        var direct = new OccupancyView(wide.Publish());
        var recorded = new OccupancyView(new OccupancyRayRecording(direct,
            (_, _, _, _, _, _) => throw new InvalidOperationException("Unexpected cast")));
        var word = wideGrid.ResolveFinest(target, 4);
        var points = new GridPoint[1];
        Check.Equal(direct.CopyOccupied(word, points), recorded.CopyOccupied(word, points));
        Check.Equal(target, points[0]);

        List<string> failures = [];
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var lattice = new DomainLattice(5, 5, 5, 5);
            var owner = new OccupancyWorld(lattice, profile);
            owner.StageCell(default, true);
            var source = owner.Publish();
            int calls = 0;
            var ray = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 3);
            var expected = source.Cast(ray, RayQuery.Closest, 5, 100);
            var wrapped = new OccupancyView(new OccupancyRayRecording(source, (input, query, depth, work, revision, result) =>
            {
                calls++;
                if (!input.Equals(ray) || query != RayQuery.Closest || depth != 5 || work != 100 ||
                    revision != source.Revision || !result.Equals(expected)) failures.Add($"{profile} callback");
            }));
            owner.StageCell(default, false);
            owner.Publish();
            var address = lattice.ResolveFinest(default, 2);
            void Check(string test, Func<bool> ok)
            {
                try { if (!ok()) failures.Add($"{profile} {test}"); }
                catch (Exception ex) { failures.Add($"{profile} {test} {ex.GetType().Name}"); }
            }
            Check("profile", () => wrapped.Profile == profile && wrapped.Lattice == lattice &&
                wrapped.Revision == source.Revision && wrapped.GetCell(default) == PointOccupancy.Occupied);
            Check("capability", () => wrapped.SupportsRegionalCells == source.SupportsRegionalCells);
            Check("classify", () => wrapped.Classify(address).Equals(source.Classify(address)) &&
                wrapped.Classify(address, 3, 1).Equals(source.Classify(address, 3, 1)));
            if (source.SupportsRegionalCells)
            {
                Check("count", () => wrapped.CountOccupied(address) == source.CountOccupied(address) &&
                    wrapped.CountOccupied(address, 1) == source.CountOccupied(address, 1));
                Check("presence", () => wrapped.HasOccupied(address) == source.HasOccupied(address));
                GridPoint[] a = [new(-1, -1, -1)], b = [new(-2, -2, -2)];
                Check("copy", () => wrapped.CopyOccupied(address, a) == source.CopyOccupied(address, b) && a[0] == b[0]);
            }
            else
            {
                foreach (var view in new[] { source, wrapped })
                {
                    Check(view.SharesPublicationWith(source) ? "bare rejection" : "wrapped rejection", () =>
                    {
                        try { view.CountOccupied(address); return false; }
                        catch (NotSupportedException error)
                        {
                            if (!error.Message.Contains(nameof(OccupancyView.CountOccupied)))
                                failures.Add(error.Message);
                            return true;
                        }
                    });
                }
            }
            Check("cast", () => calls == 0 && wrapped.Cast(ray, RayQuery.Closest, 5, 100).Equals(expected) && calls == 1);
        }
        if (failures.Count > 0) throw new InvalidOperationException(string.Join(" | ", failures));
    }
}
