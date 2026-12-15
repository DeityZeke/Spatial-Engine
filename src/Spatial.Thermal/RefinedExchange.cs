using System.Diagnostics;

namespace SpatialLab.Thermal;

public sealed partial class RefinedThermalField
{
    // Each block owns its internal links and the three positive directions.
    private readonly record struct Link(int Target, byte A, byte B, double G);
    public int FaceCount { get; private set; }
    internal long LinkBytes => (long)FaceCount*System.Runtime.CompilerServices.Unsafe.SizeOf<Link>();
    public int SeamSubfaces { get; private set; }
    public double SeamToFineJ { get; private set; }
    public double SeamAbsoluteJ { get; private set; }
    public long ProcessedLeaves { get; private set; }
    public long ProcessedFaces { get; private set; }

    private int Neighbor(int i,int axis,int sign)
    {
        int stride = axis == 0 ? 1 : axis == 1 ? Grid.Width : Grid.Width*Grid.Height;
        int count = axis == 0 ? Grid.Width : axis == 1 ? Grid.Height : Grid.Depth;
        return (uint)(i/stride%count+sign) >= count ? -1 : i+stride*sign;
    }

    private void Rebuild(HashSet<int>? changed)
    {
        long start = Stopwatch.GetTimestamp();
        HashSet<int>? affected = null;
        if (changed != null)
        {
            affected = new(changed);
            foreach (int i in changed)
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign+=2)
            {
                int neighbor = Neighbor(i,axis,sign);
                if (neighbor >= 0) affected.Add(neighbor);
            }
        }
        if (affected == null)
            for (int i = 0; i < Grid.Count; i++) PrepareFaces(i);
        else
            foreach (int i in affected) PrepareFaces(i);
        _work.FaceTicks += Stopwatch.GetTimestamp()-start;
        start = Stopwatch.GetTimestamp();
        if (affected == null)
            for (int i = 0; i < Grid.Count; i++) PrepareLimit(i);
        else
            foreach (int i in affected) PrepareLimit(i);
        StableSeconds = double.PositiveInfinity;
        foreach (var block in _blocks) StableSeconds = Math.Min(StableSeconds,block.Limit);
        _work.StabilityParents = Grid.Count;
        _work.StabilityTicks += Stopwatch.GetTimestamp()-start;
    }

    private void PrepareFaces(int i)
    {
        var b = _blocks[i];
        FaceCount -= b.Links.Length;
        SeamSubfaces -= b.Seams;
        b.Seams = 0;
        var links = new List<Link>(b.Fine ? 192 : 3);
        for (int axis = 0; axis < 3; axis++)
        {
            int stride = 1<<(2*axis);
            if (b.Fine)
                for (int j = 0; j < 64; j++)
                    if ((j/stride&3) != 3) Add(i,j,j+stride);
            int n = Neighbor(i,axis,1);
            if (n < 0) continue;
            var other = _blocks[n];
            if (!b.Fine && !other.Fine) Add(n,0,0);
            else
            {
                if (b.Fine != other.Fine) b.Seams += 16;
                for (int j = 0; j < 64; j++)
                    if ((j/stride&3) == 0) Add(n,b.Slot(j+3*stride),other.Slot(j));
            }
        }
        b.Links = links.ToArray();
        _work.FaceRecords += links.Count;
        FaceCount += links.Count;
        SeamSubfaces += b.Seams;

        void Add(int target,int a,int c)
        {
            var other = _blocks[target];
            double ka = Material(b.Mask,a).Conductivity, kb = Material(other.Mask,c).Conductivity;
            double area = b.Fine || other.Fine ? 1 : 16;
            double g = ka == 0 || kb == 0 ? 0 : area/((b.Fine ? .5 : 2)/ka+(other.Fine ? .5 : 2)/kb);
            links.Add(new(target,(byte)a,(byte)c,g));
        }
    }

    private void PrepareLimit(int i)
    {
        var b = _blocks[i];
        Span<double> sums = stackalloc double[64];
        sums.Clear();
        foreach (var link in b.Links)
        {
            sums[link.A] += link.G;
            if (link.Target == i) sums[link.B] += link.G;
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int n = Neighbor(i,axis,-1);
            if (n < 0) continue;
            foreach (var link in _blocks[n].Links)
                if (link.Target == i) sums[link.B] += link.G;
        }
        b.Limit = double.PositiveInfinity;
        for (int j = 0; j < b.Capacity.Length; j++)
            if (sums[j] > 0) b.Limit = Math.Min(b.Limit,b.Capacity[j]/sums[j]);
        _work.StabilityLeaves += b.Capacity.Length;
    }

    private readonly record struct Heater(int Block,int Child,double Watts);
    private readonly SortedList<long,Heater> _sources = new();
    public int SourceCount => _sources.Count;
    private static double Power(double watts) => double.IsFinite(watts) && watts >= 0
        ? watts : throw new ArgumentOutOfRangeException(nameof(watts));

    public void RegisterSource(long id,DomainPoint position,double watts) =>
        _sources.Add(id,new(Grid.Locate(position),RefinedThermalView.Child(position),Power(watts)));

    public void MoveSource(long id,DomainPoint position) =>
        _sources[id] = _sources[id] with { Block=Grid.Locate(position), Child=RefinedThermalView.Child(position) };

    public void SetPower(long id,double watts) => _sources[id] = _sources[id] with { Watts=Power(watts) };

    public void RemoveSource(long id)
    {
        if (!_sources.Remove(id)) throw new KeyNotFoundException();
    }

    public int Advance(double seconds) => Advance(seconds,null);

    internal int Advance(double seconds,ThermalWork? work)
    {
        if (seconds == 0) return 0;
        double time = SimulationSeconds+seconds;
        double required = Math.Ceiling(seconds/StableSeconds);
        if (!(seconds > 0 && time > SimulationSeconds && double.IsFinite(time) && required <= ThermalField.MaxSubsteps))
            throw new ArgumentOutOfRangeException(nameof(seconds));
        int steps = Math.Max(1,(int)required);
        if (seconds/steps > StableSeconds) steps++;
        double dt = seconds/steps;
        if (steps > ThermalField.MaxSubsteps || double.IsFinite(StableSeconds) && dt/StableSeconds == 0)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        long total = checked(Substeps+steps);
        double added = 0;
        for (int i = 0; i < _sources.Count; i++)
        {
            double watts = _sources.Values[i].Watts;
            if (watts > 0 && watts*dt == 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            added += watts*seconds;
        }
        if (InjectedJ+added > 1e240) throw new OverflowException();

        for (int step = 0; step < steps; step++)
        {
            long start = work == null ? 0 : Stopwatch.GetTimestamp();
            foreach (var b in _blocks) b.Energy.AsSpan().CopyTo(b.Next);
            foreach (var b in _blocks)
            foreach (var link in b.Links)
            {
                if (link.G == 0) continue;
                var other = _blocks[link.Target];
                double q = (b.Energy[link.A]/b.Capacity[link.A] - other.Energy[link.B]/other.Capacity[link.B])*(link.G*dt);
                b.Next[link.A] -= q;
                other.Next[link.B] += q;
                if (b.Fine != other.Fine)
                {
                    SeamToFineJ += b.Fine ? -q : q;
                    SeamAbsoluteJ += Math.Abs(q);
                }
            }
            if (work != null)
            {
                work.ExchangeTicks += Stopwatch.GetTimestamp()-start;
                start = Stopwatch.GetTimestamp();
            }
            for (int i = 0; i < _sources.Count; i++)
            {
                var source = _sources.Values[i];
                var b = _blocks[source.Block];
                b.Next[b.Slot(source.Child)] += source.Watts*dt;
            }
            if (work != null) work.SourceTicks += Stopwatch.GetTimestamp()-start;
            foreach (var b in _blocks) (b.Energy,b.Next) = (b.Next,b.Energy);
        }
        InjectedJ += added;
        Substeps = total;
        ProcessedLeaves += (long)steps*LeafCount;
        ProcessedFaces += (long)steps*FaceCount;
        SimulationSeconds = time;
        _dirty = true;
        if (_deferred.Count > 0)
        {
            _work = default;
            HashSet<int>? changed = null;
            foreach (int i in _deferred.ToArray())
                if (TryMerge(i)) (changed ??= []).Add(i);
            if (changed != null) Rebuild(changed);
        }
        return steps;
    }
}
