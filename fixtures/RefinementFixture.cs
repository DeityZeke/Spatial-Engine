using SpatialLab;
using SpatialLab.Thermal;
using static ThermalSlab;

internal sealed class RefinementFixture
{
    internal readonly ThermalGeometry Geometry = new();
    internal static readonly ThermalMaterial Wall = new(4000,0);
    internal static readonly GridPoint Toggle = new(-1,1,1);
    internal static readonly ThermalEdit[] Sealed = Layer(true), Removed = Layer(false);
    internal readonly ThermalEdit[][] DoorSteps;
    internal readonly ThermalMaterial Empty, Solid;
    internal readonly string Trace;
    internal readonly DomainPoint[] Points = new DomainPoint[64];
    internal static readonly ThermalGrid Background = new(new(-32,-8,-32),16,8,16,4);

    private static ThermalEdit[] Layer(bool occupied)
    {
        var layer = new List<ThermalEdit>();
        for (int z = -32; z < 32; z++)
        for (int y = -8; y < 24; y++) layer.Add(new(new(1,y,z),occupied));
        return layer.ToArray();
    }

    internal static IEnumerable<DomainPoint> Patches(int count)
    {
        int start = 7+2*16+8*128;
        for (int n = 0; n < count; n++)
        {
            int i = (start+733*n)%2048;
            yield return Background.Center(i%16,i/16%8,i/128);
        }
    }

    internal RefinementFixture(string trace)
    {
        Trace = trace;
        Empty = trace=="physical"?Atmospheric:Air;
        Solid = trace=="physical"?Concrete:trace=="wall"?Wall:Block;
        for (int i = 0; i < Points.Length; i++) Points[i] = new(i-31.5,2.5,1.5);
        GridPoint center = new(1,2,1), offset = new(1,5,5);
        var wide = (from y in Enumerable.Range(1,3) from z in Enumerable.Range(0,3)
                    select new ThermalEdit(new(1,y,z),false)).ToArray();
        DoorSteps = [[new(offset,true)],[new(center,false)],[new(center,true)],wide,
            wide.Select(edit=>edit with { Occupied=true }).ToArray(),[new(offset,false)]];
        if (trace=="wall") Geometry.Apply(Sealed);
        else Geometry.Apply((from x in Enumerable.Range(0,4) from e in Sealed
            select new ThermalEdit(new(x,e.Cell.Y,e.Cell.Z),true)).ToArray());
    }

    internal ThermalChange? Edit(int step)
    {
        if (Trace=="wall" && step%4==0) return Geometry.Apply(DoorSteps[step/4]);
        if (Trace=="distributed" && step%12==0) return Geometry.Apply([new(Toggle,step==0)]);
        return null;
    }

    private double Initial(DomainPoint p) => Trace=="wall" && p.X<1 ? 30 : 20;

    internal RefinedThermalField Refined(int count)
    {
        var field = new RefinedThermalField(Background,Geometry.Acquire(),Empty,Solid,
            Trace=="wall"?Initial:null,Patches(count));
        if (Trace!="wall") Heat(1,field.RegisterSource);
        return field;
    }

    internal ThermalField Dense(int h)
    {
        var grid = new ThermalGrid(Background.Origin,64/h,32/h,64/h,h);
        var field = new ThermalField(grid,Geometry.Acquire(),Empty,Solid,Trace=="wall"?Initial:null);
        if (Trace!="wall") Heat(h,field.RegisterSource);
        return field;
    }

    private static void Heat(int h,Action<long,DomainPoint,double> register)
    {
        int id = 0;
        for (int z = 0; z < 4; z+=h)
        for (int y = 0; y < 4; y+=h)
        for (int x = -4; x < 0; x+=h)
            register(++id,new(x+.5,y+.5,z+.5),100*h*h*h);
    }
}
