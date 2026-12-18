namespace SpatialLab.Smoke;

public sealed partial class SmokeField
{
    sealed class Node(Site p,int h,double born,bool slab=false)
    {
        internal readonly Site P=p;
        internal readonly int H=h;
        internal readonly double Area=h*h/16d,Volume=h*h*(slab?1:h)/64d;
        internal readonly bool Slab=slab;
        internal int Height=>Slab?1:H;
        internal int Size(int axis)=>axis==1?Height:H;
        internal double FaceArea(int axis)=>axis==1?Area:H*Height/16d;
        internal double Born=born,M,C,Change,Incoming,Peak;
        internal bool Solid,Roof,Active,Wanted,Source,Eligible,Forced;
        internal Node[]? Kids;
    }
    readonly record struct Face(Node A,Node B,double Area,double Distance,bool Up);
    readonly Dictionary<Site,Node> roots=[];
    readonly List<Node> leaves=[],branches=[],requests=[];
    List<Face> edges=[];
    bool dirty;
    int minimum=16,sites;
    double nextMerge=.5;
    public int Sites=>sites;
    public int PeakSites {get;private set;}
    public int PeakEdges {get;private set;}
    public int Finest=>pitch==0?minimum:pitch;
    public double InteriorArea {get;private set;}

    static Site Child(Site p,int i,int h)=>new(p.X+i%4*h,p.Y+i/4%4*h,p.Z+i/16*h);
    void Root(Site p)
    {
        if(p.X< -half||p.X>=half||p.Y<0||p.Y>=32||p.Z< -16||p.Z>=16||roots.ContainsKey(p)) return;
        if(sites>=262144) throw new InvalidOperationException("Root cap");
        roots.Add(p,new(p,16,Seconds));dirty=true;sites++;
    }
    Node? Find(Site p)
    {
        if(!roots.TryGetValue(p.Align(16),out var n)) return null;
        while(n.Kids!=null) n=n.Kids[n.Kids.Length==4?p.Y-n.P.Y:p.Offset(n.P,n.H/4)];
        return n;
    }

    void Split(Node n)
    {
        if(n.Slab){Restore(n);return;}
        if(n.Kids!=null || n.H==1 || n.Solid || sites+64>262144 || Splits>=100000)
            throw new InvalidOperationException("Split limit or invalid support");
        long t=Start();
        ObserveSplit(n);
        n.Kids=new Node[64];sites+=64;Splits++;
        int h=n.H/4;
        for(int i=0;i<64;i++) n.Kids[i]=new(Child(n.P,i,h),h,Seconds){M=n.M/64};
        n.Forced=false;n.M=0;n.Born=Seconds;
        dirty=true;End(Phase.Split,t);
    }
    void Gather(Node n)
    {
        if(n.Kids!=null)
        {
            branches.Add(n);
            foreach(var c in n.Kids) Gather(c);
        }
        else if(!n.Solid)
        {
            minimum=Math.Min(minimum,n.Height);
            n.Roof=!(vent && n.P.Y+n.Height==32);
            leaves.Add(n);
        }
    }

    void Connect()
    {
        if(!dirty) return;
        long t=Start();
        leaves.Clear();branches.Clear();minimum=16;InteriorArea=0;
        foreach(var n in roots.Values) Gather(n);
        int constructed;
        if(contactMode!=Connectivity.Full)constructed=Reconnect();
        else
        {
            edges.Clear();
            foreach(var a in leaves)
            for(int axis=0;axis<3;axis++)
            for(int sign=-1;sign<=1;sign+=2)
            {
                var b=Find(a.P.Shift(axis,sign<0?-1:a.Size(axis)));
                double area=a.FaceArea(axis);
                if(b==null || b.Solid || b.FaceArea(axis)<area || b.FaceArea(axis)==area && sign<0) continue;
                if(edges.Count>=1200000) throw new InvalidOperationException("Contact budget");
                var low=sign<0?b:a;var high=sign<0?a:b;
                edges.Add(new(low,high,area,(a.Size(axis)+b.Size(axis))/8d,axis==1));
                InteriorArea+=area;
                if(axis==1) low.Roof=false;
            }
            constructed=edges.Count;
        }
        LastConstructed=constructed;
        PinOpenings();
        PeakRecords=Math.Max(PeakRecords,Records);PeakSites=Math.Max(sites,PeakSites);
        PeakEdges=Math.Max(PeakEdges,Links);
        if(AuditEnabled){Rebuilds++;Rebuilt+=constructed;}
        dirty=false;
        End(Phase.Connect,t);
    }

    void Touch(Site p,bool required)
    {
        Root(p.Align(16));
        var n=Find(p);
        if(n==null||n.Solid) return;
        while(n.H>1){Split(n);n=Find(p)!;}
        if(required) n.Source=true;
    }

    void Prepare()
    {
        foreach(var n in leaves) n.Source=false;
        for(int i=0;i<Sources;i++)
        {
            var (p,q)=emitters.Values[i];
            if(q==0) continue;
            Touch(p,true);
            if(mode==SmokeMode.Halo)
                for(int x=-4;x<=4;x+=4) for(int y=-4;y<=4;y+=4) for(int z=-4;z<=4;z+=4)
                    Touch(new(p.X+x,p.Y+y,p.Z+z),true);
        }
        // Known-air extension only. One root of receiving support on each
        // touched face is sufficient for one simultaneous transfer.
        if(half>16)
        {
            Connect();
            foreach(var n in leaves)
            {
                if(n.M==0 && !n.Source) continue;
                for(int axis=0;axis<3;axis++)
                {
                    Root(n.P.Shift(axis,n.H).Align(16));
                    Root(n.P.Shift(axis,-1).Align(16));
                }
            }
        }
        PinOpenings();
        for(int pass=0;;pass++)
        {
            Connect();
            long t=Start();
            foreach(var n in leaves)
            {
                n.C=n.M/n.Volume;n.Change=n.Incoming=n.Peak=0;
                n.Wanted=n.Active=n.Eligible=false;
            }
            plane=lower=cross=down=back=fall=feed=lift=0;
            Evaluations+=Links;
            long moved=0;
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
            void Transfer(Face f)
            {
                var a=f.A;var b=f.B;
                if(a.M==0 && b.M==0) return;
                double gradient=(a.C-b.C)/f.Distance;
                double q=f.Area*(f.Up?(a.C==0?Rise:LocalRise(a.P,a.H,a.Height))*a.C/(1+b.C/1.5)+.09*gradient:
                    Spread*(a.Roof||b.Roof?.22:.035+.15*Math.Min(1,(a.C+b.C)*.25))*gradient);
                if(f.Up&&ShearMixing&&gradient!=0)
                    q+=f.Area*Mixing(new(Math.Max(a.P.X,b.P.X),b.P.Y,Math.Max(a.P.Z,b.P.Z)),Math.Min(a.H,b.H))*gradient;
                if(Drift!=null||ProbeY.HasValue)q=AdaptiveRate(a,b,f.Up,f.Area,q);
                if(mode==SmokeMode.Adaptive && Math.Abs(a.C-b.C)>.06)
                {
                    a.Wanted|=NeedsDetail(a,b,f.Up);
                    b.Wanted|=NeedsDetail(b,a,f.Up);
                }
                if(q==0) return;
                moved++;a.Change-=q;b.Change+=q;
                a.Active=b.Active=true;
                var target=q>0?b:a;
                target.Incoming+=Math.Abs(q);
                target.Peak=Math.Max(target.Peak,Math.Abs(q)*Math.Min(1,target.Area/(16*f.Area)));
            }
            if(contactMode==Connectivity.Hybrid)
                foreach(var f in EnumerateFaces())Transfer(f);
            else foreach(var f in edges)Transfer(f);
            End(Phase.Transport,t);
            t=Start();
            requests.Clear();
            if(mode==SmokeMode.Adaptive)
                foreach(var n in leaves)
                    if(n.H>1 && Request(n))
                        requests.Add(n);
            End(Phase.Inspect,t);
            if(requests.Count==0 || pass==2){Transfers+=moved;break;}
            foreach(var n in requests) Split(n);
        }
    }

    void Merge()
    {
        long t=Start();
        if(AuditEnabled) InspectGroups();
        foreach(var p in branches)
        {
            if(Seconds-p.Born<1.5-1e-10 || mode==SmokeMode.Halo && p.H==16) continue;
            if(p.H==4 && Policy!=Condensation.Cubic && CondenseInterior(p)) continue;
            double low=double.PositiveInfinity,high=0,total=0,incoming=0,peak=0;
            bool activeHere=false;
            foreach(var n in p.Kids!)
            {
                if(n.Solid || n.Kids!=null || n.Source || n.Wanted) goto Held;
                double c=n.M/n.Volume;
                high=Math.Max(high,c);low=Math.Min(low,c);
                total+=n.M;activeHere|=n.Active;
                incoming+=n.Incoming;peak=Math.Max(peak,n.Incoming);
            }
            if(high-low>.001 || .05*incoming>1e-8 && .05*(64*peak-incoming)>.004*p.Volume) continue;
            ObserveMerge(p,total);
            p.Kids=null;sites-=64;p.M=total;p.Active=activeHere;p.Eligible=true;
            Merges++;dirty=true;
            Held:;
        }
        End(Phase.Merge,t);
        Connect();
    }
}
