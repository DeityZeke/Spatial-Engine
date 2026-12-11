namespace SpatialLab;

internal static class ParentColumnTests
{
    public static void Refinements()
    {
        var slots = new SiblingNode[64];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = new(0xFFFFUL >> (i & 15), 1UL << (i & 3), new object());
        foreach (var mode in new[] { TreePageMode.ParentPacked, TreePageMode.ParentTiled })
        for (int count = 1; count <= 64; count++)
        {
            var work = new TreeUpdateWork();
            var record = ParentColumns.Create(slots.AsSpan(0, count), mode, null, ref work);
            int presence = 0, full = 0;
            for (int i = 0; i < count; i++)
            {
                Check.Equal(slots[i].Presence, record.ReadPresence(i));
                Check.Equal(slots[i].Full, record.ReadFull(i));
                Check.Equal(slots[i].Children, record.ReadLink(i));
                presence += System.Numerics.BitOperations.PopCount(slots[i].Presence);
                full += System.Numerics.BitOperations.PopCount(slots[i].Full);
            }
            Check.Equal(presence, record.CountPreparedMasks(false));
            Check.Equal(presence + full, record.CountPreparedMasks(true));
        }

        var lattice = new DomainLattice(6, 6, 6, 6);
        var row = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentHybridFields);
        var single = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentHybridSingle);
        var ray = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 48);
        var referenceTrace = new TreeRayTrace(128, 64, expandUniformAny: true);
        var candidateTrace = new TreeRayTrace(128, 64, expandUniformAny: true);
        var variants = RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables;
        var address = lattice.ResolveFinest(default, 1);
        TreeSnapshot? held = null;
        for (int phase = 0; phase < 4; phase++)
        {
            foreach (var world in new[] { row, single })
                switch (phase)
                {
                    case 0: world.SetBrick(default, new(1)); break;
                    case 1: world.SetNonresident(default); world.SetBrick(new GridPoint(1, 0, 0), new(1)); break;
                    case 2: world.SetBrick(default, default); break;
                    case 3: world.SetBrick(new GridPoint(1, 0, 0), default); break;
                }
            var control = row.Publish();
            var actual = single.Publish();
            var a = new SnapshotAccounting();
            var b = new SnapshotAccounting();
            control.Account(a);
            actual.Account(b);
            Check.Equal(phase is 0 or 2 ? 16L : 0L,
                a.ReservedBytes + a.GroupHeaderEstimateBytes - b.ReservedBytes - b.GroupHeaderEstimateBytes);
            if (phase == 0)
                held = actual;
            Check.Equal(PointOccupancy.Occupied, held!.GetCell(default));
            foreach (var option in new[] { RayOptions.Scalar, variants })
            foreach (var query in Enum.GetValues<RayQuery>())
            foreach (int cap in new[] { 0, 3, 5, 6 })
            foreach (int budget in new[] { 0, 1, 4, int.MaxValue })
            {
                Check.Equal(control.Classify(address, cap, budget), actual.Classify(address, cap, budget));
                Check.Equal(TreeRayTraversal.Query(control, ray, query, cap, budget, referenceTrace, option),
                    TreeRayTraversal.Query(actual, ray, query, cap, budget, candidateTrace, option));
                Check.Equal(referenceTrace.ChildTests, candidateTrace.ChildTests);
                Check.Equal(referenceTrace.LocalSteps, candidateTrace.LocalSteps);
                Check.Equal(true, referenceTrace.Steps.SequenceEqual(candidateTrace.Steps));
            }
        }
        Check.Equal(0, single.Published.Memory.Roots);
        Check.Throws<ArgumentOutOfRangeException>(() => new ParentFieldCursor(new SingleResidentTerminal(new(1))).Terminal(1));
    }

    public static void Kernel()
    {
        foreach (var mode in Enum.GetValues<TreePageMode>().Where(mode => ParentColumnWriter.Enabled(mode) && !ParentColumnWriter.UsesPaths(mode)))
        {
            foreach (var layout in Enum.GetValues<TreeLayout>())
            foreach (int depth in new[] { 2, 5, 7 })
                Replay(mode, layout, depth);
            Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(new(6, 6, 6, 6), TreeLayout.Octree,
                pages: mode, compress: true));
            ShareColumns(mode);
        }
        Check.Throws<OverflowException>(() => TreePage.CheckedOffset(65_536));
        var (writer, retired) = RetireRecord();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check.Equal(false, retired.IsAlive);
        Check.Equal(0, writer.Published.Memory.Roots);
        GC.KeepAlive(writer);
    }

    private static void Replay(TreePageMode mode, TreeLayout layout, int depth)
    {
        var lattice = new DomainLattice(depth, depth, depth, depth);
        var original = new HierarchicalBrickGrid(lattice, layout, incremental: true);
        var writer = new HierarchicalBrickGrid(lattice, layout, pages: mode,
            directory: depth == 5 ? RootDirectoryMode.Hash64 : RootDirectoryMode.Flat);
        int width = 1 << depth;
        var reference = new LabReference();
        var random = new Random(83176);
        var held = new Queue<(TreeSnapshot Control, TreeSnapshot Column)>();
        for (int batch = 0; batch < 18; batch++)
        {
            for (int k = 0; k < 64; k++)
            {
                var cell = new GridPoint(batch % 2 == 0 ? -width + (k & 3) * 4 : (k & 3) * 4,
                    ((k >> 2) & 3) * 4, (k >> 4) * 4);
                var brick = BrickCoordinates.OfCell(cell);
                if (batch % 4 == 0 && k % 3 == 0)
                {
                    writer.SetNonresident(brick);
                    original.SetNonresident(brick);
                    reference.Apply([new LabEdit(LabEditKind.NonresidentBrick, brick)]);
                    continue;
                }
                int pattern = random.Next(3);
                ulong mask = pattern == 0 ? 0UL : pattern == 1 ? ulong.MaxValue : 1UL << random.Next(64);
                writer.SetBrick(brick, new(mask));
                original.SetBrick(brick, new(mask));
                reference.Apply([new LabEdit(LabEditKind.EmptyBrick, brick)]);
                for (int b = 0; b < 64; b++)
                    if ((mask & (1UL << b)) != 0)
                        reference.Apply([new LabEdit(LabEditKind.Occupy, TreeCoordinates.ChildMin(cell, b, 0))]);
            }
            var before = original.Publish();
            var after = writer.Publish();
            var accounting = new SnapshotAccounting();
            after.Account(accounting);
            Check.Equal(before.Bounds, after.Bounds);
            Check.Equal(before.Memory.NodeBytes, after.Memory.NodeBytes);
            Check.Equal(after.Memory.NodeBytes, accounting.NodeBytes);
            Check.Equal(after.Memory.TerminalBytes, accounting.TerminalBytes);
            Check.Equal(reference.OccupiedVoxels, after.Memory.OccupiedVoxels);
            held.Enqueue((before, after));
            if (held.Count > (batch < 10 ? 2 : 8))
                held.Dequeue();
            for (int i = 0; i < 20; i++)
            {
                var cell = new GridPoint(random.Next(-width, width), random.Next(16), random.Next(16));
                var address = lattice.ResolveFinest(cell, i % (depth + 1));
                Check.Equal(reference.GetCell(cell), after.GetCell(cell));
                Check.Equal(reference.Classify(lattice.GetFinestBounds(address)), after.Classify(address).Occupancy);
                var ray = new VoxelRay(new(-width - .5, cell.Y + .5, cell.Z + .5), new(1, i % 2 * .0625, 0), width * 2.0 + 4);
                foreach (var query in Enum.GetValues<RayQuery>())
                {
                    Check.Equal(reference.Query(ray, query), TreeRayTraversal.Query(after, ray, query));
                    foreach (var history in held)
                    {
                        int cap = i % (depth + 1), budget = i % 4 == 0 ? 0 : i + 1;
                        Check.Equal(history.Control.Classify(address, cap, budget), history.Column.Classify(address, cap, budget));
                        Check.Equal(TreeRayTraversal.Query(history.Control, ray, query, cap, budget),
                            TreeRayTraversal.Query(history.Column, ray, query, cap, budget));
                    }
                }
            }
        }
        Parallel.ForEach(held, old =>
        {
            for (int i = 0; i < 8; i++)
                Check.Equal(old.Control.GetCell(new GridPoint(i - 4, i, i)), old.Column.GetCell(new GridPoint(i - 4, i, i)));
        });
    }

    private static void ShareColumns(TreePageMode mode)
    {
        var lattice = new DomainLattice(6, 6, 6, 6);
        var tree = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, pages: mode);
        for (int i = 0; i < 8; i++)
        {
            var key = TreeCoordinates.ChildMin(default, i, 3);
            tree.SetBrick(key, new(3));
        }
        var before = tree.Publish();
        var parent = RootGroup(before);
        var views = new AggregateReader(AggregateIdentity.Backing, 1024);
        var footprint = new CellAddress(default, default, 0);
        var initial = views.Read(new AggregateView(before), footprint, AggregateKind.Moments, out _);
        if (ParentColumnWriter.Layout(mode) == TreePageMode.ParentTiled)
            Check.Equal(true, parent.Presence.IsEmpty);
        else
            Check.Equal(8, parent.Presence.Length);
        Span<ulong> masks = stackalloc ulong[8];
        Span<ulong> full = stackalloc ulong[8];
        parent.CopyMasks(masks, full);
        for (int rank = 0; rank < 8; rank++)
            Check.Equal(parent.Read(rank).Presence, masks[rank]);
        Check.Throws<IndexOutOfRangeException>(() => parent.Read(8));

        tree.SetBrick(default, new(5));
        var after = tree.Publish();
        var edited = RootGroup(after);
        Check.Equal(true, ReferenceEquals(parent.PresenceBacking, edited.PresenceBacking));
        Check.Equal(true, ReferenceEquals(parent.FullBacking, edited.FullBacking));
        Check.Equal(true, ReferenceEquals(parent.Children[7], edited.Children[7]));
        var next = views.Read(new AggregateView(after), footprint, AggregateKind.Moments, out var work);
        Check.Equal(initial.Occupied, next.Occupied);
        Check.Equal(true, work.ChildHits > 0);
        tree.SetBrick(default, new(1));
        tree.SetBrick(default, new(5));
        Check.Equal(edited, RootGroup(tree.Publish()));
        tree.SetBrick(default, new(0));
        var moved = tree.Publish();
        Check.Equal(7, RootGroup(moved).Count);
        Check.Equal(true, ReferenceEquals(edited.Children[7], RootGroup(moved).Children[6]));
        using var start = new Barrier(2);
        var reader = Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 64; i++)
            {
                Check.Equal(PointOccupancy.Occupied, before.GetCell(default));
                Check.Equal(PointOccupancy.Empty, moved.GetCell(default));
            }
        });
        start.SignalAndWait();
        for (int i = 0; i < 16; i++)
        {
            tree.SetBrick(default, new(i % 2 == 0 ? 5UL : 0UL));
            tree.Publish();
        }
        reader.GetAwaiter().GetResult();
        var shallow = new HierarchicalBrickGrid(new(4, 4, 4, 4), TreeLayout.Octree, pages: mode);
        for (int i = 0; i < 8; i++)
            shallow.SetBrick(TreeCoordinates.ChildMin(default, i, 1), new(5));
        var partial = RootGroup(shallow.Publish());
        shallow.SetBrick(default, new(ulong.MaxValue));
        var fullTile = RootGroup(shallow.Publish());
        Check.Equal(mode == TreePageMode.ParentSeparate, ReferenceEquals(partial.PresenceBacking, fullTile.PresenceBacking));
        Check.Equal(false, ReferenceEquals(partial.FullBacking, fullTile.FullBacking));

        static ParentColumns RootGroup(TreeSnapshot tree)
        {
            Check.Equal(true, tree.TryGetSibling(default, out var root));
            return (ParentColumns)root.Cursor.Branch(0).Children;
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid Writer, WeakReference Retired) RetireRecord()
    {
        var lattice = new DomainLattice(6, 6, 6, 6);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, pages: TreePageMode.ParentPacked);
        writer.SetBrick(default, new(1));
        var snapshot = writer.Publish();
        snapshot.TryGetSibling(default, out var root);
        var weak = new WeakReference(root.Cursor.Branch(0).Children);
        writer.SetBrick(default, default);
        writer.Publish();
        return (writer, weak);
    }

    public static void Prepared()
    {
        foreach (int width in new[] { 8, 64 })
        {
            short[] transfer = [2, 9];
            var copiedColumn = PreparedColumn.Create(width, 5, 1, transfer);
            transfer[0] = -30;
            Check.Equal(2, copiedColumn.Value(0, new NumericContext(4, AggregateProvider.Create(2))));
            var view = PreparedFixture.Create(8, width, mixed: true);
            var baseContext = new NumericContext(17, AggregateProvider.Create(-3));
            var arr = new int[view.ParentCount * 8 * width];
            var original = Oracle(view, baseContext, width);
            Check.Equal(original, PreparedConsumption.Addresses(view, baseContext));
            Check.Equal(original, PreparedConsumption.Indexed(view, baseContext));
            Check.Equal(original, PreparedConsumption.Segmented(view, baseContext));
            Check.Equal(original, PreparedConsumption.CopyOneAtATime(view, baseContext, arr));
            Check.Equal(original, PreparedConsumption.Reduce(arr.AsSpan(0, PreparedConsumption.Gather(view, baseContext, arr))));
            Check.Equal(false, view.Parent(0).Child(2)!.Primary.TryBorrowDense(out _));
            Check.Equal(true, view.Parent(0).Child(4)!.Primary.TryBorrowDense(out var span));
            Check.Equal(width, span.Length);
            Check.Equal(PreparedFixture.Value(0, 4, 0), span[0]);
            var buffer = new PreparedBuffer(view.ParentCount, width, PreparedIdentity.Column, PreparedDestination.Stable);
            Check.Equal(64, buffer.Refresh(view, false, baseContext).Refreshed);
            var unrelated = view.SetValue(0, 4, secondary: true, 0, -33, absolute: false);
            Check.Equal(0, buffer.Refresh(unrelated, false, baseContext).Refreshed);
            var one = unrelated.SetValue(0, 4, secondary: false, 0, 12, absolute: true);
            Check.Equal(1, buffer.Refresh(one, false, baseContext).Refreshed);
            Check.Equal(12, buffer.Values[4 * width]);
            var ignored = baseContext with { Provider = baseContext.Provider.ChangeUnrelated() };
            Check.Equal(0, buffer.Refresh(one, false, ignored).Refreshed);
            var effective = ignored with { Base = 22, Provider = ignored.Provider.SetDelta(-8) };
            Check.Equal(48, buffer.Refresh(one, false, effective).Refreshed);
            Check.Equal(12, buffer.Values[4 * width]);
            foreach (var parent in one.Parents)
            foreach (var child in parent.Children)
                Check.Equal(child.Primary.RelativeSum(baseContext), child.Primary.RelativeSum(effective));
            Check.Equal(original, PreparedConsumption.Segmented(view, baseContext));

            foreach (var identity in Enum.GetValues<PreparedIdentity>())
            {
                var packed = new PreparedBuffer(view.ParentCount, width, identity, PreparedDestination.Packed);
                packed.Refresh(view, false, baseContext);
                var removed = view.Replace(0, 0, null);
                Check.Equal(63, packed.Refresh(removed, false, baseContext).Refreshed);
                Check.Equal(PreparedConsumption.Indexed(removed, baseContext), PreparedConsumption.Reduce(packed.Values));
            }
            Check.Throws<ArgumentOutOfRangeException>(() => view.Parent(0).Child(-1));
            Check.Throws<ArgumentOutOfRangeException>(() => view.Parent(0).Child(4)!.Primary.Value(width, baseContext));
            Check.Throws<ArgumentException>(() => PreparedColumn.Create(width, 3, 4, new short[] { 1, 2 }));
            Check.Throws<ArgumentException>(() => buffer.Refresh(view, true, baseContext));
        }
    }

    private static NumericReduction Oracle(PreparedSnapshot view, NumericContext context, int width)
    {
        NumericReduction reduction = default;
        for (int p = 0; p < view.ParentCount; p++)
        for (int key = 1; key < 8; key++)
        for (int i = 0; i < width; i++)
        {
            bool stored = key >= 3 && (key % 2 == 0 || i % 8 is 0 or 2 or 5 && (i < 8 || i % 8 == 5));
            bool absolute = stored && i % 8 == 4;
            int value = key == 2 ? p % 19 : (absolute ? 0 : 14) + (stored ? (p * 13 + key * 3 + i * 7) % 97 - 48 : 0);
            reduction.Add(value * context.Scale);
        }
        return reduction;
    }
}
