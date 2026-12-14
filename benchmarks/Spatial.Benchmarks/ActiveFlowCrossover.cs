using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal static partial class ActiveFlowEvidence
{
    private const int ReplaySteps = 8;
    private const int SamplesPerWorker = 3;
    private readonly record struct CellInfluence(DomainBounds Bounds, Vector3 Value, int Contributors);
    private readonly record struct CellSum(Vector3 Value, int Contributors);
    private sealed record ReplaySample(double TotalMs, double ConstructionMs, double UpdateMs, double PublishMs,
        double BulkMs, double TracersMs, long AllocatedBytes, int ActualPublications, string Proof);

    public static void RunCross(string manifest, string id, string profile)
    {
        var specification = Settings.Read(manifest).Cross.Single(c => c.Id == id);
        if (!specification.Profiles.Contains(profile)) throw new ArgumentException(nameof(profile));
        var fixture = new ActiveFlowEvidenceFixture(specification.Shape, specification.Population, specification.Active);
        var points = fixture.Queries(specification.Shape, specification.QueriesPerStep, specification.Order == "shuffled");
        var output = new Vector3[points.Length];
        var tracerStarts = new DomainPoint[specification.Tracers];
        var tracers = new DomainPoint[specification.Tracers];
        var expected = new ReferenceFrame[ReplaySteps + 1];
        for (int step = 0; step < expected.Length; step++) expected[step] = new(fixture, step);
        WindAdvection.Initialize(tracerStarts, fixture.LocalBounds, 9161);
        int cadence = specification.PublishEvery;
        var expectedProof = ReferenceReplay(cadence);
        var expectedTrajectories = tracers.ToArray();
        double rmsDisplacement = 0, maxDisplacement = 0, rmsVelocity = 0, maxVelocity = 0;
        if (cadence != 1)
        {
            ReferenceReplay(1);
            double displacementSquared = 0, velocitySquared = 0;
            for (int i = 0; i < tracers.Length; i++)
            {
                double x = Periodic(tracers[i].X, expectedTrajectories[i].X, 48),
                    y = Periodic(tracers[i].Y, expectedTrajectories[i].Y, 16),
                    z = Periodic(tracers[i].Z, expectedTrajectories[i].Z, 16);
                double square = x * x + y * y + z * z;
                displacementSquared += square;
                maxDisplacement = Math.Max(maxDisplacement, Math.Sqrt(square));
            }
            for (int step = 1; step <= ReplaySteps; step++)
            foreach (var point in points)
            {
                double error = Vector3.Distance(expected[step].Read(point), expected[HeldStep(step)].Read(point));
                velocitySquared += error * error;
                maxVelocity = Math.Max(maxVelocity, error);
            }
            rmsDisplacement = Math.Sqrt(displacementSquared / Math.Max(1, tracers.Length));
            rmsVelocity = Math.Sqrt(velocitySquared / (points.Length * ReplaySteps));
        }

        // Warm, verify every configured output and run diagnostics outside the canonical trials.
        var diagnostic = new CrossWork();
        Replay(diagnostic);
        if (!tracers.AsSpan().SequenceEqual(expectedTrajectories))
            throw new InvalidOperationException("Final tracer positions differ from the independent reference.");
        var canonical = new ReplaySample[SamplesPerWorker];
        for (int i = 0; i < canonical.Length; i++) canonical[i] = Replay(null);
        int publishedStep = HeldStep(ReplaySteps);
        var prepared = new Publisher(fixture, profile, null);
        for (int i = 1; i <= ReplaySteps; i++)
        {
            prepared.Advance(i);
            if (i % cadence == 0) prepared.Publish();
        }
        var stable = prepared.View;
        const int pointPasses = 3;
        int pointCount = Math.Min(4096, points.Length);
        var pointProof = 0UL;
        for (int i = 0; i < pointCount; i++) pointProof = Hash(pointProof, expected[publishedStep].Read(points[i]));
        var pointTrials = new double[pointPasses];
        for (int pass = 0; pass < pointPasses; pass++)
        {
            var proof = 0UL;
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < pointCount; i++) proof = Hash(proof, stable.Read(points[i]));
            pointTrials[pass] = Ms(Stopwatch.GetTimestamp() - start);
            if (proof != pointProof) throw new InvalidOperationException("Point result differs from the independent reference.");
        }
        var relevant = Relevance(stable, expected[publishedStep], points);
        var memory = MeasureLive(fixture, profile);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Case = specification, Profile = profile, Proof = expectedProof.ToString("X16"), Runtime = Runtime(),
            Steps = ReplaySteps, BatchQueries = points.Length, QueriesBetweenPublications = points.Length * cadence,
            Replay = canonical, Point = new { Reads = pointCount, SampleMs = pointTrials },
            Spatial = relevant, Memory = memory, Diagnostic = new
            {
                AnalyticalExamined = diagnostic.Discovered, AnalyticalEvolved = diagnostic.Evolved,
                diagnostic.ActiveDiscoveryMs, diagnostic.EvolutionMs, diagnostic.BuildMs,
                diagnostic.AnalyticalPreparationMs, diagnostic.AnalyticalOwners, diagnostic.Hierarchy.Examined, diagnostic.Hierarchy.Evolved,
                diagnostic.Hierarchy.AffectedOwners, diagnostic.Hierarchy.SubmittedEdits, diagnostic.Hierarchy.Publications,
                InfluenceMs = Ms(diagnostic.Hierarchy.InfluenceTicks), DiscoveryMs = Ms(diagnostic.Hierarchy.DiscoveryTicks),
                StrengthEvolutionMs = Ms(diagnostic.Hierarchy.EvolutionTicks), StagingMs = Ms(diagnostic.Hierarchy.StagingTicks),
                EditPreparationMs = Ms(diagnostic.Hierarchy.PreparationTicks), HierarchyMs = Ms(diagnostic.Hierarchy.HierarchyTicks),
                ValidationMs = Ms(diagnostic.Hierarchy.ValidationTicks), CompositionMs = Ms(diagnostic.Hierarchy.CompositionTicks),
                DirectoryMs = Ms(diagnostic.Hierarchy.DirectoryTicks), VisibilityMs = Ms(diagnostic.Hierarchy.VisibilityTicks),
                diagnostic.Hierarchy.ValidationOperations, diagnostic.Hierarchy.CopiedEntries
            },
            Fidelity = new { ComparedPointSamples = ReplaySteps * points.Length, RmsVelocity = rmsVelocity, MaximumVelocity = maxVelocity,
                RmsDisplacement = rmsDisplacement, MaximumDisplacement = maxDisplacement }
        }));

        int HeldStep(int step) => step - step % cadence;

        ReplaySample Replay(CrossWork? work)
        {
            tracerStarts.CopyTo(tracers, 0);
            ulong proof = 0;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var writer = new Publisher(fixture, profile, work);
            long built = Stopwatch.GetTimestamp();
            if (work is not null) work.BuildMs = Ms(built - start);
            double updateMs = 0, publishMs = 0, bulkMs = 0, tracerMs = 0;
            int publications = 0;
            for (int step = 1; step <= ReplaySteps; step++)
            {
                long phase = Stopwatch.GetTimestamp();
                writer.Advance(step);
                updateMs += Ms(Stopwatch.GetTimestamp() - phase);
                if (step % cadence == 0)
                {
                    phase = Stopwatch.GetTimestamp();
                    if (writer.Publish()) publications++;
                    publishMs += Ms(Stopwatch.GetTimestamp() - phase);
                }
                var view = writer.View;
                phase = Stopwatch.GetTimestamp();
                view.Bulk(points, output);
                bulkMs += Ms(Stopwatch.GetTimestamp() - phase);
                if (work is not null) VerifySamples(step);
                foreach (var velocity in output) proof = Hash(proof, velocity);
                phase = Stopwatch.GetTimestamp();
                for (int particle = 0; particle < tracers.Length; particle++)
                    tracers[particle] = Trace(tracers[particle], view.Read(tracers[particle]));
                tracerMs += Ms(Stopwatch.GetTimestamp() - phase);
            }
            foreach (var tracer in tracers) proof = Hash(proof, tracer);
            double elapsed = Ms(Stopwatch.GetTimestamp() - start);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (proof != expectedProof) throw new InvalidOperationException($"Replay differs for {id}/{profile}.");
            return new(elapsed, Ms(built - start), updateMs, publishMs, bulkMs, tracerMs, bytes, publications, proof.ToString("X16"));
        }

        void VerifySamples(int step)
        {
            var frame = expected[HeldStep(step)];
            for (int i = 0; i < output.Length; i++)
            {
                var reference = frame.Read(points[i]);
                if (BitConverter.SingleToUInt32Bits(output[i].X) != BitConverter.SingleToUInt32Bits(reference.X) ||
                    BitConverter.SingleToUInt32Bits(output[i].Y) != BitConverter.SingleToUInt32Bits(reference.Y) ||
                    BitConverter.SingleToUInt32Bits(output[i].Z) != BitConverter.SingleToUInt32Bits(reference.Z))
                    throw new InvalidOperationException($"Sample {i} at step {step} differs for {id}/{profile}.");
            }
        }

        ulong ReferenceReplay(int every)
        {
            tracerStarts.CopyTo(tracers, 0);
            ulong h = 0;
            for (int step = 1; step <= ReplaySteps; step++)
            {
                var snapshot = expected[step - step % every];
                foreach (var point in points) h = Hash(h, snapshot.Read(point));
                for (int i = 0; i < tracers.Length; i++)
                    tracers[i] = Trace(tracers[i], snapshot.Read(tracers[i]));
            }
            foreach (var tracer in tracers) h = Hash(h, tracer);
            return h;
        }

        DomainPoint Trace(DomainPoint point, Vector3 velocity)
            => WindAdvection.Step(point, velocity, fixture.LocalBounds, new(48, 16, 16), ActiveFlowEvidenceFixture.StepSeconds);

        static double Periodic(double a, double b, double width)
        {
            double distance = Math.Abs(a - b);
            return Math.Min(distance, width - distance);
        }
    }

    private static ulong Hash(ulong previous, ulong next) => unchecked((previous ^ next) * 1099511628211UL);
    private static ulong Hash(ulong previous, Vector3 v) =>
        Hash(Hash(Hash(previous, BitConverter.SingleToUInt32Bits(v.X)), BitConverter.SingleToUInt32Bits(v.Y)), BitConverter.SingleToUInt32Bits(v.Z));
    private static ulong Hash(ulong previous, DomainPoint p) =>
        Hash(Hash(Hash(previous, BitConverter.DoubleToUInt64Bits(p.X)), BitConverter.DoubleToUInt64Bits(p.Y)), BitConverter.DoubleToUInt64Bits(p.Z));

    private static object Relevance(Snapshot snapshot, ReferenceFrame oracle, DomainPoint[] points)
    {
        long groups = 0, sources = 0, visited = 0, applicable = 0;
        int maxSources = 0, counted = Math.Min(4096, points.Length);
        for (int i = 0; i < counted; i++)
        {
            var point = points[i];
            int influences = oracle.Applicable(point);
            applicable += influences;
            maxSources = Math.Max(maxSources, influences);
            if (snapshot.Materialized is { } materialized)
                visited += materialized.Dynamic.InspectTraversal(point).Work.PhysicalNodes;
            else
                foreach (var candidate in snapshot.Candidates(point))
                {
                    groups++;
                    sources += candidate.Contributors;
                }
        }
        return new
        {
            Probes = counted, oracle.Sources, oracle.Active, oracle.Cells, oracle.Owners, MeanApplicableSources = (double)applicable / counted,
            MaterializedDynamicOperations = snapshot.Materialized is { } field ? LocalFlowField.MeasureStorage([field.Dynamic]).OperationNodes : (long?)null,
            MaximumApplicableSources = maxSources, MeanCandidateCells = snapshot.Materialized is null ? (double)groups / counted : (double?)null,
            MeanSourcesInCandidateCells = snapshot.Materialized is null ? (double)sources / counted : (double?)null,
            MeanDynamicNodes = snapshot.Materialized is null ? (double?)null : (double)visited / counted
        };
    }

    private static object MeasureLive(ActiveFlowEvidenceFixture fixture, string profile)
    {
        int copies = fixture.Seed.Length > 1024 ? 2 : 4;
        var instances = new Publisher[copies];
        var held = new Snapshot[copies][];
        long baseline = GC.GetTotalMemory(true);
        for (int i = 0; i < copies; i++) instances[i] = new(fixture, profile, null);
        long live = GC.GetTotalMemory(true) - baseline;
        for (int i = 0; i < copies; i++)
        {
            var instance = instances[i];
            held[i] = new Snapshot[ReplaySteps];
            for (int j = 0; j < ReplaySteps; j++)
            {
                held[i][j] = instance.View;
                instance.Advance(j + 1);
                instance.Publish();
            }
        }
        long extra = GC.GetTotalMemory(true) - baseline - live;
        GC.KeepAlive(instances);
        GC.KeepAlive(held);
        return new { Copies = copies, InitialLiveBytesPerWriter = (double)live / copies,
            EightHeldLiveDeltaBytesPerWriter = (double)extra / copies, Retention = "eight every-step predecessors" };
    }

    private sealed class CrossWork
    {
        public int Discovered, Evolved, AnalyticalOwners;
        public double ActiveDiscoveryMs, EvolutionMs, BuildMs, AnalyticalPreparationMs;
        public readonly ActiveFlowWork Hierarchy = new();
    }

    private sealed class Publisher
    {
        private readonly ActiveFlowEvidenceFixture _fixture;
        private readonly CrossWork? _work;
        private readonly ActiveLocalFlow? _hierarchy;
        private readonly SortedDictionary<long, FlowDisturbance>? _sources;
        private readonly bool _bucket;
        public Snapshot View { get; private set; } = null!;

        public Publisher(ActiveFlowEvidenceFixture fixture, string profile, CrossWork? work)
        {
            _fixture = fixture;
            _work = work;
            if (profile is "compressed" or "explicit")
            {
                var layout = profile == "compressed" ? LocalFlowLayout.Compressed : LocalFlowLayout.Explicit;
                _hierarchy = new(fixture.Authored, layout);
                _hierarchy.Advance(0, fixture.Seed);
            }
            else
            {
                _bucket = profile == "bucket";
                _sources = [];
                foreach (var edit in fixture.Seed) _sources.Add(edit.Id, edit.Disturbance!.Value);
            }
            Publish();
        }

        public void Advance(int step)
        {
            if (_hierarchy is { } hierarchy)
            {
                hierarchy.Advance(ActiveFlowEvidenceFixture.StepSeconds, _fixture.Commands(step), _work?.Hierarchy);
                return;
            }
            var sources = _sources!;
            foreach (var edit in _fixture.Commands(step))
                if (edit.Disturbance is { } value) sources[edit.Id] = value;
                else sources.Remove(edit.Id);
            long phase = _work is null ? 0 : Stopwatch.GetTimestamp();
            var records = sources.ToArray();
            int evolved = 0;
            if (_work is not null)
            {
                _work.Discovered += records.Length;
                _work.ActiveDiscoveryMs += Ms(Stopwatch.GetTimestamp() - phase);
                phase = Stopwatch.GetTimestamp();
            }
            foreach (var (id, source) in records)
            {
                if (source.StrengthPerSecond == 0) continue;
                double strength = source.Strength + source.StrengthPerSecond * ActiveFlowEvidenceFixture.StepSeconds;
                if (strength <= 0) sources.Remove(id);
                else sources[id] = source with { Strength = strength };
                evolved++;
            }
            if (_work is not null)
            {
                _work.Evolved += evolved;
                _work.EvolutionMs += Ms(Stopwatch.GetTimestamp() - phase);
            }
        }

        public bool Publish()
        {
            if (_hierarchy is { } hierarchy)
            {
                var result = hierarchy.Publish(View is null ? null : _work?.Hierarchy);
                View = new(_fixture, hierarchy.Acquire());
                return result.Changed;
            }
            long phase = _work is null ? 0 : Stopwatch.GetTimestamp();
            var groups = _sources!.Values.GroupBy(s => s.Cell).OrderBy(g => g.Key.Depth);
            List<CellInfluence>? flat = _bucket ? null : [];
            Dictionary<CellAddress, List<CellInfluence>>? owners = _bucket ? new() : null;
            HashSet<CellAddress>? publishedOwners = _work is not null && View is not null ? new() : null;
            foreach (var cell in groups)
            {
                Vector3 value = Vector3.Zero;
                int count = 0;
                foreach (var source in cell)
                {
                    value += new Vector3((float)(source.Direction.X * source.Strength), (float)(source.Direction.Y * source.Strength),
                        (float)(source.Direction.Z * source.Strength));
                    count++;
                }
                var entry = new CellInfluence(_fixture.Lattice.GetBounds(cell.Key), value, count);
                if (flat is not null) flat.Add(entry);
                if (owners is not null || publishedOwners is not null)
                {
                    var owner = _fixture.Authored.Prevailing.ResolveResidualOwner(cell.Key);
                    if (owners is not null)
                    {
                        if (!owners.TryGetValue(owner, out var list)) owners.Add(owner, list = []);
                        list.Add(entry);
                    }
                    publishedOwners?.Add(owner);
                }
            }
            if (publishedOwners is not null)
            {
                _work!.AnalyticalPreparationMs += Ms(Stopwatch.GetTimestamp() - phase);
                _work.AnalyticalOwners += publishedOwners.Count;
            }
            View = new(_fixture, flat, owners);
            return true;
        }
    }

    private sealed class Snapshot
    {
        private readonly ActiveFlowEvidenceFixture _fixture;
        private readonly List<CellInfluence>? _flat;
        private readonly Dictionary<CellAddress, List<CellInfluence>>? _owners;
        public ActiveFlowObservation? Materialized { get; }

        public Snapshot(ActiveFlowEvidenceFixture fixture, ActiveFlowObservation materialized) =>
            (_fixture, Materialized) = (fixture, materialized);

        public Snapshot(ActiveFlowEvidenceFixture fixture, List<CellInfluence>? flat, Dictionary<CellAddress, List<CellInfluence>>? owners) =>
            (_fixture, _flat, _owners) = (fixture, flat, owners);

        public ReadOnlySpan<CellInfluence> Candidates(DomainPoint point)
        {
            if (_flat is { } all) return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(all);
            var owner = _fixture.Lattice.Resolve(point, ActiveFlowEvidenceFixture.OwnerDepth);
            return _owners!.TryGetValue(owner, out var list) ? System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list) : [];
        }

        public Vector3 Read(DomainPoint point)
        {
            if (Materialized is { } view) return view.Sample(point);
            var dynamic = Vector3.Zero;
            foreach (var entry in Candidates(point))
            {
                var b = entry.Bounds;
                if (point.X >= b.Min.X && point.X < b.Max.X && point.Y >= b.Min.Y && point.Y < b.Max.Y &&
                    point.Z >= b.Min.Z && point.Z < b.Max.Z) dynamic += entry.Value;
            }
            var basis = _fixture.Authored.Sample(point);
            return dynamic == Vector3.Zero ? basis : basis + dynamic;
        }

        public void Bulk(ReadOnlySpan<DomainPoint> points, Span<Vector3> output)
        {
            if (Materialized is { } view) view.SamplePositions(points, output);
            else
                for (int i = 0; i < points.Length; i++) output[i] = Read(points[i]);
        }
    }

    private sealed class ReferenceFrame
    {
        private readonly ActiveFlowEvidenceFixture _fixture;
        private readonly Dictionary<CellAddress, CellSum> _cells = [];
        private readonly int[] _depths;
        public int Sources { get; }
        public int Active { get; }
        public int Cells => _cells.Count;
        public int Owners { get; }

        public ReferenceFrame(ActiveFlowEvidenceFixture fixture, int step)
        {
            _fixture = fixture;
            for (int id = 0; id < fixture.Seed.Length; id++)
            {
                if (fixture.SourceAt(id, step) is not { } source) continue;
                var before = _cells.GetValueOrDefault(source.Cell);
                // The independent reference resolves the exact cell at a depth instead of testing stored bounds.
                var add = new Vector3((float)(source.Direction.X * source.Strength), (float)(source.Direction.Y * source.Strength),
                    (float)(source.Direction.Z * source.Strength));
                _cells[source.Cell] = new(before.Value + add, before.Contributors + 1);
                Sources++;
                if (source.StrengthPerSecond != 0) Active++;
            }
            _depths = _cells.Keys.Select(cell => cell.Depth).Distinct().Order().ToArray();
            Owners = _cells.Keys.Select(fixture.Authored.Prevailing.ResolveResidualOwner).Distinct().Count();
        }

        public Vector3 Read(DomainPoint point)
        {
            var total = Vector3.Zero;
            foreach (int depth in _depths)
                total += _cells.GetValueOrDefault(_fixture.Lattice.Resolve(point, depth)).Value;
            var authored = _fixture.Authored.Sample(point);
            return total == Vector3.Zero ? authored : authored + total;
        }

        public int Applicable(DomainPoint point)
        {
            int count = 0;
            foreach (int depth in _depths)
                count += _cells.GetValueOrDefault(_fixture.Lattice.Resolve(point, depth)).Contributors;
            return count;
        }
    }
}
