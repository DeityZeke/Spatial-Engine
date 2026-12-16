using System.Diagnostics;

namespace SpatialLab.Thermal;

/// <summary>Serialized writer. Only Acquire and publication reads are intended for concurrent readers.</summary>
public sealed partial class ThermalField
{
    public const int MaxSubsteps = 4096;
    private readonly record struct Heater(int Cell, double Watts);
    private readonly SortedList<long, Heater> _sources = new();
    private double[] _current, _next;
    private ThermalView _published;
    private readonly double _initial, _inputLimit;
    private double _injected, _imported, _exported, _absoluteImports;
    private ThermalMap? _map;
    private bool _geometryChanged;

    public double StableSeconds => _map?.StableSeconds ?? Grid.StableSeconds;

    public ThermalGrid Grid { get; }
    public double SimulationSeconds { get; private set; }
    public long Substeps { get; private set; }
    public int SourceCount => _sources.Count;

    public ThermalField(ThermalGrid grid, Func<DomainPoint,double>? initialCelsius = null)
        : this(grid,null,initialCelsius) { }

    public ThermalField(ThermalGrid grid, OccupancyView geometry, ThermalMaterial empty, ThermalMaterial solid,
        Func<DomainPoint,double>? initialCelsius = null, ThermalPartition? partition = null)
        : this(grid,new ThermalMap(grid,geometry,empty,solid,partition),initialCelsius) { }

    private ThermalField(ThermalGrid grid, ThermalMap? map, Func<DomainPoint,double>? initialCelsius)
    {
        ArgumentNullException.ThrowIfNull(grid);
        _map = map;
        Grid = grid;
        _current = new double[grid.Count];
        _next = new double[grid.Count];
        // Bound absolute initial energy plus future input to leave headroom for pairwise arithmetic and conversion.
        double limit = map == null ? (double.MaxValue / 32) * Math.Min(1,grid.Capacity) : 1e250;
        double magnitude = 0, correction = 0;
        if (initialCelsius != null)
        {
            for (int z = 0; z < grid.Depth; z++)
            for (int y = 0; y < grid.Height; y++)
            for (int x = 0; x < grid.Width; x++)
            {
                double t = initialCelsius(grid.Center(x,y,z));
                double energy = (t - ThermalGrid.ReferenceCelsius) * (map?.Capacity[grid.Index(x,y,z)] ?? grid.Capacity);
                magnitude += Math.Abs(energy);
                if (!(t >= -273.15 && magnitude <= limit)) throw new ArgumentOutOfRangeException(nameof(initialCelsius));
                _current[grid.Index(x,y,z)] = energy;
                double term = energy - correction;
                double sum = _initial + term;
                correction = (sum - _initial) - term;
                _initial = sum;
            }
        }
        _inputLimit = limit - magnitude;
        _published = new(grid,_current,0,0,0,_initial,0,map,0,0);
    }

    /// <summary>Reconcile the final published materials privately. Omit the partition to transmit normally.</summary>
    public void BindGeometry(OccupancyView geometry, ThermalPartition? partition = null) =>
        BindGeometry(geometry,partition,null);

    internal void BindGeometry(OccupancyView geometry, ThermalPartition? partition, ThermalWork? work)
    {
        var old = _map ?? throw new InvalidOperationException("Construct the field with a material mapping first.");
        if (geometry.SharesPublicationWith(old.Geometry) && partition == old.Partition) return;
        var next = new ThermalMap(Grid,geometry,old.Empty,old.Solid,partition,old,work);
        // Stage replacements in scratch. A rejected map or ledger leaves the previous binding intact.
        double imported = 0, exported = 0, magnitude = 0;
        for (int i = 0; i < Grid.Count; i++)
        {
            if (next.Occupied[i] == old.Occupied[i])
            {
                _next[i] = _current[i];
                continue;
            }
            var material = next.Occupied[i] ? next.Solid : next.Empty;
            exported += _current[i];
            _next[i] = next.Capacity[i] * (material.IntroducedCelsius - ThermalGrid.ReferenceCelsius);
            imported += _next[i];
            magnitude += Math.Abs(_next[i]);
        }
        if (_absoluteImports + magnitude + _injected > _inputLimit) throw new OverflowException();
        (_current,_next) = (_next,_current);
        _absoluteImports += magnitude;
        _imported += imported;
        _exported += exported;
        _map = next;
        _geometryChanged = true;
    }

    public ThermalView Acquire() => Volatile.Read(ref _published);

    public ThermalView Publish()
    {
        if (!_geometryChanged && _published.Substeps == Substeps) return _published;
        var view = new ThermalView(Grid,_current,checked(_published.Revision+1),SimulationSeconds,Substeps,_initial,_injected,_map,_imported,_exported,_boundaryJ);
        _geometryChanged = false;
        Volatile.Write(ref _published,view);
        return view;
    }

    public void RegisterSource(long id, DomainPoint position, double powerWatts) =>
        _sources.Add(id,new(Grid.Locate(position),Power(powerWatts)));

    public void MoveSource(long id, DomainPoint position) =>
        _sources[id] = _sources[id] with { Cell = Grid.Locate(position) };

    public void SetPower(long id, double powerWatts) =>
        _sources[id] = _sources[id] with { Watts = Power(powerWatts) };

    public void RemoveSource(long id)
    {
        if (!_sources.Remove(id)) throw new KeyNotFoundException();
    }

    private static double Power(double watts) => double.IsFinite(watts) && watts >= 0
        ? watts : throw new ArgumentOutOfRangeException(nameof(watts));

    /// <summary>Advances the complete interval privately. Returns the number of equal Euler substeps.</summary>
    public int Advance(double seconds) => Advance(seconds, null);

    internal int Advance(double seconds, ThermalWork? work)
    {
        if (seconds == 0) return 0;
        double time = SimulationSeconds + seconds;
        if (!(seconds > 0 && double.IsFinite(time) && time > SimulationSeconds))
            throw new ArgumentOutOfRangeException(nameof(seconds));
        double required = Math.Ceiling(seconds / StableSeconds);
        if (required > MaxSubsteps) throw new ArgumentOutOfRangeException(nameof(seconds), "Split the interval into smaller requests.");
        int steps = Math.Max(1, (int)required);
        double dt = seconds / steps;
        if (dt > StableSeconds)
        {
            if (++steps > MaxSubsteps) throw new ArgumentOutOfRangeException(nameof(seconds));
            dt = seconds / steps;
        }
        long totalSteps = checked(Substeps + steps);
        double added = 0;
        for (int i = 0; i < _sources.Count; i++)
        {
            double power = _sources.Values[i].Watts;
            if (power > 0 && power * dt == 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            added += power * seconds;
        }
        if (_injected + added + _absoluteImports > _inputLimit) throw new OverflowException("Energy input exceeds numerical range.");
        double fraction = double.IsInfinity(StableSeconds) ? 0 : dt / StableSeconds;
        if (_map == null && Grid.MaxNeighbors != 0) fraction /= Grid.MaxNeighbors;
        if (double.IsFinite(StableSeconds) && fraction == 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        for (int step = 0; step < steps; step++)
        {
            long start = work == null ? 0 : Stopwatch.GetTimestamp();
            if (_map == null) Exchange(fraction);
            else ExchangeMaterials(_map,dt);
            if (work != null)
            {
                long end = Stopwatch.GetTimestamp();
                work.ExchangeTicks += end-start;
                start = end;
            }
            for (int i = 0; i < _sources.Count; i++)
            {
                var source = _sources.Values[i];
                _next[source.Cell] += source.Watts * dt;
            }
            if (work != null) work.SourceTicks += Stopwatch.GetTimestamp()-start;
            (_current,_next) = (_next,_current);
        }
        _injected += added;
        SimulationSeconds = time;
        Substeps = totalSteps;
        return steps;
    }

    private void ExchangeMaterials(ThermalMap map, double dt)
    {
        _current.CopyTo(_next,0);
        int w = Grid.Width, plane = w*Grid.Height;
        for (int i = 0; i < _current.Length; i++)
        {
            double t = _current[i]/map.Capacity[i];
            Face(i,i+1,t,map.Faces[3*i]);
            Face(i,i+w,t,map.Faces[3*i+1]);
            Face(i,i+plane,t,map.Faces[3*i+2]);
        }

        void Face(int a, int b, double t, double conductance)
        {
            if (conductance == 0) return;
            double joules = (t - _current[b]/map.Capacity[b]) * (conductance*dt);
            _next[a] -= joules;
            _next[b] += joules;
        }
    }

    private void Exchange(double fraction)
    {
        _current.CopyTo(_next,0);
        int width = Grid.Width, height = Grid.Height, depth = Grid.Depth;
        int i = 0;
        for (int z = 0; z < depth; z++)
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++, i++)
        {
            if (x+1 < width) Face(i,i+1);
            if (y+1 < height) Face(i,i+width);
            if (z+1 < depth) Face(i,i+width*height);
        }

        void Face(int a, int b)
        {
            // Identical C on both sides, so Q = (Ea - Eb) G dt / C.
            double joules = (_current[a] - _current[b]) * fraction;
            _next[a] -= joules;
            _next[b] += joules;
        }
    }
}

internal sealed class ThermalWork
{
    public long ExchangeTicks, SourceTicks;
    public long MappingTicks, CapacityTicks, ConductanceTicks, StabilityTicks, Queries, ChangedCells, ChangedFaces;
}
