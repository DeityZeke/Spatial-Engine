using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal sealed class Opening
{
    internal readonly WindScene World;
    internal readonly HeatExperiment Heat;
    internal readonly string Mode;
    internal readonly int Hole,Probe;
    internal readonly long CreateTicks,ThermalTicks;
    internal AirFlux Flux=null!;
    internal PortAir? Air;
    internal int Orientation,Builds;
    internal bool Closed,Stopped;
    internal long MapTicks,EditTicks,BindTicks,ReadyTicks;
    internal static readonly DomainPoint Heater=new(-.5,.5,.5);

    internal Opening(string mode,int width=32,bool closed=false,double? uniform=null,bool pure=false)
    {
        long start=Stopwatch.GetTimestamp();
        Mode=mode;
        Closed=closed;
        World=new(new(-4,-4,8,8,width,1){Inlet=-width/2},1,4);
        for(int y=-4;y<4;y++) for(int z=-4;z<4;z++)
            if(closed || y!=0 || z!=0) World.World.StageCell(new(0,y,z),true);
        World.Publish();
        CreateTicks=Stopwatch.GetTimestamp()-start;
        start=Stopwatch.GetTimestamp();
        Heat=new(WebCase.Scene("port",World,true),p=>uniform??(p==Heater?50:20),
            material:pure||uniform.HasValue?0:3);
        Hole=Heat.Grid.Locate(new(.5,.5,.5));
        Probe=Hole+1;
        ThermalTicks=Stopwatch.GetTimestamp()-start;
    }

    internal void Edit(bool close,bool distant=false)
    {
        long start=Stopwatch.GetTimestamp();
        if(distant) World.World.StageCell(new(-12,-3,-3),true);
        else World.World.StageCell(new(0,0,0),close);
        World.Publish();
        EditTicks=Stopwatch.GetTimestamp()-start;
        start=Stopwatch.GetTimestamp();
        Heat.Edit(WebCase.Scene("port",World,true));
        MapTicks=Stopwatch.GetTimestamp()-start;
        Closed=close;
        Orientation=0;
        Air=null;
    }

    internal void Prepare(int axis,bool stop=false)
    {
        if(axis==Orientation && stop==Stopped) return;
        long start=Stopwatch.GetTimestamp();
        var g=Heat.Grid;
        var f=Heat.Field;
        if(Mode is "Fine" or "Mixed")
        {
            var candidate=new PortAir(Heat.Scene,g,axis,Mode=="Mixed",stop:stop);
            long t=Stopwatch.GetTimestamp();
            Flux=candidate.Bind(Heat);
            BindTicks=Stopwatch.GetTimestamp()-t;
            Air=candidate;
        }
        else if(Mode=="T3") Flux=Heat.Prepare(3,axis);
        else
        {
            List<AirFace> rates=[];
            if(Mode=="T1"&&!stop)
            {
                int a=Hole-g.Width/2;
                rates.Add(new(a,-1,-1,-axis));
                for(int j=0;j<g.Width-1;j++) rates.Add(new(a+j,a+j+1,1,axis));
                rates.Add(new(a+g.Width-1,-1,1,axis));
            }
            Flux=new(f.Materials,rates,rates.Count);
        }
        Builds++;
        Orientation=axis;
        Stopped=stop;
        ReadyTicks=Stopwatch.GetTimestamp()-start;
    }

    internal double Aperture(int cell)
    {
        foreach(var face in Flux.Active)
            if(face.A==cell && face.Axis==1) return face.Q;
        return 0;
    }
    internal int Advance(double seconds,double strength=1,double outside=20,double reference=20,AirWork? work=null)
    {
        if(Orientation==0 || !World.Geometry.SharesPublicationWith(Heat.Field.Materials.Geometry))
            throw new InvalidOperationException("Stale opening");
        return Heat.Field.Transport(Flux,Stopped?0:strength,seconds,outside,reference,work);
    }
}
