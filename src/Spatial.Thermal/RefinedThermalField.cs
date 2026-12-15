using System.Diagnostics;
using System.Numerics;

namespace SpatialLab.Thermal;

/// <summary>Work for the last binding or topology operation. Timings are in Stopwatch ticks.</summary>
public struct RefinementWork
{
    public int Classifications, Points, Parents, FineInspections, Created, Retired, Deferred, Replacements;
    public int FaceRecords, StabilityLeaves, StabilityParents, FullFallbacks;
    public long MappingTicks, TransitionTicks, FaceTicks, StabilityTicks;
}

/// <summary>Serialized writer for one optional 4³ subdivision per aligned parent.</summary>
public sealed partial class RefinedThermalField
{
    public const double MergeSpanK = .01;
    private sealed class Block
    {
        internal ulong Mask;
        internal bool Pinned;
        internal double[] Energy = new double[1], Next = new double[1], Capacity = new double[1];
        internal Link[] Links = [];
        internal double Limit;
        internal int Seams;
        internal bool Fine => Energy.Length == 64;
        internal int Slot(int child) => Fine ? child : 0;
    }

    private readonly Block[] _blocks;
    private readonly ThermalMaterial _air, _solid;
    private readonly SortedSet<int> _deferred = [];
    private OccupancyView _geometry;
    private RefinedThermalView _published;
    private bool _dirty;
    private RefinementWork _work;
    public RefinementWork LastWork => _work;
    public ThermalGrid Grid { get; }
    public long GeometryRevision => _geometry.Revision;
    public double StableSeconds { get; private set; }
    public long Substeps { get; private set; }
    public double SimulationSeconds { get; private set; }
    public double InitialJ { get; }
    public double InjectedJ { get; private set; }
    public double ImportedJ { get; private set; }
    public double ExportedJ { get; private set; }
    public double SplitResidualJ { get; private set; }
    public double MergeResidualJ { get; private set; }
    public double MaxMergeChangeK { get; private set; }
    public int FineBlocks { get; private set; }
    public int LeafCount => Grid.Count+63*FineBlocks;
    public int DeferredBlocks => _deferred.Count;
    public long Splits { get; private set; }
    public long Merges { get; private set; }
    public long Deferrals { get; private set; }

    public RefinedThermalField(ThermalGrid grid, OccupancyView geometry, ThermalMaterial empty, ThermalMaterial solid,
        Func<DomainPoint,double>? initialCelsius = null, IEnumerable<DomainPoint>? fixedPatches = null)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var o = grid.Origin;
        if (grid.CellMetres != 4 || ((o.X|o.Y|o.Z)&3) != 0 || grid.Count > Array.MaxLength/64)
            throw new ArgumentException("Expected aligned 4 m parents.",nameof(grid));
        empty.Validate();
        solid.Validate();
        Grid = grid;
        _air = empty;
        _solid = solid;
        _geometry = geometry;
        Validate(geometry);
        _blocks = new Block[grid.Count];
        for (int i = 0; i < grid.Count; i++) _blocks[i] = new();
        if (fixedPatches != null)
            foreach (var p in fixedPatches) _blocks[grid.Locate(p)].Pinned = true;

        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < grid.Count; i++) _blocks[i].Mask = ReadMask(geometry,i);
        _work.MappingTicks = Stopwatch.GetTimestamp()-start;
        start = Stopwatch.GetTimestamp();
        double magnitude = 0, correction = 0;
        for (int i = 0; i < grid.Count; i++)
        {
            var b = _blocks[i];
            if (b.Pinned || Mixed(b.Mask))
            {
                Resize(b,64);
                FineBlocks++;
                _work.Created++;
            }
            var min = Minimum(i);
            for (int j = 0; j < b.Energy.Length; j++)
            {
                b.Capacity[j] = Material(b.Mask,j).VolumetricCapacity*(b.Fine?1:64);
                if (initialCelsius == null) continue;
                var p = b.Fine ? new DomainPoint(min.X+(j&3)+.5,min.Y+((j>>2)&3)+.5,min.Z+(j>>4)+.5)
                    : new DomainPoint(min.X+2,min.Y+2,min.Z+2);
                double t = initialCelsius(p);
                b.Energy[j] = (t-20)*b.Capacity[j];
                magnitude += Math.Abs(b.Energy[j]);
                if (!(t >= -273.15 && magnitude <= 1e240)) throw new ArgumentOutOfRangeException(nameof(initialCelsius));
                double term = b.Energy[j]-correction;
                double sum = InitialJ+term;
                correction = (sum-InitialJ)-term;
                InitialJ = sum;
            }
        }
        _work.TransitionTicks = Stopwatch.GetTimestamp()-start;
        Rebuild(null);
        _published = Snapshot(0);
    }

    private void Validate(OccupancyView geometry)
    {
        var lattice = geometry.Lattice;
        if (lattice.GetCellSize(lattice.MaxDepth) != new DomainPoint(1,1,1))
            throw new ArgumentException("Expected isotropic 1 m occupancy.");
        lattice.ResolveFinest(Grid.Origin,lattice.MaxDepth);
        var end = Grid.Bounds.Max;
        lattice.ResolveFinest(new((long)end.X-1,(long)end.Y-1,(long)end.Z-1),lattice.MaxDepth);
    }

    private GridPoint Minimum(int i) => new(Grid.Origin.X+4L*(i%Grid.Width),
        Grid.Origin.Y+4L*(i/Grid.Width%Grid.Height),Grid.Origin.Z+4L*(i/(Grid.Width*Grid.Height)));

    private ulong ReadMask(OccupancyView geometry,int i)
    {
        var min = Minimum(i);
        var lattice = geometry.Lattice;
        _work.Parents++;
        _work.Classifications++;
        var result = geometry.Classify(lattice.ResolveFinest(min,lattice.MaxDepth-2));
        if (result.Stop != QueryStop.Complete) throw new InvalidOperationException("Unavailable occupancy.");
        if (result.Occupancy == RegionOccupancy.Empty) return 0;
        if (result.Occupancy == RegionOccupancy.Full) return ulong.MaxValue;
        if (result.Occupancy != RegionOccupancy.Mixed) throw new InvalidOperationException("Unresolved occupancy.");
        ulong mask = 0;
        _work.FineInspections++;
        for (int j = 0; j < 64; j++)
        {
            _work.Points++;
            var state = geometry.GetCell(new(min.X+(j&3),min.Y+((j>>2)&3),min.Z+(j>>4)));
            if (state == PointOccupancy.Nonresident) throw new InvalidOperationException("Unavailable occupancy.");
            if (state == PointOccupancy.Occupied) mask |= 1UL<<j;
        }
        return mask;
    }

    public void BindGeometry(OccupancyView view) => Bind(view,null);

    public void BindGeometry(ThermalChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        Bind(change.After,change);
    }

    private void Bind(OccupancyView view,ThermalChange? change)
    {
        _work = default;
        if (view.SharesPublicationWith(_geometry)) return;
        Validate(view);
        long start = Stopwatch.GetTimestamp();
        var changes = new SortedDictionary<int,ulong>();
        if (change != null && change.Before.SharesPublicationWith(_geometry))
        {
            foreach (var cell in change.Cells)
            {
                var end = Grid.Bounds.Max;
                var o = Grid.Origin;
                if (cell.X < o.X || cell.Y < o.Y || cell.Z < o.Z || cell.X >= end.X || cell.Y >= end.Y || cell.Z >= end.Z) continue;
                changes.TryAdd(Grid.Locate(new(cell.X,cell.Y,cell.Z)),0UL);
            }
            foreach (int i in changes.Keys.ToArray()) changes[i] = ReadMask(view,i);
        }
        else
        {
            _work.FullFallbacks++;
            for (int i = 0; i < Grid.Count; i++)
            {
                ulong mask = ReadMask(view,i);
                if (mask != _blocks[i].Mask) changes.Add(i,mask);
            }
        }
        _work.MappingTicks = Stopwatch.GetTimestamp()-start;
        // No physical mutation until every region has proved its coverage.
        start = Stopwatch.GetTimestamp();
        var changed = new HashSet<int>();
        foreach (var (i,mask) in changes)
        {
            var b = _blocks[i];
            if (mask == b.Mask) continue;
            changed.Add(i);
            _work.Replacements += BitOperations.PopCount(mask^b.Mask);
            if (!b.Fine && Mixed(mask)) Split(b);
            for (int j = 0; j < b.Energy.Length; j++)
            {
                if (((mask^b.Mask) & (1UL<<j)) == 0) continue;
                var material = Material(mask,j);
                ExportedJ += b.Energy[j];
                b.Capacity[j] = material.VolumetricCapacity*(b.Fine?1:64);
                b.Energy[j] = b.Capacity[j]*(material.IntroducedCelsius-20);
                ImportedJ += b.Energy[j];
            }
            b.Mask = mask;
            TryMerge(i);
        }
        _work.TransitionTicks = Stopwatch.GetTimestamp()-start;
        if (changed.Count > 0) Rebuild(changed);
        _geometry = view;
        _dirty = true;
    }

    public void SetRefined(DomainPoint position,bool required)
    {
        _work = default;
        int i = Grid.Locate(position);
        var b = _blocks[i];
        if (b.Pinned == required) return;
        long start = Stopwatch.GetTimestamp();
        b.Pinned = required;
        bool fine = b.Fine;
        if (required && !fine) Split(b);
        if (required) _deferred.Remove(i);
        else TryMerge(i);
        _work.TransitionTicks = Stopwatch.GetTimestamp()-start;
        if (fine != b.Fine) Rebuild([i]);
        _dirty = true;
    }

    private static bool Mixed(ulong mask) => mask != 0 && mask != ulong.MaxValue;
    private ThermalMaterial Material(ulong mask,int j) => (mask & (1UL<<j)) != 0 ? _solid : _air;

    private static void Resize(Block b,int count)
    {
        b.Energy = new double[count];
        b.Next = new double[count];
        b.Capacity = new double[count];
    }

    private void Split(Block b)
    {
        double energy = b.Energy[0], capacity = b.Capacity[0];
        Resize(b,64);
        Array.Fill(b.Energy,energy/64);
        Array.Fill(b.Capacity,capacity/64);
        SplitResidualJ += b.Energy[0]*64-energy;
        FineBlocks++;
        Splits++;
        _work.Created++;
    }

    private bool TryMerge(int i)
    {
        var b = _blocks[i];
        if (!b.Fine || b.Pinned || Mixed(b.Mask))
        {
            _deferred.Remove(i);
            return false;
        }
        double lo = b.Energy.Min(), hi = b.Energy.Max(), capacity = b.Capacity[0];
        if ((hi-lo)/capacity > MergeSpanK)
        {
            if (_deferred.Add(i)) Deferrals++;
            _work.Deferred++;
            return false;
        }
        double sum = 0, correction = 0;
        foreach (double value in b.Energy)
        {
            double next = sum+value;
            correction += Math.Abs(sum)>=Math.Abs(value) ? (sum-next)+value : (value-next)+sum;
            sum = next;
        }
        double energy = sum+correction;
        MergeResidualJ += (energy-sum)-correction;
        MaxMergeChangeK = Math.Max(MaxMergeChangeK,Math.Max(hi-energy/64,energy/64-lo)/capacity);
        Resize(b,1);
        b.Energy[0] = energy;
        b.Capacity[0] = capacity*64;
        FineBlocks--;
        Merges++;
        _work.Retired++;
        _deferred.Remove(i);
        return true;
    }

    public RefinedThermalView Acquire() => Volatile.Read(ref _published);

    public RefinedThermalView Publish()
    {
        if (!_dirty) return _published;
        var view = Snapshot(checked(_published.Revision+1));
        Volatile.Write(ref _published,view);
        _dirty = false;
        return view;
    }

    private RefinedThermalView Snapshot(long revision)
    {
        var start = new int[Grid.Count+1];
        var masks = new ulong[Grid.Count];
        var energy = new double[LeafCount];
        for (int i = 0; i < Grid.Count; i++)
        {
            var b = _blocks[i];
            masks[i] = b.Mask;
            b.Energy.CopyTo(energy,start[i]);
            start[i+1] = start[i]+b.Energy.Length;
        }
        return new(this,revision,_air,_solid,start,masks,energy);
    }
}
