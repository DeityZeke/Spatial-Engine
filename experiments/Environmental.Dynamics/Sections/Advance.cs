sealed partial class Slice
{
    internal static void Move(double[] source,double[] change,int i,int j,double f)=>PairFlux.Move(source,change,i,j,f);
    void Transport(double dt,ref Ledger l)
    {
        Array.Clear(delta);
        for(int i=0;i<N;i++)
        {
            if(Trace)
            {
                l.HorizontalImpulse+=tu[i]-U[i];l.VerticalImpulse+=tw[i]-W[i];
                ObserveFlux(i,dt); ObserveLower(i,dt);
                if(tu[i]!=0)InternalHeat+=Abs(tu[i]*dt*Dz*Rho*Cp*T[tu[i]>0?i:i+Z]);
                if(tw[i]!=0)InternalHeat+=Abs(tw[i]*dt*Dx*Rho*Cp*T[tw[i]>0?i:i+1]);
            }
            U[i]=tu[i];W[i]=tw[i];
            if(U[i]!=0)Move(T,delta,i,i+Z,U[i]*(dt/Dx));
            if(W[i]!=0)Move(T,delta,i,i+1,W[i]*(dt/Dz));
        }
        correction?.Reconstruct(U,W,dt);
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
