namespace SpatialLab.Thermal;

// Quarter-metre ticks. Half-open bounds, including at negative coordinates.
internal readonly record struct RoomPoint(int X,int Y,int Z)
{
    internal RoomPoint Block(int h)=>new(X & -h,Y & -h,Z & -h);
    internal RoomPoint Offset(int x,int y,int z)=>new(X+x,Y+y,Z+z);
    internal RoomPoint Shift(int axis,int d)=>axis switch
    {
        0=>Offset(d,0,0),1=>Offset(0,d,0),_=>Offset(0,0,d)
    };
    internal bool Inside(RoomPoint lo,RoomPoint hi)=>
        X>=lo.X && X<hi.X && Y>=lo.Y && Y<hi.Y && Z>=lo.Z && Z<hi.Z;
    internal int Index(RoomPoint origin,int h)=>
        (X-origin.X)/h+4*((Y-origin.Y)/h+4*((Z-origin.Z)/h));
}

internal readonly record struct RoomRoute(RoomPoint A,RoomPoint B,double Rate,bool Exterior=false);

// The producer supplies balanced, signed subfaces and the geometry they belong to.
internal sealed class RoomFlow(OccupancyView geometry,int pitch,IEnumerable<RoomRoute> routes)
{
    internal bool ClosedIsland {get;init;}
    internal bool RememberEndpoints {get;init;}
    internal (RoomPoint Min,RoomPoint Max)? Bounds {get;init;}
    // A prepared producer can stream rates for the consumer's current support.
    internal Action<Func<RoomPoint,int>,Action<RoomRoute>>? Supply { get; init; }
    readonly RoomRoute[] data=routes.Where(r=>r.Rate!=0).ToArray();
    internal ReadOnlySpan<RoomRoute> Routes=>data;
    internal readonly OccupancyView Geometry=geometry;
    internal readonly int Pitch=pitch;
}

internal readonly record struct RoomCell(RoomPoint P,int H,double Energy,double Capacity,bool Solid,bool Active)
{
    internal double Temperature=>20+Energy/Capacity;
}

internal sealed class RoomView
{
    readonly RoomCell[] cells;
    readonly Dictionary<(RoomPoint,int),int> index;
    readonly RoomPoint lo,hi;
    readonly bool implicitAir;
    internal ReadOnlySpan<RoomCell> Cells=>cells;
    internal RoomView(RoomCell[] data,RoomPoint min,RoomPoint max,bool background)
    {
        cells=data;lo=min;hi=max;implicitAir=background;
        index=new(data.Length);
        for(int i=0;i<data.Length;i++) index.Add((data[i].P,data[i].H),i);
    }
    internal double Sample(RoomPoint p)
    {
        if(!p.Inside(lo,hi)) throw new ArgumentOutOfRangeException(nameof(p));
        for(int h=16;h>0;h/=4)
            if(index.TryGetValue((p.Block(h),h),out int i)) return cells[i].Temperature;
        return implicitAir?20:throw new InvalidOperationException("Missing heat coverage");
    }
    internal double Joules(RoomPoint min,RoomPoint max)
    {
        if(!min.Inside(lo,hi)|| !max.Offset(-1,-1,-1).Inside(min,hi)) throw new ArgumentOutOfRangeException();
        double sum=0;
        foreach(var c in cells)
        {
            int h=c.H;
            int x=Math.Min(max.X,c.P.X+h)-Math.Max(min.X,c.P.X);
            int y=Math.Min(max.Y,c.P.Y+h)-Math.Max(min.Y,c.P.Y);
            int z=Math.Min(max.Z,c.P.Z+h)-Math.Max(min.Z,c.P.Z);
            if(x>0 && y>0 && z>0) sum+=c.Energy*(x*y*z)/(h*h*h);
        }
        return sum;
    }
}
