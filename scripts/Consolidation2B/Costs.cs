using SpatialLab.Wind;
using Spatial.Objects;
namespace Baseline;

static partial class Program
{
    static void Trial(string scene,string model,string op,Func<long> job,int n=1)
    {
        Add(scene,model,op,n,job);
        Add(scene,model+"-dup",op,n,job);
    }

    static void Measure(string family)
    {
        switch(family)
        {
            case "boundary": Boundaries(); break;
            case "consumers": Consumers(); break;
            case "shelter": Shelter(); break;
            case "exterior":
            case "publication": Vent(family); break;
            case "joint": Replay(); break;
            case "memory": Memory(); break;
            default: throw new ArgumentException(family);
        }
    }

    static long Bits(double v)=>BitConverter.DoubleToInt64Bits(v);
    static void Boundaries()
    {
        var lattice=new DomainLattice(5,5,5,5);
        var field=new WindField(lattice,WindSource.Constant(new(2,0,0)),5);
        var heat=new ThermalField(new ThermalGrid(new(-4,0,-4),8,8,8),p=>25+p.Y);
        var view=heat.Acquire();
        SmokeTemperature degrees=new Degrees(view);
        var ps=Enumerable.Range(0,128).Select(i=>new DomainPoint(i%8-3.5,(i/8)%8+.5,.5)).ToArray();
        var dst=new double[ps.Length];
        Trial("heat","Native","sample",()=>{double sum=0;foreach(var p in ps)sum+=view.Sample(p);return Bits(sum);},128);
        Trial("heat","Abstract","sample",()=>{double sum=0;foreach(var p in ps)sum+=degrees.Sample(p.X,p.Y,p.Z)!.Value;return Bits(sum);},128);
        Trial("heat","Batch","sample",()=>{view.SamplePositions(ps,dst);double sum=0;foreach(var v in dst)sum+=v;return Bits(sum);},128);
        Trial("heat","Current","acquire",()=>heat.Acquire().Revision);
        Trial("heat","Current","publish",()=>heat.Publish().Revision);
        Trial("heat","Current","average",()=>Bits(view.Average(view.Grid.Bounds)));
        Trial("wind","Native","sample",()=>{double sum=0;foreach(var p in ps)sum+=field.Evaluate(p,0).X;return Bits(sum);},128);
        Trial("wind","Scalar","sample",()=>{double sum=0;foreach(var p in ps)sum+=2;return Bits(sum);},128);
        Trial("identity","Lattice","address",()=>{long sum=0;foreach(var p in ps)sum+=lattice.GetFinestBounds(lattice.Resolve(p,5)).Min.X;return sum;},128);
        Trial("identity","Dyadic","address",()=>{long sum=0;foreach(var p in ps)sum+=Address(p.X,0);return sum;},128);
        Trial("identity","Floor","address",()=>{long sum=0;foreach(var p in ps)sum+=(long)Math.Floor(p.X);return sum;},128);
        var geom=Exposure.Scene("posts").Acquire();
        var native=Enumerable.Range(0,128).Select(i=>new N.GridPoint(i%16,0,i/16)).ToArray();
        Trial("geometry","Native","sample",()=>{long sum=0;foreach(var p in native)sum+=(int)geom.GetCell(p);return sum;},128);
        Trial("geometry","Convert","sample",()=>{long sum=0;for(int i=0;i<128;i++)sum+=(int)geom.GetCell(new(i%16,0,i/16));return sum;},128);
        Trial("geometry","Local","sample",()=>{var local=geom.Resolve(default);long sum=0;foreach(var p in native)sum+=(int)local.GetCell(p);return sum;},128);
        PortLink[] raw=[new(0,-1,0,-2),new(1,-1,0,2),new(0,1,1,0)];
        var flux=Duct.Air(2);
        var fixedFaces=flux.Faces.ToArray();
        Trial("air","Original","prepare",()=>{var edges=raw.ToArray();PortProjection.Balance(2,edges);return Bits(edges[2].Q);});
        Trial("air","Public","prepare",()=>Bits(Duct.Air(2).Faces[2].Rate));
        Trial("air","Array","face",()=>Bits(fixedFaces[2].Rate));
        Trial("air","Public","face",()=>Bits(flux.Faces[2].Rate));
        var idx=new ObjectIndex();
        for(int i=0;i<256;i++)idx.Set(i,new(i,0,0,i+2,1,1));
        var items=idx.Publish();
        long[] ids=new long[32];
        Trial("objects","Scan","query",()=>items.Query(new(128,0,0,144,1,1),ids));
    }

    static void Consumers()
    {
        foreach(var pair in new[]{("Off",Input.None,Input.None),("Zero",Input.Zero,Input.None),
            ("Draft",Input.Prescribed,Input.None),("Degrees",Input.None,Input.Prescribed),
            ("Wind",Input.Observed,Input.None),("Heat",Input.None,Input.Observed),("Both",Input.Observed,Input.Observed)})
        {
            Trial("room",pair.Item1,"replay",()=>
            {
                var r=new Room(true);
                for(int i=0;i<12;i++)
                {
                    if(i==4)r.Door(false);
                    if(i==8){r.Door(true);r.SetSource(false);}
                    r.Tick(pair.Item2,pair.Item3);
                }
                return Bits(r.Plume.Ledger.Current);
            });
        }
        Trial("room","Off","build",()=>new Room(true).Smoke.Records);
        var room=new Room(true);
        Trial("room","Toggle","edit",()=>{room.Door(!room.DoorOpen);return room.Heat.Acquire().Revision;});
        Trial("heat","Standalone","build",()=>new ThermalField(new ThermalGrid(new(-4,0,-4),8,8,8)).Grid.Count);
        Trial("wind","Standalone","build",()=>new WindField(room.Grid,WindSource.Constant(Vector3.UnitX),5).EvaluationDepth);
        Trial("smoke","Standalone","build",()=>Smoke(false).Records);
        Trial("air","Reuse","transfer",()=>Bits(Duct.Advance(air,60,20,20,.025).Right));
        Trial("air","Recreate","transfer",()=>Bits(Duct.Advance(Duct.Air(2),60,20,20,.025).Right));
    }
    static BalancedFlux air => cached ??= Duct.Air(2);
    static BalancedFlux? cached;

    static void Shelter()
    {
        foreach(string name in Shapes)
        {
            var v=Exposure.Scene(name).Acquire();
            var frontier=new Exposure(v);
            foreach(int n in new[]{1,256,2048})
            foreach(string m in new[]{"Ray","Prepare","Cached"})
            {
                Trial(name,m,"read"+n,()=>
                {
                    var lane=m=="Prepare"?new Exposure(v):frontier;
                    long total=0;
                    if(m=="Ray")for(int i=0;i<n;i++)total+=(int)Exposure.Direct(v,i%16,i/16%16);
                    else for(int i=0;i<n;i++)total+=(int)lane.Read(i%16,i/16%16);
                    return total;
                });
            }
        }
    }

    static void Vent(string family)
    {
        foreach(bool roof in new[]{false,true})
        foreach(bool skip in new[]{false,true})
        foreach(bool demand in new[]{false,true})
        {
            if(family=="exterior" && demand || family=="publication" && roof)continue;
            string model=(skip?"Skip":"Full")+(demand?"Fourth":"Each");
            Trial(roof?"roof":"walls",model,"replay",()=>
            {
                var field=Smoke(skip,roof);
                double total=0;
                for(int i=1;i<=12;i++)
                {
                    if(i==9){field.Remove(1);if(roof)field.Bind(Discharge.Sealed,[]);}
                    field.Advance(.025);
                    if(!demand || i%4==0)
                    {
                        var view=field.Publish();
                        if(i%4==0)total+=view.Ledger.Current;
                    }
                }
                return Bits(total);
            });
        }
    }
}
