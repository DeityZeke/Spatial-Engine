using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal sealed class ThroughPort(int method,bool closed=false,double? uniform=null,int width=32)
{
    internal readonly Opening Fixture=new("Mixed",width,closed,uniform);
    internal ThermalField Field=>Fixture.Heat.Field;
    internal PortConsumer Consumer=null!;
    internal PortAir Air=>Consumer.Air;
    internal AirFlux Bound=null!;
    internal int Builds;
    internal void Prepare(int sign,bool stop=false)
    {
        var e=Fixture.Heat;
        Consumer=new(new(e.Scene,e.Grid,sign,true,stop:stop,transfer:method));
        Bound=Consumer.Dense(e);
        Builds++;
    }
    internal int Advance(double seconds,double outside=20,double reference=20,AirWork? work=null)=>
        Field.Transport(Bound,1,seconds,outside,reference,work);
    internal double OpeningRate()
    {
        foreach(var face in Bound.Faces)
            if(face.A==Fixture.Hole && face.Axis==1) return face.Q;
        return 0;
    }
}
