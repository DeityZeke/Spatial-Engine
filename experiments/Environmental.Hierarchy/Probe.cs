using static System.Diagnostics.Stopwatch;
using static System.Math;
using System.Globalization;
namespace Rooms;

static partial class Lab
{
    static string directory="";
    static StreamWriter Csv(string name,string header)
    {
        var w=new StreamWriter(Path.Combine(directory,name+".csv"));
        w.WriteLine(header); return w;
    }
    static double Us(long t)=>t*1e6/Frequency;

    // Manufactured initial error, zero forcing, exact gradients vanish.
    static void Seed(Level l,string wave)
    {
        Array.Clear(l.P); Array.Clear(l.B);
        for(int z=0;z<l.Z;z++)
        for(int y=0;y<l.Y;y++)
        for(int x=0;x<l.X;x++)
        {
            double smooth=.03*Cos(PI*(y+.5)/l.Y);
            double rapid=(x+y+z)%2==0?.001:-.001;
            l.P[l.At(x,y,z)]=wave switch { "broad"=>smooth,"rapid"=>rapid,_=>smooth+rapid };
        }
    }
    static void Screen()
    {
        using var log=Csv("screen","passes,trial,us,cycles,residual");
        foreach(int passes in new[]{1,2})
        {
            var l=new Level(8);
            l.Configure(Shape.Full);
            for(int i=-4;i<7;i++)
            {
                Seed(l,"mix");
                long t=GetTimestamp();
                int cycles=l.Solve(passes);
                double us=Us(GetTimestamp()-t);
                if(i>=0) log.WriteLine($"{passes},{i},{us},{cycles},{l.Final}");
            }
        }
    }
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        using var timeout=new Timer(_=>Environment.FailFast("Time budget"),null,300000,Timeout.Infinite);
        directory=args[0];
        Directory.CreateDirectory(directory);
        if(args[1]=="screen") Screen(); else if(args[1]=="check") Check(); else if(args[1]=="probe") Projections(); else if(args[1]=="samples") Samples(); else Time(int.Parse(args[1]));
    }
}
