extern alias mix;
extern alias vert;
using System.Runtime.InteropServices;

// Preserve the exact pair selection and archived scalar assertions from Mixing and Transport.
static class Prior
{
    static void Require(bool pass,string label){if(!pass)throw new InvalidDataException(label);}
    const string Archive="docs/evidence/ed.1b.2";
    static IEnumerable<string[]> Rows(string group)=>File.ReadLines($"{Archive}/{group}/summary.csv").Skip(1).Select(l=>l.Split(','));
    static readonly Dictionary<string,string[]> Archived=Rows("base").Concat(Rows("mixed")).ToDictionary(r=>r[0]);
    static bool Same(double[] x,double[] y)=>MemoryMarshal.AsBytes(x.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(y.AsSpan()));

    internal static void Vertical()
    {
        Case p=new("Pulse");
        Case[] tests=[p,p with{Id="Neutral",Slope=0},p with{Id="Stable",Slope=9},
            p with{Id="X750",Dx=750},p with{Id="X187",Dx=187.5},p with{Id="X93",Dx=93.75},
            p with{Id="Z300",Dz=300},p with{Id="Z75",Dz=75},p with{Id="Z37",Dz=37.5},
            p with{Id="Both",Dx=187.5,Dz=75},p with{Id="Step3",Dt=3},new("Coast","coast",Flux:80,Hours:4)];
        var old=File.ReadAllLines("docs/evidence/ed.1b.1/summary.csv").Select(l=>l.Split(',')).ToArray();
        foreach(var s in tests)foreach(bool c in new[]{false,true})
        {
            var a=new Slice(s,c,true);
            var b=new vert::Slice(new(s.Id,s.Kind,s.Dx,s.Dz,Dt:s.Dt,Slope:s.Slope,Hours:s.Hours,Flux:s.Flux),c,true);
            string id=s.Id+ (c?"C":"B");
            var row=old.Single(r=>r[0]+r[1]==id);
            for(int t=300;t<=s.Hours*3600;t+=300)
            {
                while(a.Time<t)
                {
                    var last=a.Time;
                    a.Step(t-last);b.Step(t-last);
                    a.PeakCheck(a.Time-last);
                    Require(a.Time==b.Time,id);
                }
                Require(Same(a.U,b.U)&&Same(a.W,b.W)&&Same(a.P,b.P)&&Same(a.T,b.T)&&Same(a.Ground,b.Ground),id);
            }
            Require(Same([a.Peak,a.PeakAt,a.PeakCells*a.Dx,a.Lower.Rise/a.Time,a.AfterPeak,a.KE],
                new[]{5,6,10,25,15,32}.Select(i=>double.Parse(row[i])).ToArray()),"archive "+id);
            Console.WriteLine($"{id} bitwise frames={a.Time/300} archived peak={a.Peak} t={a.PeakAt} width={a.PeakCells*a.Dx} Q600={a.Lower.Rise/a.Time}");
        }
        Console.WriteLine("PASS historical parity");
    }

    internal static void Mixed()
    {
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
            var b=new mix::Slice(new(name,s.Kind,s.Dx,s.Dz,s.Lid,Dt:s.Dt,Slope:s.Slope,Hours:s.Hours,Patch:s.Patch,Flux:s.Flux,Mode:mode),true,true);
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
