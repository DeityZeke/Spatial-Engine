using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

static partial class Transit
{
    static void Bridge()
    {
        using var w=Csv("bridge","time,action,state,flow,a,b,pipe,markA,markB,markPipe,withdrawn,drainedMark,lost,lostMark,outMark,residual,carrierError,runs,profile");
        double a=500,b=500,ma=500,mb=0,removed=0,sample=0,lost=0,leak=0;
        Column pipe=new(20);
        int t=0;
        void Event(string action,string state="open",int request=2,int elapsed=1)
        {
            t+=elapsed;
            int q=state=="open"?request:0;
            double output=0;
            if(q!=0)
            {
                bool right=q>0;
                double c=right?ma/a:mb/b;
                output=pipe.Move(q,c);
                ma+=right?-q*c:output;mb+=right?output:q*c;
                a-=q;b+=q;
            }
            switch(action)
            {
                case "sample":sample+=pipe.Remove(3);removed+=3;break;
                case "leak":leak+=pipe.Remove(1,false);lost++;break;
                case "prime":
                    double v=20-pipe.Volume;
                    pipe.Add(v,ma/a);ma-=v*ma/a;a-=v;break;
            }
            pipe.Audit();
            Require(a>=ma&&ma>=0&&a<=600&&b>=mb&&mb>=0&&b<=600,"reservoir bounds");
            double mark=ma+mb+pipe.Marker+sample+leak,carrier=a+b+pipe.Volume+removed+lost;
            Close(mark,500,"bridge origin");Close(carrier,1020,"bridge volume");
            string profile=string.Join('|',Enumerable.Range(0,20).Select(i=>i>=pipe.Volume?"-":pipe.At(i+.5).ToString("G9")));
            w.WriteLine($"{t},{action},{state},{q},{a},{b},{pipe.Volume},{ma},{mb},{pipe.Marker},{removed},{sample},{lost},{leak},{output},{mark-500},{carrier-1020},{pipe.Count},{profile}");
        }
        Event("equilibrium","open",0,0);
        for(int i=0;i<5;i++)Event("inject");
        Event("close","rightClosed");Event("stop","bothClosed");Event("sleep","bothClosed",2,3600);
        Close(pipe.Marker,10,"progress");Close(pipe.At(9),1,"upstream");Close(pipe.At(10),0,"front");
        for(int i=0;i<5;i++)Event(i==0?"reopen":"advance");
        Close(mb,0,"premature");Event("arrival");Close(mb,2,"arrival");
        Event("advance");Event("reverse","open",-2);Event("reverse","open",-2);
        Event("disconnect","isolated");Event("sample","isolated");Event("reconnect","unprimed");
        Event("prime","sealed");Event("resume");Event("leak","isolated");Event("prime","sealed");Event("resume");

        using var c=Csv("contention","order,destination,request,space,committed,remaining");
        double[] free=[80,80,20],first=new double[3];
        foreach(bool backwards in new[]{false,true})
        {
            double budget=100;
            var requests=free.Select(v=>Min(v,80)).ToArray();
            double scale=Min(1,budget/requests.Sum());
            foreach(int i in backwards?new[]{2,1,0}:new[]{0,1,2})
            {
                double x=requests[i]*scale;
                budget-=x;Require(x<=free[i]&&budget>=-1e-10,"claim");
                if(backwards)Close(x,first[i],"order");else first[i]=x;
                c.WriteLine($"{backwards},{i},80,{free[i]},{x},{budget}");
            }
            Close(budget,0,"unspent");
        }
    }

    static void Journey()
    {
        using var w=Csv("journey","case,time,q,escaped,stored,runs,bytes,left,right");
        foreach(string mode in new[]{"steady","stop","reverse"})
        {
            Column p=new(1000);
            double escaped=0;
            int time=0;
            for(int i=0;i<=100;i++)
            {
                if(i==40&&mode=="stop")
                {
                    var idle=new Column(1000);
                    for(int j=0;j<40;j++)idle.Move(10,j==0?1:0);
                    for(int j=0;j<3600;j++)Close(idle.Move(0,0),0,"idle control");
                    Require(idle.Count==p.Count&&p.Count==3,"stop");
                    for(int j=0;j<p.Count;j++)Require(idle[j]==p[j],"skipped progress");
                    time+=3600;
                    w.WriteLine($"{mode},{time},0,0,{p.Marker},{p.Count},{p.Bytes},{p[0].Litres},{p.Volume-p[2].Litres}");
                }
                int q=mode=="reverse"&&i>=40?-10:10;
                escaped+=p.Move(q,i==0?1:0);
                time++;p.Audit();Close(p.Marker+escaped,10,"long column");
                int end=mode=="reverse"?79:100;
                Close(escaped,i<end?0:10,"exit");
                double x=0,left=-1,right=-1;
                for(int j=0;j<p.Count;j++)
                {
                    if(p[j].Fraction>0){left=x;right=x+p[j].Litres;}
                    x+=p[j].Litres;
                }
                if(i==40&&mode!="reverse")Close(left,400,"progress after stop");
                w.WriteLine($"{mode},{time},{q},{escaped},{p.Marker},{p.Count},{p.Bytes},{left},{right}");
                if(i==end)break;
            }
        }
    }

    static void History()
    {
        // Several arrivals within one step, then displacement beyond capacity.
        var fractional=new Column(1);
        for(int i=0;i<9;i++)fractional.Move(.1,i%2==0?1:0);
        Close(fractional.Move(1.25,.25),.5+.25*.25,"fractional flush");
        fractional.Audit();
        Require(fractional.Count==1,"fragment after full flush");
        // Same delivered quantity when advancing analytically over ten ticks.
        var batch=new Column(4);
        var ticksControl=new Column(4);
        batch.Move(1,1);ticksControl.Move(1,1);
        double delivered=batch.Move(5,0);
        for(int i=0;i<10;i++)delivered-=ticksControl.Move(.5,0);
        Close(delivered,0,"elapsed displacement");
        Close(batch.Marker,ticksControl.Marker,"elapsed inventory");
        using var w=Csv("history","signal,capacity,steps,changes,runs,high,merges,bytes,live,marker,us,alloc");
        foreach(int v in new[]{64,256})
        foreach(string signal in new[]{"constant","pulse","several","alternating","ramp","reverse"})
        {
            Column p=new(v);
            double expected=0,last=0;
            int peak=0,changes=0;
            long ticks=0,alloc=0;
            for(int i=0;i<4096;i++)
            {
                double f=signal switch{
                    "constant"=>0,"pulse"=>i==1?1:0,"several"=>i%16==1?1:0,
                    "alternating"=>i%2,_=>(i%1024)/1024d};
                int d=signal=="reverse"&&(i/7)%2==1?-1:1;
                if(f!=last)changes++;last=f;
                long b=Bytes(),start=GetTimestamp();
                double y=p.Move(d,f);
                ticks+=GetTimestamp()-start;alloc+=Bytes()-b;
                expected+=f-y;Close(p.Marker,expected,"history");peak=Max(peak,p.Count);
                if(i+1 is 16 or 128 or 4096)
                {
                    p.Audit();
                    w.WriteLine($"{signal},{v},{i+1},{changes},{p.Count},{peak},{p.Merges},{p.Bytes},{p.Count*16},{p.Marker},{Us(ticks)},{alloc}");
                }
            }
        }
        Column full=new(Column.Limit+2);
        for(int i=1;i<Column.Limit;i++)full.Move(1,i%2);
        double before=full.Marker;
        try{full.Move(1,0);throw new InvalidDataException("unbounded");}
        catch(InvalidOperationException e) when(e.Message=="composition bound"){}
        full.Audit();Close(full.Marker,before,"overflow");
        Require(full.Count==Column.Limit,"lost records");
    }

    // Each outlet supplies the same interval's inlet at the next face.
    // dv is smaller than every donor. A new arrival cannot be spent again.
    static void Chain()
    {
        using var w=Csv("chain","model,room,first,t01,t10,t50,t90,travel,sd,peak,exposure,recovered,remaining,frontError,residual,bytesPerRoom,usPerRoomStep");
        const double dt=.1,dv=.125;
        foreach(int n in new[]{-1,0,1,4,8})
        {
            double[] input=new double[1200];
            Array.Fill(input,dv,0,8);
            for(int r=1;r<=8;r++)
            {
                Exact exact=new(4);Column plug=new(4);Tanks tanks=new(Max(1,n),4);
                double sum=0,entered=0,error=0,mass=0,m1=0,m2=0,peak=0;
                long ticks=0;
                double[] cumulative=new double[input.Length];
                for(int i=0;i<input.Length;i++)
                {
                    entered+=input[i];
                    double c=input[i]/dv,old=mass;
                    long a=GetTimestamp();
                    double y=n switch{-1=>exact.Move(dv,c),0=>plug.Move(dv,c),_=>tanks.Move(dv,c)};
                    ticks+=GetTimestamp()-a;
                    Require(y<=old+1e-10&&y>=0&&y<=dv,"newly arrived donor");
                    mass=n switch{-1=>exact.Mass,0=>plug.Marker,_=>tanks.Mass.Sum()};
                    sum+=y;Close(entered,mass+sum,"serial ledger");
                    error=Max(error,Abs(entered-mass-sum));
                    input[i]=y;cumulative[i]=sum;
                    double t=(i+.5)*dt;
                    m1+=y*t;m2+=y*t*t;peak=Max(peak,y/dv);
                }
                double front=dt*Array.FindIndex(input,x=>x>1e-10),mean=m1/sum;
                double T(double f)=>dt*(1+Array.FindIndex(cumulative,x=>x>=f));
                if(n<=0){Close(front,3.2*r,"serial front");Close(sum,1,"serial recovery");}
                Close(mean-.4,3.2*r,"mean delay",1e-5);
                w.WriteLine($"{Label(n)},{r},{front},{T(.01)},{T(.1)},{T(.5)},{T(.9)},{mean-.4},{Sqrt(Max(0,m2/sum-mean*mean))},{peak},{sum*dt/dv},{sum},{mass},{front-3.2*r},{error},{(n<0?1280:n==0?plug.Bytes:n*8)},{Us(ticks)/input.Length}");
            }
        }
    }
}
