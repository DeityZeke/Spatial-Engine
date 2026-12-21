extern alias history;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
static partial class Program
{
    static void Main(string[] args)
    {
        VerifySources();
        switch(args[0])
        {
            case "control": Test(); Compare(); break;
            case "run": Run(args[1],args[2]=="mixed"); break;
            case "test": OperatorChecks(); break;
            case "passive": Passive(args[1]); break;
            case "timing": Timing(int.Parse(args[1]),args[2]); break;
            case "pack": Pack(args[1]); break;
            default: throw new ArgumentException();
        }
    }

    static void VerifySources()
    {
        string[] hashes=["1475CD2DF4E6A3AB03DC189C3EA64DEDDDE2F3864836EE8D55CD6BD6D4DF46B1",
            "3C9945543703A3642CADA39F1EAF5541A565076088FF832CD0121D1CFF916CC8",
            "BA7331C0B48D9D5573ED3A34255D54CD898B6431CBE238A396B1DA5637AAF0D8"];
        foreach(var (name,hash) in new[]{"Slice","Measurements","Pressure"}.Zip(hashes))
        {
            var file=$"experiments/Environmental.VerticalMomentum/{name}.cs";
            Require(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file)))==hash,file);
        }
    }
    static bool Same(double[] a,double[] b)=>
        MemoryMarshal.AsBytes(a.AsSpan()).SequenceEqual(MemoryMarshal.AsBytes(b.AsSpan()));

    static void Compare()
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
            var b=new history::Slice(new(s.Id,s.Kind,s.Dx,s.Dz,Dt:s.Dt,Slope:s.Slope,Hours:s.Hours,Flux:s.Flux),c,true);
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
}
