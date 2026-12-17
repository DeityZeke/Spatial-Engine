using System.Diagnostics;

namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    readonly record struct Contact(int A,int B,double G);
    readonly record struct Stream(int From,int To,double Q);
    readonly List<Contact> contacts=[];
    readonly List<Stream> streams=[];
    double[] temp=[],delta=[];
    double conductive,advective;
    internal double Stable=>Math.Min(conductive,speed>0?advective/speed:double.PositiveInfinity);
    internal int Contacts=>contacts.Count;
    internal int Streams=>streams.Count;
    internal long ScratchBytes=>16L*temp.Length;
    internal long EdgeBytes=>16L*(contacts.Capacity+streams.Capacity);
    internal long ListBytes=>IntPtr.Size*(long)(leaves.Capacity+branches.Capacity+requests.Capacity);

    void Gather(Node n)
    {
        if(n.Children!=null)
        {
            branches.Add(n);
            foreach(var c in n.Children) Gather(c);
            return;
        }
        var m=n.Solid?wall:air;
        n.C=Volume(n)*m.VolumetricCapacity;n.K=m.Conductivity;
        n.Slot=leaves.Count;n.Sum=0;
        leaves.Add(n);
    }

    void Rebuild()
    {
        if(!dirty) return;
        long t=Start();
        leaves.Clear();branches.Clear();contacts.Clear();
        foreach(var n in roots.Values) Gather(n);
        if(count!=leaves.Count) throw new InvalidOperationException("Duplicate coverage");
        if(temp.Length<count)
        {
            temp=new double[count];delta=new double[count];
        }
        if(local!=null)
        {
            if(Trace && Work!=null) Work.IndexTicks+=Stopwatch.GetTimestamp()-t;
            Repair();
        }
        else foreach(var a in leaves)
        for(int axis=0;axis<3;axis++)
        for(int sign=-1;sign<=1;sign+=2)
        {
            var b=Find(a.P.Shift(axis,sign<0?-1:a.H));
            // The smaller face owns the seam. Positive normal breaks equal ties.
            if(b==null || b.H<a.H || b.H==a.H && sign<0) continue;
            double g=a.K==0 || b.K==0 ? 0 : (a.H*a.H/16d)/(a.H/(8*a.K)+b.H/(8*b.K));
            contacts.Add(new(a.Slot,b.Slot,g));
            a.Sum+=g;b.Sum+=g;
        }
        if(Trace && Work!=null)
        {
            Work.Global+=count;
            Work.Stability+=count;
            Work.Packed+=contacts.Count;
            if(local==null)
            {
                Work.Probes+=6L*count;
                Work.Removed+=Work.Prior;
                Work.Created+=contacts.Count;
                Work.Prior=contacts.Count;
            }
        }
        Rebuilds++;
        End(Phase.Connect,t);
        Map();
        dirty=false;
    }

    internal void Bind(RoomFlow? observation,double strength)
    {
        if(!double.IsFinite(strength)||strength<0 || strength>100) throw new ArgumentException();
        if(flow!=observation)
        {
            if(observation!=null)
            {
                if(observation.Bounds is {} box && (box.Min!=lo || box.Max!=hi) || background!=observation.ClosedIsland || !geometry.SharesPublicationWith(observation.Geometry) ||
                    observation.Pitch>minH || observation.Pitch is not (1 or 4))
                    throw new InvalidOperationException("Incompatible airflow");
                foreach(var r in observation.Routes)
                {
                    if(background && r.Exterior || !double.IsFinite(r.Rate) || Find(r.A) is not {Solid:false} ||
                        !r.Exterior && Find(r.B) is not {Solid:false}) throw new InvalidOperationException("Blocked route");
                }
            }
            endpoints=null;
            flow=observation;
            Map();
        }
        if(local!=null) local.Reset=true;
        speed=strength;
    }

    void Map()
    {
        long t=Start();
        streams.Clear();
        foreach(var n in leaves) n.Out=0;
        if(flow!=null)
        {
            Bindings++;
            if(Trace && Work!=null) Work.Routes+=flow.Routes.Length;
            if(flow.Supply!=null) MapSupplied(flow);
            else foreach(var r in flow.Routes)
            {
                int a=Find(r.A)!.Slot,b=r.Exterior?-1:Find(r.B)!.Slot;
                if(a==b) continue;
                if(r.Rate<0) (a,b)=(b,a);
                double q=Math.Abs(r.Rate);
                streams.Add(new(a,b,q));
                if(a>=0) leaves[a].Out+=q;
            }
        }
        End(Phase.Map,t);
        t=Start();
        conductive=advective=double.PositiveInfinity;
        foreach(var n in leaves)
        {
            if(n.Sum>0) conductive=Math.Min(conductive,n.C/n.Sum);
            if(n.Out>0) advective=Math.Min(advective,.8*Volume(n)/n.Out);
        }
        End(Phase.Stability,t);
    }

    internal bool[] Seam()
    {
        bool[] edge=new bool[count];
        foreach(var f in contacts)
            if(leaves[f.A].H!=leaves[f.B].H) edge[f.A]=edge[f.B]=true;
        return edge;
    }

    // Only the homogeneous x-extension fixture may elide untouched roots.
    void Guard()
    {
        if(!background) return;
        foreach(var n in leaves)
        {
            if(n.E==0 && !n.Source) continue;
            for(int d=-1;d<=1;d+=2)
            {
                var p=n.P.Shift(0,d<0?-1:n.H);
                if(p.Inside(lo,hi) && Find(p)==null) AddRoot(p.Block(16),0);
            }
        }
    }
}
