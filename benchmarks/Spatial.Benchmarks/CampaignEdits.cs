using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private sealed record EditFixture(LabEdit[] Initial, LabEdit[] Remove, LabEdit[] Restore, VoxelRay[] Rays);
    private sealed record PhaseSamples(double[] StageNs, double[] PublishNs, double[] QueryNs,
        double[] EditToVisibleNs, double[] QueryNsPerRay, double[] StageBytes, double[] PublishBytes, double[] QueryBytes);

    private void Edits(bool mixed)
    {
        if (mixed)
        {
            foreach (string locality in new[] { "local", "scattered" })
            foreach (int batch in new[] { 1, 16 })
            {
                var fixture = MakeEditFixture(locality, batch);
                foreach (int ratio in new[] { 1, 16, 128, 1024 })
                    MeasureEdits(fixture, ratio, batch * ratio, 0, ratio >= 128 ? 8 : 16,
                        $"{locality}-batch{batch}");
            }

            foreach (string locality in new[] { "local", "scattered" })
            {
                const int batch = 16;
                var fixture = MakeEditFixture(locality, batch, far: true);
                foreach (int ratio in new[] { 1, 16, 128, 1024 })
                    MeasureEdits(fixture, ratio, batch * ratio, 0, ratio >= 128 ? 8 : 16,
                        $"long-{locality}-batch{batch}");
            }
            return;
        }

        foreach (string kind in new[] { "first-last", "parent-stays-mixed", "repeated-brick", "door", "excavate" })
        {
            var fixture = MakeEditFixture(kind, 1);
            MeasureEdits(fixture, fixture.Remove.Length, 0, 0, 16, kind);
        }
        foreach (string locality in new[] { "local", "scattered" })
        foreach (int batch in new[] { 1, 4, 16, 64, 256 })
            MeasureEdits(MakeEditFixture(locality, batch), batch, 0, 0, 16, locality);
        var retained = MakeEditFixture("scattered", 16);
        MeasureEdits(retained, 4, 0, 4, 16, "scattered-retain");
        MeasureEdits(retained, 8, 0, 8, 16, "scattered-retain");
    }

    private void CompositionEditMix()
    {
        const int batch = 16;
        bool pageReaders = pages is TreePageMode.TwoLevels or TreePageMode.UpperCompressedPages;
        foreach (string locality in new[] { "local", "scattered" })
        {
            var shortRays = MakeEditFixture(locality, batch);
            foreach (int ratio in new[] { 16, 128 })
                MeasureEdits(shortRays, ratio, batch * ratio, 0, ratio >= 128 ? 8 : 16, $"{locality}-batch{batch}");

            var longRays = MakeEditFixture(locality, batch, far: true);
            foreach (int ratio in new[] { 1, 16, 128, 1024 })
                MeasureEdits(longRays, ratio, batch * ratio, 0, ratio >= 128 ? 8 : 16, $"long-{locality}-batch{batch}",
                    studyHandoffs: pageReaders);
        }
    }

    private static EditFixture MakeEditFixture(string kind, int batch, bool far = false)
    {
        // All point mutations alternate between two authored states, including the retained-reader cases.
        LabEdit[] background = [.. Enumerable.Range(0, 512).Select(i => Occupy(4 * i, 32, 0))];
        var targets = kind switch
        {
            "first-last" => new[] { new GridPoint(4096, 0, 0) },
            "parent-stays-mixed" => [new GridPoint(1, 32, 0)],
            "repeated-brick" => Enumerable.Range(1, 15).Select(i => new GridPoint(i % 4, 32 + i / 4, 0)).ToArray(),
            "door" => Enumerable.Range(0, 16).Select(i => new GridPoint(8, i % 4, i / 4)).ToArray(),
            "excavate" => Enumerable.Range(0, 256).Select(i => new GridPoint(8 + i % 16, i / 16 % 4, i / 64)).ToArray(),
            "local" => Enumerable.Range(0, batch).Select(i => new GridPoint(i * 4 + 1, 32, 0)).ToArray(),
            "scattered" => Enumerable.Range(0, batch).Select(i => new GridPoint(i % 16 * 4096 + i / 16 * 4 + 1, 32, 0)).ToArray(),
            _ => throw new ArgumentException("Unknown edit fixture.", nameof(kind))
        };
        var restore = targets.Select(p => new LabEdit(LabEditKind.Occupy, p)).ToArray();
        var remove = targets.Select(p => new LabEdit(LabEditKind.Clear, p)).ToArray();
        // Short in-brick, long late-hit and miss rays. The fourth ray crosses the edited region.
        int last = far ? 3075 : 387;
        VoxelRay[] rays = [Ray(-1, 0.5, 0.5, 4), Ray(4, 1.5, 1.5, last - 1), Ray(4, 2.5, 2.5, last - 1),
            kind is "local" or "scattered" or "parent-stays-mixed" or "repeated-brick"
                ? Ray(0.75, 32.5, 0.5, 6) : Ray(4, 0.5, 0.5, 24)];
        LabEdit[] initial = [.. background, Occupy(0, 0, 0), Occupy(last, 1, 1), .. restore];
        return new EditFixture(initial, remove, restore, rays);
    }

    private void MeasureEdits(EditFixture fixture, int axis, int queries, int retained, int publications, string name,
        bool studyDirections = false, DomainLattice? lattice = null, bool studyHandoffs = false)
    {
        long baseline = GC.GetTotalMemory(true);
        var world = World(lattice);
        Apply(world, fixture.Initial);
        var initial = world.Publish();
        var memory = Memory(initial, baseline);
        var readerRays = studyHandoffs ? fixture.Rays.Select(ray => Trace(initial, ray, RayQuery.Closest)).ToArray() : null;
        ulong parity = ValidateEdits(world, fixture, publications);
        var diagnostic = EditMemory(world, fixture, retained, publicationStudy);

        var ring = new ComparedSnapshot[retained];
        var ns = new double[Samples];
        var bytes = new double[Samples];
        var phases = new PhaseSamples(new double[Samples], new double[Samples], new double[Samples],
            new double[Samples], new double[Samples], new double[Samples], new double[Samples], new double[Samples]);
        var removalNs = studyDirections ? new double[Samples] : null;
        var restorationNs = studyDirections ? new double[Samples] : null;
        ulong checksum = 0;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            Array.Clear(ring);
            ulong hash = 14695981039346656037UL;
            long removalTicks = 0;
            long stage = 0, publish = 0, query = 0, stageBytes = 0, publishBytes = 0, queryBytes = 0;
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < publications; i++)
            {
                if (retained > 0)
                    ring[i % retained] = world.Published;
                long t0 = Stopwatch.GetTimestamp();
                long a0 = GC.GetAllocatedBytesForCurrentThread();
                Apply(world, (i & 1) == 0 ? fixture.Remove : fixture.Restore);
                long t1 = Stopwatch.GetTimestamp();
                long a1 = GC.GetAllocatedBytesForCurrentThread();
                var snapshot = world.Publish();
                long t2 = Stopwatch.GetTimestamp();
                long a2 = GC.GetAllocatedBytesForCurrentThread();
                for (int j = 0; j < queries; j++)
                    hash = Mix(hash, Hash(snapshot.Query(fixture.Rays[(i * queries + j) & 3], RayQuery.Closest, options: rayOptions)));
                long t3 = Stopwatch.GetTimestamp();
                long a3 = GC.GetAllocatedBytesForCurrentThread();
                hash = Mix(hash, (ulong)snapshot.OccupiedVoxels);

                if (studyDirections && (i & 1) == 0)
                    removalTicks += t2 - t0;
                stage += t1 - t0;
                publish += t2 - t1;
                query += t3 - t2;
                stageBytes += a1 - a0;
                publishBytes += a2 - a1;
                queryBytes += a3 - a2;
            }
            long elapsed = Stopwatch.GetTimestamp() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            GC.KeepAlive(ring);
            if (sample == -Warmups)
                checksum = hash;
            else
                Check(hash == checksum, $"edit checksum {name}/{axis}");
            if (sample < 0)
                continue;
            ns[sample] = ToNs(elapsed) / publications;
            bytes[sample] = (double)allocated / publications;
            if (studyDirections)
            {
                removalNs![sample] = ToNs(removalTicks) / (publications / 2);
                restorationNs![sample] = ToNs(stage + publish - removalTicks) / (publications / 2);
            }
            phases.StageNs[sample] = ToNs(stage) / publications;
            phases.PublishNs[sample] = ToNs(publish) / publications;
            phases.QueryNs[sample] = queries == 0 ? 0 : ToNs(query) / publications;
            phases.EditToVisibleNs[sample] = ToNs(stage + publish) / publications;
            phases.QueryNsPerRay[sample] = queries == 0 ? 0 : ToNs(query) / (publications * queries);
            phases.StageBytes[sample] = (double)stageBytes / publications;
            phases.PublishBytes[sample] = (double)publishBytes / publications;
            phases.QueryBytes[sample] = (double)queryBytes / publications;
        }
        _results.Add(new Result(name, axis, publications, Hex(Mix(checksum, parity)), ns, bytes,
            new { Edits = fixture.Remove.Length, QueriesPerPublication = queries, Retained = retained, Phases = phases, RemovalNs = removalNs,
                RestorationNs = restorationNs, Diagnostic = diagnostic, ReaderRays = readerRays }, memory));
    }

    private ulong ValidateEdits(ComparisonWorld world, EditFixture fixture, int publications)
    {
        var reference = new LabReference();
        reference.Apply(fixture.Initial);
        var history = new List<(ComparedSnapshot Snapshot, long Revision, BrickRayResult[] Rays, bool Occupied)>();
        ulong hash = 14695981039346656037UL;
        for (int i = 0; i < publications; i++)
        {
            var prior = world.Published;
            bool restore = (i & 1) != 0;
            var edits = restore ? fixture.Restore : fixture.Remove;
            Apply(world, edits);
            Check(world.Published == prior, "publication visibility");
            reference.Apply(edits);
            var snapshot = world.Publish();
            Check(snapshot.Revision == prior.Revision + 1, "publication revision");
            foreach (var edit in edits)
            {
                var sample = edit.Kind is LabEditKind.NonresidentBrick or LabEditKind.EmptyBrick
                    ? BrickCoordinates.MinCell(edit.Position) : edit.Position;
                Check(snapshot.GetCell(sample) == reference.GetCell(sample), $"published {edit}");
                hash = Mix(hash, (ulong)edit.Kind);
                hash = Mix(hash, (ulong)edit.Position.X);
                hash = Mix(hash, (ulong)edit.Position.Y);
                hash = Mix(hash, (ulong)edit.Position.Z);
            }
            Check(reference.OccupiedVoxels == snapshot.OccupiedVoxels, "published voxel count");
            var expected = fixture.Rays.Select(r => reference.Query(r, RayQuery.Closest)).ToArray();
            history.Add((snapshot, snapshot.Revision, expected, restore));
        }

        foreach (var (snapshot, revision, expected, occupied) in history)
        {
            Check(snapshot.Revision == revision, "historical revision");
            foreach (var edit in fixture.Restore)
            {
                var point = edit.Kind == LabEditKind.NonresidentBrick ? BrickCoordinates.MinCell(edit.Position) : edit.Position;
                var target = !occupied ? PointOccupancy.Empty : edit.Kind == LabEditKind.NonresidentBrick
                    ? PointOccupancy.Nonresident : PointOccupancy.Occupied;
                Check(snapshot.GetCell(point) == target, "historical point");
            }
            for (int i = 0; i < expected.Length; i++)
            {
                CheckRay(expected[i], snapshot.Query(fixture.Rays[i], RayQuery.Closest, options: rayOptions), RayQuery.Closest, "historical ray");
                hash = Mix(hash, Hash(expected[i]));
            }
        }
        return hash;
    }

    private static object EditMemory(ComparisonWorld world, EditFixture fixture, int retained, bool publicationStudy)
    {
        var ring = new ComparedSnapshot[retained];
        long sampledStage = 0, sampledPublish = 0, finalReserved = 0, removed = 0;
        int copiedShards = 0, rebuildRoots = 0, rebuildBricks = 0, buildNodes = 0;
        int pagesWritten = 0, pageArraysReused = 0, pathSplits = 0, pathMerges = 0;
        int virtualHeadsExpanded = 0, scratchBranchSlots = 0, pagePrefixBindings = 0;
        long pageBytesWritten = 0;
        int rewrittenBranchGroups = 0, rewrittenTerminalGroups = 0, branchSlots = 0, terminalSlots = 0, changedMasks = 0,
            unchangedMasks = 0, paths = 0, terminals = 0, groupsReused = 0, dirtyRoots = 0, boundsNodes = 0,
            earliestStable = int.MaxValue, deepestStable = -1, deepestChanged = -1;
        long directoryEntries = 0, directoryBytes = 0, copiedReferences = 0, directoryRootsScanned = 0;
        int changedPartitions = 0, sharedPartitions = 0, summariesScanned = 0;
        var trace = publicationStudy ? new TreePublicationTrace() : null;
        long initialManaged = GC.GetTotalMemory(true);
        world.TracePublication(trace);
        for (int i = 0; i < 2 * (retained + 1); i++)
        {
            bool restoring = (i & 1) != 0;
            var prior = world.Published;
            if (retained > 0)
                ring[i % retained] = prior;

            Apply(world, restoring ? fixture.Restore : fixture.Remove);
            sampledStage = Math.Max(sampledStage, GC.GetTotalMemory(false) - initialManaged);
            var snapshot = world.Publish();
            sampledPublish = Math.Max(sampledPublish, GC.GetTotalMemory(false) - initialManaged);
            if (snapshot.Flat is { } flat)
                copiedShards += flat.ChangedShards(prior.Flat!);
            else
            {
                var work = snapshot.Tree!.Publication;
                rebuildRoots += work.RebuiltRoots;
                rebuildBricks += work.BricksRebuilt;
                buildNodes += work.NodesBuilt;
                var directory = work.Directory;
                directoryEntries += directory.EntriesCopied;
                directoryBytes += directory.EntrySlotBytesCopied;
                copiedReferences += directory.ReferencesCopied;
                directoryRootsScanned += directory.PartitionRootsScanned;
                changedPartitions += directory.PartitionsChanged;
                sharedPartitions += directory.PartitionsShared;
                summariesScanned += directory.GlobalPartitionSummariesScanned;
                var copied = work.Incremental;
                pathSplits += copied.PathSplits;
                pathMerges += copied.PathMerges;
                virtualHeadsExpanded += copied.VirtualHeadsExpanded;
                scratchBranchSlots += copied.ScratchBranchSlots;
                pagePrefixBindings += copied.PagePrefixBindings;
                pagesWritten += copied.PagesWritten;
                pageBytesWritten += copied.PageBytesWritten;
                pageArraysReused += copied.PageArraysReused;
                rewrittenBranchGroups += copied.BranchGroupsWritten;
                rewrittenTerminalGroups += copied.TerminalGroupsWritten;
                branchSlots += copied.BranchSlotsWritten;
                terminalSlots += copied.TerminalSlotsWritten;
                changedMasks += copied.ChangedMasks;
                unchangedMasks += copied.UnchangedMasks;
                paths += copied.PathsVisited;
                terminals += copied.TerminalsChanged;
                boundsNodes += copied.BoundsNodesVisited;
                dirtyRoots += work.DirtyRoots;
                groupsReused += work.ReusedGroups;
                if (copied.PathsVisited > 0)
                {
                    earliestStable = Math.Min(earliestStable, copied.FirstUnchangedLevel);
                    deepestStable = Math.Max(deepestStable, copied.DeepestUnchangedLevel);
                    deepestChanged = Math.Max(deepestChanged, copied.DeepestChangedLevel);
                }
            }
            if (i < 2)
            {
                var accounting = new SnapshotAccounting();
                Account(snapshot, accounting);
                if (restoring)
                    finalReserved = accounting.ReservedBytes;
                else
                    removed = accounting.ReservedBytes;
            }
        }

        world.TracePublication(null);
        var (current, historical, indexHistorical) = RetainedStorage(world.Published, ring);
        long held = GC.GetTotalMemory(true);
        Array.Clear(ring);
        long released = GC.GetTotalMemory(true);
        int iterations = 2 * (retained + 1);
        return new
        {
            CurrentReservedBytes = current, HistoricalExtraReservedBytes = historical,
            HistoricalIndexBytes = indexHistorical,
            RemovedStateReservedBytes = removed, RefilledStateReservedBytes = finalReserved,
            ReservedBytesRecoveredOnRemoval = finalReserved - removed, ManagedReclaimedAfterReleaseBytes = held - released,
            MaxSampledStageManagedIncreaseBytes = sampledStage, MaxSampledPostPublishManagedIncreaseBytes = sampledPublish,
            CopiedShardDirectoriesPerPublication = (double)copiedShards / iterations,
            RootsRebuiltPerPublication = (double)rebuildRoots / iterations,
            BricksRebuiltPerPublication = (double)rebuildBricks / iterations,
            NodesBuiltPerPublication = (double)buildNodes / iterations,
            Incremental = new
            {
                TerminalsChanged = (double)terminals / iterations, PathsVisited = (double)paths / iterations,
                DirtyRoots = (double)dirtyRoots / iterations, GroupsReused = (double)groupsReused / iterations,
                TerminalGroupsWritten = (double)rewrittenTerminalGroups / iterations,
                BranchGroupsWritten = (double)rewrittenBranchGroups / iterations,
                BranchSlotsWritten = (double)branchSlots / iterations, TerminalSlotsWritten = (double)terminalSlots / iterations,
                ChangedMasks = (double)changedMasks / iterations, UnchangedMasks = (double)unchangedMasks / iterations,
                BoundsNodesVisited = (double)boundsNodes / iterations,
                PathSplits = (double)pathSplits / iterations, PathMerges = (double)pathMerges / iterations,
                VirtualHeadsExpanded = (double)virtualHeadsExpanded / iterations,
                ScratchBranchSlots = (double)scratchBranchSlots / iterations,
                PagePrefixBindings = (double)pagePrefixBindings / iterations,
                PagesWritten = (double)pagesWritten / iterations,
                PageBytesWritten = (double)pageBytesWritten / iterations,
                PageArraysReused = (double)pageArraysReused / iterations,
                ShallowestStableLevel = earliestStable == int.MaxValue ? (int?)null : earliestStable,
                DeepestStableLevel = deepestStable < 0 ? (int?)null : deepestStable,
                DeepestChangedLevel = deepestChanged < 0 ? (int?)null : deepestChanged
            },
            Directory = new
            {
                EntriesCopied = (directoryEntries + (trace?.DirectoryRootsCopied ?? 0)) / (double)iterations,
                EntrySlotBytesCopied = (directoryBytes + (trace?.DirectoryRootsCopied ?? 0) * 40L) / (double)iterations,
                ReferencesCopied = copiedReferences / (double)iterations,
                PartitionsChanged = (double)changedPartitions / iterations,
                PartitionsShared = (double)sharedPartitions / iterations,
                PartitionRootsScanned = directoryRootsScanned / (double)iterations,
                GlobalPartitionSummariesScanned = (double)summariesScanned / iterations
            },
            Instrumented = trace is null ? null : new
            {
                StageLookupNs = ToNs(trace.StageLookupTicks) / iterations,
                StageTerminalNs = ToNs(trace.StageTerminalTicks) / iterations,
                StagePendingNs = ToNs(trace.StagePendingTicks) / iterations,
                StageRootCopyNs = ToNs(trace.StageRootCopyTicks) / iterations,
                StageBricksCopied = (double)trace.StageBricksCopied / iterations,
                EditOrderingNs = ToNs(trace.EditOrderingTicks) / iterations,
                LocalUpdateNs = ToNs(trace.LocalUpdateTicks) / iterations,
                SummaryNs = ToNs(trace.SummaryTicks) / iterations,
                RootBoundsNs = ToNs(trace.RootBoundsTicks) / iterations,
                RootLookupNs = ToNs(trace.RootLookupTicks) / iterations,
                RootIndexNs = ToNs(trace.RootIndexTicks) / iterations,
                RootIndexAllocatedBytes = (double)trace.RootIndexAllocatedBytes / iterations,
                RootIndexNodesBuilt = (double)trace.RootIndexNodesBuilt / iterations,
                RootMembershipChanges = (double)trace.RootMembershipChanges / iterations,
                RootReplaceNs = ToNs(trace.RootReplaceTicks) / iterations,
                DirectorySummaryNs = ToNs(trace.DirectorySummaryTicks) / iterations,
                SnapshotCreateNs = ToNs(trace.SnapshotCreateTicks) / iterations,
                DirectoryCopyNs = ToNs(trace.DirectoryCopyTicks) / iterations,
                SnapshotScanNs = ToNs(trace.SnapshotScanTicks) / iterations,
                DirectoryRootsCopied = (double)trace.DirectoryRootsCopied / iterations,
                GlobalRootsScanned = (double)trace.GlobalRootsScanned / iterations
            }
        };
    }

    private static (long Current, long Historical, long IndexHistorical) RetainedStorage(ComparedSnapshot current, ComparedSnapshot[] ring)
    {
        // Keep the accounting object's strong references out of the subsequent reclamation sample.
        var unique = new SnapshotAccounting();
        Account(current, unique);
        long currentBytes = TrackedBytes(unique);
        long currentIndex = unique.RootIndexBytes + unique.RootIndexHeaders;
        foreach (var snapshot in ring)
            Account(snapshot, unique);
        return (currentBytes, TrackedBytes(unique) - currentBytes, unique.RootIndexBytes + unique.RootIndexHeaders - currentIndex);
    }

    private static long TrackedBytes(SnapshotAccounting accounting) => accounting.ReservedBytes + accounting.GroupHeaderEstimateBytes
        + accounting.PageObjectEstimateBytes + accounting.DirectoryPartitionEstimateBytes + accounting.RootIndexHeaders;
}
