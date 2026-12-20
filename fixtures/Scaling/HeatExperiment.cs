using System.Diagnostics;
using System.Numerics;
using SpatialLab.Flow;
using SpatialLab.Thermal;
using SpatialLab.Downstream;

namespace SpatialLab.Scaling;

// A single retained response per experimental consumer. No discovery on strength changes.
internal sealed class HeatExperiment
{
    internal readonly ThermalField Field;
    internal ThermalGrid Grid => Field.Grid;
    internal WebCase Scene {get; private set;}
    readonly WeatherCache _cache = new(4);
    internal WeatherResponse? Wind;
    internal AirFlux? Flux;
    internal long Samples, SampleTicks, FaceTicks, WeatherTicks, Builds;
    int _model = -1, _axis;
    bool _periodic;
    internal HeatExperiment(WebCase scene, Func<DomainPoint,double> initial, int h=1, int material=0,
        ThermalGrid? grid=null)
    {
        Scene=scene;
        var b=scene.Box;
        var lo=b.Cell(b.X,b.Y,0);
        var hi=b.Cell(b.X+b.Width-1,b.Y+b.Height-1,b.Length-1);
        grid??=new ThermalGrid(new(Math.Min(lo.X,hi.X),lo.Y,Math.Min(lo.Z,hi.Z)),
            (int)(Math.Abs(lo.X-hi.X)+1)/h,b.Height/h,(int)(Math.Abs(lo.Z-hi.Z)+1)/h,h);
        ThermalMaterial air=material==2?new(1.1614*1007,.0263):new(1000,material==0?0:100);
        ThermalMaterial solid=material==2?new(2016000,1.95):new(4000,material==1?50:0);
        Field=new(grid,scene.Geometry,air,solid,initial);
    }

    internal static WebCase Empty()=>WebCase.Scene("air",new WindScene(new(-32,-8,64,32,64,1){Inlet=-32},1,4));
    internal static bool Inside(DomainPoint p)=>p.X is >-13 and <-2 && p.Y is >1 and <8 && p.Z is >-8 and <6;
    internal static WebCase Shop(int door)=>DirectionalScenes.Get(door switch{0=>"ordinary",1=>"door",_=>"partial"});
    internal void Edit(WebCase next)
    {
        Field.BindGeometry(next.Geometry);
        Scene=next;
        Flux=null;
        Wind=null;
    }
    internal DomainPoint Center(int i)=>Grid.Center(i%Grid.Width,i/Grid.Width%Grid.Height,i/(Grid.Width*Grid.Height));
    internal static Vector3 Point(DomainPoint p)=>new((float)p.X,(float)p.Y,(float)p.Z);

    internal AirFlux Prepare(int model,int axis,int distance=16,bool rebuild=false,bool periodic=false,bool profile=false)
    {
        if (model is <0 or >3 || Math.Abs(axis) is not (1 or 3)) throw new ArgumentOutOfRangeException();
        long start=Stopwatch.GetTimestamp();
        WeatherResponse? wind=null;
        if(model>=2)
        {
            if(Grid.CellMetres!=1) throw new InvalidOperationException("Environmental control requires 1 m.");
            var scene=Scene with {Box=Scene.Box with {Axis=axis}};
            wind=_cache.Bind(scene,distance,1,out _).Response;
            if(!wind.Resolved || !wind.Matches(scene,distance,1) ||
                !wind.Input.Geometry.SharesPublicationWith(Field.Materials.Geometry))
                throw new InvalidOperationException("Unresolved or incompatible response.");
        }
        WeatherTicks+=Stopwatch.GetTimestamp()-start;
        if(!rebuild && Flux?.Map==Field.Materials && Wind==wind && (_model,_axis,_periodic)==(model,axis,periodic))
            return Flux;
        start=Stopwatch.GetTimestamp();
        AirFlux result;
        if(wind!=null)
        {
            var view=wind.Acquire(1);
            result=Reconstruct(view.Sample,Math.Abs(axis),model==3,profile);
        }
        else result=Rows(model,axis,periodic);
        FaceTicks+=Stopwatch.GetTimestamp()-start;
        Builds++;
        (_model,_axis,_periodic,Wind,Flux)=(model,axis,periodic,wind,result);
        return result;
    }

    AirFlux Rows(int model,int axis,bool periodic)
    {
        var g=Grid;
        int stride=Math.Abs(axis)==1?1:g.Width*g.Height;
        int length=stride==1?g.Width:g.Depth;
        List<AirFace> faces=[];
        int inspected=0;
        double q=Math.Sign(axis)*g.CellMetres*g.CellMetres;
        if(model!=0)
        for(int i=0;i<g.Count;i++)
        {
            if(i/stride%length!=0) continue;
            int j=0;
            while(j<length && !Field.Materials.Occupied[i+j*stride]) j++;
            inspected+=length+(periodic?0:1);
            if(j<length) continue;
            int end=i+(length-1)*stride;
            for(int a=i;a<end;a+=stride) faces.Add(new(a,a+stride,Math.Abs(axis),q));
            if(periodic) faces.Add(new(end,i,Math.Abs(axis),q));
            else
            {
                faces.Add(new(i,-1,-Math.Abs(axis),-q));
                faces.Add(new(end,-1,Math.Abs(axis),q));
            }
        }
        return new(Field.Materials,faces,inspected);
    }

    internal AirFlux Reconstruct(Func<Vector3,AirSample> sample,int open,bool correct,bool profile=false)
    {
        long start=Stopwatch.GetTimestamp();
        var g=Grid;
        if(g.CellMetres!=1) throw new InvalidOperationException();
        var solid=Field.Materials.Occupied;
        var v=new Vector3[g.Count];
        for(int i=0;i<v.Length;i++)
        {
            if(solid[i]) continue;
            var a=sample(Point(Center(i)));
            if(a.State<=SpatialLab.Flow.AirState.Solid || !float.IsFinite(a.Velocity.LengthSquared()))
                throw new InvalidOperationException("Invalid wind coverage.");
            v[i]=a.Velocity;
            Samples++;
        }
        if(profile) SampleTicks+=Stopwatch.GetTimestamp()-start;
        List<AirFace> faces=new(3*g.Count);
        int inspected=0;
        for(int i=0;i<v.Length;i++)
        {
            Visit(i,1,1,i%g.Width,g.Width);
            Visit(i,2,g.Width,i/g.Width%g.Height,g.Height);
            Visit(i,3,g.Width*g.Height,i/(g.Width*g.Height),g.Depth);
        }
        return new(Field.Materials,faces,inspected,correct);

        void Visit(int a,int axis,int stride,int pos,int size)
        {
            bool exterior=axis==open || open==0 && axis!=2;
            int b=a+stride;
            if(pos+1<size)
            {
                inspected++;
                if(!solid[a]&&!solid[b])
                    faces.Add(new(a,b,axis,((double)v[a][axis-1]+v[b][axis-1])*.5));
            }
            if(!exterior) return;
            if(pos==0) { inspected++; if(!solid[a]) faces.Add(new(a,-1,-axis,-v[a][axis-1])); }
            if(pos==size-1) { inspected++; if(!solid[a]) faces.Add(new(a,-1,axis,v[a][axis-1])); }
        }
    }
}
