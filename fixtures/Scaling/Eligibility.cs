using System.Diagnostics;
using System.Numerics;
using SpatialLab.Downstream;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

internal static class Eligibility
{
    internal static int Reader(int model)=>model switch{0=>0,1=>4,2=>5,_=>throw new ArgumentOutOfRangeException()};
    internal static WebCase Pair(int d,bool mirror=false,bool roof=false,bool renew=false)
    {
        var s=new WindScene(new(0,0,2,roof?2:1,48));
        int x=mirror?1:0;
        s.Put(x,0,renew?1:4,true);
        if(renew) s.Put(1-x,0,d+1,true);
        if(roof) for(int k=0;k<48;k++) for(int j=0;j<2;j++) s.Put(j,1,k,true);
        s.Publish();
        return WebCase.Scene("pair",s);
    }
}

// Detailed diagnostic, never retained by a weather observation.
internal sealed class InfluenceRun
{
    internal readonly WindBox Box;
    internal readonly SweepWork Work;
    internal readonly AirSample[] Data;
    internal readonly InfluenceAudit Audit;
    internal readonly WindCapture Trace;
    internal InfluenceRun(WebCase s,int d,bool structural,double speed=1,Action<InfluenceAudit>? configure=null)
    {
        Box=s.Box;
        int n=checked(Box.Area*Box.Length);
        if(n>131072 || Box.Length>256 || World.Budget<(1536L<<20)) throw new Limit("diagnostic extent");
        Audit=new(n);
        configure?.Invoke(Audit);
        Work=new(){Prescribed=Box.Area*speed};
        Trace=new(true);
        var p=new ScalingProbe(Box.Length,false,false,false,Stopwatch.GetTimestamp()){Influence=Audit,Structural=structural};
        Data=new WindSweep(Box,s.Geometry,speed,s.Options(d),Work,p,Trace).Build();
        if(Work.Failure!=null) throw new Limit(Work.Failure);
    }
    internal Vector3 Normal(int i)=>Box.Local(Data[i].Velocity);
    internal double Residual=>Work.Prescribed+Work.Supplied-Work.Damped-Work.Capacity-Work.Inaccessible-Work.Outlet;
}
