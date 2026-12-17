using SpatialLab.Smoke;
using SpatialLab.Thermal;

namespace SpatialLab.Draft;

internal sealed class Climate(string profile,double seconds=0)
    :SmokeTemperature(profile is "ambient" or "missing"?20:100)
{
    public override double? Sample(double x,double y,double z)=>profile switch
    {
        "missing"=>null,"ambient"=>20,"cold"=>-20,"hot"=>100,
        "local"=>x*x+z*z<1&&y<2?100:20,
        "column"=>x*x+z*z<1?100:20,
        "warm"=>y>=5.5?60:20,
        "cool"=>y>=5.5?60-80*Math.Min(1,seconds/12):20,
        "gradient"=>20+10*Math.Clamp(y,0,8),
        "switch"=>seconds<6?100:-20,
        _=>throw new ArgumentException(profile)
    };
}

internal sealed class HeatReading(ThermalView? dense,RefinedThermalView? adaptive,ThermalBalance balance)
    :SmokeTemperature(balance.MaxCelsius)
{
    internal ThermalBalance Balance=>balance;
    internal int Count=>adaptive?.LeafCount??dense!.Grid.Count;
    internal int Pitch(DomainPoint p)=>adaptive?.CellMetresAt(p)??dense!.Grid.CellMetres;
    public override double? Sample(double x,double y,double z)
    {
        if(x is < -4 or >=4||y is <0 or >=8||z is < -4 or >=4)return null;
        DomainPoint p=new(x,y,z);
        return adaptive?.Sample(p)??dense!.Sample(p);
    }
}

// Conduction in a separate insulated volume. Fire only registers sources.
internal sealed class Fire
{
    readonly ThermalField? dense;
    readonly RefinedThermalField? adaptive;
    internal HeatReading Reading {get;private set;}
    internal double Watts {get;private set;}
    internal long Steps=>dense?.Substeps??adaptive!.Substeps;
    internal Fire(int pitch,DomainPoint patch)
    {
        if(pitch==0)
        {
            var world=new OccupancyWorld(new(4,4,4,4));
            adaptive=new(new(new(-4,0,-4),2,2,2,4),world.Publish(),new(1000,100),new(1000,100),fixedPatches:[patch]);
        }
        else dense=new(new ThermalGrid(new(-4,0,-4),8/pitch,8/pitch,8/pitch,pitch));
        Reading=Publish();
    }
    internal void Control(DomainPoint p,double watts)
    {
        if(watts>0)
        {
            if(Watts==0){dense?.RegisterSource(1,p,watts);adaptive?.RegisterSource(1,p,watts);}
            else
            {
                dense?.MoveSource(1,p);adaptive?.MoveSource(1,p);
                dense?.SetPower(1,watts);adaptive?.SetPower(1,watts);
            }
        }
        else if(Watts>0){dense?.RemoveSource(1);adaptive?.RemoveSource(1);}
        Watts=watts;
    }
    internal void Advance(){dense?.Advance(.1);adaptive?.Advance(.1);}
    internal HeatReading Publish()
    {
        var d=dense?.Publish();var a=adaptive?.Publish();
        return Reading=new(d,a,d?.Measure()??a!.Measure());
    }
    internal static void Emit(SmokeField f,int id,Site start,double rate)
    {
        for(int j=0;j<4;j++)
            if(rate>0)f.Set(id+j,new(start.X+j%2,start.Y,start.Z+j/2),rate/4);
            else f.Remove(id+j);
    }
}
