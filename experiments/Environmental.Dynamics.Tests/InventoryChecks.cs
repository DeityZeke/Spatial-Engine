using static ExchangeKind;

static class InventoryChecks
{
    static double massError,fieldError,airError,systemError,roundoff;
    static void Need(bool ok,string name){if(!ok)throw new InvalidDataException(name);}
    static void Near(double a,double b,bool field=false)
    {
        double d=Abs(a-b);
        if(field)fieldError=Max(fieldError,d);else massError=Max(massError,d);
        if(!(d<=(field?1e-10:1e-9)+1e-11*Max(Abs(a),Abs(b))))
            throw new InvalidDataException($"expected {b:R}, observed {a:R}");
    }
    static void Audit(Inventory q)
    {
        var b=q.Budget;
        double air=q.Values.ToArray().Sum()*q.Plan.Grid.Dx*q.Plan.Grid.Dz;
        double system=air+q.Stores.ToArray().Sum();
        Near(air,q.AirMass);
        Near(air-b.InitialAir,b.Released-b.Removed);
        Near(system-b.InitialSystem,b.Added-b.Lost);
        airError=Max(airError,Abs(b.AirError));systemError=Max(systemError,Abs(b.SystemError));
        roundoff=Max(roundoff,b.Roundoff);
        foreach(double c in q.Values)Need(c>=0&&double.IsFinite(c),"concentration");
        foreach(double g in q.Stores)Need(g>=0&&double.IsFinite(g),"account");
    }
    static void Reject(Action action)
    {
        try{action();}
        catch(Exception e)when(e is ArgumentException or ArithmeticException){return;}
        throw new InvalidDataException("accepted invalid input");
    }
    static void Same(Inventory a,Inventory b)
    {
        Need(a.Time==b.Time&&a.Values.SequenceEqual(b.Values)&&a.Stores.SequenceEqual(b.Stores),"state");
    }
    static Movement Still(SectionGrid g,double dt)=>new(g,new double[g.N],new double[g.N],dt);
    static void Pulses()
    {
        var g=SectionGrid.Flat(2,2,2,1.5);
        var p=new InventoryPlan("smoke",g,Scheme.T2,new Episode(1,Emit,0,.35,.55,10));
        foreach(double[] times in new double[][]{[1],[.5,1],[.1,.25,.4,.5,.7,1],[.35,.55,1],[.19,.46,.91,1]})
        {
            var q=new Inventory(p,new double[4]);
            foreach(double t in times)
            {
                var held=q.Publish();
                double start=q.Time;
                var motion=Still(g,t-start);
                Reject(()=>q.Advance(start,t,Still(g,.01)));
                Reject(()=>q.Advance(start,t,Still(SectionGrid.Flat(2,2,2,1.5),t-start)));
                Reject(()=>q.Advance(start,t,null!));
                q.Advance(start,t,motion);Audit(q);
                Near(q.AirMass,10*(Clamp(t,.35,.55)-.35));
                Reject(()=>q.Advance(start,t,motion));
                var fresh=new Inventory(p,new double[4]);
                fresh.Load(held);fresh.Advance(start,t,motion);Same(q,fresh);
                q.Load(held);Need(q.Budget.Released==0&&q.Transfers[0]==default,"restore ledger");
                q.Advance(start,t,motion);Same(q,fresh);Audit(q);
                Near(held.Read(0,0)*3,10*(Clamp(start,.35,.55)-.35));
            }
            Near(q.AirMass,2);
        }
        // Multiple fast transitions consumed by one slow advance.
        var slow=new Inventory(new("tracer",g,Scheme.T0,
            new(4,Emit,1,.1,.2,10),new(5,Emit,1,.25,.3,20),new(6,Emit,1,.4,.6,5),
            new(7,Emit,1,.7,.7,50)),new double[4]);
        slow.Retire(5,0);slow.Retire(6,.5);
        var save=slow.Publish();slow.Advance(0,1,Still(g,1));Near(slow.AirMass,1.5);
        Reject(()=>slow.Retire(4,.15));Reject(()=>slow.Retire(8,1));
        slow.Load(save);slow.Advance(0,1,Still(g,1));Near(slow.AirMass,1.5);
        Reject(()=>slow.Advance(1,1,Still(g,1)));
        Reject(()=>slow.Advance(1,double.NaN,Still(g,1)));
        Reject(()=>slow.Load(new Inventory(p,new double[4]).Publish()));
        Need(slow.Time==1,"failed restore");Near(slow.AirMass,1.5);
        Console.WriteLine("PASS pulse 2 g, five schedules, pre/mid saves, delayed input, cancellation, retirement and slow consumption");
    }
    static void Competition()
    {
        var g=SectionGrid.Flat(2,2,1,1);
        var p=new InventoryPlan("dust",g,Scheme.T0,new(8,Collect,0,0,2,3,0,.25),
            new(2,Collect,0,0,2,2,9.25,10),new(4,Pickup,1,0,5,2,3));
        var q=new Inventory(p,[3,0,0,0]);
        var flow=Still(g,1);
        q.Advance(0,1,flow);Audit(q);
        Near(q.Values[0],2);Near(q.Budget.Removed,1);
        Near(q.Transfers[1].Unmet+q.Transfers[2].Unmet,4);
        var held=q.Publish();
        q.Advance(1,2,flow);q.Advance(2,3,flow);Audit(q);
        Near(q.Stores[0],0);Near(q.Values[1],3);Near(q.Stores[1],10);Near(q.Stores[2],.25);
        var fresh=new Inventory(p,new double[4]);
        fresh.Load(held);fresh.Advance(1,2,flow);fresh.Advance(2,3,flow);Same(q,fresh);
        q.Load(held);q.Advance(1,2,flow);q.Advance(2,3,flow);Same(q,fresh);Audit(q);
        Near(held.Stores[0],1);
        var sink=new Inventory(new("two",g,Scheme.T0,new(20,Lose,0,0,1,4),new(10,Collect,0,0,1,2,0,8)),[3,0,0,0]);
        sink.Advance(0,1,flow);Near(sink.Stores[0],2);Near(sink.Budget.Lost,1);Audit(sink);
        var bad=new Episode(1,Emit,0,0,2,1);
        Reject(()=>new InventoryPlan("bad",g,Scheme.T0,bad,bad));
        foreach(var e in new[]{bad with{Rate=-1},bad with{Rate=double.NaN},bad with{End=-2},bad with{Cell=4},
            bad with{Initial=1},bad with{Kind=Collect,Initial=1,Capacity=.5}})
            Reject(()=>new InventoryPlan("bad",g,Scheme.T2,e));
        Reject(()=>new Inventory(p,[-1,0,0,0]));
        Reject(()=>new Inventory(p,[0,0,double.PositiveInfinity,0]));
        var failed=new Inventory(new("overflow",g,Scheme.T0,new(1,Pickup,0,0,3,1,2),new(2,Emit,1,0,3,1e308)),new double[4]);
        Reject(()=>failed.Advance(0,2,Still(g,2)));
        Need(failed.Time==0&&failed.Stores[0]==2&&failed.Transfers[0]==default&&failed.AirMass==0,"partial debit");
        failed.Retire(2,0);failed.Advance(0,1,flow);Near(failed.AirMass,1);Audit(failed);
        Console.WriteLine("PASS 3 g donor, 5 g demand, 1 g captured, 2 g retained. Priority, exhaustion, failure after staged debit and retry");
    }

    // Two four-cell components. The fourth edge of each square closes the circuit.
    // The explicit donor reference never calls the transport or transfer kernels.
    static readonly (int a,int b)[] faces=[(0,2),(2,3),(3,1),(1,0),(4,6),(6,7),(7,5),(5,4)];
    static void RandomCase(int seed)
    {
        var rng=new Random(seed);
        var g=new SectionGrid(4,2,2,1,[7,3,5,1,7,3,5,1]);
        double[] initial=Enumerable.Range(0,8).Select(i=>i==0?2d:i>3?1d:0d).ToArray();
        var control=new Scalar(g,initial,Scheme.T2);
        var tracer=new Inventory(new("arbitrary",g,Scheme.T2),initial);
        var plain=new Inventory(new("plain",g,Scheme.T0),initial);
        var bare=new Scalar(g,initial,Scheme.T0);
        double release=rng.NextDouble()*5,draw=rng.NextDouble()*3,loss=rng.NextDouble();
        double left=rng.NextDouble()*10,capacity=rng.NextDouble()*4;
        var q=new Inventory(new("random",g,Scheme.T0,new(9,Lose,0,0,80,loss),
            new(1,Pickup,0,.125,40,release,left),new(3,Collect,0,.25,60,draw,0,capacity)),initial);
        double[] grams=initial.Select(v=>2*v).ToArray();
        double captured=0,escaped=0,available=left,t=0;
        for(int step=0;step<100;step++)
        {
            try
            {
                double dt=rng.Next(1,5)*.25;
                double f=step==0?.25:step==1?0:(rng.NextDouble()-.5)*1.4;
                double a=f*2/dt,b=f/dt;
                var m=new Movement(g,[a,-a,0,0,a,-a,0,0],[-b,0,b,0,-b,0,b,0],dt);
                double end=t+dt;
                double Exposure(double begin,double stop)=>Clamp(end,begin,stop)-Clamp(t,begin,stop);
                double pickup=Min(release*Exposure(.125,40),available);
                grams[0]+=pickup;available-=pickup;
                double kept=Min(grams[0],Min(draw*Exposure(.25,60),capacity-captured));
                grams[0]-=kept;captured+=kept;
                double lost=Min(grams[0],loss*Exposure(0,80));
                grams[0]-=lost;escaped+=lost;
                double[] old=[..grams];
                foreach(var (i,j) in faces)
                {
                    double moved=f*(f<0?old[j]:old[i]);
                    grams[i]-=moved;grams[j]+=moved;
                }
                q.Advance(t,end,m);Audit(q);
                for(int i=0;i<8;i++)Near(q.Values[i],grams[i]/2,true);
                Near(q.Stores[0],available);Near(q.Stores[1],captured);
                Near(q.Values[..4].ToArray().Sum()*2+available+captured,4+left-escaped);
                Near(q.Values[4..].ToArray().Sum()*2,8);
                control.Advance(m);bare.Advance(m);tracer.Advance(t,end,m);plain.Advance(t,end,m);
                Need(control.Values.SequenceEqual(tracer.Values)&&bare.Values.SequenceEqual(plain.Values),"bare parity");
                if(step==0)Near(plain.Values[0]*2,3);
                Audit(tracer);Audit(plain);
                Near(tracer.Values[..4].ToArray().Sum()*2,4);
                foreach(double c in tracer.Values)Need(c<=2+1e-10,"T2 upper bound");
                foreach(double c in tracer.Values[4..])Near(c,1,true);
                t=end;
            }
            catch(Exception ex){throw new InvalidDataException($"seed={seed} first step={step} time={t}",ex);}
        }
    }
    static void MotionHistory()
    {
        // One closed square next to two solid cells. The application records motion
        // boundaries and submits each segment to the unseen owner when it catches up.
        var grid=new SectionGrid(3,2,1,1,[7,3,5,1,0,0]);
        var plan=new InventoryPlan("pollen",grid,Scheme.T0,new(1,Emit,0,.1,.3,10),
            new(2,Pickup,1,.4,.6,5,2),new(3,Collect,2,.6,1,2,0,1));
        Reject(()=>new InventoryPlan("solid",grid,Scheme.T0,new Episode(0,Emit,4,0,1,1)));
        Reject(()=>new Inventory(plan,[0,0,0,0,1,0]));
        Inventory live=new(plan,new double[6]),slow=new(plan,new double[6]);
        Movement Segment(double s)=>new(grid,[s,-s,0,0,0,0],[-s,0,s,0,0,0],.25);
        var motions=new[]{Segment(.75),Segment(.5),Segment(-.25),Segment(-.75)};
        var history=new List<Inventory.Snapshot>();
        for(int i=0;i<4;i++)
        {
            history.Add(live.Publish());
            live.Advance(i*.25,(i+1)*.25,motions[i]);
            Audit(live);
        }
        Reject(()=>slow.Advance(0,1,motions[0]));
        for(int i=0;i<4;i++)slow.Advance(i*.25,(i+1)*.25,motions[i]);
        Same(live,slow);
        var resumed=new Inventory(plan,new double[6]);
        foreach(var checkpoint in history)
        {
            live.Load(checkpoint);resumed.Load(checkpoint);
            for(int i=(int)(checkpoint.Time*4);i<4;i++)
            {
                live.Advance(i*.25,(i+1)*.25,motions[i]);
                resumed.Advance(i*.25,(i+1)*.25,motions[i]);
                Audit(live);Audit(resumed);
            }
            Same(live,slow);Same(resumed,slow);
        }
        Near(history[0].AirMass,0);Near(history[1].AirMass,1.5);Near(history[2].Stores[1],1.5);
        Reject(()=>history[2].Read(2,0));
        Near(slow.Budget.Added,2);Near(slow.Stores[1],1);
        Console.WriteLine("PASS unseen pollen, four motion intervals, four retained checkpoints and every continuation");
    }
    public static void Run()
    {
        Pulses();Competition();MotionHistory();
        // Longer stencils than the tiny oracle squares. Exercise a nonzero T2 correction.
        var g=SectionGrid.Flat(10,2,1,1);
        double[] u=new double[20],w=new double[20],initial=new double[20];
        for(int i=0;i<18;i+=2){u[i]=.6;u[i+1]=-.6;}
        w[0]=-.6;w[18]=.6;initial[4]=initial[6]=1;
        var flow=new Movement(g,u,w,1);
        var limited=new Inventory(new("dye",g,Scheme.T2),initial);
        var reference=new Scalar(g,initial,Scheme.T2);
        var donor=new Scalar(g,initial,Scheme.T0);
        for(int t=0;t<24;t++)
        {
            limited.Advance(t,t+1,flow);reference.Advance(flow);donor.Advance(flow);
            Need(reference.Values.SequenceEqual(limited.Values),"T2 parity");
            foreach(double c in limited.Values)Need(c<=1+1e-10,"pulse overshoot");
            Audit(limited);
        }
        Need(!donor.Values.SequenceEqual(limited.Values),"inactive correction");
        var tiny=new Inventory(new("ulp",g,Scheme.T0,new Episode(1,Pickup,4,0,1,1e-20,1e-20)),initial);
        tiny.Advance(0,1,Still(g,1));
        Need(tiny.Stores[0]==1e-20&&tiny.Transfers[0].Accepted==0,"sub-ulp pickup");
        for(int i=0;i<100;i++)RandomCase(i);
        Console.WriteLine($"PASS 100 seeds x 100 steps. Worst mass {massError:R} g, concentration {fieldError:R} g/m³, air {airError:R} g, system {systemError:R} g, max interval roundoff {roundoff:R} g");
    }
}
