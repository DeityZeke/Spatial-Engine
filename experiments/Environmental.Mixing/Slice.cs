record Case(string Id,string Kind="pulse",double Dx=375,double Dz=150,int Lid=1800,int Width=24000,
    double Dt=6,double Slope=3,int Hours=2,int Patch=1500,double Flux=200,bool Single=false,
    bool Sponge=false,bool Lift=true,bool Mirror=false,long Origin=0,long Extent=24000,
    double Offset=0,int Mode=0,double Seed=0)
{
    public bool Solar=>Kind=="solar";
    public bool Coast=>Kind is "coast" or "ridge" or "solar";
    public int Off=>Solar?43200:Coast?7200:1800;
}

struct Ledger
{
    public double Advection,Forcing,Drag,Sponge,Projection,Diagnosis,HorizontalImpulse,VerticalImpulse;
    public double AdvX,AdvZ,ForceX,ForceZ,FrictionX,FrictionZ,ConstraintX,ConstraintZ;
    public double Viscous,MixX,MixZ;
    public double Work=>Viscous+Advection+Forcing+Drag+Sponge+Projection+Diagnosis;
    public double Gross=>Abs(Viscous)+Abs(Advection)+Abs(Forcing)+Abs(Drag)+Abs(Sponge)+Abs(Projection)+Abs(Diagnosis);
    public void Add(Ledger t,double c)
    {
        Viscous+=c*t.Viscous;MixX+=c*t.MixX;MixZ+=c*t.MixZ;
        Advection+=c*t.Advection;Forcing+=c*t.Forcing;Drag+=c*t.Drag;Sponge+=c*t.Sponge;
        Projection+=c*t.Projection;Diagnosis+=c*t.Diagnosis;
        HorizontalImpulse+=c*t.HorizontalImpulse;VerticalImpulse+=c*t.VerticalImpulse;
        AdvX+=c*t.AdvX;AdvZ+=c*t.AdvZ;ForceX+=c*t.ForceX;ForceZ+=c*t.ForceZ;
        FrictionX+=c*t.FrictionX;FrictionZ+=c*t.FrictionZ;
        ConstraintX+=c*t.ConstraintX;ConstraintZ+=c*t.ConstraintZ;
    }
}
sealed partial class Slice
{
    public const double Rho=1.15,Cp=1005,G=9.81,Ref=293.15;
    public readonly Case S;
    public readonly bool Vertical,Trace;
    public readonly int X,Z,N,Layers,Active;
    public readonly int[] Floor;
    public readonly double Dx,Dz;
    public readonly double[] U,W,T,P,Ground,Input;
    readonly double[] u,w,du,dw,tu,tw,delta,head,phi;
    readonly Pressure? factor;
    public long Logical=>8L*(13L*N+2L*X)+4L*X+(factor?.Bytes??0);
    public long FactorBytes=>factor?.Bytes??0;
    public readonly long Setup;
    public long PredictTicks,SolveTicks,CorrectTicks,BoundaryTicks,TransportTicks,SurfaceTicks,AuditTicks;
    public int Steps,Retries;
    public double Time,External,GrossInput,PeakHeatError,PeakEnergyError,HeatError,EnergyError,
        WorstDiv,WorstPressure,MaxCfl,KE,GrossWork,MaxImpulseError;
    public Ledger Work;
    double initialHeat,initialKE,initialU,initialW;
    public Slice(Case s,bool vertical,bool trace=false)
    {
        S=s;Vertical=vertical;Trace=trace;
        Dx=s.Dx;Dz=s.Dz;X=(int)(s.Width/Dx);Z=(int)(s.Lid/Dz);N=X*Z;
        Layers=s.Single?1:(int)(300/Dz);
        if(X*Dx!=s.Width||Z*Dz!=s.Lid||s.Extent<s.Width||Layers<1)throw new ArgumentException();
        Floor=new int[X];Ground=new double[X];Input=new double[X];
        U=new double[N];W=new double[N];T=new double[N];P=new double[N];
        u=new double[N];w=new double[N];du=new double[N];dw=new double[N];
        tu=new double[N];tw=new double[N];delta=new double[N];head=new double[N];phi=new double[N];
        for(int x=0;x<X;x++)
        {
            double r=Local(x)-s.Offset;
            int k=s.Kind=="ridge"?(int)Round(Max(0,600*(1-Abs(r-3000)/1500))/Dz,MidpointRounding.AwayFromZero):0;
            Floor[x]=k;Active+=Z-k;
            Ground[x]=Ref;
            Input[x]=s.Solar?0:s.Coast?((r>0)^s.Mirror?s.Flux:0):
                s.Kind=="uniform"?s.Flux:s.Flux*Max(0,Min(r+Dx/2,s.Patch*.5)-Max(r-Dx/2,-s.Patch*.5))/Dx;
            for(int z=k;z<Z;z++)T[x*Z+z]=Base(z);
        }
        if(s.Seed!=0)T[(X/2+(s.Seed<0?-2:1))*Z]+=Abs(s.Seed);
        long t=GetTimestamp();
        if(vertical)factor=new(this);
        Setup=GetTimestamp()-t;
        ResetBudget();
    }
    public bool Air(int i)=>i%Z>=Floor[i/Z];
    public bool East(int i)=>i+Z<N&&Air(i)&&Air(i+Z);
    public bool Up(int i)=>i%Z<Z-1&&Air(i);
    public double Local(int x)=>S.Origin+(x+.5)*Dx-S.Width*.5-S.Origin;
    public double Base(int z)=>S.Slope*.001*((z+.5)*Dz);
    public double Buoy(int i)=>S.Lift?G*(T[i]-Base(i%Z))/Ref:0;
    public double Temp(int i)=>Ref+T[i]-G*((i%Z+.5)*Dz)/Cp;
    public double Left(double[] f,int i)=>i>=Z?f[i-Z]:0;
    public double Below(double[] f,int i)=>i%Z>0?f[i-1]:0;
    public double Div(double[] a,double[] b,int i)=>(a[i]-Left(a,i))/Dx+(b[i]-Below(b,i))/Dz;
    double Scale=>Rho*Dz/X;
    double Heat()
    {
        double sum=0;
        for(int i=0;i<N;i++)if(Air(i))sum+=T[i]-Base(i%Z);
        sum*=Rho*Dz*Cp;
        if(S.Solar)for(int x=0;x<X;x++)sum+=(Ground[x]-Ref)*(x<X/2?12e6:1.45e6);
        return sum/X;
    }
    public void ResetBudget()
    {
        initialHeat=Heat();initialKE=KE=.5*Scale*(U.Sum(q=>q*q)+W.Sum(q=>q*q));
        initialU=Scale*U.Sum();initialW=Scale*W.Sum();
    }
    // Exact split increments for accepted predictions only.
    static double Diff(double a,double b)=>.5*(a-b)*(a+b);
    void Momentum(int i,int j,double f)
    {
        int r=f>=0?j:i;
        du[r]+=f*(u[i]-u[j]);
        if(Vertical)dw[r]+=f*(w[i]-w[j]);
    }
    double PredictFace(double old,double adv,double force,bool low,bool sponge,double dt,ref Ledger l,bool vertical=false)
    {
        double a=old+adv,b=a+force,c=b/(1+dt/(low?310:880)),d=sponge?c/(1+dt/600):c;
        if(Trace)
        {
            l.Advection+=Diff(a,old);l.Forcing+=Diff(b,a);l.Drag+=Diff(c,b);l.Sponge+=Diff(d,c);
            if(vertical){l.AdvZ+=adv;l.ForceZ+=force;l.FrictionZ+=d-b;}
            else{l.AdvX+=adv;l.ForceX+=force;l.FrictionX+=d-b;}
        }
        return d;
    }
    void Predict(double dt,ref Ledger l)
    {
        Array.Clear(du);Array.Clear(dw);
        for(int i=0;i<N;i++)
        {
            u[i]=.5*(U[i]+Left(U,i));
            if(Vertical)w[i]=.5*(W[i]+Below(W,i));
        }
        for(int i=0;i<N-Z;i++)if(U[i]!=0)Momentum(i,i+Z,U[i]*(dt/Dx));
        for(int i=0;i<N-1;i++)if(W[i]!=0)Momentum(i,i+1,W[i]*(dt/Dz));
        if(!Vertical)for(int x=0;x<X;x++)
        {
            double h=0;
            for(int z=Z-1;z>=Floor[x];z--)
            {
                int i=x*Z+z;
                double b=Buoy(i)*Dz;
                head[i]=h-.5*b;h-=b;
            }
        }
        for(int i=0;i<N;i++)
        {
            int x=i/Z,z=i%Z;
            if(East(i))tu[i]=PredictFace(U[i],.5*(du[i]+du[i+Z]),
                Vertical?0:(head[i]-head[i+Z])*dt/Dx,z<Max(Floor[x],Floor[x+1])+Layers,
                S.Sponge&&(z+.5)*Dz>=S.Lid-600,dt,ref l);
            if(Vertical&&Up(i))tw[i]=PredictFace(W[i],.5*(dw[i]+dw[i+1]),
                .5*dt*(Buoy(i)+Buoy(i+1)),z<Floor[x]+Layers,false,dt,ref l,true);
        }
    }
    // C solves -laplacian(phi)=-div(v*). B integrates independent cut corrections.
    void Solve()
    {
        if(Vertical)
        {
            for(int i=0;i<N;i++)phi[i]=delta[i]=-Div(tu,tw,i);
            factor!.Solve(phi);
        }
        else
        {
            phi[0]=0;
            for(int x=0;x<X-1;x++)
            {
                double sum=0;
                int k=Max(Floor[x],Floor[x+1]);
                for(int z=k;z<Z;z++)sum+=tu[x*Z+z];
                delta[x]=sum/(Z-k);
                phi[x+1]=phi[x]+delta[x]*Dx;
            }
        }
    }
    void Correct(double dt,ref Ledger l)
    {
        double mean=0;
        for(int i=0;i<N;i++)
        {
            if(!Air(i))continue;
            int x=i/Z;
            if(East(i))
            {
                double a=tu[i];
                tu[i]+=Vertical?(phi[i]-phi[i+Z])/Dx:-delta[x];
                if(Trace){l.Projection+=Diff(tu[i],a);l.ConstraintX+=tu[i]-a;}
            }
            if(Vertical&&Up(i))
            {
                double a=tw[i];tw[i]+=(phi[i]-phi[i+1])/Dz;
                if(Trace){l.Projection+=Diff(tw[i],a);l.ConstraintZ+=tw[i]-a;}
            }
            mean+=P[i]=Rho*(Vertical?phi[i]/dt:head[i]+phi[x]/dt);
        }
        for(int i=0;i<N;i++)if(Air(i))P[i]-=mean/Active;
        if(!Vertical)
        {
            for(int x=0;x<X;x++)
            {
                double y=0,cut=0;
                for(int z=Floor[x];z<Z;z++)
                {
                    int i=x*Z+z;
                    y-=(tu[i]-Left(tu,i))*Dz/Dx;
                    cut+=tu[i];
                    tw[i]=z==Z-1?0:y;
                    if(Trace){l.Diagnosis+=Diff(tw[i],W[i]);l.ConstraintZ+=tw[i]-W[i];}
                }
                WorstPressure=Max(WorstPressure,Abs(cut)*dt/Dx);
                WorstDiv=Max(WorstDiv,Abs(y)*dt/Dz);
            }
        }
        else if(Trace)
        {
            // Apply the operator independently, including the removed gauge row.
            for(int i=0;i<N;i++)if(Air(i))
            {
                double r=-delta[i];
                if(East(i))r+=(phi[i]-phi[i+Z])/(Dx*Dx);
                if(i>=Z&&East(i-Z))r+=(phi[i]-phi[i-Z])/(Dx*Dx);
                if(Up(i))r+=(phi[i]-phi[i+1])/(Dz*Dz);
                if(i>0&&Up(i-1))r+=(phi[i]-phi[i-1])/(Dz*Dz);
                WorstPressure=Max(WorstPressure,Abs(r)*dt);
            }
        }
    }
    public void Project(double[] a,double[] b)
    {
        a.CopyTo(tu,0);b.CopyTo(tw,0);
        Ledger l=new(); Solve();Correct(1,ref l);
        tu.CopyTo(a,0);tw.CopyTo(b,0);
    }
    double Boundary(double dt)
    {
        double max=0;
        for(int i=0;i<N;i++)
        {
            if((!East(i)&&tu[i]!=0)||(!Up(i)&&tw[i]!=0))throw new ArithmeticException("wall");
            WorstDiv=Max(WorstDiv,Abs(Div(tu,tw,i))*dt);
            max=Max(max,dt*((Max(0,tu[i])+Max(0,-Left(tu,i)))/Dx+
                (Max(0,tw[i])+Max(0,-Below(tw,i)))/Dz));
        }
        return max;
    }
    internal static void Move(double[] source,double[] change,int i,int j,double f)
    {
        double a=f*(f>=0?source[i]:source[j]);
        change[i]-=a;change[j]+=a;
    }
    void Transport(double dt,ref Ledger l)
    {
        Array.Clear(delta);
        for(int i=0;i<N;i++)
        {
            if(Trace)
            {
                l.HorizontalImpulse+=tu[i]-U[i];l.VerticalImpulse+=tw[i]-W[i];
                ObserveFlux(i,dt);
                if(tu[i]!=0)InternalHeat+=Abs(tu[i]*dt*Dz*Rho*Cp*T[tu[i]>0?i:i+Z]);
                if(tw[i]!=0)InternalHeat+=Abs(tw[i]*dt*Dx*Rho*Cp*T[tw[i]>0?i:i+1]);
            }
            U[i]=tu[i];W[i]=tw[i];
            if(U[i]!=0)Move(T,delta,i,i+Z,U[i]*(dt/Dx));
            if(W[i]!=0)Move(T,delta,i,i+1,W[i]*(dt/Dz));
        }
        for(int i=0;i<N;i++)T[i]+=delta[i];
    }
    void HeatSurface(double dt)
    {
        double beam=900*Max(0,Sin((Time+dt*.5)*2*PI/86400)*Cos(.35));
        for(int x=0;x<X;x++)
        {
            int i=x*Z+Floor[x];
            double f=Time<S.Off?Input[x]:0,external=f;
            if(S.Solar)
            {
                bool sea=x<X/2;
                double air=0;
                for(int z=0;z<Layers;z++)air+=T[i+z]-Base(z);
                external=beam*(sea?.92:.79)-(132+6*(Ground[x]-Ref));
                f=(sea?18:14)*(Ground[x]-Ref-air/Layers);
                Ground[x]+=(external-f)*dt/(sea?12e6:1.45e6);
            }
            External+=external*dt/X;GrossInput+=Abs(external)*dt/X;
            for(int z=0;z<Layers;z++)T[i+z]+=f*dt/(Rho*Dz*Cp*Layers);
        }
    }
    void Audit()
    {
        double ke=0,su=0,sw=0;
        for(int i=0;i<N;i++)
        {
            if(!(Abs(U[i])<=50&&Abs(W[i])<=50&&double.IsFinite(P[i])&&
                (!Air(i)||Temp(i) is >=230 and <=355)))throw new ArithmeticException($"state {i} U={U[i]} W={W[i]}");
            ke+=U[i]*U[i]+W[i]*W[i];su+=U[i];sw+=W[i];
        }
        foreach(double t in Ground)if(!(t is >=230 and <=355))throw new ArithmeticException("ground");
        KE=.5*Scale*ke;
        HeatError=Heat()-initialHeat-External;PeakHeatError=Max(PeakHeatError,Abs(HeatError));
        if(Trace)
        {
            EnergyError=KE-initialKE-Work.Work;
            PeakEnergyError=Max(PeakEnergyError,Abs(EnergyError));
            MaxImpulseError=Max(MaxImpulseError,Max(Abs(Scale*su-initialU-Work.AdvX-Work.ForceX-Work.FrictionX-Work.MixX-Work.ConstraintX),
                Abs(Scale*sw-initialW-Work.AdvZ-Work.ForceZ-Work.FrictionZ-Work.MixZ-Work.ConstraintZ)));
        }
        if(!(WorstDiv<=1e-8&&WorstPressure<=1e-8&&Abs(HeatError)<=.001+1e-8*GrossInput&&
            Abs(EnergyError)<=1e-6+1e-8*GrossWork))throw new ArithmeticException($"budget {WorstDiv} {WorstPressure} {HeatError} {EnergyError}");
    }
    public void Step(double limit)
    {
        double dt=Min(S.Dt,limit);
        Ledger l;
        long Now()=>Trace?GetTimestamp():0;
        long t=Now();
        while(true)
        {
            if(S.Mode!=0&&Weight(dt)>.85)
            {
                Retries++;dt/=2;if(dt<.25)throw new ArithmeticException("diffusion CFL");
                RetryTicks+=Now()-t;t=Now();
                continue;
            }
            l=new();Predict(dt,ref l);
            long a=Now();PredictTicks+=a-t;
            if(S.Mode is 2 or 3)
            {
                Diffuse(tu,Field.Horizontal,dt,ref l);
                if(Vertical)Diffuse(tw,Field.Vertical,dt,ref l);
                long mixed=Now();ViscousTicks+=mixed-a;a=mixed;
            }
            Solve();long b=Now();SolveTicks+=b-a;
            Correct(dt,ref l);long c=Now();CorrectTicks+=c-b;
            long trial=t;
            double cfl=Boundary(dt);t=Now();BoundaryTicks+=t-c;
            if(cfl<=.85){MaxCfl=Max(MaxCfl,cfl);break;}
            RetryTicks+=t-trial;
            Retries++;dt/=2;if(dt<.25)throw new ArithmeticException("CFL");
        }
        Transport(dt,ref l);long end=Now();TransportTicks+=end-t;
        if(S.Mode is 1 or 3)
        {
            Diffuse(T,Field.Thermal,dt,ref l);
            long mixed=Now();ThermalTicks+=mixed-end;end=mixed;
        }
        if(Trace){Work.Add(l,Scale);GrossWork+=l.Gross*Scale;}
        HeatSurface(dt);t=Now();SurfaceTicks+=t-end;
        Time+=dt;Steps++;Audit();AuditTicks+=Now()-t;
    }
    public void Advance(double seconds)
    {
        while(Time<seconds)Step(seconds-Time);
    }
}
