using System.Diagnostics;

namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    internal readonly int Locality;
    internal sealed class Effort
    {
        public long Created,Removed,Probes,Prior,Packed,Global,Stability,Routes,Prediction,
            EligibilityScans,DirtyEdges,ChildChecks,Condensation,Reuses,Fallbacks,IndexTicks,PackTicks,
            RetireTicks,RepairTicks,SortComparisons,ReverseScans,NewSites,Eligible,PeakArcs;
    }
    internal Effort? Work;
    // Only the optional maintenance configurations own these lists. A negative
    // direction denotes the reverse incidence, never a second physical transfer.
    readonly record struct Arc(Site Other,double G,int Direction);
    sealed class Site(RoomPoint p,int h,bool solid,double born,Site? parent):Node(p,h,solid,born)
    {
        internal readonly Site? Parent=parent;
        internal readonly List<Arc> Links=new(6);
        internal bool Fresh=true,Order,Check,Blocked;
        internal int Key(Arc edge)=>edge.Direction>=0?Slot:edge.Other.Slot;
        internal bool Before(Arc a,Arc b)=>Key(a)<Key(b) || Key(a)==Key(b) && a.Direction<b.Direction;
    }
    sealed class Maintenance
    {
        internal bool Reset=true;
        internal double Interval;
    }
    readonly Maintenance? local;
    Node Make(RoomPoint p,int h,bool solid,Node? parent)=>local==null?
        new Node(p,h,solid,Seconds):new Site(p,h,solid,Seconds,(Site?)parent);

    void Retire(Site n)
    {
        long t=Start();
        foreach(var edge in n.Links)
        {
            var other=edge.Other;
            int i=0;
            while(i<other.Links.Count && other.Links[i].Other!=n) i++;
            if(i==other.Links.Count) throw new InvalidOperationException("Lost reciprocal incidence");
            other.Links.RemoveAt(i);
            if(Work!=null){Work.ReverseScans+=i+1;Work.Removed++;}
        }
        n.Links.Clear();n.Fresh=true;
        if(Trace && Work!=null) Work.RetireTicks+=Stopwatch.GetTimestamp()-t;
    }

    void Join(Site a,Site b,int direction)
    {
        if(b.Fresh && a.Slot>b.Slot) return;
        if(b.H<a.H || a.H==b.H && (direction&1)==0)
        {
            (a,b)=(b,a);
            direction^=1;
        }
        double g=a.K==0 || b.K==0?0:(a.H*a.H/16d)/(a.H/(8*a.K)+b.H/(8*b.K));
        a.Links.Add(new(b,g,direction));
        b.Links.Add(new(a,g,~direction));
        a.Order=b.Order=true;
        if(Work!=null) Work.Created++;
    }

    // Descend only on the face touching the new leaf. A tick inside the
    // adjacent block identifies that side for either normal.
    void Face(Site a,int axis,int sign,RoomPoint p,int size)
    {
        if(Work!=null) Work.Probes++;
        var b=(Site?)Find(p);
        if(b==null) return;
        if(b.H>=size)
        {
            Join(a,b,2*axis+(sign>0?1:0));
            return;
        }
        int h=size/4;
        for(int u=0;u<4;u++)
        for(int v=0;v<4;v++)
            Face(a,axis,sign,p.Shift((axis+1)%3,u*h).Shift((axis+2)%3,v*h),h);
    }

    void Repair()
    {
        long t=Start();
        local!.Reset=true;
        foreach(Site a in leaves)
        {
            if(!a.Fresh) continue;
            if(Work!=null) Work.NewSites++;
            for(int axis=0;axis<3;axis++)
            {
                Face(a,axis,-1,a.P.Shift(axis,-1),a.H);
                Face(a,axis,1,a.P.Shift(axis,a.H),a.H);
            }
        }
        if(Trace && Work!=null) { Work.RepairTicks+=Stopwatch.GetTimestamp()-t;t=Start(); }
        // Existing leaves keep their relative DFS order even when slots shift.
        // Only incident lists with new links can need sorting.
        foreach(Site a in leaves)
        {
            a.Fresh=false;
            var links=a.Links;
            if(a.Order)
            {
                for(int i=1;i<links.Count;i++)
                {
                    var edge=links[i];
                    int j=i;
                    while(j>0)
                    {
                        if(Work!=null) Work.SortComparisons++;
                        if(!a.Before(edge,links[j-1])) break;
                        links[j]=links[j-1];j--;
                    }
                    links[j]=edge;
                }
                a.Order=false;
            }
            foreach(var f in links)
            {
                if(f.Direction<0) continue;
                contacts.Add(new(a.Slot,f.Other.Slot,f.G));
                a.Sum+=f.G;f.Other.Sum+=f.G;
            }
        }
        if(Trace && Work!=null)
        {
            Work.PackTicks+=Stopwatch.GetTimestamp()-t;
            Work.PeakArcs=Math.Max(Work.PeakArcs,2L*contacts.Count);
        }
    }

    internal int ArcCapacity=>local==null?0:leaves.Concat(branches).Sum(n=>((Site)n).Links.Capacity);

    void Eligibility(double dt)
    {
        // Any altered support, strength, time interval or source invalidates
        // cached vetoes. With prepared air use the complete donor pass.
        bool all=local!.Reset || flow!=null || local.Interval!=dt;
        local.Interval=dt;local.Reset=false;
        if(Work!=null) Work.EligibilityScans+=count;
        if(all)
        {
            if(Work!=null){Work.Fallbacks++;Work.Prediction+=count;}
            foreach(Site p in branches) p.Blocked=false;
            Predict(dt);
            return;
        }
        requests.Clear();
        foreach(Site n in leaves)
        {
            if(!n.Active) continue;
            n.Check=true;
            foreach(var f in n.Links) f.Other.Check=true;
            if(Work!=null) Work.DirtyEdges+=n.Links.Count;
        }
        foreach(Site n in leaves)
        {
            if(!n.Check) continue;
            n.Check=false;
            if(Work!=null) Work.Prediction++;
            double tempHere=n.E/n.C,power=0;
            foreach(var f in n.Links)
                power+=Math.Abs(f.G*(tempHere-f.Other.E/f.Other.C));
            n.Impact=power;
            bool pending=63*dt*power>0.01*n.C;
            if(n.Pending!=pending && n.Parent!=null) n.Parent.Blocked=false;
            n.Pending=pending;
            if(pending && n.H>minH) requests.Add(n);
        }
        DemandCount+=requests.Count;
    }

    readonly HashSet<RoomPoint>? halo;
    bool sourceChanged;
    void SourceEvent()
    {
        sourceChanged=true;
        if(local!=null) local.Reset=true;
    }

    void EstablishHalo()
    {
        halo!.Clear();
        foreach(var (p,w) in heaters.Values)
        {
            if(w==0) continue;
            int stride=minH*4;
            for(int z=-stride;z<=stride;z+=stride)
            for(int y=-stride;y<=stride;y+=stride)
            for(int x=-stride;x<=stride;x+=stride)
            {
                var q=p.Offset(x,y,z).Block(stride);
                if(!q.Inside(lo,hi) || !halo.Add(q)) continue;
                while(Find(q) is {} n && n.H>minH) Split(n,"source");
            }
        }
        sourceChanged=false;
    }
}
