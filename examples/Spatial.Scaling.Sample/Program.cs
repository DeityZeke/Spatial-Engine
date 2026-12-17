using System.Diagnostics;
using System.Text.Json;
using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;

internal static partial class Program
{
    static string output="";
    static readonly Process Host=Process.GetCurrentProcess();
    static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
    static void Save(string name,object item)=>File.WriteAllText(Path.Combine(output,name+".json"),JsonSerializer.Serialize(item,Json));
    static int checks;
    static void Check(bool ok,string label)
    {
        checks++;
        if(!ok) throw new InvalidOperationException(label);
    }
    static void Match(SweepWork w,SweepWork a,bool beams)
    {
        bool Near(double x,double y)=>Math.Abs(x-y)<=1e-6*Math.Max(1,Math.Abs(x));
        Check(Near(a.Outlet,w.Outlet)&&Near(a.Capacity,w.Capacity)&&Near(a.Inaccessible,w.Inaccessible)&&
            Near(a.Supplied,w.Supplied)&&Near(a.Damped,w.Damped)&&a.Exchanges==w.Exchanges,"transport");
        if(beams) Check(w.Splits==a.Splits && w.Merges==a.Merges && w.OutletBeams==a.OutletBeams,"topology");
    }
    static void Verify()
    {
        foreach(var c in Case.Principal.Concat([new Case("empty","empty"),new("random"),new("complex",Form:4),
            new("seam",Length:128),new("thin","posts",16,8,32,Size:1,Pitch:.25)]))
        foreach(string mode in new[]{"R","E"})
        {
            var s=new World(c);
            var a=new Solve(s,mode,"A");
            if(c.Kind=="empty") Check(a.Data.All(v=>v==new AirSample(Vector3.UnitZ,AirState.Exposed))
                && a.Work.Splits==0 && a.Work.Recovery==0,"empty");
            if(c.L<=64&&c.H<=32&&c.Pitch==1)
            {
                var old=new DownstreamWind().Bind(s.Geometry,s.Flow,s.Box,
                    mode=="E"?a.Options with{Detail=false}:new SweepOptions(),out var oldWork);
                Check(old.Resolved,"accepted reference");
                Match(a.Work,oldWork!,true);
                for(int k=0;k<c.L;k++) for(int y=0;y<c.H;y++) for(int x=0;x<c.W;x++)
                {
                    var expected=old.Sample(new(x+.5f,y+.5f,k+.5f));
                    var v=a.Data[(k*c.H+y)*c.W+x];
                    Check(expected.State==v.State && Vector3.Distance(expected.Velocity,v.Velocity)<=1e-5,"accepted sample");
                }
            }
            foreach(string layout in new[]{"A","U1","U2"})
            foreach(int slab in new[]{0,1,7,16})
            {
                var trial=new Solve(s,mode,layout,slab,reference:a.Data);
                Match(trial.Work,a.Work,layout=="A");
                Check(trial.Probe.Hash==a.Probe.Hash,"exact samples "+c.Name+layout);
                if(layout=="A") Check(trial.Probe.Rows.Zip(a.Probe.Rows).All(p=>p.First.Active==p.Second.Active &&
                    p.First.Merges==p.Second.Merges && p.First.Splits==p.Second.Splits),"seams");
                var plain=new Solve(s,mode,layout,capture:false);
                Check(plain.Data.AsSpan().SequenceEqual(a.Data),"uninstrumented");
            }
        }
        var prefix=new World(new("start",Length:32));
        var extended=new World(new("long",Length:128));
        Check(prefix.Cells.SetEquals(extended.Cells.Where(p=>p.Z<32)),"nested forest");
        Check(prefix.Trunks.SequenceEqual(extended.Trunks.Take(prefix.Trunks.Count)),"tree order");
        foreach(var c in new[]{Case.Posts(),Case.Check(),new Case("trees")})
        {
            var s=new World(c);
            var a=new Solve(s,"E","A");
            for(int k=0;k<c.L;k++) for(int y=0;y<c.H;y++) for(int x=0;x<c.W;x++)
                Check((a.Data[(k*c.H+y)*c.W+x].State==AirState.Solid)==s.Cells.Contains(new(x,y,k)),"independent geometry");
            var u=new Solve(s,"E","U2");
            foreach(var p in Sheet(c))
            {
                var q=p;var r=p;
                for(int step=0;step<480;step++)
                {
                    long reads=0,fallbacks=0;
                    var next=q+Sampling.Read(a.View!,q,1,ref reads,ref fallbacks)/120;
                    var other=r+Sampling.Read(u.View!,r,1,ref reads,ref fallbacks)/120;
                    Check(next==other,"matched particle transport");
                    if(WindTracks.Sweep(a.View!,q,next)<=AirState.Solid) break;
                    q=next;r=other;
                }
            }
        }
        var posts=WindScene.Posts();
        posts.Bind(new SweepOptions(Upstream:2,BlendOnly:true,Spread:16,Exterior:true){Local=true});
        var expectedPosts=new Solve(new World(Case.Posts()),"E","A");
        for(int k=0;k<48;k++) for(int y=0;y<8;y++) for(int x=0;x<32;x++)
            Check(posts.At(x,y,k)==expectedPosts.Data[(k*8+y)*32+x],"posts");
        Console.WriteLine($"PASS scaling {checks} checks");
    }

    static void Main(string[] args)
    {
        output=Directory.CreateDirectory(args[0]).FullName;
        long available=args.Length>2?long.Parse(args[2]):GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
        World.Budget=Math.Min(2L<<30,Math.Min(available*35/100,available-(2L<<30)));
        if(World.Budget<128L<<20) throw new Limit("available RAM");
        switch(args[1])
        {
            case "geometryD": GeometryD();break;
            case "accuracyD": AccuracyD(false);break;
            case "forestD": AccuracyD(true);break;
            case "motionD": MotionD();break;
            case "retained1" or "retained2": RetainedD(args[1]);break;
            case "directed1" or "directed2" or "directed3": TimingD(args[1][^1]-'0');break;
            case "reportD": ReportD();break;
            case "heatCheck": HeatCheck();break;
            case "heatUniform": HeatUniform();break;
            case "heatStress": HeatStress();break;
            case "heatAngles": HeatAngles();break;
            case "heatShop": HeatShop();break;
            case "heatTime1" or "heatTime2" or "heatTime3": HeatTime(args[1]);break;
            case "heatMemory1" or "heatMemory2": HeatMemory(args[1]);break;
            case "heatProfile": HeatProfile();break;
            case "heatReport": HeatReport();break;
            case "portChecks": PortChecks();break;
            case "portAccuracy": PortAccuracy();break;
            case "portTime1" or "portTime2" or "portTime3": PortTime(args[1]);break;
            case "portFinal": PortFinal();break;
            case "portReport": PortReport();break;
            case "roomChecks": RoomChecks();break;
            case "roomSlab": RoomSlab();break;
            case "roomAccuracy": RoomAccuracy();break;
            case "roomTime1" or "roomTime2" or "roomTime3": RoomTime(args[1]);break;
            case "roomReplay1" or "roomReplay2" or "roomReplay3": RoomReplay(args[1]);break;
            case "roomMemory1" or "roomMemory2": RoomMemory(args[1]);break;
            case "roomFaces": RoomFaces();break;
            case "roomReport": RoomReport();break;
            case "localExact": LocalExact();LocalChurn();break;
            case "localChurn": LocalChurn();break;
            case "localPolicy": LocalPolicy();break;
            case "localTime1" or "localTime2" or "localTime3": LocalTime(args[1]);break;
            case "localScale1" or "localScale2": LocalScale(args[1]);break;
            case "localAir1" or "localAir2": LocalAir(args[1]);break;
            case "localReport": LocalReport();break;
            case "transferChecks": TransferChecks();break;
            case "transferAir1" or "transferAir2": TransferAir(args[1]);break;
            case "transferShop": TransferShop();break;
            case "transferTime1" or "transferTime2" or "transferTime3": TransferTime(args[1]);break;
            case "transferMemory1" or "transferMemory2": TransferMemory(args[1]);break;
            case "transferReport": TransferReport();break;
            case "transferReader": TransferReader();break;
            case "weather1" or "weather2" or "weather3": WeatherTiming(args[1][^1]-'0');break;
            case "weathertests": WeatherTests();break;
            case "edited-errors": WeatherEdits();break;
            case "authority1" or "authority2" or "authority3": WeatherTiming(args[1][^1]-'0',true);break;
            case "perturb": AuthorityPerturb();break;
            case "fieldsA": AuthorityFields();break;
            case "sheets": AuthorityPaths();break;
            case "access1" or "access2": AuthorityCost(args[1][^1]-'0');break;
            case "reportA": AuthorityReport();break;
            case "thresholdA": AuthorityThreshold();break;
            case "weatherreport": WeatherReport();break;
            case "held": WeatherHolds();break;
            case "expiry": ExpiryScreen();break;
            case "corridor": WeatherLarge();break;
            case "ownership1" or "ownership2" or "ownership3": WeatherMemory(args[1][^1]-'0');break;
            case "weatherdiag": WeatherDiagnostics();break;
            case "baseline2": WindowsBaseline();break;
            case "check2": WindowChecks();break;
            case "matrix2" or "long2": WindowsMatrix(args[1]=="long2");break;
            case "bench1" or "bench2" or "bench3": Timing(args[1][^1]-'0',available,true,true);break;
            case "renewal2": RenewalChecks();break;
            case "resident1" or "resident2" or "resident3": WebMemory(args[1][^1]-'0');break;
            case "webtime1" or "webtime2" or "webtime3": WebBench(args[1][^1]-'0');break;
            case "webaudit": WebAudit();break;
            case "webreport": WebReport();break;
            case "webcheck": WebChecks(false);break;
            case "webstream": WebChecks(true);break;
            case "report2": WindowsReport();break;
            case "report": Report();break;
            case "behavior": RecoveryScreen();break;
            case "fmatrix" or "long": FilterMatrix(args[1]=="long");break;
            case "scalar1" or "scalar2" or "scalar3": Timing(args[1][^1]-'0',available,true);break;
            case "select": SelectScalar();break;
            case "freport": ScalarReport();break;
            case "filters": FilterChecks();break;
            case "baseline": Baseline();break;
            case "verify": Verify();break;
            case "fidelity": Resolution();Samplers();Simple();break;
            case "worlds" or "forest" or "obstacles" or "depth": Matrix(args[1]);break;
            case "1" or "2" or "3": Timing(int.Parse(args[1]),available);break;
            default: throw new ArgumentException();
        }
    }
}
