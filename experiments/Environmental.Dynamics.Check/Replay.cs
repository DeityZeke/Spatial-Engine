extern alias frozen;
global using Spatial.Next;
global using static System.Math;
global using static System.Diagnostics.Stopwatch;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using IslandLab;

static partial class Compare
{
    static void Need(bool ok,string label)
    {
        if(!ok)throw new InvalidDataException(label);
    }
    static void Same(double[] a,double[] b,string label)=>
        Need(MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan())),label);
    static frozen::Case Historical(Case s)=>JsonSerializer.Deserialize<frozen::Case>(JsonSerializer.Serialize(s))!;
    static OccupancyWorld Register(Grid g,ReadOnlySpan<int> heights,int remote=0)
    {
        g.Dimensions();
        var world=new OccupancyWorld();
        for(int y=0;y<g.Y*g.Ry;y++)
        for(int x=0;x<g.X*g.Rx;x++)
        for(int z=0;z<g.Rz*heights[x/g.Rx+g.X*(y/g.Ry)];z++)
            world.Set(g.Point(x,y,z),PointOccupancy.Occupied);
        for(int r=0;r<remote;r++)world.Set(g.Point(100000+64*r,0,0),PointOccupancy.Occupied);
        return world;
    }
    static void Sections(string dir)
    {
        using var log=File.CreateText(dir+"/sections.csv");log.AutoFlush=true;
        log.WriteLine("case,mask,frames,cells,steps,retries,time,thermalError,workError,div,pressure,cfl,sha256,wall");
        int count=0;
        foreach(var (s,c) in Program.Matrix())
        {
            var start=GetTimestamp();
            var old=new frozen::Slice(Historical(s),c,true);
            Grid g=new(new(-3,5,7),old.X,1,old.Z,s.Dx,s.Dz);
            bool mask=count++%2==0;
            var compiled=new Columns().Acquire(Register(g,old.Floor).Publish(),g,mask);
            var a=new Slice(s,c,true,compiled);
            Need(a.Heights.SequenceEqual(old.Floor),s.Id);
            using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            void Field(double[] x,double[] y)
            {
                Same(x,y,s.Id+" "+a.Time);
                hash.AppendData(MemoryMarshal.AsBytes(x.AsSpan()));
            }
            for(int t=0;t<=s.Hours*3600;t+=300)
            {
                a.Advance(t);old.Advance(t);
                Field(a.U,old.U);Field(a.W,old.W);Field(a.T,old.T);Field(a.P,old.P);Field(a.Ground,old.Ground);
                Field([a.Time,a.Steps,a.Retries,a.KE,a.External,a.HeatError,a.EnergyError,a.WorstDiv,a.WorstPressure,a.MaxCfl,a.Work.Work],
                    [old.Time,old.Steps,old.Retries,old.KE,old.External,old.HeatError,old.EnergyError,old.WorstDiv,old.WorstPressure,old.MaxCfl,old.Work.Work]);
                Need(GetElapsedTime(start).TotalSeconds<900,"trajectory cap");
            }
            log.WriteLine($"{s.Id},{mask},{1+a.Time/300},{a.Active},{a.Steps},{a.Retries},{a.Time},{a.PeakHeatError},{a.PeakEnergyError},{a.WorstDiv},{a.WorstPressure},{a.MaxCfl},{Convert.ToHexString(hash.GetHashAndReset())},{GetElapsedTime(start).TotalSeconds}");
        }
        Need(count==132,"coverage");
    }
    static void Islands(string dir)
    {
        var history=File.ReadAllLines("docs/evidence/ed.1a/baseline.csv");
        using var log=File.CreateText(dir+"/islands.csv");log.AutoFlush=true;
        log.WriteLine("wet,hour,steps,solves,cfl,residual,energy,water,deltaJ,deltaWater,condensed,rain,speed,leak,sha256");
        foreach(bool wet in new[]{false,true})
        {
            var start=GetTimestamp();
            Scene s=new("A",Moist:wet,Rain:wet);
            var old=new frozen::IslandLab.Atmosphere(new("A",Moist:wet,Rain:wet));
            var a=new Atmosphere(s);
            Grid g=new(new(1L<<34,-(1L<<35),-2),s.N,s.N,s.Layers,s.Dx,s.Dz);
            var b=new Atmosphere(s,new Columns().Acquire(Register(g,old.Bottom).Publish(),g,true),!wet){Trace=new(s)};
            Need(a.Bottom.SequenceEqual(old.Bottom)&&b.Bottom.SequenceEqual(a.Bottom)&&a.Type.Select(t=>(int)t).SequenceEqual(old.Type.Select(t=>(int)t)),"terrain");
            var held=new IslandLab.Frame(b);
            var first=held.Sample(0,0,1650,0);
            for(int h=0;h<=(wet?72:6);h++)
            {
                int t=h*3600;
                a.Advance(t);old.Advance(t);b.Advance(t);
                var state=Checks.Fingerprint(a);
                Need(state==frozen::IslandLab.Checks.Fingerprint(old)&&(!wet||state==history[h+1].Split(',')[1]),"island "+h);
                if(wet)Need(Checks.Fingerprint(b)==state,"Next wet "+h);
                else
                {
                    Same(a.U,b.U,"u");Same(a.V,b.V,"v");Same(a.W,b.W,"w");Same(a.Pressure,b.Pressure,"p");
                    Same(a.Theta,b.Theta,"heat");Same(a.Ground,b.Ground,"soil");Same(a.Store,b.Store,"store");Same(a.Sunlight,b.Sunlight,"sun");
                }
                var r=a.Balance();
                Need(a.Blocked()==0&&b.Blocked()==0&&r==old.Balance()&&r==b.Balance()&&first!=null&&held.Sample(0,0,1650,0)==first,"budgets or frame");
                log.WriteLine($"{wet},{h},{a.Steps},{a.Solves},{a.MaxCfl},{a.WorstResidual},{r.EnergyError},{r.WaterError},{r.DeltaJ},{r.DeltaWater},{a.Condensed},{a.Deposited},{a.MaxSpeed},{a.MaxLeak},{state}");
                if(h==3)b=b.Fork();
                Need(GetElapsedTime(start).TotalSeconds<900,"island cap");
            }
        }
    }
    static void Main(string[] args)
    {
        Directory.CreateDirectory(args[1]);
        switch(args[0])
        {
            case "operators":OperationsTiming(args[1],int.Parse(args[2]));break;
            case "attribution":Attribution(args[1],int.Parse(args[2]));break;
            case "analyze":Analyze(args[1]);break;
            case "timing":Timing(args[1],int.Parse(args[2]));break;
            case "contracts":Wind();Contracts();break;
            case "prior":Prior.Vertical();Prior.Mixed();break;
            case "sections":Sections(args[1]);break;
            case "islands":Islands(args[1]);break;
            default:throw new ArgumentException();
        }
    }
}
