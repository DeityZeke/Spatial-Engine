namespace IslandLab;

sealed partial class Atmosphere
{
    public const double Reference=293.15, Rho=1.15, Cp=1005, Gravity=9.81, Latent=2500000;
    public readonly Scene S;
    public readonly int[] Bottom;
    public readonly Cover[] Type;
    public readonly double[] Ground, Store, Sunlight, Evap, Rainfall, RainRate;
    // East, north and top faces. Temperature stores T + gz/cp - Reference.
    public readonly double[] U,V,W,Theta,Vapour,Cloud,Tag,Pressure;
    readonly double[] u,v,du,dv,buffer,trialU,trialV,head,correction,div;
    readonly int[] cells, east, north, up, floor;
    readonly Lid lid;
    readonly int n,m;
    readonly double dx,dz,mass;
    readonly double initialEnergy,initialWater;
    public double Time, Solar, Reflected, Loss, Sensible, Evaporated, Condensed, Recycled, Deposited;
    public double MaxCfl, WorstResidual, MaxSpeed, MaxEnergyError, MaxWaterError, MaxLeak;
    public long Steps, Solves, ThermalTicks, MomentumTicks, PressureTicks, BoundaryTicks, TransportTicks, MoistureTicks, AuditTicks;
    public double Shortest=double.MaxValue;
    public int Active => cells.Length;
    public long StateBytes => (5L*S.Count+3L*m+3L*(Vapour.Length+Evap.Length))*8;
    public long ScratchBytes => (9L*S.Count+m)*8;
    public long MeshBytes => lid.Bytes+4L*(Bottom.Length+Type.Length+floor.Length+Active+east.Length+north.Length+up.Length);
    public double AirMass => mass;
    public double Height(int k) => (k+.5)*dz;
    public double Air(int i) => Reference + Theta[i] - Gravity*Height(i/m)/Cp;
    static double Background(double z) => .003*z;
    static double SurfaceReference(double z) => Reference+Background(z)-Gravity*z/Cp;

    public Atmosphere(Scene s,ColumnGeometry? geometry=null,bool minimal=false)
    {
        if(s.Land is not ("land" or "ocean" or "coast" or "mirror" or "island" or "ridge" or "flat") || (minimal&&s.Moist)||(s.Rain&&!s.Moist)||s.Width<=0||!double.IsFinite(s.RH+s.Contrast+s.Offset))
            throw new ArgumentException("Unsupported island");
        geometry?.Require(s.N,s.N,s.Layers,s.Dx,s.Dz,s.Spread?(int)(300/s.Dz):1);
        if(s.Dz is not (150 or 300) || s.Ceiling<1800 || s.Layers>40 || s.N>48 ||
            s.N<8 || s.Dt is not (6 or 12) || s.RH is <0 or >1) throw new ArgumentException();
        S=s; n=s.N; m=s.Area; dx=s.Dx; dz=s.Dz; mass=Rho*dz;
        int count=s.Count;
        Bottom=new int[m]; Type=new Cover[m]; floor=new int[m];
        Ground=new double[m]; Store=new double[m]; Sunlight=new double[m]; Evap=minimal?[]:new double[m];
        Rainfall=minimal?[]:new double[m]; RainRate=minimal?[]:new double[m]; correction=new double[m];
        U=new double[count]; V=new double[count]; W=new double[count]; Pressure=new double[count];
        u=new double[count]; v=new double[count]; du=new double[count]; dv=new double[count];
        trialU=new double[count]; trialV=new double[count]; head=new double[count]; div=new double[count];
        Theta=new double[count]; Vapour=minimal?[]:new double[count]; Cloud=minimal?[]:new double[count]; Tag=minimal?[]:new double[count];
        buffer=new double[count];
        for(int j=0;j<m;j++)
        {
            (Type[j],Bottom[j])=Terrain.At(s,j);
            if(geometry!=null) Bottom[j]=geometry.Height(j);
            if(Bottom[j]+(s.Spread?(int)(300/dz):1)>s.Layers)throw new ArgumentException("Insufficient air");
            floor[j]=j+Bottom[j]*m;
            Ground[j]=SurfaceReference(Bottom[j]*dz);
            if(s.Contrast!=0) Ground[j]+=Type[j]==Cover.Ocean?-s.Contrast:s.Contrast;
            Store[j]=Terrain.Surface[(int)Type[j]].Store;
            for (int i=floor[j];i<count;i+=m)
            {
                Theta[i]=Background(Height(i/m));
                if (s.Moist) Vapour[i]=s.RH*Exchange.Saturation(Air(i),Height(i/m));
            }
        }
        cells=Enumerable.Range(0,count).Where(i=>i>=floor[i%m]).ToArray();
        east=cells.Where(i=>i%n<n-1 && i+1>=floor[(i+1)%m]).ToArray();
        north=cells.Where(i=>i%m<m-n && i+n>=floor[(i+n)%m]).ToArray();
        up=cells.Where(i=>i<count-m).ToArray();
        long start=GetTimestamp();
        lid=new(s,Bottom);
        FactorTicks=GetTimestamp()-start;
        LayerCount=s.Spread?(int)(300/dz):1;
        (initialEnergy,initialWater)=Storage();
    }
    public double X(int i) => .5*(U[i]+(i%n==0?0:U[i-1]));
    public double Y(int i) => .5*(V[i]+(i%m<n?0:V[i-n]));
    public double Z(int i) => .5*(W[i]+(i<m?0:W[i-m]));

    // Previous momentum, advective derivative from upwind cell centres, then drag and hydrostatic force.
    void Predict(double dt)
    {
        long start=GetTimestamp();
        Array.Clear(du); Array.Clear(dv);
        foreach(int i in cells) { u[i]=X(i); v[i]=Y(i); }
        AdvectMomentum(east,1,U,dt/dx);
        AdvectMomentum(north,n,V,dt/dx);
        AdvectMomentum(up,m,W,dt/dz);
        for(int j=0;j<m;j++)
        {
            double h=0;
            for(int i=S.Count-m+j;i>=floor[j];i-=m)
            {
                double b=S.Lift ? Gravity*dz*(Theta[i]-Background(Height(i/m)))/Reference : 0;
                head[i]=h-.5*b;
                h-=b;
            }
        }
        void Faces(int[] list,int stride,double[] old,double[] next,double[] change)
        {
            foreach(int i in list)
            {
                int r=i+stride;
                bool low=i<floor[i%m]+LayerCount*m || r<floor[r%m]+LayerCount*m;
                next[i]=(old[i]+.5*(change[i]+change[r])+(head[i]-head[r])*dt/dx)/(1+dt/(low?310:880));
                if(S.Sponge && Height(i/m)>=S.Ceiling-600)
                {
                    double before=next[i];
                    next[i]/=1+dt/600;
                    DragImpulse+=Abs(before-next[i])*mass;
                    DragEnergy+=.5*mass*(before*before-next[i]*next[i]);
                }
            }
        }
        Faces(east,1,U,trialU,du); Faces(north,n,V,trialV,dv);
        long t=GetTimestamp(); MomentumTicks+=t-start;

        // L * correction = -sum of outgoing predicted speeds. Units of correction are m/s.
        Array.Clear(correction);
        foreach(int i in east) { correction[i%m]-=trialU[i]; correction[(i+1)%m]+=trialU[i]; }
        foreach(int i in north) { correction[i%m]-=trialV[i]; correction[(i+n)%m]+=trialV[i]; }
        long solveStart=GetTimestamp();
        lid.Solve(correction); Solves++;
        SubTicks+=GetTimestamp()-solveStart;
        Array.Clear(div);
        foreach(int i in east)
        {
            double f=trialU[i]+=correction[i%m]-correction[(i+1)%m];
            div[i]+=f; div[i+1]-=f;
        }
        foreach(int i in north)
        {
            double f=trialV[i]+=correction[i%m]-correction[(i+n)%m];
            div[i]+=f; div[i+n]-=f;
        }
        double mean=0;
        foreach(int i in cells) mean+=Pressure[i]=Rho*(head[i]+correction[i%m]*dx/dt);
        mean/=Active;
        foreach(int i in cells) Pressure[i]-=mean;
        PressureTicks+=GetTimestamp()-t;
    }

    void AdvectMomentum(int[] list,int stride,double[] flux,double dtOverH)
    {
        foreach(int a in list)
        {
            int b=a+stride;
            double f=flux[a]*dtOverH;
            PairFlux.Advect(u,du,a,b,f);
            PairFlux.Advect(v,dv,a,b,f);
        }
    }

    // Store trial upward flux in buffer until the whole candidate step passes the donor limit.
    double Continuity(double dt)
    {
        long start=GetTimestamp();
        double max=0;
        for(int j=0;j<m;j++)
        {
            double vertical=0;
            for(int i=floor[j];i<S.Count;i+=m)
            {
                double below=vertical;
                vertical-=div[i]*dz/dx;
                if(i>=S.Count-m)
                {
                    WorstResidual=Max(WorstResidual,Abs(vertical)*dt/dz);
                    vertical=0;
                }
                buffer[i]=vertical;
                double outflow=Max(0,trialU[i])+Max(0,trialV[i])+
                    (i%n>0 ? Max(0,-trialU[i-1]) : 0)+(i%m>=n ? Max(0,-trialV[i-n]) : 0);
                max=Max(max,dt*(outflow/dx+(Max(0,vertical)+Max(0,-below))/dz));
            }
        }
        BoundaryTicks+=GetTimestamp()-start;
        return max;
    }

    // Transfer each face once from the old state. All transfers have equal and opposite partners.
    static void Move(int[] list,int stride,double[] flux,double weight,double[] src,double[] dst)
    {
        foreach(int i in list)
        {
            int k=i+stride;
            PairFlux.Move(src,dst,i,k,weight*flux[i]);
        }
    }
    void Transport(double[] values,double dt)
    {
        values.CopyTo(buffer,0);
        Move(east,1,U,dt/dx,values,buffer);
        Move(north,n,V,dt/dx,values,buffer);
        Move(up,m,W,dt/dz,values,buffer);
        buffer.CopyTo(values,0);
    }
    public void Step(double limit)
    {
        double dt=Min(S.Dt,limit);
        while(true)
        {
            double impulse=DragImpulse,energy=DragEnergy;
            Predict(dt);
            double cfl=Continuity(dt);
            if(cfl<=.85) { MaxCfl=Max(MaxCfl,cfl); break; }
            // Reject the trial drag diagnostics along with the predicted velocities.
            DragImpulse=impulse;DragEnergy=energy;
            dt*=.5;
            if(dt<.25) throw new ArithmeticException("CFL exhausted at "+Time);
        }
        long t=GetTimestamp();
        trialU.CopyTo(U,0); trialV.CopyTo(V,0); buffer.CopyTo(W,0);
        Trace?.Flux(this,up,dt);
        Transport(Theta,dt);
        if(S.Moist) { Transport(Vapour,dt); Transport(Cloud,dt); Transport(Tag,dt); }
        TransportTicks+=GetTimestamp()-t;
        t=GetTimestamp(); Heat(dt); ThermalTicks+=GetTimestamp()-t;
        if(S.Moist) { t=GetTimestamp(); Water(dt); MoistureTicks+=GetTimestamp()-t; }
        Time+=dt; Steps++; Shortest=Min(Shortest,dt);
        t=GetTimestamp(); Audit(); AuditTicks+=GetTimestamp()-t;
    }
    public void Advance(double until)
    {
        if(until<Time) throw new ArgumentException("Clock reversal");
        while(Time<until) Step(until-Time);
    }
}
