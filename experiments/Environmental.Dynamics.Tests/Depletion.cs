using static ExchangeKind;

// This file also runs against archived, unchanged Inventory implementations.
static class Depletion
{
    static void Require(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
    internal static void Near(double a,double b)
        =>Require(Math.Abs(a-b)<=1e-9+1e-11*Math.Abs(b),$"{a:R} vs {b:R}");

    internal static void Transaction(Inventory q,Action operation)
    {
        var snap=q.Publish();
        var totals=q.Transfers.ToArray();
        var b=q.Budget;
        try{operation();}
        catch(ArithmeticException)
        {
            Require(q.Time==snap.Time&&q.AirMass==snap.AirMass&&q.Budget==b&&q.Values.SequenceEqual(snap.Values)
                &&q.Stores.SequenceEqual(snap.Stores)&&q.Publish().Ends.SequenceEqual(snap.Ends)
                &&q.Transfers.SequenceEqual(totals),"partial commit");
            throw;
        }
    }

    public static void Run(bool historical=false)
    {
        int accepted=0,rejected=0;
        foreach(var (n,tenths) in new[]{(64,101),(32,1001),(96,11),(128,3)})
        foreach(bool emit in new[]{false,true})
        foreach(var scheme in new[]{Scheme.T0,Scheme.T2})
        {
            var g=SectionGrid.Flat(n,n,1,1);
            double value=tenths/10d,expected=(double)(g.N*tenths/10m);
            int t=emit?1:0;
            List<Episode> events=[];
            for(int i=0;i<g.N;i++)
            {
                if(emit)events.Add(new(i,Emit,i,0,1,value));
                events.Add(new(i+g.N,Lose,i,t,t+1,value));
            }
            var plan=new InventoryPlan("drain",g,scheme,events.ToArray());
            var initial=Enumerable.Repeat(emit?0:value,g.N).ToArray();
            var q=new Inventory(plan,initial);
            var still=new Movement(g,new double[g.N],new double[g.N],1);
            if(emit){q.Advance(0,1,still);accepted++;}
            var frame=q.Publish();
            Near(q.AirMass,expected);
            Require(q.Values.IndexOfAnyExcept(value)<0,"initial");
            // Independent ordinary and compensated reductions of the same inputs.
            double plain=0,stable=0,c=0;
            foreach(double v in q.Values)
            {
                plain+=v;
                double part=v-c,sum=stable+part;
                c=sum-stable-part;stable=sum;
            }
            string label=$"n={n} {scheme} emit={emit} initial={q.AirMass:R} reference={expected:R} sequential={plain:R} compensated={stable:R} delta={stable-plain:R}";
            void Drain(Inventory owner)
            {
                Transaction(owner,()=>owner.Advance(t,t+1,still));
                accepted++;
                Require(owner.AirMass==0&&owner.Values.IndexOfAnyExcept(0d)<0&&owner.Stores.IndexOfAnyExcept(0d)<0,"not empty");
                for(int i=0;i<g.N;i++)Require(owner.Transfers[t*g.N+i].Accepted==value,"incomplete loss");
                Near(owner.Budget.Lost,expected);Near(owner.Budget.AirError,0);Near(owner.Budget.SystemError,0);
            }
            try{Drain(q);}
            catch(ArithmeticException e)when(historical)
            {
                rejected++;
                var trial=(double[])typeof(Inventory).GetField("trial",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(q)!;
                Require(trial.AsSpan().IndexOfAnyExcept(0d)<0,"physical residue");
                Console.WriteLine($"REJECT {label} {e.Message} trial=0 rollback={q.Time}");
                continue;
            }
            Console.WriteLine($"ACCEPT {label} lost={q.Budget.Lost:R} residual={q.Budget.AirError:R}");
            var next=new Inventory(plan,initial);
            next.Load(frame);Drain(next);
            next.Load(q.Publish());
            Require(next.Time==t+1&&next.AirMass==0&&next.Budget.Lost==0,"empty load");
        }
        Console.WriteLine($"DRAINS accepted advances={accepted} rejected={rejected}");
    }
}
