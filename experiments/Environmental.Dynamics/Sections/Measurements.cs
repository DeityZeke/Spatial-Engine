struct Plane
{
    // Per metre alongshore. Positive up, down recorded as a positive magnitude.
    public double Rise,Sink,HeatUp,HeatDown,AnomalyUp,AnomalyDown,AbsoluteTransfer;
    public void Add(double q,double theta,double anomaly)
    {
        AbsoluteTransfer+=Abs(q*theta);
        if(q>=0){Rise+=q;HeatUp+=q*theta;AnomalyUp+=q*anomaly;}
        else{Sink-=q;HeatDown-=q*theta;AnomalyDown-=q*anomaly;}
    }
    public double Net=>Rise-Sink;
    public double GrossHeat=>AbsoluteTransfer*Slice.Rho*Slice.Cp;
    public double NetHeat=>(HeatUp-HeatDown)*Slice.Rho*Slice.Cp;
    public double NetAnomaly=>(AnomalyUp-AnomalyDown)*Slice.Rho*Slice.Cp;
}
record Frame(double Time,double[] U,double[] W,double[] T,double[] P,double[] Ground)
{
    internal required Case Owner {get;init;}
    internal required bool Vertical {get;init;}
    internal ColumnGeometry? Geometry {get;init;}
    internal required SectionGrid Support {get;init;}
    public double Read(Case s,double east,double asl)
    {
        if(s!=Owner) throw new ArgumentException("Frame mapping");
        // Slice requires Extent >= Width. Retain its actual immutable terrain,
        // independent of the procedure or occupancy publication that supplied it.
        double half=s.Width*.5;
        int x=ObservationAxis.Cell(east,s.Origin-half,s.Origin+half,Support.Dx,Support.X);
        int z=ObservationAxis.Cell(asl,0,s.Lid,Support.Dz,Support.Z);
        if(x<0||z<0)throw new ArgumentOutOfRangeException();
        if(z<Support.Floor(x))throw new ArgumentException("solid");
        return T[x*Support.Z+z];
    }
}
sealed partial class Slice
{
    readonly ColumnGeometry? acquired;
    public Frame Publish()=>new(Time,[..U],[..W],[..T],[..P],[..Ground])
        {Support=grid,Geometry=acquired,Owner=S,Vertical=Vertical};
    public void Load(Frame f)
    {
        if(f.Owner!=S||f.Vertical!=Vertical||f.Geometry!=acquired||f.U.Length!=N||f.W.Length!=N||f.T.Length!=N||f.P.Length!=N||f.Ground.Length!=X)
            throw new ArgumentException("Incompatible frame");
        f.U.CopyTo(U,0);f.W.CopyTo(W,0);f.T.CopyTo(T,0);f.P.CopyTo(P,0);f.Ground.CopyTo(Ground,0);
        Time=f.Time;ResetBudget();
    }
    public Plane Lower,Upper;
    void ObserveFlux(int i,double dt)
    {
        double q=tw[i]*Dx*dt;
        if(q==0)return;
        int j=q>0?i:i+1;
        double z=(i%Z+1)*Dz;
        if(z==600)Lower.Add(q,T[j],T[j]-Base(j%Z));
        if(z==1200)Upper.Add(q,T[j],T[j]-Base(j%Z));
    }
    public double Peak,MinW,PeakAt,PeakX,PeakZ,PeakCentre,LowMax,LowMin,PeakReturn,
        Onset=-1,AfterPeak,AfterTime,Reach,MaxLow,MostInflow,Windward,Lee,PeakAcceleration,PriorMax;
    public int PeakCells;
    void ResetObservations()
    {
        LowPlane=Lower=Upper=default;
        Peak=MinW=PeakAt=PeakX=PeakZ=PeakCentre=LowMax=LowMin=PeakReturn=0;
        AfterPeak=AfterTime=Reach=MaxLow=MostInflow=Windward=Lee=PeakAcceleration=0;
        Onset=-1;PeakCells=0;
        // Acceleration uses the velocity at the interval boundary, even on rollback.
        PriorMax=W.Max();
    }
    double Low(int x)
    {
        double sum=0;
        for(int i=0;i<300/Dz;i++)sum+=U[x*Z+Floor[x]+i];
        return sum*Dz/300;
    }
    (int count,double centre) Span(int i)
    {
        double sum=0,weight=0;
        int count=0;
        for(int j=i;j>=0&&W[j]>=.5*W[i];j-=Z)Include(j);
        for(int j=i+Z;j<N&&W[j]>=.5*W[i];j+=Z)Include(j);
        void Include(int j){count++;sum+=W[j]*Local(j/Z);weight+=W[j];}
        return (count,weight>0?sum/weight:0);
    }
    public void PeakCheck(double dt)
    {
        int m=0;
        for(int i=0;i<N;i++)
        {
            if(W[i]>W[m])m=i;
            MinW=Min(MinW,W[i]);
            if(W[i]>.01)Reach=Max(Reach,(i%Z+1)*Dz);
            if(S.Kind=="ridge")
            {
                double x=Local(i/Z);
                if(x>=1500&&x<3000)Windward=Max(Windward,W[i]);
                if(x>=3000&&x<4500)Lee=Min(Lee,W[i]);
            }
        }
        if(W[m]>Peak)
        {
            Peak=W[m];PeakAt=Time;PeakX=Local(m/Z);PeakZ=(m%Z+1)*Dz;
            (PeakCells,PeakCentre)=Span(m);
        }
        PeakAcceleration=Max(PeakAcceleration,(W[m]-PriorMax)/dt);PriorMax=W[m];
        if(Time>S.Off&&W[m]>AfterPeak){AfterPeak=W[m];AfterTime=Time;}
        if(Onset<0&&W[m]>.01)Onset=Time;
        LowMax=Max(LowMax,Low(X/2-1)); LowMin=Min(LowMin,Low(X/2-1));
        for(int x=0;x<X-1;x++)MaxLow=Max(MaxLow,Abs(Low(x)));
        for(int z=(int)(300/Dz);z<Z;z++)PeakReturn=Min(PeakReturn,U[(X/2-1)*Z+z]);
        int edge=(int)Round(S.Patch*.5/Dx);
        MostInflow=Max(MostInflow,(Low(X/2-1-edge)-Low(X/2-1+edge))*.5);
    }
}
