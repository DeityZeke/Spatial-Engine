namespace SpatialLab.Smoke;

// Optional observer. No diagnostic maps in the ordinary simulation.
public sealed partial class SmokeField
{
    public readonly record struct Work(bool Request,bool RecentMerge,bool RecentSplit,
        bool Blocked,double Received,double Net);
    public Work Inspect(Site p)
    {
        if(pitch!=0)return default;
        var n=Find(p);
        if(n==null)return default;
        bool recent=merged!=null && merged.TryGetValue((n.Slab?p.Align(4):n.P,n.H),out var t) && Seconds-t<1;
        return new(n.Wanted||n.Source||n.H>1&&Request(n),recent,n.H<16&&!n.Slab&&Seconds-n.Born<1,
            n.H==1&&Seconds-n.Born>=1.5,n.Incoming,n.Change);
    }
    public bool AuditEnabled {get;set;}
    public sealed class Rejections
    {
        public int Geometry,Nested,Direct,Compatible,Vertical,Horizontal,Span,Source,Gradient,Incoming,Young,Eligible,LoadedSpan;
    }
    public Rejections Groups {get;private set;}=new();
    public int LoadedMerges,EmptyMerges,RootLoaded,Reopened,Rebuilds;
    public long Rebuilt;
    public double MergedMass,FirstLoaded=-1;
    Dictionary<(Site,int),double>? merged;
    void ObserveMerge(Node n,double total)
    {
        if(!AuditEnabled) return;
        (merged??=[])[(n.P,n.H)]=Seconds;
        MergedMass+=total;
        if(total==0) EmptyMerges++;
        if(total>=.1*n.Volume)
        {
            LoadedMerges++;
            if(n.H==16)RootLoaded++;
            if(FirstLoaded<0) FirstLoaded=Seconds;
        }
    }
    void ObserveSplit(Node n)
    {
        if(merged!=null && merged.Remove((n.P,n.H),out double time) && Seconds-time<=.50000001)
            Reopened++;
    }
    void InspectGroups()
    {
        var g=Groups=new();
        foreach(var n in branches)
        {
            var kids=n.Kids!;
            if(kids.Length!=64) continue;
            bool solid=false,nested=false,source=false,gradient=false;
            foreach(var k in kids)
            {
                solid|=k.Solid;nested|=k.Kids!=null;source|=k.Source;gradient|=k.Wanted;
            }
            if(solid) g.Geometry++;
            if(nested) g.Nested++;
            if(nested||solid) continue;
            g.Direct++;
            double lo=double.MaxValue,hi=0,peak=0,sum=0,massSum=0;
            bool vertical=false,horizontal=false;
            for(int i=0;i<64;i++)
            {
                var k=kids[i];
                double c=k.M/k.Volume;
                lo=Math.Min(lo,c);hi=Math.Max(hi,c);
                peak=Math.Max(peak,k.Incoming);sum+=k.Incoming;massSum+=k.M;
                for(int j=0;j<4;j++)
                {
                    vertical|=Math.Abs(c-kids[(i&~12)+4*j].M/k.Volume)>.001;
                    horizontal|=Math.Abs(c-kids[(i&~3)+j].M/k.Volume)>.001 ||
                        Math.Abs(c-kids[(i&15)+16*j].M/k.Volume)>.001;
                }
            }
            bool incoming=.05*sum>1e-8 && .05*(64*peak-sum)>.004*n.Volume;
            bool young=Seconds-n.Born<1.5-1e-10;
            if(hi-lo>.001){g.Span++;if(massSum>=.1*n.Volume)g.LoadedSpan++;}
            else g.Compatible++;
            if(vertical)g.Vertical++;
            if(horizontal)g.Horizontal++;
            if(gradient)g.Gradient++;
            if(source)g.Source++;
            if(incoming)g.Incoming++;
            if(young)g.Young++;
            if(!young&&!source&&!gradient&&!incoming&&hi-lo<=.001)g.Eligible++;
        }
    }
    public (int regular,int meaningful,double area) ContactAudit()
    {
        int regular=0,meaningful=0;
        double area=0;
        foreach(var f in EnumerateFaces())
        {
            var a=f.A;var b=f.B;
            if(a.H==b.H && a.Height==b.Height) regular++;
            double ca=a.M/a.Volume,cb=b.M/b.Volume;
            if((ca>=.1)!=(cb>=.1)) area+=f.Area;
            double slope=(ca-cb)/f.Distance;
            double q=f.Area*(f.Up?Rise*ca/(1+cb/1.5)+.09*slope:
                Spread*(a.Roof||b.Roof?.22:.035+.15*Math.Min(1,(ca+cb)*.25))*slope);
            if(Math.Abs(q)>1e-6)meaningful++;
        }
        return (regular,meaningful,area);
    }
    // Approximate array payload and x64 object ownership. Calibrate independently.
    public long EstimatedBytes=>pitch!=0?18L*mass.Length:
        EdgeCapacityBytes+112L*sites+8L*(sites-roots.Count+leaves.Capacity+branches.Capacity+requests.Capacity)+24L*branches.Count;
}
