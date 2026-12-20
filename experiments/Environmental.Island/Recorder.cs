using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace IslandLab;

static class Recorder
{
    static readonly (Scene S,int Hours)[] Runs =
    [
        (new("Coast","coast"),24), (new("Short step","coast",Dt:6),24),
        (new("Fine coast","coast",48,Dt:6),24), (new("Tall coast","coast",Layers:9),24),
        (new("Flat island","flat"),24), (new("Ridge","ridge"),24), (new("Dry island"),24),
        (new("No lift",Moist:true,Rain:true,Lift:false),24),
        (new("Island",Moist:true,Rain:true),72),
        (new("Wide sea",N:48,Width:36000,Moist:true,Rain:true),24),
        (new("Ocean","ocean"),24)
    ];
    static double Sec(long ticks) => ticks/(double)Frequency;
    public static void Run(string dir)
    {
        using var stations=new StreamWriter(Path.Combine(dir,"stations.csv")) {AutoFlush=true};
        using var stats=new StreamWriter(Path.Combine(dir,"hourly.csv")) {AutoFlush=true};
        using var times=new StreamWriter(Path.Combine(dir,"runs.csv")) {AutoFlush=true};
        using var coast=new StreamWriter(Path.Combine(dir,"coast.csv")) {AutoFlush=true};
        stations.WriteLine("scenario,hour,site,x,y,ground,material,z,surfaceC,absorbedWm2,airC,u,v,w,pressurePa,qGkg,rhPct,cloudGkg,lakeGkg,evapMmHr,rainMmHr,totalRainMm,storeMm");
        stats.WriteLine("scenario,hour,solar,reflected,loss,groundToAir,storedJm2,energyErrorJm2,waterChangeMm,waterErrorMm,evapMm,condenseMm,reevapMm,rainMm,vapourMm,cloudMm,lakeMm,exportLakeMm,peakCloudGkg,peakRH,lowestC,highestC,speed,up,down,flowPeak,cflPeak,residualPeak,steps,solverSeconds,heapBytes");
        times.WriteLine("scenario,n,layers,width,hours,active,dtMin,steps,solves,initSeconds,solverSeconds,totalSeconds,publicationSeconds,outputSeconds,frameBytes,stateBytes,scratchBytes,meshBytes,peakEnergyRatio,peakWaterRatio,leak");
        coast.WriteLine("scenario,minutes,deltaC,shoreU,returnU,upperMeanU,up,down");
        var manifest=new List<object>();
        foreach(var (s,hours) in Runs)
        {
            long begin=GetTimestamp();
            var a=new Atmosphere(s);
            long init=GetTimestamp()-begin, solve=0, pub=0, bytes=0;
            var points=new List<object>();
            string file=s.Name.Replace(" ","")+".gz";
            using(var stream=File.Create(Path.Combine(dir,file)))
            using(var zip=new GZipStream(stream,CompressionLevel.Fastest))
            using(var w=new BinaryWriter(zip))
            {
                for(int minute=0;minute<=hours*60;minute+=10)
                {
                    long t=GetTimestamp();
                    a.Advance(minute*60);
                    solve+=GetTimestamp()-t;
                    if(Sec(solve)>300 || GC.GetTotalMemory(false)>1L<<30) throw new Exception("resource cap");
                    if(s.Land=="coast") Transect(a,minute,coast);
                    if(minute%60!=0) continue;
                    Checks.Need(a.Blocked()==0,"solid");
                    t=GetTimestamp();
                    var snapshot=new Frame(a);
                    pub+=GetTimestamp()-t; bytes=snapshot.Bytes;
                    snapshot.Write(w);
                    Hour(a,minute/60,snapshot,stations,stats,points,Sec(solve));
                }
            }
            double total=Sec(GetTimestamp()-begin);
            manifest.Add(new {s.Name,s.N,s.Width,s.Layers,s.Dt,s.Moist,s.Rain,file,hours,a.Bottom,a.Type,points});
            times.WriteLine($"{s.Name},{s.N},{s.Layers},{s.Width},{hours},{a.Active},{a.Shortest},{a.Steps},{a.Solves},{Sec(init)},{Sec(solve)},{total},{Sec(pub)},{total-Sec(solve+init+pub)},{bytes},{a.StateBytes},{a.ScratchBytes},{a.MeshBytes},{a.MaxEnergyError},{a.MaxWaterError},{a.MaxLeak}");
            Console.WriteLine($"{s.Name} {hours}h in {Sec(solve):F2}s, peak {a.MaxSpeed:F4} m/s, condensed {a.Condensed:F6} rain {a.Deposited:F6} E {a.MaxEnergyError:E3} water {a.MaxWaterError:E3}");
            if(!s.Lift || s.Land=="ocean") Checks.Need(a.MaxSpeed<1e-7,"unforced motion");
        }
        File.WriteAllText(Path.Combine(dir,"manifest.json"),JsonSerializer.Serialize(new {runs=manifest,
            sites=Terrain.Sites.Select(p=>new {p.Name,p.X,p.Y}),materials=Enum.GetNames<Cover>()}));
    }
    static void Transect(Atmosphere a,int minute,StreamWriter csv)
    {
        var s=a.S;
        int j=s.Area/2+s.N/2-1;
        double flow=a.U[j], maxDown=0,maxUp=0,back=0;
        for(int k=0;k<s.Layers;k++)
        {
            back=Min(back,a.U[j+k*s.Area]);
            for(int x=0;x<s.N;x++)
            {
                double z=a.W[s.Area/2+x+k*s.Area];
                maxUp=Max(maxUp,z); maxDown=Min(maxDown,z);
            }
        }
        double diff=a.Ground[s.Index(2625,375)]-a.Ground[s.Index(-2625,375)];
        csv.WriteLine($"{s.Name},{minute},{diff},{flow},{back},{-flow/(s.Layers-1)},{maxUp},{maxDown}");
    }
    static void Hour(Atmosphere a,int hour,Frame frame,StreamWriter station,StreamWriter csv,List<object> points,double seconds)
    {
        var s=a.S;
        foreach(var (name,x,y) in Terrain.Sites)
        for(int k=a.Bottom[s.Index(x,y)];k<s.Layers;k++)
        {
            var r=frame.Sample(x,y,a.Height(k),a.Time)!.Value;
            station.WriteLine($"{s.Name},{hour},{name},{x},{y},{r.GroundHeight},{r.Material},{r.LayerCentre},{r.SurfaceC:F6},{r.Solar:F4},{r.AirC:F6},{r.U:F7},{r.V:F7},{r.W:F7},{r.AnomalyPa:F6},{r.Vapour:F7},{r.Humidity:F6},{r.Cloud:F8},{r.Lake:F7},{r.Evaporation:F7},{r.Rain:F7},{r.Accumulation:F7},{r.Store:F6}");
        }
        double speed=0,rh=0,exported=0;
        for(int j=0;j<s.Area;j++)
        for(int i=j+a.Bottom[j]*s.Area;i<s.Count;i+=s.Area)
        {
            speed=Max(speed,Sqrt(Pow(a.X(i),2)+Pow(a.Y(i),2)+Pow(a.Z(i),2)));
            if(s.Moist) rh=Max(rh,100*a.Vapour[i]/Atmosphere.Saturation(a.Air(i),a.Height(i/s.Area)));
            if(a.Type[j]!=Cover.Lake) exported+=a.Tag[i]*a.AirMass/s.Area;
        }
        var b=a.Balance();
        double low=a.Ground.Min()-273.15,high=a.Ground.Max()-273.15, up=a.W.Max(),down=a.W.Min();
        long heap=GC.GetTotalMemory(false);
        double factor=a.AirMass/s.Area;
        csv.WriteLine($"{s.Name},{hour},{a.Solar},{a.Reflected},{a.Loss},{a.Sensible},{b.DeltaJ},{b.EnergyError},{b.DeltaWater},{b.WaterError},{a.Evaporated},{a.Condensed},{a.Recycled},{a.Deposited},{a.Vapour.Sum()*factor},{a.Cloud.Sum()*factor},{a.Tag.Sum()*factor},{exported},{a.Cloud.Max()*1000},{rh},{low},{high},{speed},{up},{down},{a.MaxSpeed},{a.MaxCfl},{a.WorstResidual},{a.Steps},{seconds},{heap}");
        points.Add(new {hour,speed,rh,up,down,low,high,energy=b.DeltaJ,solar=a.Solar-a.Reflected,loss=a.Loss,
            error=b.EnergyError,water=b.WaterError,evap=a.Evaporated,rain=a.Deposited,condense=a.Condensed,
            cloud=a.Cloud.Sum()*factor,seconds,heap,cfl=a.MaxCfl,residual=a.WorstResidual});
    }
}
