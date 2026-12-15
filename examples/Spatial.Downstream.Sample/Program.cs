using SpatialLab.Downstream;
using SpatialLab.Flow;
using System.Numerics;

static partial class Program
{
    static int assertions;
    static void Require(bool ok,string context)
    {
        if (!ok) throw new InvalidOperationException(context);
        assertions++;
    }
    static void Main(string[] args)
    {
        if(args.Length > 0)
        {
            Directory.CreateDirectory(args[0]);
            directory=args[0];
            if(args.Length>1 && args[1]=="local") { LocalChecks(); return; }
            if(args.Length>1 && args[1]=="stalls") { AttributeStalls(); return; }
            if(args.Length > 1 && args[1]=="4b") { if(args.Length>2) Campaign(args); else RecoveryChecks(); return; }
            if(args.Length > 1) { Worker(args); return; }
        }
        Reference();
        Verify();
        Traces();
        Console.WriteLine($"PASS downstream {assertions} checks");
    }

    static void Reference()
    {
        foreach (var (radius,wall,offer,lost) in new[]{(5,3,11,0),(3,3,49,0),(7,7,85,140)})
        {
            WindScene scene = WindScene.Wall(radius,wall:wall);
            scene.Bind(new(Audit:true));
            var work = scene.Last!;
            Require(work.Routes.Single(a=>a.X==0 && a.Y==0 && a.Z==7).Offer == offer,"offer");
            Require(work.Inaccessible == lost && work.Capacity == offer-4 && work.Outlet == (radius == 5 ? 114 : 4),"ledger");
            Require(scene.At(0,0,7).Velocity.Z==4 && scene.At(0,0,16).Velocity.Z==4,"concentration");
            if (radius == 5)
            {
                var still = work.Routes.Where(a=>a.Z==7 && a.Offer>0 && scene.At(a.X,a.Y,a.Z).Velocity==Vector3.Zero).ToArray();
                Require(still.Length==4 && still.All(a=>a.X*a.X+a.Y*a.Y==4 &&
                    (a.Left==.5 && a.Right==.5 || a.Up==.5 && a.Down==.5)),"cancellation");
            }
            Match(scene);
        }
        Match(WindScene.Sparse());
    }
    static void Match(WindScene s)
    {
        var baseline = s.Bind(new(BeamLayout.Fine));
        foreach(var option in new SweepOptions[]{new(BeamLayout.Split),new(Schedule:-1),new(Schedule:291)})
        {
            var view = s.Bind(option);
            Require(s.Last!.AreaError == 0 && s.Last!.Classified==s.Box.Area*s.Box.Length && s.Last!.Writes==s.Last!.Classified,"coverage");
            for(int z=0;z<s.Box.Length;z++)
            for(int y=s.Box.Y;y<s.Box.Y+s.Box.Height;y++)
            for(int x=s.Box.X;x<s.Box.X+s.Box.Width;x++)
            {
                Vector3 p=s.Box.World(new(x+.5f,y+.5f,z+.5f));
                Require(view.Sample(p)==baseline.Sample(p),"beam parity");
            }
        }
    }
}
