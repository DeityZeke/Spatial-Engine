namespace SpatialLab.Thermal;

/// <summary>Immutable, tightly packed leaf energies. Adjacent offsets differ by one or sixty-four.</summary>
public sealed class RefinedThermalView
{
    private readonly double[] _energy;
    private readonly ulong[] _masks;
    private readonly int[] _start;
    private readonly ThermalMaterial _air, _solid;
    public ThermalGrid Grid { get; }
    public long GeometryRevision { get; }
    public long Revision { get; }
    public long Substeps { get; }
    public double SimulationSeconds { get; }
    public double InitialJ { get; }
    public double InjectedJ { get; }
    public double ImportedJ { get; }
    public double ExportedJ { get; }
    public int DeferredBlocks { get; }
    public int LeafCount => _energy.Length;
    public int FineBlocks => (LeafCount-Grid.Count)/63;
    public long PayloadBytes => 8L*LeafCount+8L*_masks.Length+4L*_start.Length;

    internal RefinedThermalView(RefinedThermalField field, long revision, ThermalMaterial air, ThermalMaterial solid,
        int[] start, ulong[] masks, double[] energy)
    {
        Grid = field.Grid;
        GeometryRevision = field.GeometryRevision;
        Revision = revision;
        Substeps = field.Substeps;
        SimulationSeconds = field.SimulationSeconds;
        InitialJ = field.InitialJ;
        InjectedJ = field.InjectedJ;
        ImportedJ = field.ImportedJ;
        ExportedJ = field.ExportedJ;
        DeferredBlocks = field.DeferredBlocks;
        (_air,_solid,_start,_masks,_energy) = (air,solid,start,masks,energy);
    }

    internal static int Child(DomainPoint p) => (int)(((long)Math.Floor(p.X)&3) |
        (((long)Math.Floor(p.Y)&3)<<2) | (((long)Math.Floor(p.Z)&3)<<4));

    private bool Fine(int i) => _start[i+1]-_start[i] == 64;
    private int Index(int i,DomainPoint p) => Fine(i) ? Child(p) : 0;
    private ThermalMaterial Material(int i,int j) => (_masks[i] & (1UL<<j)) != 0 ? _solid : _air;
    private double Capacity(int i,int j) => Material(i,j).VolumetricCapacity*(Fine(i)?1:64);
    private double Temperature(int i,int j) => 20+_energy[_start[i]+j]/Capacity(i,j);

    public int CellMetresAt(DomainPoint p) => Fine(Grid.Locate(p)) ? 1 : 4;
    public bool IsOccupied(DomainPoint p)
    {
        int i = Grid.Locate(p);
        return (_masks[i] & (1UL<<Index(i,p))) != 0;
    }
    public double CapacityAt(DomainPoint p)
    {
        int i = Grid.Locate(p);
        return Capacity(i,Index(i,p));
    }
    public double Sample(DomainPoint p)
    {
        int i = Grid.Locate(p);
        return Temperature(i,Index(i,p));
    }
    public void SamplePositions(ReadOnlySpan<DomainPoint> points, Span<double> results)
    {
        if (results.Length < points.Length) throw new ArgumentException("Output too short.");
        for (int i = 0; i < points.Length; i++) results[i] = Sample(points[i]);
    }

    public double Average(DomainBounds box)
    {
        var a = box.Min;
        var b = box.Max;
        var o = Grid.Origin;
        var end = Grid.Bounds.Max;
        if (!(a.X < b.X && a.Y < b.Y && a.Z < b.Z && a.X >= o.X && a.Y >= o.Y && a.Z >= o.Z
            && b.X <= end.X && b.Y <= end.Y && b.Z <= end.Z)) throw new ArgumentOutOfRangeException(nameof(box));
        double sum = 0, volume = 0;
        int x1 = Grid.Cell(Math.BitDecrement(b.X),o.X), y1 = Grid.Cell(Math.BitDecrement(b.Y),o.Y),
            z1 = Grid.Cell(Math.BitDecrement(b.Z),o.Z);
        for (int z = Grid.Cell(a.Z,o.Z); z <= z1; z++)
        for (int y = Grid.Cell(a.Y,o.Y); y <= y1; y++)
        for (int x = Grid.Cell(a.X,o.X); x <= x1; x++)
        {
            int i = Grid.Index(x,y,z);
            int h = Fine(i)?1:4;
            for (int j = 0; j < _start[i+1]-_start[i]; j++)
            {
                double weight = Overlap(o.X+4L*x+(j&3),h,a.X,b.X)
                    * Overlap(o.Y+4L*y+((j>>2)&3),h,a.Y,b.Y)
                    * Overlap(o.Z+4L*z+(j>>4),h,a.Z,b.Z);
                sum += Temperature(i,j)*weight;
                volume += weight;
            }
        }
        return sum/volume;

        static double Overlap(double x,int h,double lo,double hi) =>
            Math.Max(0,Math.Min(hi,x+h)-Math.Max(lo,x))/(hi-lo);
    }

    public ThermalBalance Measure()
    {
        double sum = 0, correction = 0, min = double.PositiveInfinity, max = double.NegativeInfinity;
        for (int i = 0; i < Grid.Count; i++)
        for (int j = 0; j < _start[i+1]-_start[i]; j++)
        {
            double t = Temperature(i,j);
            min = Math.Min(min,t);
            max = Math.Max(max,t);
            double term = _energy[_start[i]+j]-correction;
            double next = sum+term;
            correction = (next-sum)-term;
            sum = next;
        }
        return new(InitialJ,InjectedJ,0,sum,min,max) { ImportedJ=ImportedJ,ExportedJ=ExportedJ };
    }
}
