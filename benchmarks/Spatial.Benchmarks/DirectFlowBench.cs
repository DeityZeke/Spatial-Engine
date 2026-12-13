using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private delegate void PositionBatch(ReadOnlySpan<DomainPoint> input, Span<Vector3> output);

    private static void MeasureDirectFlow(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        bool scatter = scene == "scattered", extreme = scene == "depth30", configurable = scene == "anisotropic";
        bool consumer = scene == "showcase" && count == 16;
        bool dense = profile == "dense", tree = profile is "explicit" or "compressed";
        bool direct = !(dense || tree);
        var lattice = scatter ? new DomainLattice(30, 6, 5, 7) : configurable ? new(30, 7, 5, 6) : new(30, 8, 8, 8);
        int ownerDepth = scatter ? 2 : extreme ? 0 : configurable ? 2 : 4;
        int limit = scatter ? 8 : extreme ? 30 : configurable ? 7 : 8;
        int relative = limit - ownerDepth;
        var root = new CellAddress(LocalFlowRoot, default, 0);
        var owner = new CellAddress(root.Root, extreme ? default : new(1, 1, 1), ownerDepth);
        var source = FlowSource.Uniform(lattice, LocalFlowBase, scatter || extreme ? null : root);
        var prevailing = new FlowField(source, ownerDepth, limit, limit);
        var authored = Author();
        var lookup = authored.ToDictionary(e => e.Address);
        var bounds = lattice.GetBounds(owner);
        var extent = lattice.GetCellSize(ownerDepth);
        var points = authored.Select(e => lattice.GetCenter(e.Address)).ToArray();
        var editPoint = points[0];
        var editValue = Oracle(editPoint, lookup);
        LocalFlowField? emptyTree = tree ? new(prevailing, profile == "explicit" ? LocalFlowLayout.Explicit : LocalFlowLayout.Compressed) : null;
        DirectFlowField? emptyDirect = direct ? new(prevailing, profile switch
        {
            "scan" => DirectFlowLayout.Scan, "mask" => DirectFlowLayout.DepthMask, "compact" => DirectFlowLayout.Compact,
            _ => throw new ArgumentException(profile)
        }) : null;
        var denseData = dense ? Bake() : [];
        long allocated = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
        object field = Build();
        double coldNs = ToNs(Stopwatch.GetTimestamp() - start);
        long coldBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var sample = Sampler(field);
        var batch = field switch
        {
            DirectFlowField f => (PositionBatch)f.SamplePositions,
            LocalFlowField f => f.SamplePositions,
            FlowSource f => f.SamplePositions,
            _ => throw new InvalidOperationException()
        };
        int copies = count > 4096 ? 3 : count > 1024 ? 8 : 24;
        var live = new object[copies];
        long beforeLive = GC.GetTotalMemory(true);
        for (int i = 0; i < copies; i++) live[i] = Build();
        double managed = (GC.GetTotalMemory(true) - beforeLive) / (double)copies;
        GC.KeepAlive(live);
        var backing = Backing(field);
        var memory = new { backing.StructuralBytes, backing.Storage, ManagedLiveBytes = managed, ColdAllocatedBytes = coldBytes,
            PriorSourceBytes = source.RawBackingBytes, AuthoredInputBytes = authored.Length * Unsafe.SizeOf<FlowEdit>(),
            CookedDenseBytes = denseData.Length * Unsafe.SizeOf<Vector3>(), CopyCount = copies,
            DirectEntryStride = DirectFlowStorage.EntryStride, GeneralStride = Unsafe.SizeOf<DirectFlowRecord>(), CompactStride = Unsafe.SizeOf<CompactFlowRecord>() };
        var hash = WindHash(editValue);
        rows.Add(new("P01", "first-build", count, 1, Hex(hash), [coldNs], [coldBytes], 0, 0, 0, [], null, memory));
        MeasureApp(rows, "P01", "build-and-read", count, count > 4096 ? 2 : 8, _ => WindHash(Read(Build(), editPoint)), _ => hash, memory: memory);

        const int requests = 8192;
        var coherent = new DomainPoint[requests];
        var shuffled = new DomainPoint[requests];
        var random = new Random(67231);
        int width = 1 << relative;
        for (int i = 0; i < requests; i++)
        {
            if (scatter || extreme)
            {
                int slot = i % points.Length;
                coherent[i] = points[slot];
                var nearby = authored[random.Next(points.Length)].Address;
                shuffled[i] = i % 4 == 0 ? lattice.GetCenter(nearby with { Local = nearby.Local with { X = nearby.Local.X ^ 1 } })
                    : lattice.GetCenter(nearby);
                continue;
            }
            coherent[i] = lattice.GetCenter(Fine(i % width, (i / width) % width, (i / width / width) % width));
            shuffled[i] = i % 4 == 0 && !dense && scene != "dense" ? lattice.GetCenter(new(root.Root, default, ownerDepth))
                : i % 2 == 0 ? points[random.Next(points.Length)] : lattice.GetCenter(Fine(random.Next(width), random.Next(width), random.Next(width)));
        }
        Run("coherent", coherent);
        Run("shuffled", shuffled);

        if (!dense)
        {
            ulong sum = 0; int seen = 0;
            Action<CellAddress, FlowOperationKind, Vector3> consume = (cell, kind, value) => { sum += OperationHash(cell, kind, value); seen++; };
            ulong exact = 0;
            foreach (var e in authored) exact += OperationHash(e.Address, Kind(e), e.Value);
            exact = Mix(exact, (uint)authored.Length);
            MeasureApp(rows, "P03", "authored-iteration", count, count > 4096 ? 4 : 64, _ =>
            {
                sum = 0;
                seen = 0;
                if (field is LocalFlowField a) a.VisitOperations(consume);
                else ((DirectFlowField)field).VisitOperations(consume);
                return Mix(sum, (uint)seen);
            }, _ => exact, new { AuthoredRecords = authored.Length });
            if (scatter || extreme || scene == "dense" || scene == "showcase" && count is 1 or 16 or 128)
                MeasureEdits();
        }
        if (consumer)
        {
            var moving = new DomainPoint[10_000];
            var initial = new DomainPoint[moving.Length];
            WindAdvection.Initialize(initial, bounds, 778);
            const int steps = 8;
            var expected = Replay(pos => Oracle(pos, lookup));
            var expectPositions = moving.ToArray();
            Check(expected == Replay(sample) && expectPositions.AsSpan().SequenceEqual(moving), "exact showcase tracer replay");
            MeasureApp(rows, "P05", "consumer-tracers", moving.Length, 8, _ => Replay(sample), _ => expected, new { Steps = steps, Samples = steps * moving.Length });

            ulong Replay(Func<DomainPoint, Vector3> read)
            {
                initial.CopyTo(moving, 0);
                for (int step = 0; step < steps; step++)
                for (int i = 0; i < moving.Length; i++)
                    moving[i] = WindAdvection.Step(moving[i], read(moving[i]), bounds, extent, .125);
                ulong result = 0;
                foreach (var position in moving) result = Mix(result, WindPointHash(position));
                return result;
            }
        }

        object Build() => emptyTree is not null ? emptyTree.Apply(authored) :
            emptyDirect is not null ? emptyDirect.Apply(authored) : FlowSource.Full(lattice, owner, new(limit, limit, limit), denseData);
        static Func<DomainPoint, Vector3> Sampler(object state) => state switch
        {
            LocalFlowField f => f.Sample, DirectFlowField f => f.Sample, FlowSource f => f.Sample, _ => throw new InvalidOperationException()
        };
        static Vector3 Read(object state, DomainPoint p) => state switch
        {
            LocalFlowField f => f.Sample(p), DirectFlowField f => f.Sample(p), FlowSource f => f.Sample(p), _ => throw new InvalidOperationException()
        };
        static object Apply(object state, FlowEdit edit) => state switch
        {
            LocalFlowField f => f.Apply([edit]), DirectFlowField f => f.Apply([edit]), _ => throw new InvalidOperationException()
        };
        static (long StructuralBytes, object? Storage) Backing(object state)
        {
            if (state is LocalFlowField f) { var data = LocalFlowField.MeasureStorage([f]); return (data.PayloadBytes, data); }
            if (state is DirectFlowField d) { var data = DirectFlowField.MeasureStorage([d]); return (data.StructuralBytes, data); }
            return (((FlowSource)state).RawBackingBytes, null);
        }

        void Run(string pattern, DomainPoint[] input)
        {
            var expected = input.Select(p => Oracle(p, lookup)).ToArray();
            var output = new Vector3[input.Length];
            batch(input, output);
            Check(expected.AsSpan().SequenceEqual(output), "complete direct-flow oracle");
            object? work = null;
            if (field is DirectFlowField view)
            {
                long depths = 0, tested = 0, hits = 0, indexedHits = 0, absentOwners = 0, populated = 0;
                foreach (var p in input)
                {
                    var observation = view.Inspect(p);
                    depths += observation.DepthLookups;
                    tested += observation.RecordTests;
                    hits += observation.Observation.Total;
                    if (observation.DepthLookups > 0) indexedHits += observation.Observation.Total;
                    populated += BitOperations.PopCount(observation.PopulatedDepths);
                    if (!observation.Observation.HasLocalBacking) absentOwners++;
                }
                work = new { Requests = input.Length, DepthLookups = depths, LinearRecordTests = tested, Matched = hits,
                    MissingOwners = absentOwners, PopulatedDepthsObserved = populated, RejectedDepthLookups = depths - indexedHits };
            }
            else if (field is LocalFlowField local) work = ObserveRouting(local, input);
            MeasureApp(rows, "P02", pattern + "-point", count, input.Length, i => WindHash(sample(input[i])), i => WindHash(expected[i]), work, memory);
            ulong proof = FlowProof(expected);
            MeasureApp(rows, "P02", pattern + "-bulk", count, 12, _ => { batch(input, output); return FlowProof(output); }, _ => proof);
        }

        void MeasureEdits()
        {
            var old = authored[0];
            var change = old with { Value = new(-5, 2, -1) };
            var after = new Dictionary<CellAddress, FlowEdit>(lookup) { [change.Address] = change };
            var fork = lattice.Resolve(lattice.GetCenter(old.Address), limit);
            if (fork == old.Address) fork = fork with { Local = fork.Local with { X = fork.Local.X ^ 1 } };
            if (lookup.ContainsKey(fork)) fork = new(new(15, -4, 7), default, limit);
            if (source.Region is not null && fork.Root != root.Root) fork = new(root.Root, default, limit);
            var add = new FlowEdit(fork, FlowEditKind.SetAbsolute, Vector3.Zero);
            var inserted = Apply(field, add);
            var insertionPoint = lattice.GetCenter(fork);
            Mutation("replace-local", field, change, editPoint, Oracle(editPoint, after), editValue);
            Mutation("insert-local", field, add, insertionPoint, Vector3.Zero, Oracle(insertionPoint, lookup));
            Mutation("remove-local", inserted, new(fork, FlowEditKind.RemoveOperation), insertionPoint, Oracle(insertionPoint, lookup), Vector3.Zero);

            var history = new object[9];
            history[0] = field;
            for (int i = 1; i < history.Length; i++)
            {
                var edit = change with { Value = change.Value with { Y = i } };
                history[i] = Apply(history[i - 1], edit);
                after[edit.Address] = edit;
                Check(Read(history[i], editPoint) == Oracle(editPoint, after), "retained replacement evidence");
            }
            ulong check = history.Aggregate(0UL, (h, v) => Mix(h, WindHash(Read(v, editPoint))));
            object retained = field is LocalFlowField
                ? LocalFlowField.MeasureStorage(history.Cast<LocalFlowField>().ToArray())
                : DirectFlowField.MeasureStorage(history.Cast<DirectFlowField>().ToArray());
            const int historyCopies = 12;
            var probeHistory = new object[historyCopies * 8];
            long historicalStart = GC.GetTotalMemory(true);
            for (int i = 0; i < probeHistory.Length; i++)
            {
                int slot = i % 8;
                var input = slot == 0 ? field : probeHistory[i - 1];
                probeHistory[i] = Apply(input, change with { Value = change.Value with { Y = slot + 1 } });
            }
            double extraLive = (GC.GetTotalMemory(true) - historicalStart) / (double)historyCopies;
            GC.KeepAlive(probeHistory);
            MeasureApp(rows, "P04", "eight-held-reads", count, 32, _ => history.Aggregate(0UL, (h, v) => Mix(h, WindHash(Read(v, editPoint)))),
                _ => check, memory: new { Original = backing.Storage, Retained = retained, ExtraManagedLiveBytes = extraLive });

            void Mutation(string name, object state, FlowEdit edit, DomainPoint p, Vector3 revised, Vector3 previous)
            {
                var proofs = new List<object>(11);
                for (int i = 0; i < 12; i++)
                {
                    if (state is DirectFlowField d)
                    {
                        _ = d.ApplyWithDiagnostics([edit], out var w);
                        if (i != 0) proofs.Add(new { TotalNs = ToNs(w.TotalTicks), ValidationNs = ToNs(w.ValidationTicks), LayoutNs = ToNs(w.LayoutTicks),
                            DirectoryNs = ToNs(w.DirectoryTicks), w.DirectoryBytes, w.ValidationRecords, w.CopiedEntries, w.TouchedBuckets, w.AncestorProbes });
                    }
                    else
                    {
                        _ = ((LocalFlowField)state).ApplyWithDiagnostics([edit], out var w);
                        if (i != 0) proofs.Add(FlowEditMetrics(w));
                    }
                }
                ulong proof = Mix(WindHash(revised), WindHash(previous));
                MeasureApp(rows, "P04", name, count, count > 4096 ? 16 : 64, _ =>
                    Mix(WindHash(Read(Apply(state, edit), p)), WindHash(Read(state, p))), _ => proof, new { Diagnostics = proofs });
            }
        }

        Vector3 Oracle(DomainPoint samplePosition, Dictionary<CellAddress, FlowEdit> values)
        {
            // Direct address proof with an independent authored map and explicit per-operation Float32 rounding.
            var finest = lattice.Resolve(samplePosition, limit);
            var result = LocalFlowBase;
            for (int depth = ownerDepth; depth <= limit; depth++)
            {
                long widthAtDepth = 1L << (limit - depth);
                var target = new CellAddress(finest.Root,
                    new(finest.Local.X / widthAtDepth, finest.Local.Y / widthAtDepth, finest.Local.Z / widthAtDepth), depth);
                if (!values.TryGetValue(target, out var op)) continue;
                result = op.Kind == FlowEditKind.SetAbsolute ? op.Value : new((float)((double)result.X + op.Value.X),
                    (float)((double)result.Y + op.Value.Y), (float)((double)result.Z + op.Value.Z));
            }
            return result;
        }

        Vector3[] Bake()
        {
            int side = 1 << relative;
            var data = new Vector3[side * side * side];
            for (int z = 0; z < side; z++)
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
                data[(z * side + y) * side + x] = Oracle(lattice.GetCenter(Fine(x, y, z)), lookup);
            return data;
        }

        CellAddress Fine(int x, int y, int z) => new(owner.Root, new((owner.Local.X << relative) + x,
            (owner.Local.Y << relative) + y, (owner.Local.Z << relative) + z), limit);

        FlowEdit[] Author()
        {
            if (scatter) return Enumerable.Range(0, count).Select(i => new FlowEdit(
                new(new(-17L * i - 1, i & 127, -2), new(i & 15, (i >> 4) & 15, 0), 8),
                FlowEditKind.SetDelta, new(i % 17 + 1, i % 4, -3))).ToArray();
            if (extreme)
            {
                var center = new CellAddress(owner.Root, new(8068321, 470011, 670039991), limit);
                return Enumerable.Range(0, count).Select(i =>
                {
                    int depth = i == 0 ? 30 : i * 3;
                    int shift = 30 - depth;
                    return new FlowEdit(new(center.Root, new(center.Local.X >> shift, center.Local.Y >> shift, center.Local.Z >> shift), depth),
                        i == 0 ? FlowEditKind.SetAbsolute : FlowEditKind.SetDelta, new(-3, i % 7, 1));
                }).ToArray();
            }

            var result = new List<FlowEdit>(count);
            if (scene != "dense" && count >= 4)
            {
                result.Add(new(owner, FlowEditKind.SetDelta, new(-2, 0, 1)));
                result.Add(new(lattice.GetChild(owner, 6), FlowEditKind.SetAbsolute, new(0, -.5f, 3)));
                result.Add(new(lattice.GetChild(lattice.GetChild(owner, 6), 2), FlowEditKind.SetDelta, new(1, -.25f, 2)));
            }
            int side = 1 << relative;
            for (int i = 0; result.Count < count; i++)
            {
                int cell = (i * 729 + 89) & (side * side * side - 1);
                result.Add(new(Fine(cell % side, cell / side % side, cell / (side * side)),
                    i % 5 == 0 ? FlowEditKind.SetAbsolute : FlowEditKind.SetDelta, new(i % 9 - 2, i % 5 * .25f, 1)));
            }
            return result.ToArray();
        }
    }

    private static FlowOperationKind Kind(FlowEdit edit) => edit.Kind == FlowEditKind.SetAbsolute ? FlowOperationKind.Absolute : FlowOperationKind.Additive;
    private static ulong OperationHash(CellAddress cell, FlowOperationKind kind, Vector3 value)
    {
        ulong x = Mix((ulong)cell.Root.X, (ulong)cell.Local.X);
        ulong y = Mix((ulong)cell.Root.Y, (ulong)cell.Local.Y);
        ulong z = Mix((ulong)cell.Root.Z, (ulong)cell.Local.Z);
        return Mix(Mix(Mix(x, y), z), Mix((uint)(cell.Depth * 8 + (int)kind), WindHash(value)));
    }
}
