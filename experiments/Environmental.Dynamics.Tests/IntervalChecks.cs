using static ExchangeKind;

static class IntervalChecks
{
    static void Need(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
    static void Near(double value,double expected,double floor=1e-9)
        =>Need(Abs(value-expected)<=floor+1e-11*Abs(expected),$"{value:R} vs {expected:R}");
    static void Reject(Action f)
    {
        try{f();}catch(Exception ex)when(ex is ArgumentException or ArithmeticException){return;}
        throw new InvalidDataException("false acceptance");
    }
    static Movement Still(SectionGrid grid,double dt)=>new(grid,new double[grid.N],new double[grid.N],dt);
    static void Unchanged(Inventory owner,Action fail)
    {
        var state=owner.Publish();
        var ledger=owner.Budget;
        var requests=owner.Transfers.ToArray();
        Reject(fail);
        Need(owner.Time==state.Time&&owner.AirMass==state.AirMass&&owner.Budget==ledger&&
            owner.Values.SequenceEqual(state.Values)&&owner.Stores.SequenceEqual(state.Stores)&&
            owner.Publish().Ends.SequenceEqual(state.Ends)&&owner.Transfers.SequenceEqual(requests),"failed commit leaked");
    }
    static void Long(double dt)
    {
        var g=SectionGrid.Flat(1,1,2,1.25);
        var motion=Still(g,dt);
        var plan=new InventoryPlan("turnover",g,Scheme.T0,
            new(0,Emit,0,0,30000,3),new(1,Collect,0,0,30000,1,0,30000),new(2,Lose,0,0,30000,2));
        var q=new Inventory(plan,[0]);
        var reload=new Inventory(plan,[0]);
        double origin=0,peakAir=0,peakStore=0,peakLedger=0;
        for(int i=0;i<100000;i++)
        {
            var step=StepInterval.Fixed(i,dt);
            if(i%997==0)
            {
                var state=reload.Publish();
                if(i%2==0)reload=new(plan,[0]);
                reload.Load(state);
                origin=reload.Time;
            }
            q.Advance(step,motion);
            reload.Advance(step,motion);
            Need(q.Time==reload.Time&&q.Values.SequenceEqual(reload.Values)&&q.Stores.SequenceEqual(reload.Stores),"load sensitivity");
            double time=dt switch{.1=>(i+1)/10d,.2=>(i+1)/5d,.25=>(i+1)/4d,_=>(i+1)/(dt==1d/30?30d:60d)};
            Near(q.Time,time,1e-12);Near(q.Stores[1],time);Near(q.AirMass,0);Near(q.Values[0],0,1e-10);
            Near(q.Budget.Added,3*time);Near(q.Budget.Lost,2*time);
            Near(q.Transfers[1].Accepted,time);Near(q.Transfers[0].Requested,3*time);
            Near(reload.Transfers[1].Accepted,time-origin);Near(reload.Budget.Lost,2*(time-origin));
            Near(reload.Budget.Added,3*(time-origin));
            Near(q.Budget.AirError,0);Near(q.Budget.SystemError,0);
            peakAir=Max(peakAir,q.AirMass);peakStore=Max(peakStore,Abs(q.Stores[1]-time));
            peakLedger=Max(peakLedger,Abs(q.Budget.Added-3*time));
        }
        Console.WriteLine($"LONG steps=100000 dt={dt:R} time={q.Time:R} peakAir={peakAir:R} peakStoreError={peakStore:R} peakAddedError={peakLedger:R} systemResidual={q.Budget.SystemError:R}");
    }
    static void Clock()
    {
        var g=SectionGrid.Flat(2,2,1,1);
        var plan=new InventoryPlan("switch",g,Scheme.T2,new Episode(0,Emit,0,.35,.55,10));
        var q=new Inventory(plan,[0,0,0,0]);
        Movement Flow(double v,double dt)=>new(g,[v,-v,0,0],[-v,0,v,0],dt);
        var fast=Flow(.5,.1);var slow=Flow(-.5,.2);
        q.Advance(0,.1,fast);q.Advance(.1,.3,slow);q.Advance(.3,.4,fast);
        Near(q.AirMass,.5);
        var prior=q.Publish();
        foreach(double start in new[]{BitIncrement(.4),BitDecrement(.4),.3,double.NaN})
            Unchanged(q,()=>q.Advance(start,.5,fast));
        foreach(double end in new[]{.4,.39,.51,double.PositiveInfinity,double.NaN})
            Unchanged(q,()=>q.Advance(.4,end,fast));
        Unchanged(q,()=>q.Advance(.4,.5,slow));
        Unchanged(q,()=>q.Advance(.4,.5,Still(SectionGrid.Flat(2,2,1,1),.1)));
        q.Advance(.4,.5,fast);q.Advance(.5,.55,Flow(.5,.05));
        Near(q.AirMass,2);Near(prior.AirMass,.5);
        var delayed=new Inventory(plan,[0,0,0,0]);
        delayed.Load(prior);delayed.Advance(.4,.5,fast);delayed.Advance(.5,.55,Flow(.5,.05));
        Need(q.Values.SequenceEqual(delayed.Values),"switch replay");
        // Test both sides of the one-spacing allowance on either side of .75.
        foreach(var away in new Func<double,double>[]{BitIncrement,BitDecrement})
        {
            new StepInterval(.5,away(.75)).Check(.25);
            Reject(()=>new StepInterval(.5,away(away(.75))).Check(.25));
        }
        // Extra clock tolerance cannot relax the donor CFL.
        var edge=new Inventory(new("edge",g,Scheme.T0),[1,0,0,0]);
        Unchanged(edge,()=>edge.Advance(0,BitIncrement(1),Flow(.85,1)));
        edge.Advance(0,1,Flow(.85,1));
        foreach(int exp in new[]{28,29,53})
        {
            double epoch=ScaleB(1,exp);
            var at=new Inventory(new("offset",g,Scheme.T0,new Episode(0,Emit,0,epoch,epoch+1,10)),[0,0,0,0]);
            at.Advance(0,epoch,Still(g,epoch));
            if(exp==28)
            {
                at.Advance(epoch,epoch+.1,fast);
                double elapsed=at.Time-epoch;
                Need(at.Transfers[0].Accepted==10*elapsed&&at.Values[2]==10*elapsed*(elapsed*.5),"one duration");
            }
            else Unchanged(at,()=>at.Advance(epoch,epoch+.1,fast));
        }
        double lo=BitDecrement(.35),hi=BitIncrement(.35);
        var exact=new Inventory(plan,[0,0,0,0]);
        exact.Advance(0,lo,Still(g,lo));
        Need(exact.AirMass==0,"early pulse");
        // Examine the same edge with a well-resolved interval terminating on
        // or one representable instant beyond it, never a sub-ulp step.
        foreach(double end in new[]{.35,hi,BitDecrement(.55),.55,BitIncrement(.55)})
        {
            exact=new(plan,[0,0,0,0]);
            exact.Advance(0,end,Still(g,end));
            Need(exact.Transfers[0].Requested==10*(Min(end,.55)-.35),"event snapped");
        }
        Console.WriteLine("PASS 100/200/100 ms, short final, reversal, clock horizon, adjacent event endpoints, CFL and strict origin");
    }
    static void Transfers()
    {
        var g=SectionGrid.Flat(1,1,1,1);
        var m=Still(g,1);
        // Near cancellation, exhausted receiver, retirement and a real residual.
        var q=new Inventory(new("net",g,Scheme.T0,new(0,Emit,0,0,4,1.000001),
            new(1,Collect,0,0,4,1,2,2.25),new(2,Lose,0,0,4,.75)),[0]);
        q.Retire(2,1.5);q.Advance(0,1,m);Near(q.AirMass,.000001);
        q.Advance(1,2,m);Near(q.AirMass,.625002);
        Near(q.Transfers[1].Unmet,1.75);
        var failed=new Inventory(new("large",g,Scheme.T0,new(0,Emit,0,0,3,.5),
            new(1,Pickup,0,1,3,1.5,1e16)),[0]);
        failed.Retire(0,2.5);failed.Advance(0,1,m);
        // At 1e16 the represented debit for 1.5 is 2 g. Both endpoints
        // would change but the paired transfer would destroy .5 g.
        for(int i=0;i<2;i++)Unchanged(failed,()=>failed.Advance(1,2,m));
        failed.Retire(1,1);failed.Advance(1,2,m);Near(failed.AirMass,1);
        var tiny=new Inventory(new("tiny",g,Scheme.T0,new Episode(1,Pickup,0,0,2,.1,1e16)),[0]);
        tiny.Advance(0,1,m);Need(tiny.AirMass==0&&tiny.Transfers[0].Unmet==.1,"unrepresentable");
        var overflow=new Inventory(new("diagnostic",g,Scheme.T0,new Episode(0,Collect,0,0,3,1e308,0,1)),[0]);
        overflow.Advance(0,1,m);var fresh=new Inventory(overflow.Plan,[0]);fresh.Load(overflow.Publish());
        overflow.Advance(1,2,m);fresh.Advance(1,2,m);
        Need(double.IsPositiveInfinity(overflow.Transfers[0].Requested)&&fresh.Time==overflow.Time,"reporting range");
        // Independent corruption of either endpoint. The air ledger agrees
        // exactly in the last two controls while the finite partner is wrong.
        foreach(double defect in new[]{-1e-7,1e-7})
        {
            Reject(()=>Inventory.Audit(1,1+defect,[],[],0,0));
            Reject(()=>Inventory.Audit(1,2,[1],[0],1,defect));
            Reject(()=>Inventory.Audit(1,2,[2],[1+defect],1,0));
            double[] stores=Enumerable.Repeat(2d,11).ToArray();
            for(int i=0;i<stores.Length;i++)
            {
                var staged=(double[])stores.Clone();
                staged[i]=1+defect;
                Reject(()=>Inventory.Audit(1,2,stores,staged,1,0));
            }
        }
        Console.WriteLine("PASS ±1e−7 g faults, paired endpoint rounding, retirement, diagnostic overflow, rollback and retry");
    }
    static void MatchedContinuations()
    {
        var g=SectionGrid.Flat(2,2,1,1);
        var motion=new Movement(g,[.5,-.5,0,0],[-.5,0,.5,0],.1);
        foreach(var scheme in new[]{Scheme.T0,Scheme.T2})
        {
            var p=new InventoryPlan("matched",g,scheme,new(0,Emit,0,.35,.55,10),
                new(1,Pickup,1,0,12,.5,1.25),new(2,Collect,3,0,12,.2,.1,.6),
                new(3,Lose,3,0,12,.05));
            Inventory Create()=>new(p,[0,0,0,0]);
            var direct=Create();
            var observed=Create();
            var restored=Create();
            foreach(var q in new[]{direct,observed,restored})q.Retire(3,4.25);
            for(int i=0;i<120;i++)
            {
                var interval=StepInterval.Fixed(i,.1);
                var prior=restored.Publish();
                if(i%2==0)restored=Create();
                restored.Load(prior);
                for(int j=0;j<16;j++)Near(observed.Publish().Read(j%2,j/2%2),direct.Values[2*(j%2)+j/2%2],1e-10);
                direct.Advance(interval,motion);
                observed.Advance(interval,motion);
                restored.Advance(interval,motion);
                foreach(var q in new[]{observed,restored})
                    Need(q.Time==direct.Time&&q.AirMass==direct.AirMass&&q.Values.SequenceEqual(direct.Values)&&
                        q.Stores.SequenceEqual(direct.Stores)&&q.Publish().Ends.SequenceEqual(direct.Publish().Ends),"continuation");
                Need(observed.Budget==direct.Budget&&observed.Transfers.SequenceEqual(direct.Transfers),"probe effects");
                // Pulse overlaps in integer hundredths, pickup and collection
                // from actual endpoint deltas. The loss stops at 4.25 s.
                double pulse=Max(0,Min(55,10*i+10)-Max(35,10*i))/10d;
                var t=restored.Transfers;
                Near(t[0].Accepted,pulse);
                Near(t[1].Accepted,prior.Stores[1]-restored.Stores[1]);
                Near(t[2].Accepted,restored.Stores[2]-prior.Stores[2]);
                Near(t[3].Requested,Clamp(425-10*i,0,10)*.0005);
                Near(restored.AirMass-prior.AirMass,pulse+t[1].Accepted-t[2].Accepted-t[3].Accepted);
                Near(restored.Budget.InitialAir,prior.AirMass);
                Near(restored.Budget.Added,pulse);Near(restored.Budget.Lost,t[3].Accepted);
            }
            Near(direct.Budget.Added,2);Near(direct.Stores[1],0);
        }
        Console.WriteLine("PASS matched T0/T2 circulation and competition over 120 intervals, heavy probes and alternating restores");
    }
    public static void Run()
    {
        Clock();Transfers();MatchedContinuations();
        foreach(double dt in new[]{.1,.2,1d/30,1d/60,.25})Long(dt);
    }
}
