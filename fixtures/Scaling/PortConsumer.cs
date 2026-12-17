using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal sealed class PortConsumer(PortAir air)
{
    internal readonly MovementWork Work=new();
    internal PortAir Air=>air;
    internal Action<AirFace,int,int,string>? Inspect {get;set;}
    internal long OrderTicks,BindTicks;
    internal RoomFlow Room(bool remember=false)
    {
        if(air.Method==0) return HeaterRoom.Adapt(air);
        RoomPoint Point(int i)=>HeaterRoom.At(air.Domain,i);
        return new(air.Geometry,4,[])
        {
            RememberEndpoints=remember,
            Bounds=(Point(0),Point(air.Domain.Count-1).Offset(4,4,4)),
            Supply=(pitch,send)=>air.Supply(i=>pitch(Point(i))==4,
                f=>send(new(Point(f.A),f.B<0?default:Point(f.B),f.Q,f.B<0)),Work,Inspect)
        };
    }
    internal AirFlux Dense(HeatExperiment e)
    {
        long start=Stopwatch.GetTimestamp();
        if(air.Method==0)
        {
            var old=air.Bind(e);
            BindTicks+=Stopwatch.GetTimestamp()-start;
            return old;
        }
        var g=e.Grid;
        var map=e.Field.Materials;
        if(!air.Geometry.SharesPublicationWith(map.Geometry) || g.Origin!=air.Domain.Origin ||
            (g.Width,g.Height,g.Depth,g.CellMetres)!=(air.Domain.Width,air.Domain.Height,air.Domain.Depth,1))
            throw new InvalidOperationException("Stale dense observation");
        for(int i=0;i<air.Owner.Length;i++)
            if((air.Owner[i]<0)!=map.Occupied[i]) throw new InvalidOperationException("Material mismatch");
        // All open meter faces may be demanded. Allocate the final consumer
        // buffer once and expose only the occupied prefix to transport.
        int capacity=0;
        foreach(var c in air.Connections) if(c.Q!=0) capacity+=c.Width*c.Width;
        if(capacity!=0) capacity+=checked((int)air.Coarse*144);
        if(capacity>600000) throw new InvalidOperationException("Dense mapping cap");
        var data=new AirFace[capacity];
        int used=0;
        air.Supply(_=>true,f=>data[used++]=f,Work,Inspect);
        long t=Stopwatch.GetTimestamp();
        if(air.Method==2) Array.Sort(data,0,used,FaceOrder.Instance);
        OrderTicks+=Stopwatch.GetTimestamp()-t;
        var flux=new AirFlux(map,data,used,g.Count*3+g.Count/g.Width);
        BindTicks+=Stopwatch.GetTimestamp()-start;
        return flux;
    }
    sealed class FaceOrder:IComparer<AirFace>
    {
        internal static readonly FaceOrder Instance=new();
        public int Compare(AirFace a,AirFace b)=>a.A==b.A?a.Axis.CompareTo(b.Axis):a.A.CompareTo(b.A);
    }
}
