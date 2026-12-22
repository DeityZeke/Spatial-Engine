using static ExchangeKind;

// Also compiled unchanged against the pinned pre-correction assembly.
static class InventoryRegression
{
    static void Check(bool ok,string text){if(!ok)throw new InvalidDataException(text);}
    static void Near(double actual,double expected)
        =>Check(Math.Abs(actual-expected)<=1e-9+1e-11*Math.Abs(expected),$"{actual:R} != {expected:R}");
    public static void Run(bool historical=false)
    {
        var g=SectionGrid.Flat(32,32,1,1);
        var plan=new InventoryPlan("balanced",g,Scheme.T0,Enumerable.Range(0,g.N).SelectMany(i=>new Episode[]{
            new(i*3,Emit,i,0,20,.3),new(i*3+1,Collect,i,0,20,.1,0,100),new(i*3+2,Lose,i,0,20,.2)}).ToArray());
        var motion=new Movement(g,new double[g.N],new double[g.N],1);
        Inventory Empty()=>new(plan,new double[g.N]);
        foreach(string lane in new[]{"alone","publish","probes","same","fresh"})
        {
            var q=Empty();
            int reset=0;
            for(int t=1;t<=20;t++)
            {
                if(lane!="alone")
                {
                    var frame=q.Publish();
                    if(lane=="probes")for(int i=0;i<g.N;i++)Near(frame.Read(i/32,i%32),0);
                    if(t==6&&lane is "same" or "fresh")
                    {
                        if(lane=="fresh")q=Empty();
                        q.Load(frame);reset=5;
                    }
                }
                var before=q.Budget;
                var transfers=q.Transfers.ToArray();
                try{q.Advance(t-1,t,motion);}
                catch(ArithmeticException ex)when(historical)
                {
                    Check(q.Time==t-1&&q.Budget==before&&transfers.AsSpan().SequenceEqual(q.Transfers),"rollback");
                    // Read-only inspection of the old uncommitted buffers. Reconstruct
                    // the old sequential gross reductions in their actual phase order.
                    double[] Read(string field)=>(double[])typeof(Inventory).GetField(field,
                        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!.GetValue(q)!;
                    double release=before.Released,remove=before.Removed;
                    for(int i=0;i<g.N;i++){release+=.3;remove+=.1;remove+=.3-.1;}
                    double attempt=Read("trial").Sum();
                    Console.WriteLine($"OLD {lane} step={t} {ex.GetType().Name} {ex.Message} before={before} time={q.Time} store={q.Stores[g.N]:R} tentativeStore={Read("next")[g.N]:R} trialAir={attempt:R} referenceStore={t/10d:R} released={release:R} removed={remove:R} residual={attempt-(release-remove):R} referenceAir=0 reset={reset}");
                    break;
                }
                double units=g.N*(t-reset)/10d;
                var b=q.Budget;
                for(int i=0;i<g.N;i++)
                {
                    Near(q.Values[i],0);Near(q.Stores[g.N+2*i],t/10d);
                    Near(q.Stores[i],0);Near(q.Stores[g.N+2*i+1],0);
                    Near(q.Transfers[i].Accepted,3*(t-reset)/10d);
                    Near(q.Transfers[g.N+2*i].Accepted,(t-reset)/10d);
                    Near(q.Transfers[g.N+2*i+1].Accepted,2*(t-reset)/10d);
                }
                Near(q.AirMass,0);Near(q.AirMass+q.Stores.ToArray().Sum(),g.N*t/10d);
                Near(b.Released,3*units);Near(b.Added,3*units);Near(b.Removed,3*units);Near(b.Lost,2*units);
                Near(b.AirError,0);Near(b.SystemError,0);
                if(t is 10 or 20)Console.WriteLine($"DENSE {lane} t={t} reset={reset} store={q.Stores[g.N]:R} air={q.AirMass:R} {q.Budget}");
            }
        }
        foreach(double dt in new[]{.1,.2,1d/30,1d/60,.25})
        foreach(string input in new[]{"add","index","ms"})
        foreach(double speed in new[]{0d,.5})
        {
            if(input=="ms"&&dt!=.1&&dt!=.2)continue;
            var grid=SectionGrid.Flat(2,2,1,1);
            var flow=new Movement(grid,[speed,-speed,0,0],[-speed,0,speed,0],dt);
            var q=new Inventory(new("pulse",grid,Scheme.T2,new Episode(1,Emit,0,.35,.55,10)),new double[4]);
            for(int t=1;t<=64;t++)
            {
                double start=q.Time,end=input switch{"ms"=>t*(int)(dt*1000)/1000d,"add"=>start+dt,_=>t*dt};
                double prior=q.AirMass;
                try{q.Advance(start,end,flow);}
                catch(ArgumentException ex)when(historical)
                {
                    Check(q.Time==start&&q.AirMass==prior,"clock rollback");
                    Console.WriteLine($"OLD {input} v={speed} step={t} dt={dt:R} start={start:R} end={end:R} actual={end-start:R} preAir={prior:R} referenceAir={10*(Math.Clamp(end,.35,.55)-.35):R} {ex.Message} before staging");
                    break;
                }
                Near(q.AirMass,10*(Math.Clamp(end,.35,.55)-.35));
                if(t==64)Console.WriteLine($"CLOCK {input} v={speed} dt={dt:R} end={end:R} mass={q.AirMass:R}");
            }
        }
    }
}
