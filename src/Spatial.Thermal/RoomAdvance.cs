namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    internal double Reservoir=20;
    internal int PeakCount;
    internal long DemandCount;

    void Predict(double dt)
    {
        requests.Clear();
        foreach(var n in leaves)
        {
            temp[n.Slot]=n.E/n.C;
            n.Impact=0;n.Pending=false;
        }
        foreach(var f in contacts)
        {
            double w=Math.Abs(f.G*(temp[f.A]-temp[f.B]));
            leaves[f.A].Impact+=w;
            leaves[f.B].Impact+=w;
        }
        foreach(var r in streams)
        {
            if(r.To<0) continue;
            double donor=r.From<0?Reservoir-20:temp[r.From];
            leaves[r.To].Impact+=air.VolumetricCapacity*speed*r.Q*Math.Abs(donor-temp[r.To]);
        }
        foreach(var n in leaves)
        {
            n.Pending=63*dt*n.Impact>0.01*n.C;
            if(n.Pending && n.H>minH) requests.Add(n);
        }
        DemandCount+=requests.Count;
    }

    void ApplyRequests()
    {
        if(requests.Count==0) return;
        long t=Start();
        foreach(var n in requests) Split(n,"transfer");
        End(Phase.Split,t);
        requests.Clear();
        Rebuild();
    }

    void Condense()
    {
        // Parent-first traversal permits at most one level of retreat per update.
        foreach(var p in branches)
        {
            if(Locality==2 && ((Site)p).Blocked && !local!.Reset) continue;
            if(Work!=null) Work.Condensation++;
            if(Locality==2) ((Site)p).Blocked=true;
            if(halo!=null && p.H==minH*4 && halo.Contains(p.P)) {HeldSource++;continue;}
            var children=p.Children!;
            bool solid=children[0].Solid;
            double low=double.PositiveInfinity,high=double.NegativeInfinity,e=0;
            bool active=false;
            foreach(var c in children)
            {
                if(Work!=null) Work.ChildChecks++;
                if(c.Children!=null) { HeldNested++;goto Keep; }
                if(c.Solid!=solid) { HeldMixed++;goto Keep; }
                if(c.Source) { HeldSource++;goto Keep; }
                if(c.Pending) { HeldDemand++;goto Keep; }
                double v=c.E/c.C;
                low=Math.Min(low,v);high=Math.Max(high,v);e+=c.E;
                active|=c.Active;
            }
            if(high-low>.009) { HeldSpan++;goto Keep; }
            if(Seconds-p.Born<2) { HeldYoung++;if(Locality==2) ((Site)p).Blocked=false;goto Keep; }
            double mean=e/(Volume(p)*(solid?wall:air).VolumetricCapacity);
            MaxDisturbance=Math.Max(MaxDisturbance,Math.Max(high-mean,mean-low));
            if(local!=null) foreach(Site c in children) Retire(c);
            p.Children=null;p.E=e;p.Solid=solid;p.Active=active;p.Pending=false;p.Source=false;
            count-=63;Merges++;dirty=true;
            if(Trace) Events.Add((p.P,p.H,"merge"));
            continue;
            Keep:
            if(Trace) Events.Add((p.P,p.H,"hold"));
        }
    }

    void Commit(double dt)
    {
        long t=Start();
        foreach(var n in leaves)
        {
            temp[n.Slot]=n.E/n.C;
            delta[n.Slot]=0;n.Active=false;
        }
        foreach(var f in contacts)
        {
            double transfer=dt*f.G*(temp[f.A]-temp[f.B]);
            delta[f.A]-=transfer;delta[f.B]+=transfer;
        }
        foreach(var n in leaves)
        {
            n.Active=delta[n.Slot]!=0;
            n.E+=delta[n.Slot];
            if(Locality==2 && n.Active && ((Site)n).Parent is {} parent) parent.Blocked=false;
        }
        foreach(var (p,w) in heaters.Values)
        {
            if(w==0) continue;
            var n=Find(p)!;
            n.E+=dt*w;n.Active=true;
            Input+=dt*w;absolute+=dt*w;
        }
        End(Phase.Conduct,t);
        if(speed==0 || streams.Count==0) return;
        t=Start();
        foreach(var n in leaves) temp[n.Slot]=n.E/n.C;
        if(Audit!=null) Audit(this,double.NegativeInfinity);
        foreach(var r in streams)
        {
            double e=(r.From<0?Reservoir-20:temp[r.From])*air.VolumetricCapacity*dt*speed*r.Q;
            if(e==0) continue;
            if(r.From>=0) { leaves[r.From].E-=e;leaves[r.From].Active=true; }
            else { Boundary+=e;absolute+=Math.Abs(e); }
            if(r.To>=0) { leaves[r.To].E+=e;leaves[r.To].Active=true; }
            else { Boundary-=e;absolute+=Math.Abs(e); }
        }
        End(Phase.Advect,t);
    }

    internal void Advance(double seconds)
    {
        if(!double.IsFinite(seconds)||seconds<=0) throw new ArgumentException();
        Events.Clear();
        double remaining=seconds;
        while(remaining>1e-12)
        {
            if(++Steps>10000) throw new InvalidOperationException("Trajectory cap");
            bool adaptive=mode>=3;
            long t=Start();
            bool input=false;
            if(halo!=null && sourceChanged) EstablishHalo();
            foreach(var n in leaves) n.Source=false;
            foreach(var (p,w) in heaters.Values)
            {
                if(w==0) continue;
                input=true;
                var n=Find(p)!;
                while(adaptive && n.H>minH)
                {
                    Split(n,"source");
                    n=Find(p)!;
                }
                n.Source=true;
            }
            Guard();
            End(Phase.Split,t);
            Rebuild();
            PeakCount=Math.Max(PeakCount,count);
            if(!input && initial==0 && Input==0 && Imported==0 && Boundary==0 && Reservoir==20 && branches.Count==0)
            {
                Idle++;LastStep=remaining;Seconds+=remaining;return;
            }
            if(adaptive)
            {
                t=Start();
                double horizon=Math.Min(.1,Math.Min(Stable,remaining));
                if(Locality==2) Eligibility(horizon);
                else
                {
                    Predict(horizon);
                    if(Work!=null) Work.Prediction+=count;
                }
                if(Audit!=null) Audit(this,horizon);
                if(halo!=null) requests.Clear();
                End(Phase.Predict,t);
                if(mode==4) ApplyRequests();
            }
            LastStep=Math.Min(Stable,remaining);
            if(!(LastStep>0)) throw new ArithmeticException();
            if(Audit!=null) Audit(this,-LastStep);
            Commit(LastStep);
            Seconds+=LastStep;remaining-=LastStep;
            if(!adaptive) continue;
            if(mode==3) ApplyRequests();
            PeakCount=Math.Max(PeakCount,count);
            t=Start();
            Condense();
            End(Phase.Merge,t);
            Rebuild();
            Audit?.Invoke(this,0);
        }
    }

    internal (int[] retained,int[] active,int[] inactive) Census()
    {
        int[] r=new int[3],a=new int[3];
        foreach(var n in leaves)
        {
            int i=n.H==16?0:n.H==4?1:2;
            r[i]++;
            if(n.Active) a[i]++;
        }
        return (r,a,[r[0]-a[0],r[1]-a[1],r[2]-a[2]]);
    }
}
