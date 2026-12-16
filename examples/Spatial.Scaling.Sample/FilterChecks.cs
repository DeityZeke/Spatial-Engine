using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Numerics;

internal static partial class Program
{
    static readonly int[] Distances=[0,1,2,3,4,8,16];
    static readonly ScalarFilter[] Filters=[ScalarFilter.F0,ScalarFilter.FX,ScalarFilter.FA,ScalarFilter.FXA];
    static SweepOptions Profile(int d,bool restricted=false,ScalarFilter filter=ScalarFilter.F0)=>
        new SweepOptions(Upstream:2,BlendOnly:true,Spread:d,Exterior:!restricted){Local=true,Filter=filter};
    static void Exact(SweepWork a,SweepWork b,bool topology=true)
    {
        Match(b,a,topology);
        Check(a.TransitionHash==b.TransitionHash && a.Edges==b.Edges && a.Equal==b.Equal && a.Tiny==b.Tiny &&
            a.Inactive==b.Inactive && a.GeometryRejected==b.GeometryRejected && a.Starts==b.Starts &&
            a.Expired==b.Expired && a.Cut==b.Cut && a.Live==b.Live && a.Resets==b.Resets &&
            a.Supplied==b.Supplied && a.Damped==b.Damped && a.Transferred==b.Transferred &&
            a.Inaccessible==b.Inaccessible && a.Capacity==b.Capacity && (!topology || a.Outlet==b.Outlet) &&
            a.Adjusted==b.Adjusted && a.EligibleApproach==b.EligibleApproach && a.Recovery==b.Recovery &&
            a.Queries==b.Queries && a.Classified==b.Classified && a.Writes==b.Writes &&
            b.Negative==0 && b.Failure==null,$"exact front {a.TransitionHash} {b.TransitionHash} outlet {a.Outlet:R} vs {b.Outlet:R} topology {topology}");
        if(topology) Check(a.Visits==b.Visits && a.Events.SequenceEqual(b.Events) &&
            a.Planes.SequenceEqual(b.Planes) && a.Routes.SequenceEqual(b.Routes),"audit parity");
    }
    static void Same(Solve a,Solve b)
    {
        Exact(a.Work,b.Work,!a.Probe.Uniform&&!b.Probe.Uniform);
        Check(a.Probe.Hash==b.Probe.Hash && b.Probe.MaxError==0,"bitwise full field");
    }
    static WindScene Adverse(int index)
    {
        var rng=new Random(13579+index);
        int w=index<7?64:rng.Next(1,33),h=index<7?16:rng.Next(1,19);
        WindScene s=new(new(-3,-2,w,h,24));
        for(int k=0;k<24;k++) for(int y=0;y<h;y++) for(int x=0;x<w;x++)
        {
            bool solid=index switch{
                0=>false,1=>y==0,2=>k==5 && y==4 && x==32,
                3=>k==5 && y is 0 or 15 && x is 0 or 63,
                4=>k==6 && (x+y)%2==0,5=>k==6,
                6=>k is 4 or 10 && x is 0 or 31 or 32 or 63,
                _=>rng.Next(100)<index%44};
            if(solid) s.Put(x-3,y-2,k,true);
        }
        s.Publish();return s;
    }
    static void FilterChecks()
    {
        for(int i=0;i<71;i++)
        {
            var s=Adverse(i);
            var opt=Profile(Distances[(i+6)%7],i%3==0) with{Audit=true};
            var before=s.Bind(opt);
            var w=s.Last!;
            foreach(var filter in Filters.Skip(1))
            {
                var a=s.Bind(opt with{Filter=filter});
                Exact(w,s.Last!);
                for(int k=0;k<s.Box.Length;k++) for(int y=0;y<s.Box.Height;y++) for(int x=0;x<s.Box.Width;x++)
                {
                    Vector3 p=new(x-2.5f,y-1.5f,k+.5f);
                    Check(a.Sample(p)==before.Sample(p),"cell");
                }
            }
        }
        foreach(var f in Filters) foreach(int d in Distances)
        {
            var s=WindScene.Wall(wall:-1);
            for(int k=7;k<=9;k++) for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
                if(x!=0 || y!=0 || k!=8) s.Put(x,y,k,true);
            s.Publish();
            var opt=Profile(d,filter:f);
            var old=s.Bind(opt);
            Vector3 center=new(.5f,.5f,8.5f);
            Check(s.At(0,0,8).State==AirState.Still && old==s.Bind(opt),"sealed or reuse");
            s.World.StageRegion(s.World.Lattice.ResolveFinest(new(0,0,4),4),SpatialLab.OccupancyAuthority.Unavailable);
            s.Publish();
            Check(!s.Bind(opt).Resolved && old.Sample(center).State==AirState.Still,"withdraw or history");
        }
        foreach(int divisor in new[]{8,6,4})
        {
            double even=2,odd=0;
            for(int i=0;i<32;i++)
            {
                double diff=(even-odd)*4/divisor;
                (even,odd)=(even-diff,odd+diff);
                Check(even>=0 && odd>=0 && Math.Abs(even+odd-2)<1e-10,"alternating stability");
            }
            Console.WriteLine($"Alternating degree-four diagnostic /{divisor} after 32 steps {even} {odd}");
        }
        // Same nested population, no obstruction in the added air.
        var low=new World(new Case("low",Length:256));
        var tall=new World(low.C with{Height=64});
        Check(low.Cells.SetEquals(tall.Cells),"height placement");
        foreach(var f in Filters)
        {
            var x=new Solve(low,"E","A",spread:16,filter:f);
            var y=new Solve(tall,"E","A",spread:16,filter:f);
            for(int k=0;k<low.C.L;k++)
            {
                Check(x.Data.AsSpan(k*2048,2048).SequenceEqual(y.Data.AsSpan(k*4096,2048)),"height overlap");
                for(int i=2048;i<4096;i++)
                    Check(y.Data[k*4096+i]==new AirSample(Vector3.UnitZ,AirState.Exposed),"unaffected air");
            }
        }
        foreach(int d in Distances)
        {
            var wall=WindScene.Wall(length:48);
            var options=Profile(d,filter:ScalarFilter.FXA);
            var held=wall.Bind(options);
            var p=new Vector3(.5f,.5f,8.5f);
            var before=held.Sample(p);
            wall.Toggle();
            Check(wall.Bind(options).Sample(p).State==AirState.Solid && held.Sample(p)==before,"closed publication");
            wall.Toggle();
            Check(wall.Bind(options).Sample(p)==before,"restored publication");
        }
        Console.WriteLine($"PASS scalar {checks} checks");
    }
}
