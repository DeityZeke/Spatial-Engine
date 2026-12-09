using SpatialLab;

internal static class ScenarioTests
{
    private static readonly ComparedBackend[] Backends = Enum.GetValues<ComparedBackend>();
    private const int Seed = 0x5A152026;

    public static void ReplayAndPublish()
    {
        foreach (var kind in Enum.GetValues<LabScene>())
        {
            var options = new LabOptions(kind, Density: 43, RemoteBricks: 4);
            var scenario = LabScenario.Generate(options);
            var regenerated = LabScenario.Generate(options);
            Check.Equal(scenario.Fingerprint(), regenerated.Fingerprint());
            Check.Equal(true, scenario.Initial.SequenceEqual(regenerated.Initial));
            Check.Equal(true, scenario.Frames.Zip(regenerated.Frames).All(pair => pair.First.Edits.SequenceEqual(pair.Second.Edits)));
            var session = new LabSession(scenario);
            Verify(session, scenario.ExpectedInitial);
            for (int i = 0; i < scenario.Frames.Length * 2; i++)
            {
                var before = Backends.Select(session.Snapshot).ToArray();
                var expectedBefore = session.Reference.Query(scenario.Ray, RayQuery.Closest);
                session.Stage();
                session.Stage();
                Verify(session, expectedBefore);
                Check.Equal(true, before.SequenceEqual(Backends.Select(session.Snapshot)));
                session.Publish();
                Verify(session, scenario.Frames[i % scenario.Frames.Length].Expected);
                for (int b = 0; b < before.Length; b++)
                {
                    Check.Equal(before[b].Revision + 1, session.Snapshot(Backends[b]).Revision);
                    Check.Equal(expectedBefore, before[b].Query(scenario.Ray, RayQuery.Closest));
                }
                int frames = session.PublishedFrames;
                session.Publish();
                Check.Equal(frames, session.PublishedFrames);
            }
        }
    }

    public static void SeededScenarioParity()
    {
        var random = new Random(Seed);
        foreach (var kind in Enum.GetValues<LabScene>())
        {
            var scenario = LabScenario.Generate(new LabOptions(kind, Width: 24, FinestDepth: 11, Density: 29, Spacing: 11, RemoteBricks: 6, Detail: 5));
            var session = new LabSession(scenario);
            for (int phase = 0; phase <= scenario.Frames.Length; phase++)
            {
                if (phase != 0)
                {
                    session.Stage();
                    session.Publish();
                }

                for (int i = 0; i < 96; i++)
                {
                    var ray = scenario.Ray with
                    {
                        Origin = scenario.Ray.Origin with { Y = random.NextDouble() * 8 - 1, Z = random.NextDouble() * 12 - 4 },
                        Direction = new DomainPoint(1, random.NextDouble() * 0.2 - 0.1, random.NextDouble() * 0.3 - 0.15)
                    };
                    var closest = session.Reference.Query(ray, RayQuery.Closest);
                    var any = session.Reference.Query(ray, RayQuery.Any);
                    foreach (var backend in Backends)
                    {
                        var snap = session.Snapshot(backend);
                        Check.Equal(closest, snap.Query(ray, RayQuery.Closest));
                        Check.Equal(any, snap.Query(ray, RayQuery.Any));
                        int cap = i % (scenario.Lattice.MaxDepth + 1);
                        var capped = snap.Query(ray, RayQuery.Closest, cap, i % 18);
                        if (capped.Proof != RayProof.Unresolved)
                            Check.Equal(closest, capped);
                        if (capped.Candidate is { } candidate)
                            Check.Equal(closest.Candidate, candidate);
                    }
                }
            }
        }
    }

    public static void IndependentScenarioControls()
    {
        var basis = new LabOptions(LabScene.Sparse);
        var original = LabScenario.Generate(basis);
        var extent = LabScenario.Generate(basis with { Spacing = 48 });
        var resident = LabScenario.Generate(basis with { RemoteBricks = 8 });
        var complexity = LabScenario.Generate(basis with { Detail = 8 });
        var coarser = LabScenario.Generate(basis with { FinestDepth = 10 });
        Check.Equal(false, original.Visible == extent.Visible);
        Check.Equal(original.Initial.Length, extent.Initial.Length);
        Check.Equal(original.Visible, resident.Visible);
        Check.Equal(original.Visible, complexity.Visible);
        Check.Equal(original.Initial.Length + 8, resident.Initial.Length);
        Check.Equal(original.Initial.Length + 7, complexity.Initial.Length);
        Check.Equal(new DomainPoint(4, 4, 4), coarser.Lattice.GetCellSize(10));
        Check.Equal(true, original.Initial.SequenceEqual(coarser.Initial));
        Check.Equal(false, LabScenario.Generate(new LabOptions(LabScene.Fragmented, Density: 38, Seed: 5)).Initial.SequenceEqual(
            LabScenario.Generate(new LabOptions(LabScene.Fragmented, Density: 38, Seed: 6)).Initial));
        Check.Throws<ArgumentOutOfRangeException>(() => LabScenario.Generate(basis with { Spacing = 1000 }));
    }

    public static void BoundedInspection()
    {
        var scenario = LabScenario.Generate(new LabOptions(LabScene.Sparse));
        var session = new LabSession(scenario);
        var regions = new SpatialRegion[2048];
        var single = new SpatialRegion[1];
        foreach (var backend in Backends)
        {
            var snap = session.Snapshot(backend);
            var expected = snap.Query(scenario.Ray, RayQuery.Closest);
            var all = Inspect(snap, scenario.Visible, 12, true, regions);
            Check.Equal(false, all.Truncated);
            Check.Equal(true, all.Count > 0);
            var low = Inspect(snap, scenario.Visible, 1, true, regions);
            Check.Equal(true, regions.Take(low.Count).All(region => region.LogicalDepth <= 1));
            if (backend == ComparedBackend.Wide64)
                Check.Equal(true, regions.Take(low.Count).Any(region => region.Kind == SpatialRegionKind.Virtual && region.PhysicalDepth == -1));
            if (backend == ComparedBackend.BrickGrid)
                Check.Equal(0, low.Count);

            var truncated = Inspect(snap, scenario.Visible, 12, true, single);
            Check.Equal(true, truncated.Truncated);
            Check.Equal(expected, snap.Query(scenario.Ray, RayQuery.Closest));
            var trace = new TreeRayTrace(1, 0);
            if (snap.Tree is { } hierarchy)
            {
                Check.Equal(expected, TreeRayTraversal.Query(hierarchy, scenario.Ray, RayQuery.Closest, trace: trace));
                Check.Equal(true, trace.Truncated);
            }

            int count = Inspect(snap, scenario.Visible, 12, false, regions).Count;
            foreach (var entry in regions.Take(count).Where(region => region.Kind is SpatialRegionKind.Terminal or SpatialRegionKind.UniformTerminal))
            {
                Check.Equal(10, entry.LogicalDepth);
                Check.Equal(12, entry.EvidenceDepth);
                Check.Equal(4L, entry.Bounds.Max.X - entry.Bounds.Min.X);
                Check.Equal(entry.Presence, snap.GetBrick(BrickCoordinates.OfCell(entry.Bounds.Min)).Block.Mask);
            }
        }

        session.Stage();
        session.Publish();
        foreach (var backend in Backends)
        {
            var snap = session.Snapshot(backend);
            int length = Inspect(snap, scenario.Visible, 12, false, regions).Count;
            Check.Equal(true, regions.Take(length).Any(region => region.Kind == SpatialRegionKind.Nonresident));
            Check.Equal(RayProof.Unresolved, snap.Query(scenario.Ray, RayQuery.Closest).Proof);
        }
    }

    private static InspectionResult Inspect(ComparedSnapshot snapshot, GridBounds visible, int display,
        bool virtuals, Span<SpatialRegion> regions) => snapshot.Flat is { } flat ? flat.Inspect(visible, display, virtuals, regions)
        : snapshot.Tree!.Inspect(visible, display, virtuals, virtuals, regions);

    private static void Verify(LabSession session, BrickRayResult expected)
    {
        var scenario = session.Scenario;
        var ray = scenario.Ray;
        Check.Equal(expected, session.Reference.Query(ray, RayQuery.Closest));
        int depth = scenario.Lattice.MaxDepth - 1;
        var cell = scenario.Lattice.ResolveFinest(scenario.Sample, depth);
        var occupancy = session.Reference.Classify(scenario.Lattice.GetFinestBounds(cell));
        foreach (var backend in Backends)
        {
            var snap = session.Snapshot(backend);
            Check.Equal(expected, snap.Query(ray, RayQuery.Closest));
            Check.Equal(session.Reference.Query(ray, RayQuery.Any), snap.Query(ray, RayQuery.Any));
            Check.Equal(occupancy, snap.Classify(cell).Occupancy);
        }
    }
}
