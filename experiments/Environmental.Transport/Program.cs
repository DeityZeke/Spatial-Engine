extern alias history;
using System.Runtime.InteropServices;
static partial class Program
{
    const string Archive="docs/evidence/ed.1b.2";
    static IEnumerable<string[]> Rows(string group)=>File.ReadLines($"{Archive}/{group}/summary.csv").Skip(1).Select(l=>l.Split(','));
    static readonly Dictionary<string,string[]> Archived=Rows("base").Concat(Rows("mixed")).ToDictionary(r=>r[0]);
    static bool Same(double[] x,double[] y)=>MemoryMarshal.AsBytes(x.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(y.AsSpan()));
    static void Main(string[] args)
    {
        Directory.CreateDirectory(args[^1]);
        switch(args[0])
        {
            case "pack": Pack(args[1]);break;
            case "run": Run(args[1]);break;
            case "timing": Timing(int.Parse(args[1]),args[2]);break;
            case "test": Manufactured(args[1]);break;
            case "control": Control(args[1]);break;
            default:throw new ArgumentException();
        }
    }
    static void Control(string dir)
    {
        using var output=File.CreateText(dir+"/archive.csv");
        output.WriteLine("key,h,seconds,rise,sink,backgroundJ,predictedJ,errorW,anomalyW,diffusionW,combinedW");
        int n=0;
        double worst=0;
        foreach(var group in new[]{"base","mixed"})
        foreach(string json in File.ReadLines($"{Archive}/{group}/"+(group=="base"?"extended.jsonl":"ledgers.jsonl")))
        {
            using var doc=JsonDocument.Parse(json);
            var a=doc.RootElement;
            var id=a.GetProperty("key").GetString()!;
            var row=Archived[id];
            double dz=double.Parse(row[5]),s=double.Parse(row[7])*.001,t=double.Parse(row[8]);
            foreach(int h in new[]{600,1200})
            {
                var p=a.GetProperty(h==600?"Lower":"Upper");
                double V(string k)=>p.GetProperty(k).GetDouble();
                double u=V("Rise"),d=V("Sink"),bg=V("NetHeat")-V("NetAnomaly");
                double predicted=1.15*1005*s*(h*(u-d)-.5*dz*(u+d));
                double mix=a.GetProperty("Diff"+h).GetDouble();
                output.WriteLine($"{id},{h},{t},{u},{d},{bg},{predicted},{(bg-predicted)/t},{V("NetAnomaly")/t},{mix/t},{(mix+V("NetHeat"))/t}");
                worst=Max(worst,Abs(bg-predicted)/t);n++;
            }
        }
        Console.WriteLine($"archive {n} planes, worst absolute discrepancy {worst} W/m");
        Require(n==210&&worst<1e-6,"attribution");
        foreach(var mode in new[]{0,1,2,3})
        foreach(string name in new[]{"Pulse","Both","Fine","Wide","Neutral","Stable","Step3","High","Coast"})
        {
            string key=$"C{mode}-{name}";
            if(mode==2&&name!="Pulse"||!Archived.ContainsKey(key))continue;
            var r=Archived[key];
            double D(int i)=>double.Parse(r[i]);
            var s=new Case(name,name=="Coast"?"coast":"pulse",D(4),D(5),name=="High"?3600:1800,Dt:D(6),
                Slope:D(7),Hours:(int)D(8)/3600,Patch:name=="Wide"?3000:1500,Flux:name=="Wide"?100:name=="Coast"?80:200,Mode:mode);
            var a=new Slice(s,true,true);
            var b=new history::Slice(new(name,s.Kind,s.Dx,s.Dz,s.Lid,Dt:s.Dt,Slope:s.Slope,Hours:s.Hours,Patch:s.Patch,Flux:s.Flux,Mode:mode),true,true);
            for(int t=300;t<=D(8);t+=300)
            {
                while(a.Time<t)
                {
                    double last=a.Time;
                    a.Step(t-last);b.Step(t-last);a.PeakCheck(a.Time-last);
                    Require(a.Time==b.Time,key);
                }
                Require(Same(a.U,b.U)&&Same(a.W,b.W)&&Same(a.P,b.P)&&Same(a.T,b.T)&&Same(a.Ground,b.Ground),key);
            }
            Require(Same([a.Peak,a.PeakAt,a.Lower.Rise/a.Time,a.KE],[D(11),D(12),D(22),D(21)]),key);
            Console.WriteLine($"{key} identical {a.Time/300} frames and archived peak={a.Peak}, time={a.PeakAt}, Q600={a.Lower.Rise/a.Time}, KE={a.KE}");
        }
    }
}
