using Spatial.Next;
using static Spatial.Next.PointOccupancy;

static void Check(bool ok, string what) { if (!ok) throw new InvalidDataException(what); }
static void Reject(Action op)
{
    try { op(); throw new InvalidDataException("invalid accepted"); } catch (ArgumentException) { }
}
static IEnumerable<GridPoint> Cube(GridPoint p, int size)
{
    for (int z = 0; z < size; z++) for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        yield return new(p.X + x, p.Y + y, p.Z + z);
}

if (args.FirstOrDefault() == "concurrent")
{
    var w = new OccupancyWorld(Travel.Coarse);
    using var sync = new Barrier(5);
    using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(60));
    int done = 0;
    var locations = Enumerable.Range(0, 32).Select(i => new GridPoint(i * 1072 - 16384, 0, 0)).ToArray();
    var readers = Enumerable.Range(0, 4).Select(_ => Task.Factory.StartNew(() =>
    {
        long observed = 0, reads = 0, changes = 0;
        var ring = new Queue<(OccupancyView, OccupancyView.Local)>();
        sync.SignalAndWait(stop.Token);
        do
        {
            var view = w.Acquire();
            Check(view.Revision >= observed, "regression");
            if (view.Revision != observed) changes++;
            observed = view.Revision;
            var state = (PointOccupancy)(observed % 3);
            foreach (var p in locations) Check(view.GetCell(p) == state, "mixed");
            ring.Enqueue((view, view.Resolve(locations[0])));
            if (ring.Count > 8)
            {
                var (old, h) = ring.Dequeue();
                Check(h.GetCell(locations[0]) == (PointOccupancy)(old.Revision % 3) && old.GetCell(locations[^1]) == h.GetCell(locations[0]), "held");
            }
            reads++;
        } while (Volatile.Read(ref done) == 0 && !stop.IsCancellationRequested);
        return (reads, changes);
    }, TaskCreationOptions.LongRunning)).ToArray();
    sync.SignalAndWait(stop.Token);
    for (int i = 1; i <= 6000; i++)
    {
        foreach (var p in locations) w.Set(p, (PointOccupancy)(i % 3));
        Check(w.Publish().Revision == i && w.Last.Partitions > 1, "revision");
        if (i % 32 == 0) Thread.Yield();
    }
    Volatile.Write(ref done, 1);
    foreach (var t in readers) { var (reads, changes) = t.Result; Check(changes > 1, "overlap"); Console.WriteLine($"PASS 6000 revisions, {reads} acquisitions, {changes} transitions"); }
    return;
}

int groups = 0, rays = 0;
var rng = new Random(71623);
foreach (var mode in Enum.GetValues<Travel>())
{
    var w = new OccupancyWorld(mode);
    var root = new GridPoint(-16, 0, 0);
    var cells = Cube(root, 16).ToArray();
    var map = new Dictionary<GridPoint, PointOccupancy>();
    foreach (int n in new[] { 0, 1, 2, 255, 256, 257, 2048, 3840, 3841, 4095, 4096, 0, 999 })
    {
        rng.Shuffle(cells);
        for (int i = 0; i < 4096; i++) w.Set(cells[i], map[cells[i]] = i < n ? Occupied : n == 999 ? Nonresident : Empty);
        var view = w.Publish();
        Check(view.Measure().EntryBytes == 48, "row");
        Check(cells.All(p => view.GetCell(p) == map[p]), "points");
        foreach (int size in new[] { 4, 8, 16 })
            foreach (var p in cells.Where(p => ((p.X | p.Y | p.Z) & (size - 1)) == 0))
            {
                var all = Cube(p, size).ToArray();
                var hits = all.Where(q => map[q] == Occupied).ToArray();
                bool gap = all.Any(q => map[q] == Nonresident);
                var kind = gap ? RegionOccupancy.Unresolved : hits.Length == 0 ? RegionOccupancy.Empty : hits.Length == all.Length ? RegionOccupancy.Full : RegionOccupancy.Mixed;
                Check(view.Count(p, size) == (hits.Length, gap) && view.Classify(p, size).Occupancy == kind, "region");
                Check(view.Presence(p, size) == (hits.Length > 0 ? Occupied : gap ? Nonresident : Empty), "presence");
                foreach (int cap in new[] { 0, 1, 16, 4096 })
                {
                    var dst = new GridPoint[cap]; var copy = view.Copy(p, dst, size);
                    int examined = cap >= hits.Length ? all.Length : (Array.IndexOf(all, hits[cap]) / size + 1) * size;
                    Check(copy.Written == Math.Min(cap, hits.Length) && dst.Take(copy.Written).SequenceEqual(hits.Take(cap)) &&
                        (copy.Stop == OccupancyRegionStop.Complete) == (cap >= hits.Length) && copy.SawUnavailable == all.Take(examined).Any(q => map[q] == Nonresident), "ordered");
                }
                groups++;
            }
        foreach (var p in cells) w.Set(p, map[p]);
        Check(w.Publish() == view, "semantic no-op");
    }
    for (int i = 0; i < 96; i++)
    {
        int n = 4 << (i % 3);
        var p = i % 2 == 0 ? new GridPoint(-n, 0, 0) : new(rng.Next(-22, 6), rng.Next(-9, 8), rng.Next(-9, 8));
        var s = (PointOccupancy)(i / 2 % 3);
        var old = w.Acquire(); var handle = old.Resolve(p); var was = old.GetCell(p);
        w.Replace(p, n, s);
        foreach (var q in Cube(p, n)) map[q] = s;
        Check(w.Acquire() == old, "unpublished");
        var v = w.Publish();
        Check(handle.GetCell(p) == was && old.GetCell(p) == was, "local lifetime");
        Reject(() => handle.GetCell(new(p.X + 16, p.Y, p.Z)));
        for (int j = 0; j < 32; j++)
        {
            GridPoint o = j == 0 ? p : new(rng.Next(-23, 6), rng.Next(-9, 17), rng.Next(-9, 17));
            ulong bits = 0, gaps = 0; int k = 0;
            foreach (var q in Cube(o, 4))
            {
                var e = map.GetValueOrDefault(q);
                if (e == Occupied) bits |= 1UL << k;
                if (e == Nonresident) gaps |= 1UL << k;
                k++;
            }
            Check(v.Mask(o) == (bits, gaps), "offset");
        }
        w.Set(p, Occupied); w.Set(p, s); Check(w.Publish() == v, "cancel");
        w.Set(p, Nonresident); w.Discard(); Check(w.Publish() == v, "discard");
    }
    Reject(() => w.Replace(new(GridPoint.Limit - 2, 0, 0), 4, Occupied));
    Reject(() => w.Set(default, (PointOccupancy)3));
    Reject(() => w.Acquire().Mask(new(GridPoint.Limit - 1, 0, 0)));
    Reject(() => w.Acquire().Classify(new(1, 0, 0)));
    foreach (long x in new[] { -GridPoint.Limit, GridPoint.Limit - 1 })
    {
        GridPoint p = new(x, x, x); w.Set(p, Occupied); Check(w.Publish().GetCell(p) == Occupied, "signed");
    }
    w = new(mode);
    var blocks = Cube(new(-3, -3, -3), 6).Select(p => (p, s: (PointOccupancy)rng.Next(3))).Where(b => b.s != Empty).ToArray();
    foreach (var b in blocks) w.Set(b.p, b.s);
    var held = w.Publish();
    foreach (var b in blocks) w.Set(b.p, Empty);
    Check(w.Publish().Measure().Regions == 0, "retire");
    GridBounds bounds = new(new(-32, -32, -32), new(32, 32, 32));
    for (int i = 0; i < 1000; i++)
    {
        double U() => rng.NextDouble() * 2 - 1;
        int sign = 1 - 2 * (i & 1);
        var ray = new VoxelRay(new(-6 * sign, i % 3 == 0 ? 0 : U() * 3, U() * 3), (i % 4) switch
        {
            0 => new DomainPoint(sign, 0, 0),
            1 => new(sign, 1e-9, 0),
            2 => new(sign, U(), U()),
            _ => new(sign, .5, -.5)
        }, i % 7 == 0 ? 3 : 14);
        var hits = blocks.Select(b => (b.p, b.s, t: Box(ray, b.p))).Where(b => b.t.HasValue).OrderBy(b => b.t!.Value.Enter).ToArray();
        bool gap = hits.FirstOrDefault().s == Nonresident;
        var first = hits.FirstOrDefault(b => b.s == Occupied);
        var expected = gap ? RayProof.Unresolved : first.t.HasValue ? RayProof.Hit : RayProof.Miss;
        var actual = held.Cast(bounds, ray);
        Check(actual.Proof == expected && actual.Candidate.HasValue == first.t.HasValue, "proof");
        if (first.t is { } h)
        {
            var hit = actual.Candidate!.Value;
            Check(hit.Cell == first.p && Math.Abs(hit.Interval.Enter - h.Enter) < 1e-9 && Math.Abs(hit.Interval.Exit - h.Exit) < 1e-9, "interval");
        }
        Check(held.Cast(bounds, ray, RayQuery.Any).Proof == (first.t.HasValue ? RayProof.Hit : expected), "any");
        rays++;
    }
    VoxelRay test = new(new(-2, .5, .5), new(1, 0, 0), 8);
    w.Set(new(-1, 0, 0), Nonresident); w.Set(default, Occupied); var gapView = w.Publish();
    Check(gapView.Cast(bounds, test).Proof == RayProof.Unresolved && gapView.Cast(bounds, test).Candidate?.Cell == default(GridPoint), "gap before");
    Check(gapView.Cast(bounds, test, budget: 0).Stop == QueryStop.WorkBudget && gapView.Cast(bounds, test, inspectionDepth: 3).Stop == QueryStop.InspectionDepth, "limits");
    w.Set(new(-1, 0, 0), Empty); w.Set(new(1, 0, 0), Nonresident);
    Check(w.Publish().Cast(bounds, test).Proof == RayProof.Hit, "later gap");
    for (int i = 0; i < 512; i++) w.Set(new(i * 16, 0, 0), Occupied);
    w.Publish(); Check(w.Capacity <= 64, "trim");
}
Console.WriteLine($"PASS {groups} aligned groups, {rays} independent rays, 9216 offset masks, transitions and isolation");

static RayInterval? Box(VoxelRay r, GridPoint p)
{
    double a = 0, b = r.MaxParameter;
    bool Axis(double o, double d, long x)
    {
        if (d == 0) return o >= x && o < x + 1;
        double l = (x - o) / d, h = (x + 1 - o) / d;
        a = Math.Max(a, Math.Min(l, h)); b = Math.Min(b, Math.Max(l, h)); return a < b;
    }
    return Axis(r.Origin.X, r.Direction.X, p.X) && Axis(r.Origin.Y, r.Direction.Y, p.Y) && Axis(r.Origin.Z, r.Direction.Z, p.Z) ? new(a, b) : null;
}
