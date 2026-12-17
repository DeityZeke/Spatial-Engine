namespace SpatialLab.Smoke;

// Signed quarter-meter addresses. All boxes are half open.
public readonly record struct Site(int X,int Y,int Z)
{
    public Site Align(int h)=>new(X & -h,Y & -h,Z & -h);
    public Site Shift(int axis,int n)=>axis switch {0=>new(X+n,Y,Z),1=>new(X,Y+n,Z),_=>new(X,Y,Z+n)};
    internal int Offset(Site p,int h)=>(X-p.X)/h+4*((Y-p.Y)/h+4*((Z-p.Z)/h));
    internal GridPoint Meter=>new(X>>2,Y>>2,Z>>2);
}

public enum Condensation { Cubic, Interior, Profile }
public enum SmokeMode { Fine, Meter, Adaptive, Halo }
public enum Coverage { Air, Solid, Outside }
public readonly record struct SmokeCell(Site P,int H,double Mass,bool Active,bool New,bool Eligible,bool Slab=false)
{
    public int Height=>Slab?1:H;
    public double Volume=>H*H*Height/64d;
    public double Concentration=>Mass/Volume;
}

public readonly record struct Balance(double Initial,double Emitted,double Imported,double Escaped,
    double Dissipated,double Displaced,double Retired,double Current)
{
    public double Residual=>Current-(Initial+Emitted+Imported-Escaped-Dissipated-Displaced-Retired);
}

public sealed class SmokeView
{
    readonly SmokeCell[] cells;
    readonly Dictionary<(Site,int),int>? lookup;
    readonly HashSet<GridPoint> solids;
    readonly int half,pitch;
    public readonly Balance Ledger;
    public readonly VentObservation? Ventilation;
    public double RoomQuantity=>Ledger.Current-(Ventilation?.Inventory??0);
    public readonly double Seconds;
    public readonly OccupancyView? Geometry;
    public ReadOnlySpan<SmokeCell> Cells=>cells;
    internal SmokeView(SmokeCell[] data,HashSet<GridPoint> occupied,int radius,int h,
        Balance balance,double seconds,OccupancyView? geometry,VentObservation? ventilation=null)
    {
        Ventilation=ventilation;
        cells=data;solids=occupied;half=radius;pitch=h;Ledger=balance;Seconds=seconds;Geometry=geometry;
        if(h>0 && occupied.Count==0) return;
        lookup=new(data.Length);
        for(int i=0;i<data.Length;i++) lookup.Add((data[i].P,data[i].Slab?-4:data[i].H),i);
    }
    public Coverage Read(Site p,out SmokeCell result)
    {
        result=default;
        if(p.X< -half || p.X>=half || p.Y<0 || p.Y>=32 || p.Z< -16 || p.Z>=16) return Coverage.Outside;
        if(lookup==null)
        {
            result=cells[(p.X+half)/pitch+2*half/pitch*(p.Y/pitch+32/pitch*((p.Z+16)/pitch))];
            return Coverage.Air;
        }
        if(solids.Contains(p.Meter)) return Coverage.Solid;
        for(int h=16;h>=1;h/=4)
            if(lookup.TryGetValue((p.Align(h),h),out int index)){result=cells[index];return Coverage.Air;}
        if(lookup.TryGetValue((new(p.X&-4,p.Y,p.Z&-4),-4),out int slab))
        {result=cells[slab];return Coverage.Air;}
        result=new(p.Align(16),16,0,false,false,false);
        return Coverage.Air;
    }
    public double Quantity(Site lo,Site hi)
    {
        if(lo.X< -half || hi.X>half || lo.Y<0 || hi.Y>32 || lo.Z< -16 || hi.Z>16 ||
            lo.X>=hi.X || lo.Y>=hi.Y || lo.Z>=hi.Z) throw new ArgumentOutOfRangeException();
        double sum=0;
        foreach(var c in cells)
        {
            int x=Math.Min(hi.X,c.P.X+c.H)-Math.Max(lo.X,c.P.X);
            int y=Math.Min(hi.Y,c.P.Y+c.Height)-Math.Max(lo.Y,c.P.Y);
            int z=Math.Min(hi.Z,c.P.Z+c.H)-Math.Max(lo.Z,c.P.Z);
            if(x>0 && y>0 && z>0) sum+=c.Concentration*(x*y*z/64d);
        }
        return sum;
    }
}
