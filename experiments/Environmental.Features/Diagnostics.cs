using static System.Diagnostics.Stopwatch;
using static System.Math;
using System.Numerics;
namespace Rooms;

static partial class Study
{
    static void Knots()
    {
        using var w=Csv("knots","time,reads,tempMAE,smokeMAE,windMAE");
        var s=new Scene("original");
        var m=new Trial(Kind.Feature,s);
        var points=Points();
        View? first=null;
        Reading old=default;
        for(int i=0;i<500;i++)
        {
            m.Advance(s.At(i));
            if(i<400 || i%10!=9)continue;
            var v=Publish(m,Access.Feature);
            var table=Publish(m,Access.Baked);
            var direct=Publish(m,Access.Virtual);
            if(first==null){first=v;old=v.Read(points[0]);}
            if(first.Read(points[0])!=old) throw new InvalidDataException("Stale snapshot changed");
            double t=0,c=0,u=0;
            foreach(var p in points)
            {
                var a=v.Read(p);var b=table.Read(p);
                if(b!=direct.Read(p)) throw new InvalidDataException("Knot disagreement");
                t+=Abs(a.T-b.T);c+=Abs(a.C-b.C);u+=Vector3.Distance(a.V,b.V);
            }
            w.WriteLine($"{(i+1)/10},{points.Length},{t/points.Length},{c/points.Length},{u/points.Length}");
        }
    }

    static void Cadence()
    {
        using var w=Csv("cadence","scene,mode,dt,seconds,steps,iterations,us,perSecond,div,weight,arrival,lower,reversal,peakMeanError,peakMassError,editDelay,exchange,smoke,flag");
        foreach(string name in new[]{"original","reversal","impulse","fine"})
        foreach(string mode in name=="fine"?new[]{"Warm","Feature"}:new[]{"Tuned","Feature"})
        {
            var reference=new List<(Region a,Region b)>();
            foreach(double dt in new[]{.05,.1,.2})
            {
                var s=new Scene(name,dt);
                var m=new Trial(mode=="Feature"?Kind.Feature:Kind.Tuned,s);
                bool fine=name=="fine";
                var grid=new Case("grid8",8,240,.05);
                int n=fine?(int)(12/dt):s.Steps;
                long ticks=0;
                double arrival=0,lower=0,rev=0,te=0,me=0,lag=0;
                int sign=0,done=0;
                string flag="ok";
                Exchange sum=default;
                for(int i=0;i<n;i++)
                {
                    int tick=(int)Round(i*dt/.05);
                    var f=fine?grid.Input(tick):s.At(i);
                    if(f.Width(0)!=m.Width)
                    {
                        double last=i*dt;
                        while(last>.0499 && (fine?grid.Input((int)Round(last/.05)-1):new Scene(name,.05).At((int)Round(last/.05)-1)).Doors==f.Doors)last-=.05;
                        lag=Max(lag,i*dt-last);
                    }
                    long t=GetTimestamp();
                    try {m.Advance(f);}
                    catch(InvalidDataException e){flag=e.Message.Replace(',',' ');break;}
                    ticks+=GetTimestamp()-t;
                    done++;
                    sum.Accumulate(m.Flux);
                    if(Abs(m.Flux.High)>.001*dt)
                    {
                        if(sign*Sign(m.Flux.High)<0&&rev==0)rev=done*dt;
                        sign=Sign(m.Flux.High);
                    }
                    Region a=fine&&mode=="Warm"?Fine(m.Grid!.a,0):m.Region(0);
                    Region b=fine&&mode=="Warm"?Fine(m.Grid!.a,1):m.Region(1);
                    if(b.Mass>=.1&&arrival==0)arrival=done*dt;
                    if(b.Low>=.1&&lower==0)lower=done*dt;
                    if(dt==.05)reference.Add((a,b));
                    var expected=reference[(int)Round(done*dt/.05)-1];
                    te=Max(te,Max(Abs(expected.a.Mean-a.Mean),Abs(expected.a.Contrast-a.Contrast)));
                    me=Max(me,Max(Abs(expected.b.Mass-b.Mass),Abs(expected.b.Low-b.Low)));
                }
                w.WriteLine($"{name},{mode},{dt},{done*dt},{done},{m.Iterations},{Us(ticks)},{Us(ticks)/Max(1,done*dt)},{m.Div},{m.Small?.PeakWeight??0},{arrival},{lower},{rev},{te},{me},{lag},{sum.Forward},{sum.Mass},{flag}");
            }
        }
        static Region Fine(Block a,int side)
        {
            double sum=0,contrast=0,mass=0,low=0;
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            for(int x=0;x<24;x++)
            {
                int i=a.At(24*side+x,y,z);
                sum+=a.T[i];contrast+=y<10?-a.T[i]:a.T[i];mass+=a.M[i];if(y<10)low+=a.M[i];
            }
            return new(sum/7680,contrast/3840,mass,low,0,0);
        }
    }

    static void World()
    {
        using var w=Csv("world","extent,inactive,active,registryB,simUs,pubUs,lookupUs,observationUs,simB,advances,publications,reads,iterations,check,hash");
        var points=Points();
        foreach(var (exponent,idle,count) in new[]{(6,0,1),(20,0,1),(20,128,1),(20,4096,1),(20,4096,5)})
        {
            var s=new Scene("original");
            long b=GC.GetAllocatedBytesForCurrentThread();
            var site=new Association(exponent,idle);
            long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
            var trials=Enumerable.Range(0,count).Select(i=>new Trial(i==0?Kind.Tuned:Kind.Feature,s)).ToArray();
            long sim=0,pub=0,find=0,reads=0;double check=0;
            for(int i=0;i<500;i++)
            {
                var f=s.At(i);
                long t=GetTimestamp();
                foreach(var m in trials) m.Advance(f);
                sim+=GetTimestamp()-t;
                if(i%10!=9) continue;
                t=GetTimestamp();
                foreach(var m in trials)
                {
                    var v=new View(m);
                    if(m==trials[0])site.Current=v;
                    GC.KeepAlive(v);
                }
                pub+=GetTimestamp()-t;
                t=GetTimestamp();
                var prepared=site.Find(points[0]);
                find+=GetTimestamp()-t;
                t=GetTimestamp();
                check+=Consume(prepared,points,512,0,[]);
                reads+=GetTimestamp()-t;
            }
            w.WriteLine($"{1<<exponent},{idle},{count},{bytes},{Us(sim)},{Us(pub)},{Us(find)},{Us(reads)},{trials.Sum(m=>m.Payload)},{count*500},{count*50},25600,{trials[0].Iterations},{check:R},{trials[0].Grid!.Hash():X16}");
        }
    }

    static void Condense()
    {
        using var w=Csv("transition","time,rounds,compressUs,expandUs,energyDelta,massDelta,peakKError,peakSmokeError,contrastError,lowerError,settleSeconds");
        using var sparse=Csv("sparse","time,nativeB,derivedB,buildUs,temperatureMAE,smokeMAE,velocityMAE");
        var points=Points();
        var s=new Scene("original");
        var trial=new Trial(Kind.Tuned,s);
        var control=new Trial(Kind.Tuned,s);
        var g=trial.Grid!.a;var r=control.Grid!.a;
        double[] bins=new double[16];
        double settling=0;
        int stable=0;
        for(int i=0;i<1200;i++)
        {
            trial.Advance(s.At(i));control.Advance(s.At(i));
            if(i==499 || i==849 || i==1199)
            {
                var v=new View(control);
                long t=GetTimestamp();
                var reduced=new View(v,2);
                double us=Us(GetTimestamp()-t),dt=0,dc=0,dv=0;
                foreach(var p in points)
                {
                    var a=v.Read(p);var b=reduced.Read(p);
                    dt+=Abs(a.T-b.T);dc+=Abs(a.C-b.C);dv+=Vector3.Distance(a.V,b.V);
                }
                sparse.WriteLine($"{(i+1)*.1},{v.Bytes},{reduced.Bytes},{us},{dt/points.Length},{dc/points.Length},{dv/points.Length}");
            }
            if(i==499)
            {
                double heat=g.T.Sum(),mass=g.M.Sum();
                long compression=0,expansion=0;
                for(int pass=1;pass<=16;pass++)
                {
                    // Four bands per room aligned to cell rows (2,3,3,2).
                    long t=GetTimestamp();
                    Array.Clear(bins);
                    for(int z=0;z<8;z++)
                    for(int y=0;y<10;y++)
                    for(int x=0;x<24;x++)
                    {
                        int k=g.At(x,y,z),j=Index(x,y);
                        bins[j]+=g.T[k];bins[j+8]+=g.M[k];
                    }
                    compression+=GetTimestamp()-t;
                    t=GetTimestamp();
                    for(int z=0;z<8;z++)
                    for(int y=0;y<10;y++)
                    for(int x=0;x<24;x++)
                    {
                        int k=g.At(x,y,z),j=Index(x,y);
                        double cells=j%4 is 0 or 3?192:288;
                        g.T[k]=bins[j]/cells;g.M[k]=bins[j+8]/cells;
                    }
                    expansion+=GetTimestamp()-t;
                    double e=(g.T.Sum()-heat)*1206/64,m=g.M.Sum()-mass;
                    if(Abs(e)>1e-6 || Abs(m)>1e-10) throw new InvalidDataException("Transition drift");
                    if(pass is 1 or 16) Write(pass,e,m,Us(compression)/pass,Us(expansion)/pass);
                }
            }
            else if(i>499)
            {
                bool ok=g.Cells.All(j=>Abs(g.T[j]-r.T[j])<.5 && Abs(g.M[j]-r.M[j])*64<.1);
                stable=ok?stable+1:0;
                if(settling==0 && stable==10)settling=(i-499)*.1;
                if((i+1)%10==0)Write(16,(g.T.Sum()-r.T.Sum())*1206/64,g.M.Sum()-r.M.Sum(),0,0);
            }
            void Write(int rounds,double heat,double mass,double compress,double expand)
            {
                double peak=g.Cells.Max(j=>Abs(g.T[j]-r.T[j])),smoke=g.Cells.Max(j=>64*Abs(g.M[j]-r.M[j]));
                w.WriteLine($"{(i+1)*.1},{rounds},{compress},{expand},{heat},{mass},{peak},{smoke},{trial.Region(0).Contrast-control.Region(0).Contrast},{trial.Region(1).Low-control.Region(1).Low},{settling}");
            }
        }
        static int Index(int x,int y)=>(x<12?0:4)+(y<2?0:y<5?1:y<8?2:3);
    }
}
