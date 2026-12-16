using System.Diagnostics;
using System.Numerics;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

internal sealed class Solve
{
    internal readonly ScalingProbe Probe;
    internal readonly SweepWork Work;
    internal readonly SweepOptions Options;
    internal readonly AirSample[] Data;
    internal readonly DownstreamView? View;
    internal readonly double Ms,PublishMs;
    internal readonly long Scratch;
    internal readonly double Balance;
    private DownstreamView? published;
    internal Solve(World s,string mode,string layout,int slab=0,bool capture=true,AirSample[]? reference=null,
        int? spread=null,ScalarFilter filter=ScalarFilter.F0,int divisor=0,WindowMode windows=WindowMode.FXA,bool profile=false)
    {
        var c=s.C;
        if(c.W>64 || c.H>64 || c.Cells>(slab==0?4194304:8388608) || slab<0)
            throw new Limit($"front or output cap {c.W}x{c.H}x{c.L}, dense bytes {c.Cells*16}");
        int slots=slab==0?c.L:Math.Min(c.L,slab);
        long estimate=checked(s.Estimate+2L*slots*c.W*c.H*16+16L*c.L*c.H+512L*c.W*c.H+(8L<<20));
        if(estimate>World.Budget) throw new Limit($"solver memory {estimate}");
        long t=Stopwatch.GetTimestamp();
        var w=Work=new(){Prescribed=c.W*c.H};
        if(profile) w.Windows=new(s.Box.Area,layout=="A");
        bool mix=mode!="R";
        Options=new(layout=="U1"?BeamLayout.Fine:BeamLayout.Merge,Reach:c.Distance(6),
            Upstream:mix?c.Distance(2):0,BlendOnly:true,Spread:mix?(spread??c.Distance(16)):0,
            Exterior:mode=="E"&&!c.Restricted,Detail:capture){Local=true,Windows=windows,Filter=filter,ExchangeDivisor=divisor};
        Probe=new(slots,slab!=0,layout=="U2",capture,t){Reference=reference};
        if(capture && spread.HasValue && layout=="A") Probe.MergeAt=new int[checked(3*s.Box.Area)];
        var sweep=new WindSweep(s.Box,s.Geometry,1,Options,w,Probe);
        w.InitializeTicks=Stopwatch.GetTimestamp()-t;
        Data=sweep.Build();
        long built=Stopwatch.GetTimestamp();
        if(w.Failure!=null) throw new Limit($"{w.Failure}, visits={w.Visits}, queries={w.Queries}, writes={w.Writes}");
        if(slab==0)
        {
            Volatile.Write(ref published,new DownstreamView(s.Geometry,s.Flow,s.Box,Data));
            View=Volatile.Read(ref published);
            PublishMs=Stopwatch.GetElapsedTime(built).TotalMilliseconds;
        }
        Ms=Stopwatch.GetElapsedTime(t,built).TotalMilliseconds;
        Scratch=w.ScratchBytes-(layout=="U2"?4L*s.Box.Area:0)+(slab>0?Data.LongLength*16:0);
        Balance=w.Prescribed+w.Supplied-w.Damped-w.Inaccessible-w.Capacity-w.Outlet;
        if(w.Negative!=0 || w.Writes!=c.Cells || Math.Abs(Balance)>Math.Max(1,w.Prescribed)*1e-6 || Probe.MaxError>1e-5
            || w.AreaError>1e-6 || (slab==0 && View==null))
            throw new InvalidOperationException($"Invalid solve {c.Name} {layout} {mode} balance {Balance} diff {Probe.MaxError}");
    }

    internal double Consume()
    {
        var v=View!;
        double result=0;
        for(int i=0;i<4096;i++)
        {
            var a=v.Sample(new((i*17%v.Box.Width)+.5f,(i*31+i/19)%v.Box.Height+.5f,(i*53+i/7)%v.Box.Length+.5f));
            result+=a.Velocity.X+2*a.Velocity.Y+3*a.Velocity.Z;
        }
        return result;
    }
}
