namespace SpatialLab.Smoke;

public sealed partial class SmokeField
{
    public readonly record struct Loss(double Time,Site Origin,double Mass,double Reassigned,
        double MomentShift,double MaxChange,double Opacity);
    public List<Loss>? Losses {get;private set;}

    static bool NeedsDetail(Node a,Node b,bool up)
    {
        if(!a.Forced && !a.Slab)return true;
        if(up)return false;
        return Math.Abs(a.C-b.C)>(a.Slab?.06:.5)+.15*Math.Max(a.C,b.C);
    }
    static bool Request(Node n)
    {
        if(n.Wanted || n.Forced && n.C<.1)return true;
        if(.05*n.Incoming<=1e-8)return false;
        // Peak is a single quarter-square share of one incident face.
        // A distributed incoming plane loads 16 such footprints evenly.
        if(n.Slab||n.Forced)
            return .05*(16*n.Peak-n.Incoming)>(n.Slab?.004+.04*n.C:.08)*n.Volume;
        return .05*(64*n.Peak-n.Incoming)>.004*n.Volume;
    }
    void Restore(Node slab)
    {
        var parent=roots[slab.P.Align(16)];
        var p=parent.Kids![slab.P.Offset(parent.P,4)];
        var planes=p.Kids!;
        if(planes.Length!=4)return; // Another requested plane already reopened this meter.
        p.Kids=null;sites-=4;
        Split(p);
        for(int i=0;i<64;i++)p.Kids![i].M=planes[i/4%4].M/16;
    }

    // True means this group is handled here, including a retained profile.
    bool CondenseInterior(Node p)
    {
        var cells=p.Kids!;
        if(cells.Length==4)
        {
            if(cells.Any(c=>c.M!=0))return true;
            p.Kids=null;sites-=4;Merges++;dirty=true;p.Eligible=true;
            ObserveMerge(p,0);
            return true;
        }
        Span<double> sums=stackalloc double[4];
        Span<double> low=stackalloc double[4];
        Span<double> high=stackalloc double[4];
        low.Fill(double.MaxValue);sums.Clear();high.Clear();
        double min=double.MaxValue,max=0,total=0;
        bool activeHere=false;
        for(int i=0;i<64;i++)
        {
            var c=cells[i];
            if(c.Source||c.Solid)return true;
            double value=c.M/c.Volume;
            int j=i/4%4;
            sums[j]+=c.M;total+=c.M;
            low[j]=Math.Min(low[j],value);high[j]=Math.Max(high[j],value);
            min=Math.Min(min,value);max=Math.Max(max,value);
            activeHere|=c.Active;
        }
        bool profile=Policy==Condensation.Profile;
        if(profile)
        {
            if(total==0)return false;
            for(int j=0;j<4;j++)
                if(low[j]<.1 && high[j]>=.1 || high[j]-low[j]>.02+.08*sums[j]*4)return true;
        }
        else
        {
            if(min<.1 || max-min>Math.Min(6,.60*total) || max-min<=.001)return false;
            // Reject concentrated child inflow relative to its own horizontal plane.
            for(int j=0;j<4;j++)
            {
                double sum=0,peak=0;
                for(int i=0;i<16;i++)
                {
                    double q=cells[j*4+i%4+16*(i/4)].Incoming;
                    sum+=q;peak=Math.Max(peak,q);
                }
                if(.05*(peak-sum/16)*64>.08)return false;
            }
        }
        if(AuditEnabled)
        {
            double moved=0,moment=0,error=0,opacity=0;
            foreach(var c in cells)
            {
                double after=profile?sums[c.P.Y-p.P.Y]*4:total;
                double change=after*c.Volume-c.M;
                moved+=Math.Abs(change);
                moment+=change*(c.P.Y+.5)/4;
                error=Math.Max(error,Math.Abs(change)/c.Volume);
                opacity=Math.Max(opacity,Math.Abs(Math.Exp(-.25*after)-Math.Exp(-.25*c.M/c.Volume)));
            }
            (Losses??=[]).Add(new(Seconds,p.P,total,moved/2,moment,error,opacity));
        }
        ObserveMerge(p,total);
        if(profile)
        {
            p.Kids=new Node[4];sites-=60;
            for(int j=0;j<4;j++)
            {
                bool activePlane=false;
                for(int i=0;i<16;i++)activePlane|=cells[j*4+i%4+16*(i/4)].Active;
                p.Kids[j]=new(p.P.Shift(1,j),4,Seconds,true){M=sums[j],Active=activePlane,Eligible=true};
            }
        }
        else
        {
            p.Kids=null;sites-=64;p.Forced=true;p.Eligible=true;p.M=total;p.Active=activeHere;
        }
        Merges++;dirty=true;
        return true;
    }
}
