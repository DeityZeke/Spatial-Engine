using static ExchangeKind;
using static Depletion;

static class DepletionCycles
{
    static void Require(bool ok,string message){if(!ok)throw new InvalidDataException(message);}
    static Movement Still(SectionGrid g)=>new(g,new double[g.N],new double[g.N],.25);
    public static void Run()
    {
        DecimalCycles();
        Partial();
        double peak=0,ledger=0;
        int advances=0,rejects=0;
        for(int seed=3200;seed<3216;seed++)
        {
            try{Lifecycle(seed,ref peak,ref ledger,ref advances,ref rejects);}
            catch(Exception e){throw new InvalidDataException($"failed seed={seed}",e);}
        }
        Console.WriteLine($"LIFE seeds=3200..3215 advances={advances} expectedRejects={rejects} worstPhysicalG={peak:R} worstLedgerG={ledger:R}");
    }

    // Revisit the failing scale repeatedly. Change ID priority across drains
    // without changing the physical set of cells or the accepted schedule.
    static void DecimalCycles()
    {
        var g=SectionGrid.Flat(64,64,1,1);
        var still=new Movement(g,new double[g.N],new double[g.N],1);
        var ids=Enumerable.Range(0,g.N).ToArray();
        List<Episode> schedule=[];
        decimal[] expected=new decimal[4];
        for(int cycle=0;cycle<4;cycle++)
        {
            if(cycle==1)Array.Reverse(ids);
            if(cycle==2)new Random(3233).Shuffle(ids);
            for(int i=0;i<g.N;i++)
            {
                int time=cycle*2;
                decimal v=cycle==0?10.1m:(i%3==0?100.1m:(i%3==1?.3m:1.1m));
                expected[cycle]+=v;
                schedule.Add(new(time*g.N+i,Emit,i,time,time+1,(double)v));
                schedule.Add(new((time+1)*g.N+ids[i],Lose,i,time+1,time+2,(double)v));
            }
        }
        var plan=new InventoryPlan("decimal",g,Scheme.T0,schedule.ToArray());
        var q=new Inventory(plan,new double[g.N]);
        var twin=new Inventory(plan,new double[g.N]);
        double worst=0;
        decimal total=0;
        for(int i=0;i<8;i++)
        {
            q.Advance(i,i+1,still);twin.Advance(i,i+1,still);
            twin.Load(twin.Publish());
            Require(q.Values.SequenceEqual(twin.Values)&&q.AirMass==twin.AirMass,"decimal restore");
            if(i%2==0)total+=expected[i/2];
            else Require(q.Values.IndexOfAnyExcept(0d)<0,"decimal residue");
            double error=Abs(q.AirMass-(i%2==0?(double)expected[i/2]:0));
            Near(error,0);worst=Max(worst,error);
            Near(q.Budget.Added,(double)total);
            if(i%2==1)Near(q.Budget.Lost,(double)total);
        }
        Console.WriteLine($"DECIMAL advances=16 turnover={total} peakAirErrorG={worst:R} addedErrorG={q.Budget.Added-(double)total:R} residualG={q.Budget.SystemError:R}");
    }

    static void Partial()
    {
        int advances=0;
        double worst=0;
        var g=SectionGrid.Flat(33,31,2,1);
        var m=Still(g);
        int[] order=Enumerable.Range(0,g.N).ToArray();
        foreach(int mode in new[]{0,1,2})
        {
            if(mode==1)Array.Reverse(order);
            if(mode==2)new Random(3232).Shuffle(order);
            foreach(var method in new[]{Scheme.T0,Scheme.T2})
            foreach(bool finite in new[]{false,true})
            {
                // Endpoints ordered by ID, independent of physical cell order.
                List<Episode> events=[];
                decimal total=0;
                double[] air=new double[g.N];
                for(int j=0;j<g.N;j++)
                {
                    int i=order[j];
                    decimal mass=i%13==0?10000m:(i%17+1)/1024m;
                    total+=mass;
                    double v=(double)mass;
                    if(finite)events.Add(new(j,Pickup,i,0,.25,4*v,v));
                    else air[i]=v/2;
                    events.Add(new(j+g.N,finite?Collect:Lose,i,.25,.75,2*v,0,finite?v:0));
                }
                var q=new Inventory(new("mixed",g,method,events.ToArray()),air);
                for(int step=0;step<3;step++)
                {
                    q.Advance(StepInterval.Fixed(step,.25),m);advances++;
                    double expected=(double)(total*(2-step)/2);
                    worst=Max(worst,Abs(q.AirMass-expected));Near(q.AirMass,expected);
                }
                Require(q.Values.IndexOfAnyExcept(0d)<0,"partial residue");
                Near(q.Budget.InitialSystem,(double)total);
                Near(q.Budget.Lost,finite?0:(double)total);
                Near(q.Budget.SystemError,0);
                if(finite)
                    for(int j=0;j<g.N;j++)
                    {
                        Require(q.Stores[j]==0,"pickup residue");
                        Require(q.Stores[g.N+j]==q.Plan.Events[j].Initial,"wrong partner");
                    }
            }
        }
        // Leave exactly 2^-30 g in each cell. A real small remainder must survive.
        double rem=ScaleB(1,-30);
        var near=new Inventory(new("near",g,Scheme.T2,Enumerable.Range(0,g.N)
            .Select(i=>new Episode(i,Lose,i,0,.25,4*(1-rem))).ToArray()),Enumerable.Repeat(.5,g.N).ToArray());
        near.Advance(0,.25,m);advances++;
        Require(near.AirMass==rem*g.N&&near.Values.IndexOfAnyExcept(rem/2)<0,"near-empty mass lost");
        Console.WriteLine($"PARTIAL advances={advances} worstG={worst:R} preservedG={near.AirMass:R}");
    }

    static void Lifecycle(int seed,ref double peak,ref double ledger,ref int advances,ref int rejects)
    {
        var rng=new Random(seed);
        // Two by two closed loop, isolated pocket, solid. Each air cell is 2 m³.
        var g=new SectionGrid(3,2,1,2,[7,3,5,1,1,0]);
        List<Episode> events=[];
        decimal[] expected=new decimal[8];
        for(int cycle=0;cycle<8;cycle++)
        {
            for(int i=0;i<4;i++)
            {
                int id=cycle*16+i;
                int units=rng.Next(12,65);
                double v=units/16d;
                expected[cycle]+=units/16m;
                bool finite=(cycle+i)%2==0;
                events.Add(new(id,finite?Pickup:Emit,i,cycle,cycle+.25,4*v,finite?v:0));
                events.Add(new(id+4,Collect,i,cycle+.25,cycle+.5,rng.Next(1,7)/4d,0,.25));
                events.Add(new(id+8,Lose,i,cycle+.5,cycle+.75,.125));
                events.Add(new(id+12,Lose,i,cycle+.75,cycle+1,128));
            }
        }
        var shuffled=events.ToArray();rng.Shuffle(shuffled);
        var plan=new InventoryPlan("circulation",g,seed%2==0?Scheme.T0:Scheme.T2,shuffled);
        Inventory Create()=>new(plan,[0,0,0,0,.25,0]);
        var q=Create();var twin=Create();
        var flow=new Movement(g,[.25,-.25,0,0,0,0],[-.5,0,.5,0,0,0],.25);
        var rest=Still(g);
        List<Inventory.Snapshot> retained=[];
        for(int i=0;i<32;i++)
        {
            var step=StepInterval.Fixed(i,.25);
            var m=i%4==3||rng.Next(4)==0?rest:flow;
            if(i%4==3)
            {
                var held=twin.Publish();retained.Add(held);
                twin=Create();twin.Load(held);
                // Reject a wrong movement after staging, then retry.
                try{twin.Advance(step,new Movement(g,new double[6],new double[6],.5));throw new InvalidDataException("bad movement");}
                catch(ArgumentException){rejects++;}
                Require(twin.Time==held.Time&&twin.Values.SequenceEqual(held.Values)&&twin.Stores.SequenceEqual(held.Stores)
                    &&twin.Budget.Removed==0&&twin.Transfers.IndexOfAnyExcept(default(Transfer))<0,"retry leaked");
            }
            q.Advance(step,m);twin.Advance(step,m);advances+=2;
            if(i%4==3)twin.Load(twin.Publish());
            Require(q.Values.SequenceEqual(twin.Values)&&q.Stores.SequenceEqual(twin.Stores)&&q.AirMass==twin.AirMass&&
                q.Time==twin.Time&&q.Values[4]==.25&&q.Values[5]==0,"retention or connectivity");
            decimal air=0,system=0;
            foreach(double v in q.Values){Require(v>=0,"negative");air+=2*(decimal)v;}
            foreach(double v in q.Stores){Require(v>=0,"negative store");system+=(decimal)v;}
            double error=Abs(q.AirMass-(double)air);
            if(i%4==0)error=Max(error,Abs(q.AirMass-(double)(expected[i/4]+.5m)));
            if(i%4==3)Require(q.Values[..4].IndexOfAnyExcept(0d)<0,"cycle residue");
            var b=q.Budget;
            double discrepancy=Abs((double)(system+air-(decimal)b.InitialSystem-(decimal)b.Added+(decimal)b.Lost));
            peak=Max(peak,error);ledger=Max(ledger,discrepancy);
            Near(error,0);Near(discrepancy,0);
        }
        foreach(var held in retained)Require(held.Read(2,0)==.25&&held.AirMass>.5,"held mutation");
    }
}
