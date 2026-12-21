// One event per identity. Each pickup owns its remaining supply, each collector
// owns its received mass. External emission/loss crosses the system boundary.
enum ExchangeKind { Emit, Pickup, Collect, Lose }
readonly record struct Episode(int Id,ExchangeKind Kind,int Cell,double Start,double End,
    double Rate,double Initial=0,double Capacity=0)
{
    internal bool Release=>Kind is ExchangeKind.Emit or ExchangeKind.Pickup;
}
readonly record struct Transfer(double Requested,double Accepted)
{
    public double Unmet=>Requested-Accepted;
}
readonly record struct Balance(double InitialAir,double InitialSystem,double Released=0,
    double Removed=0,double Added=0,double Lost=0,double Roundoff=0,double AirError=0,double SystemError=0);

// Shared immutable identity, geometry and prescribed schedule. A snapshot keeps this
// exact plan alive. A different plan, even with the same label, cannot consume it.
sealed class InventoryPlan
{
    public readonly string Name;
    public readonly SectionGrid Grid;
    public readonly Scheme Method;
    public readonly double Volume;
    readonly Episode[] events;
    public ReadOnlySpan<Episode> Events=>events;
    internal readonly int Releases;

    public InventoryPlan(string name,SectionGrid grid,Scheme method,params Episode[] schedule)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(schedule);
        Name=name;Grid=grid;Method=method;Volume=grid.Dx*grid.Dz;
        if(!(Volume>0&&double.IsFinite(Volume))||method is not (Scheme.T0 or Scheme.T2))
            throw new ArgumentException("inventory support or scheme");
        events=schedule.OrderByDescending(e=>e.Release).ThenBy(e=>e.Id).ToArray();
        HashSet<int> ids=[];
        foreach(var e in events)
        {
            if(e.Id<0||!ids.Add(e.Id)||e.Kind is <ExchangeKind.Emit or >ExchangeKind.Lose||
                (uint)e.Cell>=(uint)grid.N||!grid.Air(e.Cell)||
                !(e.Start>=0&&e.End>=e.Start&&e.Rate>=0&&e.Initial>=0&&e.Capacity>=0)||
                !double.IsFinite(e.Start+e.End+e.Rate+e.Initial+e.Capacity)||
                e.Kind!=ExchangeKind.Collect&&e.Capacity!=0||
                e.Kind==ExchangeKind.Collect&&e.Initial>e.Capacity||
                e.Kind is ExchangeKind.Emit or ExchangeKind.Lose&&e.Initial!=0)
                throw new ArgumentException("invalid or duplicate episode");
            if(e.Release)Releases++;
        }
    }
}

// Diagnostics are optional and never determine the physical result.
sealed class InventoryProfile
{
    public long Integration,Release,Removal,Transport,Audit;
}

sealed class Inventory
{
    public readonly InventoryPlan Plan;
    readonly double[] air,trial,store,next,ends,requests;
    readonly Transfer[] totals,pending;
    readonly ScalarFlux flux;
    public double Time {get;private set;}
    public double AirMass {get;private set;}
    public Balance Budget {get;private set;}
    public ReadOnlySpan<double> Values=>air;
    public ReadOnlySpan<double> Stores=>store;
    public ReadOnlySpan<Transfer> Transfers=>totals;
    public long StateBytes=>8L*(air.Length+2*store.Length);
    public long ScratchBytes=>16L*air.Length+flux.ExtraBytes+32L*store.Length;
    public long DiagnosticBytes=>16L*store.Length;

    public Inventory(InventoryPlan plan,ReadOnlySpan<double> initial)
    {
        Plan=plan;
        if(initial.Length!=plan.Grid.N)throw new ArgumentException("inventory shape");
        air=initial.ToArray();trial=new double[air.Length];
        for(int i=0;i<air.Length;i++)
        {
            if(!(air[i]>=0)||!plan.Grid.Air(i)&&air[i]!=0)throw new ArgumentException("invalid concentration");
            AirMass+=air[i]*plan.Volume;
        }
        flux=new(plan.Grid,trial,new double[air.Length],plan.Method,null);
        int n=plan.Events.Length;
        store=new double[n];next=new double[n];ends=new double[n];requests=new double[n];
        totals=new Transfer[n];pending=new Transfer[n];
        for(int i=0;i<n;i++){store[i]=plan.Events[i].Initial;ends[i]=plan.Events[i].End;}
        double system=AirMass+Stored(store);
        if(!double.IsFinite(system))throw new ArgumentException("invalid mass");
        Budget=new(AirMass,system);
    }

    static double Stored(double[] amounts)
    {
        double sum=0;
        foreach(double mass in amounts)sum+=mass;
        return sum;
    }

    // A dated cut can shorten an unconsumed window, never undo accepted work.
    public void Retire(int id,double at)
    {
        for(int i=0;i<ends.Length;i++)
            if(Plan.Events[i].Id==id&&at>=Time&&at<ends[i]){ends[i]=at;return;}
        throw new ArgumentException("unknown, late or redundant retirement");
    }

    void Exchange(int start,int stop,ref double gross,ref double external)
    {
        for(int i=start;i<stop;i++)
        {
            var e=Plan.Events[i];
            double request=requests[i],mass=trial[e.Cell]*Plan.Volume,amount=request;
            double held=store[i];
            switch(e.Kind)
            {
                case ExchangeKind.Pickup:
                    amount=Min(held,request);held-=amount;break;
                case ExchangeKind.Collect:
                    double room=e.Capacity-held;
                    amount=Min(Min(request,mass),room);
                    held=amount==room?e.Capacity:held+amount;break;
                case ExchangeKind.Lose:
                    amount=Min(request,mass);break;
            }
            if(amount>0)
            {
                double updated=e.Release?mass+amount:mass-amount;
                double c=updated/Plan.Volume;
                if(!double.IsFinite(c))throw new ArithmeticException("unrepresentable transfer");
                // If either endpoint cannot represent the change, report unmet demand
                // and leave both untouched. Never debit only one side of a transfer.
                bool finite=e.Kind is ExchangeKind.Pickup or ExchangeKind.Collect;
                if(updated==mass||c==trial[e.Cell]||finite&&held==store[i])
                {
                    amount=0;held=store[i];
                }
                else
                {
                    trial[e.Cell]=c;
                    if(!finite)external+=amount;
                }
            }
            next[i]=held;
            gross+=amount;
            pending[i]=new(totals[i].Requested+request,totals[i].Accepted+amount);
            if(!double.IsFinite(pending[i].Requested)||!double.IsFinite(held)||held<0)
                throw new ArithmeticException("invalid endpoint");
        }
    }

    // The caller supplies exactly one validated movement for [start,end).
    // All physical writes before the commit point target reusable trial storage.
    public void Advance(double start,double end,Movement motion,InventoryProfile? profile=null)
    {
        if(start!=Time||!(end>start&&double.IsFinite(end))||motion==null||
            motion.Grid!=Plan.Grid||motion.Dt!=end-start)throw new ArgumentException("motion interval or support");
        long stamp=profile==null?0:GetTimestamp();
        air.CopyTo(trial,0);
        for(int i=0;i<requests.Length;i++)
        {
            var e=Plan.Events[i];
            requests[i]=e.Rate*Max(0,Min(end,ends[i])-Max(start,e.Start));
        }
        if(profile!=null){profile.Integration+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        var b=Budget;
        double released=b.Released,removed=b.Removed,added=b.Added,lost=b.Lost;
        Exchange(0,Plan.Releases,ref released,ref added);
        if(profile!=null){profile.Release+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        Exchange(Plan.Releases,requests.Length,ref removed,ref lost);
        if(profile!=null){profile.Removal+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        motion.Apply(flux);
        if(profile!=null){profile.Transport+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        double mass=0,roundoff=b.Roundoff;
        for(int i=0;i<trial.Length;i++)
        {
            double c=trial[i];
            if(c<0)
            {
                if(c< -1e-12)throw new ArithmeticException("negative concentration");
                roundoff-=c*Plan.Volume;trial[i]=c=0;
            }
            mass+=c*Plan.Volume;
        }
        double system=mass+Stored(next);
        double airError=Residual(mass,b.InitialAir+released-removed);
        double systemError=Residual(system,b.InitialSystem+added-lost);

        trial.CopyTo(air,0);next.CopyTo(store,0);pending.CopyTo(totals,0);
        Budget=new(b.InitialAir,b.InitialSystem,released,removed,added,lost,roundoff,airError,systemError);
        AirMass=mass;Time=end;
        if(profile!=null)profile.Audit+=GetTimestamp()-stamp;
    }

    static double Residual(double actual,double expected)
    {
        double error=actual-expected;
        if(!double.IsFinite(error)||Abs(error)>1e-9+1e-11*Max(actual,Abs(expected)))
            throw new ArithmeticException("mass balance");
        return error;
    }

    public sealed class Snapshot
    {
        public readonly InventoryPlan Plan;
        public readonly double Time,AirMass;
        readonly double[] air,store,ends;
        public ReadOnlySpan<double> Values=>air;
        public ReadOnlySpan<double> Stores=>store;
        public ReadOnlySpan<double> Ends=>ends;
        public long Bytes=>8L*(air.Length+2*store.Length);
        internal Snapshot(Inventory q)
        {
            Plan=q.Plan;Time=q.Time;AirMass=q.AirMass;
            air=[..q.air];store=[..q.store];ends=[..q.ends];
        }
        public double Read(int x,int z)
        {
            var grid=Plan.Grid;
            if((uint)x>=(uint)grid.X||(uint)z>=(uint)grid.Z||!grid.Air(x*grid.Z+z))
                throw new ArgumentOutOfRangeException();
            return air[x*grid.Z+z];
        }
    }
    public Snapshot Publish()=>new(this);
    public void Load(Snapshot snapshot)
    {
        if(snapshot.Plan!=Plan)throw new ArgumentException("different inventory plan");
        snapshot.Values.CopyTo(air);snapshot.Stores.CopyTo(store);snapshot.Ends.CopyTo(ends);
        Time=snapshot.Time;AirMass=snapshot.AirMass;
        Budget=new(AirMass,AirMass+Stored(store));
        Array.Clear(totals);
    }
}
