using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private readonly record struct InfluenceSample(DomainBounds Bounds, Vector3 Value);

    private static void MeasureActiveFlow(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        const double stepSeconds = .125;
        const int steps = 8, requests = 8192;
        bool idle = scene == "idle", single = scene == "single", moving = scene is "moving" or "anisotropic", anisotropic = scene == "anisotropic";
        bool resident = scene.StartsWith("resident", StringComparison.Ordinal);
        bool scattered = scene == "scattered";
        bool demo = idle || moving || scene == "clustered";
        var lattice = anisotropic ? new DomainLattice(30, 7, 5, 6) : new(30, 8, 8, 8);
        int ownerDepth = anisotropic ? 2 : 4, limit = anisotropic ? 7 : 8;
        var extent = lattice.GetCellSize(ownerDepth);
        var fine = lattice.GetCellSize(limit);
        var region = new CellAddress(default, default, 0);
        var authored = new LocalFlowField(new(FlowSource.Uniform(lattice, new(2, .125f, .5f), region), ownerDepth, limit, limit),
            LocalFlowLayout.Compressed);
        var layout = profile == "explicit" ? LocalFlowLayout.Explicit : LocalFlowLayout.Compressed;
        var activeCount = idle ? 0 : resident ? scene switch { "resident-1" => (count + 99) / 100, "resident-10" => (count + 9) / 10, _ => count } : count;
        if (moving) activeCount = 2;
        var seed = new DisturbanceEdit[idle ? 0 : count];
        for (int i = 0; i < seed.Length; i++)
        {
            int ownerIndex = scattered ? i : resident ? i / 64 : 0;
            var cell = FineCell(ownerIndex, scattered ? 0 : i % 64);
            if (moving && i == 0) cell = lattice.Resolve(lattice.GetCenter(cell), ownerDepth + 1);
            var vector = i % 2 == 0 ? new Vector3(.5f, 0, 1) : new Vector3(0, .5f, -1);
            seed[i] = DisturbanceEdit.Set(i, new(cell, vector, 1 + i % 5 * .25, i < activeCount ? .5 : 0));
        }
        if (moving)
        {
            seed[1] = DisturbanceEdit.Set(1, new(seed[0].Disturbance!.Value.Cell, new(-1, 0, 0), .5, -1));
            seed[2] = DisturbanceEdit.Set(2, new(FineCell(0, 35), Vector3.UnitY, .75, 0));
        }
        if (single)
            seed[0] = DisturbanceEdit.Set(0, new(lattice.Resolve(new DomainPoint(150, 44, 201), limit), Vector3.UnitZ, 1, -1));
        int authoredCells = moving ? 24 : idle || single ? 0 : scene == "clustered" ? 256 : 64;
        if (authoredCells > 0)
        {
            var authoredEdits = new FlowEdit[authoredCells];
            for (int i = 0; i < authoredEdits.Length; i++)
            {
                var cell = FineCell(scattered ? i : 0, scattered ? 1 : i + 1);
                authoredEdits[i] = new(cell, i % 7 == 0 ? FlowEditKind.SetAbsolute : FlowEditKind.SetDelta,
                    i % 7 == 0 ? default : new(-.25f, .5f, 0));
            }
            authored = authored.Apply(authoredEdits);
        }

        var bounds = new DomainBounds(default, new(extent.X * (moving ? 3 : 2), extent.Y, extent.Z));
        var size = bounds.Max;
        var inputs = new DomainPoint[requests];
        var output = new Vector3[requests];
        WindAdvection.Initialize(inputs, bounds, 791);
        for (int i = 0; i < inputs.Length && seed.Length > 0; i += 2)
            inputs[i] = lattice.GetCenter(seed[(i / 2) % seed.Length].Disturbance!.Value.Cell);
        var writer = Create();
        var initial = writer.Acquire();
        var seedOracle = new SortedDictionary<long, FlowDisturbance>();
        EditReference(seedOracle, seed, 0);
        var seedInfluence = MaterializeReference(seedOracle);
        var expected = inputs.Select(p => ReferenceSample(p, seedInfluence)).ToArray();
        var proof = FlowProof(expected);
        initial.SamplePositions(inputs, output);
        Check(output.AsSpan().SequenceEqual(expected), "active field initial samples");
        var memory = MeasureMemory();
        MeasureApp(rows, "A01", "point", count, inputs.Length, i => WindHash(initial.Sample(inputs[i])),
            i => WindHash(expected[i]), memory: memory);
        MeasureApp(rows, "A01", "bulk", count, 12, _ =>
        {
            initial.SamplePositions(inputs, output);
            return FlowProof(output);
        }, _ => proof);

        // The recurring case uses a warm writer and advances a fixed active set without placement commands.
        // Movement and retirement are covered by the bounded replay below.
        if (single)
        {
            var position = lattice.GetCenter(seed[0].Disturbance!.Value.Cell);
            var basis = authored.Sample(position);
            ulong expectedLifecycle = Mix(Mix(WindHash(basis + Vector3.UnitZ), WindHash(basis + .75f * Vector3.UnitZ)), WindHash(basis));
            var phases = new ActiveFlowWork();
            for (int i = 0; i < 12; i++) Check(RetireCycle(phases) == expectedLifecycle, "single-source retirement");
            MeasureApp(rows, "A02", "introduce-evolve-retire", count, 32, _ => RetireCycle(null), _ => expectedLifecycle, Work(phases, 36));

            ulong RetireCycle(ActiveFlowWork? work)
            {
                var pulse = new ActiveLocalFlow(authored, layout);
                pulse.Advance(0, seed, work);
                pulse.Publish(work);
                var held = pulse.Acquire();
                pulse.Advance(.25, [], work);
                pulse.Publish(work);
                var midpoint = pulse.Acquire().Sample(position);
                pulse.Advance(.75, [], work);
                pulse.Publish(work);
                Check(pulse.Acquire().DynamicOwners == 0 && pulse.ActiveCount == 0, "retirement releases dynamic owner");
                return Mix(Mix(WindHash(held.Sample(position)), WindHash(midpoint)), WindHash(pulse.Acquire().Sample(position)));
            }
        }
        else if (!moving)
        {
            int changed = seed.Take(activeCount).Select(e => e.Disturbance!.Value.Cell).Distinct().Count();
            ulong updateProof = Mix((uint)activeCount, (uint)changed);
            var phaseWriter = Create();
            var phases = new ActiveFlowWork();
            for (int i = 0; i < 12; i++)
            {
                phaseWriter.Advance(stepSeconds, [], phases);
                phaseWriter.Publish(phases);
            }
            MeasureApp(rows, "A02", "step-and-publish", count, idle ? 1024 : 32, _ =>
            {
                var update = writer.Advance(stepSeconds);
                var pub = writer.Publish();
                return Mix((uint)update.Evolved, (uint)pub.SubmittedEdits);
            }, _ => updateProof, Work(phases, 12));
        }

        if (profile == "compressed" && (scene is "clustered" or "moving"))
        {
            foreach (int queries in new[] { 1, 8, 64, 512, 4096 })
            {
                ulong expectedPublication = HashReads(p => ReferenceSample(p, seedInfluence), queries);
                MeasureApp(rows, "A04", $"initial-hierarchy-read-{queries}", queries, 12, _ =>
                    HashReads(Create().Acquire().Sample, queries), _ => expectedPublication);
                MeasureApp(rows, "A04", $"initial-analytical-read-{queries}", queries, 12, _ =>
                {
                    var states = new SortedDictionary<long, FlowDisturbance>();
                    EditReference(states, seed, 0);
                    var cells = MaterializeReference(states);
                    return HashReads(p => ReferenceSample(p, cells), queries);
                }, _ => expectedPublication);
            }
            if (scene == "clustered") MeasureDirectBacking();
        }

        if (!demo) return;
        var events = new DisturbanceEdit[steps][];
        for (int i = 0; i < steps; i++) events[i] = [];
        if (moving)
        {
            var original = seed[0].Disturbance!.Value;
            events[2] = [DisturbanceEdit.Set(0, original with { Cell = lattice.Resolve(lattice.GetCenter(FineCell(1, 12)), ownerDepth + 1), Strength = 1.125 })];
            events[4] = [DisturbanceEdit.Set(0, original with { Cell = lattice.Resolve(lattice.GetCenter(FineCell(2, 20)), ownerDepth + 1), Strength = 1.25 })];
            events[6] = [DisturbanceEdit.Remove(0), DisturbanceEdit.Remove(2)];
        }

        int[] tracerSizes = scene is "clustered" or "moving" ? [1_000, 10_000] : [1_000];
        foreach (int tracers in tracerSizes)
        {
            var starts = new DomainPoint[tracers];
            var positions = new DomainPoint[tracers];
            var peer = new DomainPoint[tracers / 10];
            WindAdvection.Initialize(starts, bounds, 915);
            var alwaysFresh = References(1);
            if (tracers == 1_000 && profile == "compressed") ReplayCase(1, "static", staticField: true);
            ReplayCase(1, "every-step");
            if (profile is "compressed" or "explicit") ReplayCase(4, "every-four");
            if (scene == "moving" && profile == "compressed") ReplayCase(1, "analytical", analytical: true);

            void ReplayCase(int cadence, string name, bool staticField = false, bool analytical = false)
            {
                var reference = staticField ? Enumerable.Repeat(Array.Empty<InfluenceSample>(), steps).ToArray() : References(cadence);
                var expectedEnd = new DomainPoint[positions.Length];
                var expectedPeer = new DomainPoint[peer.Length];
                ulong expectedReplay = ReferenceReplay(reference);
                positions.CopyTo(expectedEnd, 0);
                peer.CopyTo(expectedPeer, 0);
                ReferenceReplay(alwaysFresh);
                var error = HoldError(reference, alwaysFresh, expectedEnd, positions);
                var phases = new ActiveFlowWork();
                Check(RunReplay(analytical || staticField ? null : phases) == expectedReplay && positions.AsSpan().SequenceEqual(expectedEnd) &&
                    peer.AsSpan().SequenceEqual(expectedPeer), "exact trajectory and held consumer replay");
                MeasureApp(rows, "A03", $"{name}-{tracers}", tracers, 4, _ => RunReplay(null), _ => expectedReplay,
                    new { Tracers = tracers, HeldTracers = peer.Length, Steps = steps, Cadence = cadence, error,
                        Update = analytical || staticField ? null : Work(phases, steps) });

                ulong RunReplay(ActiveFlowWork? work)
                {
                    Reset();
                    if (staticField)
                    {
                        for (int step = 0; step < steps; step++) Trace(positions, authored.Sample);
                        for (int step = 0; step < steps; step += 2) Trace(peer, authored.Sample);
                    }
                    else if (analytical)
                    {
                        var analyticalState = new SortedDictionary<long, FlowDisturbance>();
                        EditReference(analyticalState, seed, 0);
                        for (int step = 0; step < steps; step++)
                        {
                            EditReference(analyticalState, events[step], stepSeconds);
                            var field = MaterializeReference(analyticalState);
                            Trace(positions, p => ReferenceSample(p, field));
                            if (step % 2 == 0) Trace(peer, p => ReferenceSample(p, seedInfluence));
                        }
                    }
                    else
                    {
                        var active = Create();
                        var held = active.Acquire();
                        for (int step = 0; step < steps; step++)
                        {
                            active.Advance(stepSeconds, events[step], work);
                            if ((step + 1) % cadence == 0) active.Publish(work);
                            Trace(positions, active.Acquire().Sample);
                            if (step % 2 == 0) Trace(peer, held.Sample);
                        }
                    }
                    return Trajectories();
                }

                ulong ReferenceReplay(InfluenceSample[][] stages)
                {
                    Reset();
                    for (int step = 0; step < steps; step++)
                    {
                        Trace(positions, p => ReferenceSample(p, stages[step]));
                        if (step % 2 == 0) Trace(peer, p => ReferenceSample(p, staticField ? [] : seedInfluence));
                    }
                    return Trajectories();
                }

                void Reset()
                {
                    starts.CopyTo(positions, 0);
                    starts.AsSpan(0, peer.Length).CopyTo(peer);
                }

                ulong Trajectories()
                {
                    ulong h = 0;
                    foreach (var p in positions) h = Mix(h, WindPointHash(p));
                    foreach (var p in peer) h = Mix(h, WindPointHash(p));
                    return h;
                }
            }
        }

        CellAddress FineCell(int ownerIndex, int index)
        {
            int side = 1 << (limit - ownerDepth);
            int ownersPerAxis = 1 << ownerDepth;
            var p = new DomainPoint((ownerIndex % ownersPerAxis) * extent.X + (index % side + .5) * fine.X,
                (ownerIndex / ownersPerAxis % ownersPerAxis) * extent.Y + (index / side % side + .5) * fine.Y,
                (ownerIndex / ownersPerAxis / ownersPerAxis) * extent.Z + (index / side / side + .5) * fine.Z);
            return lattice.Resolve(p, limit);
        }

        ActiveLocalFlow Create()
        {
            var result = CreateStaged();
            result.Publish();
            return result;
        }

        ActiveLocalFlow CreateStaged()
        {
            var result = new ActiveLocalFlow(authored, layout, profile == "scan", profile == "individual");
            result.Advance(0, seed);
            return result;
        }

        ulong HashReads(Func<DomainPoint, Vector3> read, int queries)
        {
            ulong h = 0;
            for (int i = 0; i < queries; i++) h = Mix(h, WindHash(read(inputs[i])));
            return h;
        }

        void MeasureDirectBacking()
        {
            // The clustered fixture has one distinct fine cell per source. These two already-resolved edit batches
            // isolate backing replacement and one proof read, independently of joint authored validation.
            FlowEdit[] first = DynamicEdits(0), later = DynamicEdits(stepSeconds);
            var field = initial.Dynamic;
            var direct = new DirectFlowField(field.Prevailing, DirectFlowLayout.Compact).Apply(first);
            var probe = inputs[0];
            var firstSource = seed[0].Disturbance!.Value;
            var velocity = firstSource.Direction * (float)(firstSource.Strength + stepSeconds * firstSource.StrengthPerSecond);
            var expected = WindHash(velocity);
            MeasureApp(rows, "A04", "cluster-hierarchy-backing-only", count, 32, _ =>
                WindHash(field.Apply(later).Sample(probe)), _ => expected);
            MeasureApp(rows, "A04", "cluster-compact-backing-only", count, 32, _ =>
                WindHash(direct.Apply(later).Sample(probe)), _ => expected);

            FlowEdit[] DynamicEdits(double seconds) => seed.Select(edit =>
            {
                var source = edit.Disturbance!.Value;
                return new FlowEdit(source.Cell, FlowEditKind.SetDelta,
                    source.Direction * (float)(source.Strength + seconds * source.StrengthPerSecond));
            }).ToArray();
        }

        object MeasureMemory()
        {
            const int copies = 8, predecessors = 8;
            var worlds = new ActiveLocalFlow[copies];
            var history = new ActiveFlowObservation[copies][];
            DisturbanceEdit[] removals = seed.Select(e => DisturbanceEdit.Remove(e.Id)).ToArray();
            long before = GC.GetTotalMemory(true);
            for (int i = 0; i < copies; i++) worlds[i] = CreateStaged();
            long staged = GC.GetTotalMemory(true) - before;
            foreach (var world in worlds) world.Publish();
            long live = GC.GetTotalMemory(true) - before;
            for (int i = 0; i < copies; i++)
            {
                history[i] = new ActiveFlowObservation[predecessors];
                for (int j = 0; j < predecessors; j++)
                {
                    history[i][j] = worlds[i].Acquire();
                    worlds[i].Advance(single ? stepSeconds / 2 : stepSeconds);
                    worlds[i].Publish();
                }
            }
            long extra = GC.GetTotalMemory(true) - before - live;
            var one = ActiveFlowObservation.MeasureStorage([worlds[0].Acquire()]);
            var kept = ActiveFlowObservation.MeasureStorage([worlds[0].Acquire(), .. history[0]]);
            var currentDynamic = LocalFlowField.MeasureStorage([worlds[0].Acquire().Dynamic]);
            var retiredWorld = worlds[0];
            long retireAllocated = GC.GetAllocatedBytesForCurrentThread(), retireStart = Stopwatch.GetTimestamp();
            retiredWorld.Advance(0, removals);
            retiredWorld.Publish();
            double retireNs = ToNs(Stopwatch.GetTimestamp() - retireStart);
            retireAllocated = GC.GetAllocatedBytesForCurrentThread() - retireAllocated;
            var retired = LocalFlowField.MeasureStorage([retiredWorld.Acquire().Dynamic]);
            var caps = retiredWorld.Capacities;
            for (int i = 1; i < worlds.Length; i++) { worlds[i].Advance(0, removals); worlds[i].Publish(); }
            Array.Clear(history);
            long liveRetired = GC.GetTotalMemory(true) - before;
            GC.KeepAlive(worlds);
            GC.KeepAlive(history);
            return new
            {
                ManagedLiveBytes = (double)live / copies, StagedOnlyManagedLive = (double)staged / copies,
                HeldManagedExtra = (double)extra / copies, RetiredManagedLive = (double)liveRetired / copies,
                StructuralBytes = one.PayloadBytes, HistoryBytes = kept.PayloadBytes, AuthoredBytes = LocalFlowField.MeasureStorage([authored]).PayloadBytes,
                DynamicBytes = currentDynamic.PayloadBytes, DynamicOwners = currentDynamic.OwnerEntries, RetiredBytes = retired.PayloadBytes,
                DisturbancePayload = seed.Length * Unsafe.SizeOf<FlowDisturbance>(), ActiveIdPayload = activeCount * sizeof(long),
                DynamicDirectoryBytes = currentDynamic.OwnerKeyBytes + currentDynamic.DirectoryIndexBytes,
                RetireNs = retireNs, RetireAllocated = retireAllocated, SourceCapacity = caps.Sources, ActiveCapacity = caps.Active,
                CellCapacity = caps.Cells, UndoSourceCapacity = caps.UndoSources, UndoCellCapacity = caps.UndoCells,
                SeedDisturbances = seed.Length, ActiveDisturbances = activeCount, ImmutablePredecessors = predecessors
            };
        }

        InfluenceSample[][] References(int cadence)
        {
            var current = new SortedDictionary<long, FlowDisturbance>(seedOracle);
            var values = new InfluenceSample[steps][];
            var held = seedInfluence;
            for (int i = 0; i < steps; i++)
            {
                EditReference(current, events[i], stepSeconds);
                if ((i + 1) % cadence == 0) held = MaterializeReference(current);
                values[i] = held;
            }
            return values;
        }

        InfluenceSample[] MaterializeReference(SortedDictionary<long, FlowDisturbance> state) => state.Values
            .GroupBy(s => s.Cell).OrderBy(g => g.Key.Depth)
            .Select(g => new InfluenceSample(lattice.GetBounds(g.Key),
                g.Aggregate(Vector3.Zero, (sum, s) => sum + new Vector3((float)(s.Direction.X * s.Strength),
                    (float)(s.Direction.Y * s.Strength), (float)(s.Direction.Z * s.Strength))))).ToArray();

        Vector3 ReferenceSample(DomainPoint position, InfluenceSample[] reference)
        {
            Vector3 additional = default;
            foreach (var influence in reference)
            {
                var b = influence.Bounds;
                if (position.X >= b.Min.X && position.X < b.Max.X && position.Y >= b.Min.Y && position.Y < b.Max.Y &&
                    position.Z >= b.Min.Z && position.Z < b.Max.Z) additional += influence.Value;
            }
            var basis = authored.Sample(position);
            return additional == Vector3.Zero ? basis : basis + additional;
        }

        object HoldError(InfluenceSample[][] held, InfluenceSample[][] fresh, ReadOnlySpan<DomainPoint> actual, ReadOnlySpan<DomainPoint> reference)
        {
            double max = 0, squared = 0;
            int n = 0;
            for (int step = 0; step < steps; step++)
            for (int i = 0; i < inputs.Length; i += 3)
            {
                double error = Vector3.Distance(ReferenceSample(inputs[i], held[step]), ReferenceSample(inputs[i], fresh[step]));
                max = Math.Max(max, error);
                squared += error * error;
                n++;
            }
            double farthest = 0, displacement = 0;
            for (int i = 0; i < actual.Length; i++)
            {
                double dx = Distance(actual[i].X, reference[i].X, size.X), dy = Distance(actual[i].Y, reference[i].Y, size.Y),
                    dz = Distance(actual[i].Z, reference[i].Z, size.Z);
                double d2 = dx * dx + dy * dy + dz * dz;
                farthest = Math.Max(farthest, d2);
                displacement += d2;
            }
            return new { PointSamples = n, MaxVelocity = max, RmsVelocity = Math.Sqrt(squared / n),
                MaxDisplacement = Math.Sqrt(farthest), RmsDisplacement = Math.Sqrt(displacement / actual.Length) };

            static double Distance(double a, double b, double period)
            {
                double delta = Math.Abs(a - b);
                return Math.Min(delta, period - delta);
            }
        }

        void Trace(Span<DomainPoint> loc, Func<DomainPoint, Vector3> sample)
        {
            for (int i = 0; i < loc.Length; i++) loc[i] = WindAdvection.Step(loc[i], sample(loc[i]), bounds, size, stepSeconds);
        }
    }

    private static void EditReference(SortedDictionary<long, FlowDisturbance> state, ReadOnlySpan<DisturbanceEdit> edits, double seconds)
    {
        foreach (var edit in edits)
            if (edit.Disturbance is { } value) state[edit.Id] = value;
            else state.Remove(edit.Id);
        foreach (var (id, source) in state.ToArray())
        {
            double strength = source.Strength + source.StrengthPerSecond * seconds;
            if (strength <= 0) state.Remove(id);
            else state[id] = source with { Strength = strength };
        }
    }

    private static object Work(ActiveFlowWork work, int steps) => new
    {
        Steps = steps, work.Examined, work.Evolved, work.Retired, work.ChangedCells, work.InfluenceCells, work.AffectedOwners,
        work.SubmittedEdits, work.Mutations, work.ValidationPasses, work.ValidationOperations, work.CompositionNodes,
        work.CopiedEntries, work.AdvanceBytes, work.PreparationBytes, work.MutationBytes, work.DirectoryBytes, work.Publications,
        InfluenceNs = ToNs(work.InfluenceTicks), DiscoveryNs = ToNs(work.DiscoveryTicks), EvolutionNs = ToNs(work.EvolutionTicks),
        StagingNs = ToNs(work.StagingTicks), PreparationNs = ToNs(work.PreparationTicks), HierarchyNs = ToNs(work.HierarchyTicks),
        ValidationNs = ToNs(work.ValidationTicks), DirectoryNs = ToNs(work.DirectoryTicks), MutationNs = ToNs(work.MutationTicks),
        CompositionNs = ToNs(work.CompositionTicks), VisibilityNs = ToNs(work.VisibilityTicks)
    };
}
