using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

// Continuous EF.1 layout. Block and the independently executed Resolved are linked unchanged.
sealed partial class Model
{
    public readonly Case Run;
    public readonly Block a;
    public readonly Method Mode;
    readonly int scale,n;
    readonly double dt,h,capacity,omega;
    readonly record struct Port(int Left,int Right,bool High);
    readonly Port[] ports;
    int count,previous=-1;
    public int Iterations,Tests,Products,Reductions;
    public long PressureTicks,CoreTicks,ShiftTicks;
    public double Divergence,Start,End,Fourth,Gap;
    public int Active,Active4;
    public Exchange Flux;
    readonly bool audit;

    public Model(Case run,Method mode,bool diagnostics=false)
    {
        Run=run; Mode=mode; audit=diagnostics;
        scale=run.Scale; n=3*scale; dt=run.Dt; h=1.0/scale; capacity=1206*h*h*h;
        omega=mode!=Method.Tuned?1.65:scale switch {2=>1.45,4=>1.72,_=>1.86};
        a=new Block(2*n,5*scale/2,2*scale,h,dt);
        ports=new Port[2*scale*scale];
        if(mode is not (Method.Previous or Method.Zero))
        {
            rows=new Row[run.Cells];
            rhs=new double[a.P.Length];
        }
        if(mode==Method.PCG)
        {
            r=new double[a.P.Length]; search=new double[r.Length]; image=new double[r.Length];
        }
    }

    void Change(int width)
    {
        previous=width;
        int span=width*scale/2;
        a.Configure(0,n,span);
        count=0;
        for(int z=scale/2;z<scale/2+span;z++)
        for(int y=0;y<2*scale;y++)
            ports[count++]=new(a.At(n-1,y,z),a.At(n,y,z),y>=scale);
        if(rows.Length!=0) Compile();
    }

    double Shift()
    {
        if(count==0) return 0;
        double mean=0;
        for(int p=0;p<count;p++)
        {
            int i=ports[p].Left;
            mean+=a.NextU[i]+a.P[i]-a.P[i+1];
        }
        mean/=count;
        a.Shift(n,mean);
        return Abs(mean);
    }

    double Rhs(int i)=>a.NextU[i]-a.NextU[i-1]+a.NextV[i]-a.NextV[i-a.Row]+a.NextW[i]-a.NextW[i-a.Plane];

    void Project()
    {
        Iterations=Tests=Products=Reductions=0;
        if(Mode==Method.Zero) Array.Clear(a.P);
        if(rows.Length==0) a.BeginPressure();
        else foreach(int i in a.Cells) rhs[i]=Rhs(i);
        if(audit)
        {
            Start=Measure(out Active);
            Fourth=double.NaN;
            Active4=-1;
        }
        if(Mode==Method.PCG) Krylov();
        else Sor();
        if(audit) End=Measure(out _);
        a.Correct();
    }

    // Independent face sum, including wall closure. Units are inverse seconds.
    double Measure(out int active)
    {
        active=0;
        double peak=0;
        for(int z=0;z<a.Z;z++)
        for(int y=0;y<a.Y;y++)
        for(int x=0;x<a.X;x++)
        {
            int i=a.At(x,y,z);
            bool open=y<2*scale && z>=scale/2 && z<scale/2+previous*scale/2;
            double v=Rhs(i),c=a.P[i];
            if(x>0 && (x!=n||open)) v+=c-a.P[i-1];
            if(x<a.X-1 && (x!=n-1||open)) v+=c-a.P[i+1];
            if(y>0) v+=c-a.P[i-a.Row];
            if(y<a.Y-1) v+=c-a.P[i+a.Row];
            if(z>0) v+=c-a.P[i-a.Plane];
            if(z<a.Z-1) v+=c-a.P[i+a.Plane];
            double d=Abs(v)/h;
            if(d>1e-5) active++;
            peak=Max(peak,d);
        }
        return peak;
    }

    public void Step(Forcing f)
    {
        if(f.Width(0)!=previous) Change(f.Width(0));
        a.Predict();
        if(f.Impulse!=0)
            for(int z=2;z<6;z++)
            for(int y=0;y<4;y++) a.NextU[a.At(10,y,z)]+=f.Impulse;
        long t=GetTimestamp();
        Project();
        PressureTicks+=GetTimestamp()-t;
        Divergence=a.TransferInterior();
        if(!(Divergence<=1e-5)) throw new InvalidDataException($"Divergence {Divergence}");
        if(audit)
        {
            Gap=Max(Gap,Abs(End-Divergence));
            if(!(Gap<1e-11)) throw new InvalidDataException("Residual mismatch");
        }
        Flux=Transfer();
        for(int z=scale/2;z<scale*3/2;z++)
        for(int x=scale/2;x<scale*3/2;x++)
        {
            int i=a.At(x,0,z);
            a.Heat[i]+=f.Heat*dt/(scale*scale*capacity);
            a.Mass[i]+=f.Smoke*dt/(scale*scale);
        }
        a.Apply();
    }

    // Same paired exchange and sign convention as EF.1.
    Exchange Transfer()
    {
        Exchange result=default;
        for(int p=0;p<count;p++)
        {
            var (i,j,high)=ports[p];
            double volume=a.U[i]*dt*h*h;
            double energy=1206*volume*(volume>0?a.T[i]:a.T[j]);
            double diffusion=1206*.01*dt*h*(a.T[i]-a.T[j]);
            double smoke=volume/(h*h*h)*(volume>0?a.M[i]:a.M[j]);
            a.Heat[i]-=(energy+diffusion)/capacity;
            a.Heat[j]+=(energy+diffusion)/capacity;
            a.Mass[i]-=smoke;
            a.Mass[j]+=smoke;
            if(high) result.High+=volume;
            else result.Low+=volume;
            if(volume>0)
            {
                result.Forward+=volume;
                result.HeatAB+=energy;
                result.SmokeAB+=smoke;
            }
            else
            {
                result.Back-=volume;
                result.HeatBA-=energy;
                result.SmokeBA-=smoke;
            }
            result.Conduct+=diffusion;
        }
        return result;
    }

    public ulong Hash()
    {
        ulong value=14695981039346656037UL;
        void Add(double v)=>value=unchecked((value^BitConverter.DoubleToUInt64Bits(v))*1099511628211UL);
        foreach(int i in a.Cells)
        {
            Add(a.P[i]); Add(a.T[i]); Add(a.M[i]); Add(a.U[i]); Add(a.V[i]); Add(a.W[i]);
        }
        return value;
    }
}
