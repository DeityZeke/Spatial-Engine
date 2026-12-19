using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

static partial class Bench
{
    static string root="";
    static int rotation;
    static StreamWriter Csv(string name,string header)
    {
        var w=File.CreateText(Path.Combine(root,name+".csv"));w.WriteLine(header);return w;
    }
    static double Us(long ticks)=>ticks*1e6/Frequency;
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    internal static void Check(bool condition,string reason)
    {
        if(!condition)throw new InvalidDataException(reason);
    }
    static IEnumerable<T> Rotate<T>(T[] list,int offset)
        =>Enumerable.Range(0,list.Length).Select(i=>list[(i+offset+rotation)%list.Length]);
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        root=args[0];Directory.CreateDirectory(root);rotation=int.Parse(args[2]);
        using var timer=new Timer(_=>Environment.FailFast("worker budget"),null,300000,Timeout.Infinite);
        File.WriteAllText(Path.Combine(root,args[1]+".txt"),$"{Environment.Version} serverGC={System.Runtime.GCSettings.IsServerGC} tiering={Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO={Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation={rotation}\n");
        switch(args[1])
        {
            case "dynamic":Dynamic();break;
            case "audit":Registry();Readers();Accuracy();Concrete();break;
            case "change":Lifecycle();Complete();break;
            case "screen":Screen();Palette();break;
            default:throw new ArgumentException(args[1]);
        }
    }
    static double sink;
    static void Screen()
    {
        using var w=Csv("static","family,pattern,n,route,scale,edge,repeats,total,prepare,read,p95,alloc,payload,hits,misses,built,pages,unique,cells,gap,used,check");
        using var pub=Csv("providers","family,advance,publish,modelB,viewB,allocated,signature");
        foreach(var k in Rotate(Enum.GetValues<Family>(),0))
        {
            long b=Bytes(),t=GetTimestamp();
            var trial=k is Family.Feature or Family.Tuned or Family.Knots?Source.Advance(k==Family.Tuned?Kind.Tuned:Kind.Feature,500):null;
            var wind=k==Family.Wind?Source.Flow():null;
            long a=GetTimestamp();
            var s=Source.Publish(k,trial,wind);
            long end=GetTimestamp();
            pub.WriteLine($"{k},{Us(a-t)},{Us(end-a)},{trial?.Payload??0},{s.State?.Bytes??0},{Bytes()-b},{trial?.Region(0).Mass:R}");
            var routes=k==Family.Knots?new[]{Route.Native,Route.Baked,Route.Map,Route.Dictionary}:
                new[]{Route.Native,Route.Prepared,Route.Find,Route.Map,Route.Dictionary,Route.Centre,Route.Lazy,Route.Pages,Route.Dense};
            var warm=Points(Pattern.Moving,4096,k==Family.Wind);
            foreach(var r in routes)sink+=Consume(new(s,r),warm);
            int offset=0;
            foreach(int n in new[]{0,1,10,100,1000,10000,100000})
                Run(Pattern.Moving,n,routes);
            if(k is Family.Feature or Family.Wind or Family.Knots)
                foreach(var p in Enum.GetValues<Pattern>().Where(x=>x!=Pattern.Moving))
                    Run(p,10000,routes);
            if(k==Family.Feature)Run(Pattern.Random,1000000,[Route.Native,Route.Map,Route.Centre,Route.Dense]);
            if(k==Family.Wind)
                foreach(var (scale,edge) in new[]{(1,4),(2,4),(4,4),(4,8),(4,16)})
                    Run(Pattern.Hotspots,10000,[Route.Centre,Route.Pages,Route.Dense],scale,edge,true);

            void Run(Pattern pattern,int n,Route[] modes,int scale=4,int edge=4,bool wide=false)
            {
                var points=Points(pattern,n,k==Family.Wind,wide);
                var last=new Dictionary<Vector3,int>();
                var cells=new HashSet<Vector3>();
                long gaps=0;
                for(int i=0;i<n;i++)
                {
                    var p=points[i]-Lookup.Origin;
                    if(last.TryGetValue(p,out int prev))gaps+=i-prev;
                    last[p]=i; cells.Add(Reader.Snap(p,scale));
                }
                foreach(var mode in Rotate(modes,offset++))
                {
                    bool centre=mode is Route.Centre or Route.Lazy or Route.Pages or Route.Dense;
                    var probe=new Reader(s,mode,scale,edge,wide);
                    double expected=0;
                    foreach(var v in points)
                    {
                        var p=v-Lookup.Origin;
                        var result=s.Read(centre?Reader.Snap(p,scale):p);
                        Check(probe.Read(v)==result,"access mismatch");
                        expected+=result.Value;
                    }
                    int reps=wide?3:n<1000?21:n<100000?7:3;
                    var times=new double[reps];
                    long prep=0,read=0,allocated=0;
                    for(int i=0;i<reps;i++)
                    {
                        long before=Bytes(),start=GetTimestamp();
                        var reader=n>0?new Reader(s,mode,scale,edge,wide):null;
                        long ready=GetTimestamp();
                        double result=n==0?0:Consume(reader!,points);
                        long finish=GetTimestamp();
                        allocated+=Bytes()-before;
                        Check(result==expected,"timed output");
                        times[i]=Us(finish-start);prep+=ready-start;read+=finish-ready;
                    }
                    Array.Sort(times);
                    int built=n==0?0:probe.Built;
                    int used=mode==Route.Baked?CountKnots(points):built>0?cells.Count:0;
                    w.WriteLine($"{k},{(wide?"Wide":pattern)},{n},{mode},{scale},{edge},{reps},{times.Average()},{Us(prep)/reps},{Us(read)/reps},{times[(int)Ceiling(.95*reps)-1]},{allocated/reps},{(n==0?0:probe.Bytes)},{probe.Hits},{probe.Misses},{built},{(n==0?0:probe.Pages)},{last.Count},{cells.Count},{gaps/(double)Max(1,n-last.Count)},{used},{expected:R}");
                }
            }
        }
    }
    static double Consume(Reader reader,Vector3[] points)
    {
        double total=0;
        foreach(var p in points)total+=reader.Read(p).Value;
        return total;
    }
    static int CountKnots(Vector3[] points)
    {
        var marks=new HashSet<int>();
        foreach(var v in points)
        {
            var q=v-Lookup.Origin;
            int first=q.X<3?0:12;
            var f=q*4-new Vector3(.5f);
            for(int i=0;i<8;i++)
                marks.Add(Clamp((int)Floor(f.X)+(i&1),first,first+11)+24*(Clamp((int)Floor(f.Y)+(i>>1&1),0,9)+10*Clamp((int)Floor(f.Z)+(i>>2),0,7)));
        }
        return marks.Count;
    }
}
