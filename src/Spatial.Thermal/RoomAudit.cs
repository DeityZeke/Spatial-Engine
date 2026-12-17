namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    // Test-only word stream. Compare integer identities and actual IEEE bits,
    // without a checksum, tolerance or dependence on object identity.
    internal sealed class Tape
    {
        readonly List<long> data=[];
        int cursor;
        bool record;
        internal long Words,Reconstructions;
        internal Action<RoomHeat,double>? Inspect;
        internal void Begin(bool write)
        {
            record=write;cursor=0;
            if(write) data.Clear();
        }
        void Word(long v)
        {
            if(record) data.Add(v);
            else if(cursor>=data.Count || v!=data[cursor])
                throw new InvalidOperationException($"Mismatch at word {cursor} of {data.Count}, value {v}");
            cursor++;Words++;
        }
        void Real(double v)=>Word(BitConverter.DoubleToInt64Bits(v));
        void Address(RoomPoint p){Word(p.X);Word(p.Y);Word(p.Z);}
        internal void End(RoomHeat h)
        {
            foreach(var (p,size,kind) in h.Events)
            {
                if(kind=="hold") continue;
                Address(p);Word(size);Word(kind switch{"source"=>1,"transfer"=>2,"merge"=>3,"material"=>4,_=>5});
            }
            if(cursor!=data.Count) throw new InvalidOperationException("Missing operation");
        }

        internal void Observe(RoomHeat h,double dt)
        {
            Real(dt);Real(h.Seconds);Real(h.Stable);Word(h.Steps);Word(h.count);
            if(dt>0)
            {
                Word(h.requests.Count);
                foreach(var n in h.requests) {Address(n.P);Word(n.H);}
            }
            else if(double.IsNegativeInfinity(dt))
            {
                Word(h.streams.Count);
                foreach(var s in h.streams)
                {
                    Word(s.From);Word(s.To);Real(s.Q);
                    Real((s.From<0?h.Reservoir-20:h.temp[s.From])*h.air.VolumetricCapacity*h.LastStep*h.speed*s.Q);
                }
            }
            else if(dt<0)
            {
                Word(h.contacts.Count);
                foreach(var c in h.contacts)
                {
                    var a=h.leaves[c.A];var b=h.leaves[c.B];
                    Real(-dt*c.G*(a.E/a.C-b.E/b.C));
                }
            }
            else
            {
                Real(h.Input);Real(h.Boundary);Real(h.Exported);Real(h.Imported);Real(h.MaxDisturbance);
                Word(h.SourceSplits);Word(h.TransferSplits);Word(h.Merges);
                foreach(var n in h.leaves)
                {
                    Address(n.P);Word(n.H);Word(n.Solid?1:0);Word(n.Active?1:0);
                    Real(n.E);Real(n.C);Real(20+n.E/n.C);
                }
            }
            if(h.verified!=h.Rebuilds)
            {
                h.VerifyConnections();
                h.verified=h.Rebuilds;
                Reconstructions++;
            }
            if(record) Inspect?.Invoke(h,dt);
        }
    }
    long verified=-1;

    internal readonly record struct Identity(RoomPoint P,int H,RoomPoint Q,int K);
    internal IEnumerable<Identity> Identities()
    {
        foreach(var c in contacts)
        {
            var a=leaves[c.A];var b=leaves[c.B];
            yield return new(a.P,a.H,b.P,b.H);
        }
    }
    internal void VerifyConnections()
    {
        // Use the original six probes per leaf, independent of local incidence,
        // comparing spatial owners in canonical order rather than array handles.
        int i=0;
        foreach(var a in leaves)
        for(int axis=0;axis<3;axis++)
        for(int side=0;side<2;side++)
        {
            var b=Find(a.P.Shift(axis,side==0?-1:a.H));
            if(b==null || b.H<a.H || a.H==b.H && side==0) continue;
            double g=a.K==0 || b.K==0?0:(a.H*a.H/16d)/(a.H/(8*a.K)+b.H/(8*b.K));
            var c=contacts[i++];
            if(a!=leaves[c.A] || b!=leaves[c.B] ||
                BitConverter.DoubleToInt64Bits(g)!=BitConverter.DoubleToInt64Bits(c.G))
                throw new InvalidOperationException($"Incorrect face {a.P} {b.P}");
        }
        if(i!=contacts.Count || local!=null && leaves.Sum(n=>((Site)n).Links.Count)!=2*i)
            throw new InvalidOperationException("Duplicate or stale incidence");
    }

    internal IEnumerable<(RoomPoint P,int H,double Power,double Largest,double Estimate)> Influences(double dt)
    {
        double[] largest=new double[count];
        foreach(var f in contacts)
        {
            double w=Math.Abs(f.G*(temp[f.A]-temp[f.B]));
            largest[f.A]=Math.Max(largest[f.A],w);largest[f.B]=Math.Max(largest[f.B],w);
        }
        foreach(var n in leaves) yield return (n.P,n.H,n.Impact,largest[n.Slot],63*dt*n.Impact/n.C);
    }

    internal (long Fine,long Tiny) FineChange()
    {
        long fine=0,tiny=0;
        foreach(var n in leaves)
            if(n.H==1)
            {
                fine++;
                if(Math.Abs(n.E/n.C-temp[n.Slot])<=1e-6) tiny++;
            }
        return (fine,tiny);
    }
    internal void CollapseUniform(RoomPoint p)
    {
        var n=roots[p.Block(16)];
        n=n.Children![p.Index(n.P,4)];
        if(n.Children==null || n.Children.Any(c=>c.Solid || c.E!=0 || c.Children!=null))
            throw new InvalidOperationException("Cold structural fixture only");
        if(local!=null) foreach(Site c in n.Children) Retire(c);
        n.Children=null;count-=63;dirty=true;
        Rebuild();
    }
}
