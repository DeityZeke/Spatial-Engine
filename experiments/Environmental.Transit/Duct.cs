using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

// Physical order from left to right. Reverse flow consumes the opposite end.
// Never merge merely similar concentrations. Exhaustion fails before mutation.
sealed class Column
{
    public readonly record struct Run(double Litres,double Fraction);
    Run[] ring=new Run[4];
    int head;
    public const int Limit=8192;
    public int Count {get;private set;}
    public long Bytes=>ring.Length*16L;
    public long Merges;
    public readonly double Capacity;
    public double Volume {get;private set;}
    public double Marker {get;private set;}
    public Column(double capacity,double initial=0)
    {
        Capacity=capacity;
        Add(capacity,initial);
    }
    int Slot(int i)=>(head+i)&(ring.Length-1);
    public Run this[int i]=>i>=0&&i<Count?ring[Slot(i)]:throw new IndexOutOfRangeException();
    void Space()
    {
        if(Count<ring.Length)return;
        if(Count==Limit)throw new InvalidOperationException("composition bound");
        var next=new Run[Count*2];
        for(int i=0;i<Count;i++)next[i]=this[i];
        ring=next;head=0;
    }
    public void Add(double volume,double c,bool left=true)
    {
        if(!(c>=0&&c<=1&&volume>=0&&volume+Volume<=Capacity+1e-9))throw new ArgumentException("fill");
        if(volume==0)return;
        int i=left?0:Count-1;
        if(Count>0&&this[i].Fraction==c)
        {
            ring[Slot(i)]=new(this[i].Litres+volume,c);Merges++;
        }
        else
        {
            Space();
            if(left)head=Slot(-1);
            ring[Slot(left?0:Count)]=new(volume,c);
            Count++;
        }
        Volume+=volume;Marker+=volume*c;
    }
    public double Remove(double volume,bool right=true)
    {
        if(!(volume>=0&&volume<=Volume))throw new ArgumentException("withdrawal");
        // A full drain owns every remaining run. Subtracting decimal run
        // lengths one by one can otherwise leave a sub-ulp request or sliver.
        if(volume==Volume)
        {
            double all=Marker;
            head=Count=0;
            Marker=Volume=0;
            return all;
        }
        double left=volume,total=0;
        while(left>0)
        {
            int i=right?Count-1:0;
            var r=this[i];
            double n=Min(left,r.Litres);
            total+=r.Fraction*n;
            if(n==r.Litres){if(!right)head=Slot(1);Count--;}
            else ring[Slot(i)]=new(r.Litres-n,r.Fraction);
            left-=n;
        }
        Marker-=total;Volume-=volume;
        return total;
    }
    public double Move(double signedVolume,double c)
    {
        if(!double.IsFinite(signedVolume)||!(c>=0&&c<=1)||Abs(Volume-Capacity)>1e-8)
            throw new ArgumentException("invalid full-column displacement");
        if(signedVolume==0)return 0;
        bool right=signedVolume>0;
        double shift=Abs(signedVolume),n=Min(shift,Volume);
        if(Count==Limit&&this[right?0:Count-1].Fraction!=c&&n<this[right?Count-1:0].Litres)
            throw new InvalidOperationException("composition bound");
        double output=Remove(n,right);
        Add(n,c,right);
        return output+(shift-n)*c;
    }
    public double At(double x)
    {
        if(!(x>=0&&x<Volume))throw new ArgumentOutOfRangeException(nameof(x));
        for(int i=0;i<Count;i++){var r=this[i];if(x<r.Litres)return r.Fraction;x-=r.Litres;}
        throw new InvalidOperationException("uncovered");
    }
    public void Audit()
    {
        double total=0,smoke=0;
        for(int i=0;i<Count;i++)
        {
            var r=this[i];Transit.Require(r.Litres>0&&r.Fraction>=0&&r.Fraction<=1,"invalid run");
            total+=r.Litres;smoke+=r.Litres*r.Fraction;
        }
        Transit.Close(total,Volume,"carrier");Transit.Close(smoke,Marker,"marker");
    }
}

// Single tank or equal serial tanks. Each microstep reads only old donors.
// In-place reverse traversal keeps new arrivals out of the donor set.
sealed class Tanks(int count,double volume)
{
    public readonly double[] Mass=new double[count];
    public readonly double Size=volume/count;
    public double Move(double signedVolume,double c)
    {
        if(signedVolume==0)return 0;
        double shift=Abs(signedVolume);
        int stages=Max(1,(int)Ceiling(2*shift/Size-1e-12));
        double dv=shift/stages,w=dv/Size,outlet=0;
        int d=signedVolume>0?1:-1;
        for(int j=0;j<stages;j++)
        {
            int end=d>0?Mass.Length-1:0;
            outlet+=w*Mass[end];
            for(int i=end;i>=0&&i<Mass.Length;i-=d)
            {
                int prior=i-d;
                double input=prior<0||prior>=Mass.Length?dv*c:w*Mass[prior];
                Mass[i]+=input-w*Mass[i];
            }
        }
        return outlet;
    }
}

static partial class Transit
{
    static readonly int[] variants=[-1,0,1,2,4,8,16];
    static string Label(int n)=>n switch{-1=>"Exact",0=>"Plug",1=>"Mixed",_=>"Series"+n};
    static (double q,double c) Flow(string trace,double time)
    {
        double q=trace switch {
            "pause" when time>=1.5&&time<5.5=>0,
            "reverse" when time>=2=>-1,
            "variable" when time>=1=>2,
            _=>1
        };
        return(q,trace=="step"||time<1?1:0);
    }

    // Independent characteristic oracle for the prescribed signals. All
    // inputs and shifts are integral multiples of 0.025 L in this fixture.
    sealed class Exact(double v)
    {
        readonly Queue<double> cells=new(Enumerable.Repeat(0d,(int)Round(v*40)));
        bool reverse;
        public double Move(double dv,double c)
        {
            if(dv==0)return 0;
            if((dv<0)!=reverse)
            {
                var a=cells.Reverse().ToArray();cells.Clear();
                foreach(double x in a)cells.Enqueue(x);
                reverse=!reverse;
            }
            double n=Abs(dv)*40;
            Close(n,Round(n),"oracle quantum");
            double total=0;
            for(int i=0;i<(int)Round(n);i++){total+=cells.Dequeue();cells.Enqueue(c);}
            return total/40;
        }
        public double Mass=>cells.Sum()/40;
    }
    static void Duct()
    {
        using var w=Csv("duct","event,model,volume,dt,arrival,p10,p50,p90,mean,sd,peak,exposure,supplied,recovered,remaining,residual,bytes,peakRuns,usPerSecond,receiverError");
        using var series=Csv("pulse","event,model,time,q,inlet,outlet,stored,cumulative,residual,runs,left,centre,right");
        foreach(string name in new[]{"pulse","step","variable","pause","reverse"})
        foreach(double volume in name=="pulse"?new[]{.05,.1,.4,4}:new[]{4d})
        foreach(double dt in volume==4?new[]{.025,.05,.1,.2}:new[]{.1})
        foreach(int n in variants)
        {
            if(dt!=.1&&n is 2 or 4 or 16)continue;
            var plug=new Column(volume);var tanks=new Tanks(Max(1,n),volume);var oracle=new Exact(volume);
            int steps=(int)Round(40/dt);
            double[] outflow=new double[steps];
            double injected=0,escaped=0,peak=0,exposure=0,mass=0,error=0,m1=0,m2=0,received=0,pending=0;
            int peakRuns=1;long ticks=0;
            for(int i=0;i<steps;i++)
            {
                double t=Round(i*dt,6);
                var (q,c)=Flow(name,t);
                // Split at a physical event instead of smearing a stop across a long tick.
                double point=name=="pause"?(t<1.5?1.5:5.5):double.PositiveInfinity;
                double elapsed=0,displaced=0,outlet=0;
                while(elapsed<dt-1e-10)
                {
                    (q,c)=Flow(name,Round(t+elapsed,6));
                    double duration=dt-elapsed;
                    if(point>t+elapsed+1e-10)duration=Min(duration,point-t-elapsed);
                    double v=q*duration;
                    long start=GetTimestamp();
                    double m=n switch {-1=>oracle.Move(v,c),0=>plug.Move(v,c),_=>tanks.Move(v,c)};
                    ticks+=GetTimestamp()-start;
                    injected+=Abs(v)*c;escaped+=m;outlet+=m;displaced+=Abs(v);elapsed+=duration;
                    mass=n switch {-1=>oracle.Mass,0=>plug.Marker,_=>tanks.Mass.Sum()};
                    if(n==0)plug.Audit();
                    if(n>0)Require(tanks.Mass.All(a=>a>=-1e-10&&a<=tanks.Size+1e-10),"tanks");
                    Close(mass+escaped,injected,"pulse");
                    error=Max(error,Abs(mass+escaped-injected));
                }
                peakRuns=Max(peakRuns,plug.Count);
                pending+=outlet;
                if((i+1)%4==0||i==steps-1){received+=pending;pending=0;}
                Close(received+pending,escaped,"consumer cadence");
                double value=displaced==0?0:outlet/displaced;
                peak=Max(peak,value);exposure+=value*dt;outflow[i]=outlet;
                m1+=outlet*(t+.5*dt);m2+=outlet*Pow(t+.5*dt,2);
                if(volume==4&&dt==.1)
                {
                    double At(double x)=>n<0?-1:n==0?plug.At(x*volume):tanks.Mass[(int)(x*n)]/tanks.Size;
                    series.WriteLine($"{name},{Label(n)},{t+dt:F2},{q},{c},{value},{mass},{escaped},{injected-escaped-mass},{(n==0?plug.Count:0)},{At(.01)},{At(.51)},{At(.99)}");
                }
            }
            var cumulative=outflow.ToArray();
            for(int i=1;i<steps;i++)cumulative[i]+=cumulative[i-1];
            double AtFraction(double f)=>(1+Array.FindIndex(cumulative,v=>v>=f*escaped))*dt;
            double mean=m1/escaped;
            double first=Array.FindIndex(outflow,x=>x>1e-10)*dt;
            if(n==0&&name is "pulse" or "step")
            {
                Close(escaped,name=="pulse"?1:40-volume,"analytical discharge");
                Require(Abs(first-volume)<=dt+1e-9,"plug front");
                if(name=="pulse")Require(Abs(mean-.5-volume)<=dt+1e-9,"plug mean");
            }
            w.WriteLine($"{name},{Label(n)},{volume},{dt},{first},{AtFraction(.1)},{AtFraction(.5)},{AtFraction(.9)},{mean},{Sqrt(Max(0,m2/escaped-mean*mean))},{peak},{exposure},{injected},{escaped},{mass},{error},{(n<0?volume*40*8:n==0?plug.Bytes:8*n)},{(n==0?peakRuns:0)},{Us(ticks)/40},{received-escaped}");
        }
    }
}
