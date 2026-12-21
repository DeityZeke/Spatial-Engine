// Recomposition of the archived ED.1B.3 section. See archive/Environmental.
record Case(string Id,string Kind="pulse",double Dx=375,double Dz=150,int Lid=1800,int Width=24000,
    double Dt=6,double Slope=3,int Hours=2,int Patch=1500,double Flux=200,bool Single=false,
    bool Sponge=false,bool Lift=true,bool Mirror=false,long Origin=0,long Extent=24000,
    double Offset=0,int Mode=0,double Seed=0,int Method=0,double Coefficient=25,bool FixedLand=false)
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
    readonly int[] Floor;
    public ReadOnlySpan<int> Heights=>Floor;
    public readonly double Dx,Dz;
    public readonly double[] U,W,T,P,Ground,Input;
    readonly double[] u,w,du,dw,tu,tw,delta,head,phi;
    readonly SectionGrid grid;
    readonly Pressure? factor;
    public long Logical=>ExtraBytes+8L*(13L*N+2L*X)+4L*X+(factor?.Bytes??0);
    public long FactorBytes=>factor?.Bytes??0;
    public readonly long Setup;
    public long PredictTicks,SolveTicks,CorrectTicks,BoundaryTicks,TransportTicks,SurfaceTicks,AuditTicks;
    public int Steps,Retries;
    public double Time,External,GrossInput,PeakHeatError,PeakEnergyError,HeatError,EnergyError,
        WorstDiv,WorstPressure,MaxCfl,KE,GrossWork,MaxImpulseError;
    public Ledger Work;
    double initialHeat,initialKE,initialU,initialW;
    public Slice(Case s,bool vertical,bool trace=false,ColumnGeometry? geometry=null)
    {
        if(s.Kind is not ("pulse" or "uniform" or "ridge" or "coast" or "solar") || s.Method is <0 or >2 || s.Mode is <0 or >3 || !(s.Dt>0&&s.Dx>0&&s.Dz>0&&s.Coefficient>=0)
            || !double.IsFinite(s.Dt+s.Dx+s.Dz+s.Coefficient+s.Slope+s.Flux+s.Offset+s.Seed)
            || s.Width<=0 || s.Lid<=0)throw new ArgumentException("Unsupported section");
        S=s;Vertical=vertical;Trace=trace;
        Dx=s.Dx;Dz=s.Dz;X=(int)(s.Width/Dx);Z=(int)(s.Lid/Dz);N=checked(X*Z);
        Layers=s.Single?1:(int)(300/Dz);
        if((s.Seed!=0&&X<4)||X<2||Z<2||Layers>Z||X*Dx!=s.Width||Z*Dz!=s.Lid||s.Extent<s.Width||Layers<1)throw new ArgumentException();
        acquired=geometry;
        geometry?.Require(X,1,Z,Dx,Dz,Layers);
        Floor=new int[X];Ground=new double[X];Input=new double[X];
        U=new double[N];W=new double[N];T=new double[N];P=new double[N];
        u=new double[N];w=new double[N];du=new double[N];dw=new double[N];
        tu=new double[N];tw=new double[N];delta=new double[N];head=new double[N];phi=new double[N];
        for(int x=0;x<X;x++)
        {
            double r=Local(x)-s.Offset;
            int k=geometry is null ? s.Kind=="ridge"?(int)Round(Max(0,600*(1-Abs(r-3000)/1500))/Dz,MidpointRounding.AwayFromZero):0 : geometry.Height(x);
            if(k+Layers>Z) throw new ArgumentException("Insufficient air");
            Floor[x]=k;Active+=Z-k;
            Ground[x]=Ref;
            Input[x]=s.Solar?0:s.Coast?((r>0)^s.Mirror?s.Flux:0):
                s.Kind=="uniform"?s.Flux:Forcing.Patch(s.Flux,r,Dx,s.Patch);
            for(int z=k;z<Z;z++)T[x*Z+z]=Base(z);
        }
        if(s.Seed!=0)T[(X/2+(s.Seed<0?-2:1))*Z]+=Abs(s.Seed);
        if(s.FixedLand)
            for(int x=0;x<X;x++)if(Abs(Local(x))>12000)Input[x]=0;
        grid=new(Floor,Z,Dx,Dz);
        if(s.Mode!=0)mixing=new(grid,s.Coefficient,s.Slope,delta,Trace,Rho,Cp);
        if(s.Method!=0)correction=new(grid,T,delta,(Scheme)s.Method,s.Method==1?s.Slope*.001:null,Trace,Rho,Cp);
        long t=GetTimestamp();
        if(vertical)factor=new(grid);
        Setup=GetTimestamp()-t;
        ResetBudget();
    }
    public bool Air(int i)=>i%Z>=Floor[i/Z];
    public bool East(int i)=>i+Z<N&&Air(i)&&Air(i+Z);
    public bool Up(int i)=>i%Z<Z-1&&Air(i);
    public double Local(int x)=>S.Origin+(x+.5)*Dx-S.Width*.5-S.Origin;
    public double Base(int z)=>S.Slope*.001*((z+.5)*Dz);
    public double Buoy(int i)=>S.Lift?Forcing.Buoyancy(T[i],Base(i%Z),G,Ref):0;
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
    // A physical restart begins a new measurement interval at the restored clock.
    // Setup belongs to this owner and is retained across intervals.
    public void ResetBudget()
    {
        Steps=Retries=0;
        Work=default;
        External=GrossInput=GrossWork=HeatError=EnergyError=PeakHeatError=PeakEnergyError=0;
        MaxImpulseError=WorstDiv=WorstPressure=MaxCfl=InternalHeat=0;
        PredictTicks=SolveTicks=CorrectTicks=BoundaryTicks=TransportTicks=SurfaceTicks=AuditTicks=0;
        ViscousTicks=ThermalTicks=RetryTicks=0;
        mixing?.ResetMeasurements();
        correction?.ResetMeasurements();
        ResetObservations();
        initialHeat=Heat();initialKE=KE=.5*Scale*(U.Sum(q=>q*q)+W.Sum(q=>q*q));
        initialU=Scale*U.Sum();initialW=Scale*W.Sum();
    }
}
