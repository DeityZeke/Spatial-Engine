using System.Runtime.CompilerServices;
[assembly:InternalsVisibleTo("Spatial.Draft.Sample")]

namespace SpatialLab.Smoke;

// Immutable for an entire Advance. Normal velocity in positive axis direction,
// averaged over a half-open face in quarter-meter coordinates. Width along X
// (Z on X faces), height along Y (Z on Y faces). Support is consumer-issued.
public abstract class SmokeDrift(object support,double outgoingBound,double inlet=0)
{
    public object Support {get;}=support;
    public double OutgoingBound {get;}=outgoingBound;
    public double Inlet {get;}=inlet;
    public abstract double Normal(Site face,int axis,int width,int height);
}

public sealed partial class SmokeField
{
    object? support;
    public object Support=>support??=new object();
    public SmokeDrift? Drift {get;private set;}
    public bool AwaitingDrift {get;private set;}
    public long Samples {get;private set;}
    public long Driven {get;private set;}
    double imported;
    void Invalidate()
    {
        support=null;
        if(Drift!=null){Drift=null;AwaitingDrift=true;}
    }
    public bool Acquire(SmokeDrift? next,bool requested=true)
    {
        if(next!=null&&(half!=16||pitch==4||mode==SmokeMode.Halo||boundary?.Law==Discharge.Local||
            !(next.OutgoingBound>=0&&next.OutgoingBound<=256&&next.Inlet>=0&&next.Inlet<=1000)))
            throw new ArgumentException("Unsupported smoke influence");
        AwaitingDrift=requested&&(next==null||!ReferenceEquals(next.Support,Support));
        Drift=requested&&!AwaitingDrift&&next!.OutgoingBound>0?next:null;
        return !AwaitingDrift;
    }

    // Optional matched-cut measurements. Discard predictor retries.
    public int? ProbeY {get;set;}
    double plane,lower,cross,down,back,fall,feed,lift;
    internal double DownLayer,BackAcross,DownStream,Feed,Lift;
    public double WestExport {get;private set;}
    public double EastExport {get;private set;}
    public double UpAtLayer {get;private set;}
    public double UpAtStream {get;private set;}
    public double Across {get;private set;}
    void Cut(Site p,int axis,double q,int w=1)
    {
        if(axis==1&&p.Y==22){plane+=q;down+=Math.Max(0,-q);}
        if(axis==1&&p.Y==ProbeY)
        {
            lower+=q;fall+=Math.Max(0,-q);
            double overlap=Math.Max(0,Math.Min(4,p.Z+w)-Math.Max(-4,p.Z))/(double)w;
            feed+=Math.Max(0,-q)*overlap;lift+=Math.Max(0,q)*overlap;
        }
        if(axis==0&&p.X==0){cross+=q;back+=Math.Max(0,-q);}
    }
    double Carry(Site p,int axis,int w,int h,double a,double b)
    {
        double u=Drift!.Normal(p,axis,w,h);
        if(!(Math.Abs(u)<=Drift.OutgoingBound+1e-9))throw new ArithmeticException("Invalid carrier");
        Samples++;
        double q=u*(u>0?a:b);
        if(q!=0)Driven++;
        return q;
    }
    double AdaptiveRate(Node a,Node b,bool up,double area,double q)
    {
        int axis=up?1:a.P.X+a.H==b.P.X?0:2;
        Site p=new(Math.Max(a.P.X,b.P.X),Math.Max(a.P.Y,b.P.Y),Math.Max(a.P.Z,b.P.Z));
        int w=Math.Min(a.H,b.H),h=up?w:Math.Min(a.Height,b.Height);
        if(Drift!=null)q+=area*Carry(p,axis,w,h,a.C,b.C);
        if(ProbeY.HasValue)Cut(p,axis,q,w);
        return q;
    }
    // Ambient outside an open outdoor box or outside the upper plume.
    double SideRate(Site p,int w,int h,double c)
    {
        double result=0;
        if(p.X==-16)result-=Carry(p,0,w,h,0,c);
        if(p.X+w==16)result+=Carry(p.Shift(0,w),0,w,h,c,0);
        if(p.Z==-16)result-=Carry(p,2,w,h,0,c);
        if(p.Z+w==16)result+=Carry(p.Shift(2,w),2,w,h,c,0);
        return result*w*h/16;
    }
}
