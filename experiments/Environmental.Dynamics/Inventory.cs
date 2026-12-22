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
    // If a reporting interval exceeds double range, signal unavailable
    // diagnostics. A historical counter cannot veto a physical step.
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
    // Kahan carry is diagnostic only. One per budget column, none per cell.
    struct Carries
    {
        public double Released,Removed,Added,Lost,Roundoff,Air,System;
    }
    Carries carry;
    static double Add(double sum,double amount,ref double correction)
    {
        double result=Accumulate(sum,amount,ref correction);
        if(!double.IsFinite(result))correction=0;
        return result;
    }
    // Physical sums are checked for finiteness at the audit boundary.
    static double Accumulate(double sum,double amount,ref double correction)
    {
        double term=amount-correction;
        double result=sum+term;
        correction=(result-sum)-term;
        return result;
    }
    public double Time {get;private set;}
    public double AirMass {get;private set;}
    public Balance Budget {get;private set;}
    public ReadOnlySpan<double> Values=>air;
    public ReadOnlySpan<double> Stores=>store;
    public ReadOnlySpan<Transfer> Transfers=>totals;
    public long StateBytes=>8L*(air.Length+2*store.Length);
    public long ScratchBytes=>16L*air.Length+flux.ExtraBytes+32L*store.Length;
    public long DiagnosticBytes=>16L*store.Length+7*8;

    public Inventory(InventoryPlan plan,ReadOnlySpan<double> initial)
    {
        Plan=plan;
        if(initial.Length!=plan.Grid.N)throw new ArgumentException("inventory shape");
        air=initial.ToArray();trial=new double[air.Length];
        AirMass=AirTotal(air,plan.Volume,plan.Grid,out _);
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
        double sum=0,carry=0;
        foreach(double mass in amounts)sum=Accumulate(sum,mass,ref carry);
        return sum;
    }

    // Use the same reduction at construction and after transport. A complete
    // withdrawal can otherwise expose all the rounding of a sequential sum.
    // As in Audit, independent lanes avoid a long serial compensation chain.
    static double AirTotal(double[] cells,double volume,SectionGrid? initial,out double roundoff)
    {
        double a=0,b=0,c=0,d=0,ca=0,cb=0,cc=0,cd=0;
        roundoff=0;
        int i=0;
        for(;i<=cells.Length-4;i+=4)
        {
            a=Accumulate(a,CellMass(cells,i,volume,initial,ref roundoff),ref ca);
            b=Accumulate(b,CellMass(cells,i+1,volume,initial,ref roundoff),ref cb);
            c=Accumulate(c,CellMass(cells,i+2,volume,initial,ref roundoff),ref cc);
            d=Accumulate(d,CellMass(cells,i+3,volume,initial,ref roundoff),ref cd);
        }
        a=Accumulate(a,b,ref ca);
        a=Accumulate(a,c,ref ca);
        a=Accumulate(a,d,ref ca);
        for(;i<cells.Length;i++)
            a=Accumulate(a,CellMass(cells,i,volume,initial,ref roundoff),ref ca);
        return a;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    static double CellMass(double[] cells,int i,double volume,SectionGrid? initial,ref double roundoff)
    {
        double c=cells[i];
        if(initial!=null)
        {
            if(!(c>=0)||!initial.Air(i)&&c!=0)throw new ArgumentException("invalid concentration");
        }
        else if(c<0)
        {
            if(c< -1e-12)throw new ArithmeticException("negative concentration");
            roundoff-=c*volume;cells[i]=c=0;
        }
        return c*volume;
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
        double grossCarry=0,externalCarry=0;
        for(int i=start;i<stop;i++)
        {
            var e=Plan.Events[i];
            double request=requests[i],mass=trial[e.Cell]*Plan.Volume,amount=request;
            if(!double.IsFinite(request))throw new ArithmeticException("demand overflow");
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
                    // Audit represented endpoint changes against the accepted
                    // amount. A large unrelated inventory must not mask a short debit.
                    double change=c*Plan.Volume-mass;
                    Residual(e.Release?change:-change,amount);
                    if(finite)Residual(e.Release?store[i]-held:held-store[i],amount);
                    else external=Accumulate(external,amount,ref externalCarry);
                    trial[e.Cell]=c;
                }
            }
            next[i]=held;
            gross=Accumulate(gross,amount,ref grossCarry);
            pending[i]=new(totals[i].Requested+request,totals[i].Accepted+amount);
            if(!double.IsFinite(held)||held<0||e.Kind==ExchangeKind.Collect&&held>e.Capacity)
                throw new ArithmeticException("invalid endpoint");
        }
    }

    // The caller supplies exactly one validated movement for [start,end).
    // All physical writes before the commit point target reusable trial storage.
    public void Advance(double start,double end,Movement motion,InventoryProfile? profile=null)
        =>Advance(new StepInterval(start,end),motion,profile);

    public void Advance(StepInterval step,Movement motion,InventoryProfile? profile=null)
    {
        var (start,end)=step;
        if(start!=Time||!(end>start&&double.IsFinite(end))||motion==null||motion.Grid!=Plan.Grid)
            throw new ArgumentException("motion interval or support");
        long stamp=profile==null?0:GetTimestamp();
        air.CopyTo(trial,0);
        for(int i=0;i<requests.Length;i++)
        {
            var e=Plan.Events[i];
            requests[i]=e.Rate*Max(0,Min(end,ends[i])-Max(start,e.Start));
        }
        if(profile!=null){profile.Integration+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        double released=0,removed=0,added=0,lost=0;
        Exchange(0,Plan.Releases,ref released,ref added);
        if(profile!=null){profile.Release+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        Exchange(Plan.Releases,requests.Length,ref removed,ref lost);
        if(profile!=null){profile.Removal+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        motion.Apply(flux,step);
        if(profile!=null){profile.Transport+=GetTimestamp()-stamp;stamp=GetTimestamp();}
        double mass=AirTotal(trial,Plan.Volume,null,out double roundoff);
        var (airError,systemError)=Audit(AirMass,mass,store,next,released-removed,added-lost);

        // No reading of cumulative diagnostics participates in authorization.
        var b=Budget;
        trial.CopyTo(air,0);next.CopyTo(store,0);pending.CopyTo(totals,0);
        Budget=new(b.InitialAir,b.InitialSystem,
            Add(b.Released,released,ref carry.Released),Add(b.Removed,removed,ref carry.Removed),
            Add(b.Added,added,ref carry.Added),Add(b.Lost,lost,ref carry.Lost),
            Add(b.Roundoff,roundoff,ref carry.Roundoff),Add(b.AirError,airError,ref carry.Air),
            Add(b.SystemError,systemError,ref carry.System));
        AirMass=mass;Time=end;
        if(profile!=null)profile.Audit+=GetTimestamp()-stamp;
    }

    // Independent of the proposed transfer ledger, reduce actual store changes
    // directly from the two buffers. Never infer them from the air debit.
    internal static (double Air,double System) Audit(double before,double after,
        ReadOnlySpan<double> stores,ReadOnlySpan<double> staged,double airNet,double externalNet)
    {
        double change=0,stored=0,correction=0;
        int i=0;
        if(staged.Length>=4)
        {
            // Independent compensated lanes shorten the dependency chain on
            // dense schedules. Keep the stored-mass reduction in plan order.
            double b=0,c=0,d=0,cb=0,cc=0,cd=0;
            for(;i<=staged.Length-4;i+=4)
            {
                change=Accumulate(change,staged[i]-stores[i],ref correction);
                b=Accumulate(b,staged[i+1]-stores[i+1],ref cb);
                c=Accumulate(c,staged[i+2]-stores[i+2],ref cc);
                d=Accumulate(d,staged[i+3]-stores[i+3],ref cd);
                stored+=staged[i];stored+=staged[i+1];stored+=staged[i+2];stored+=staged[i+3];
            }
            change=Accumulate(change,b,ref correction);
            change=Accumulate(change,c,ref correction);
            change=Accumulate(change,d,ref correction);
        }
        for(;i<staged.Length;i++)
        {
            change=Accumulate(change,staged[i]-stores[i],ref correction);
            stored+=staged[i];
        }
        if(!double.IsFinite(after+stored))throw new ArithmeticException("system overflow");
        double air=Residual(after,before+airNet);
        double system=(after-before)+change-externalNet;
        if(!double.IsFinite(after+stored-system)||Abs(system)>1e-9+1e-11*Max(after+stored,Abs(after+stored-system)))
            throw new ArithmeticException("system balance");
        return (air,system);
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
        carry=default;
        Array.Clear(totals);
    }
}
