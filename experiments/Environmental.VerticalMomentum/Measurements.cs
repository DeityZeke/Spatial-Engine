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
    public double Read(Case s,double east,double asl)
    {
        double x=east-s.Origin;
        if(x< -s.Extent*.5||x>=s.Extent*.5||x< -s.Width*.5||x>=s.Width*.5||asl<0||asl>=s.Lid)
            throw new ArgumentOutOfRangeException();
        int i=(int)((x+s.Width*.5)/s.Dx)*(int)(s.Lid/s.Dz)+(int)(asl/s.Dz);
        if(s.Kind=="ridge"&&asl<s.Dz*Round(Max(0,600*(1-Abs(((int)((x+s.Width*.5)/s.Dx)+.5)*s.Dx-s.Width*.5-3000)/1500))/s.Dz,MidpointRounding.AwayFromZero))
            throw new ArgumentException("solid");
        return T[i];
    }
}
sealed partial class Slice
{
    public Frame Publish()=>new(Time,[..U],[..W],[..T],[..P],[..Ground]);
    public void Load(Frame f)
    {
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
    public object Snapshot()
    {
        int m=Array.IndexOf(W,W.Max());
        var (count,centre)=W[m]>0?Span(m):(0,0d);
        double lo=Low(X/2-1),ret=0;
        for(int z=(int)(300/Dz);z<Z;z++)ret=Min(ret,U[(X/2-1)*Z+z]);
        return new {Time,max=W[m],min=W.Min(),z=(m%Z+1)*Dz,centre,width=count*Dx,lo,ret,
            KE,HeatError,EnergyError,WorstDiv,Lower,Upper,Work,External};
    }
    public void Track(TextWriter file)
    {
        double mx=0,mxx=0,weight=0,q300=0,q600=0,q900=0,anomaly=0,ret=0;
        int rising=0;
        for(int x=0;x<X;x++)
        {
            int i=x*Z;
            double At(int height)=>W[i+(int)(height/Dz)-1];
            q300+=Max(At(300),0)*Dx;q600+=Max(At(600),0)*Dx;q900+=Max(At(900),0)*Dx;
            if(At(600)>.01)rising++;
            for(int z=Floor[x];z<Floor[x]+300/Dz;z++)
                anomaly+=(T[i+z]-Base(z))*Dz/300/X;
            for(int z=Floor[x];z<Z;z++)if(W[i+z]>.01)
            {
                double w=W[i+z];mx+=Local(x)*w;mxx+=Local(x)*Local(x)*w;weight+=w;
            }
        }
        for(int z=(int)(300/Dz);z<Z;z++)ret=Min(ret,U[(X/2-1)*Z+z]);
        int mid=X/2*Z;
        string centre=weight>0?(mx/weight).ToString():"";
        string rms=weight>0?Sqrt(Max(0,mxx/weight-Pow(mx/weight,2))).ToString():"";
        file.WriteLine($"{S.Id},{(Vertical?"C":"B")},{Time},{centre},{rms},{q300},{q600},{q900},{anomaly},{P[mid]-P[mid-Z]},{W.Max()},{Low(X/2-1)},{ret},{(double)rising/X}");
    }
    public void Profiles(TextWriter file)
    {
        for(int z=0;z<Z;z++)
        {
            var abs=new List<double>();var spans=new List<int>();
            double umin=0,umax=0,up=0,down=0,wmax=0,wmin=0,anom=0;
            int rising=0,sinking=0,span=0;
            for(int x=0;x<X;x++)
            {
                int i=x*Z+z;
                if(!Air(i))continue;
                double f=W[i];
                abs.Add(Abs(f));
                anom+=T[i]-Base(z);
                umin=Min(umin,U[i]);umax=Max(umax,U[i]);wmax=Max(wmax,f);wmin=Min(wmin,f);
                if(f>.01){rising++;span++;}
                else if(span>0){spans.Add(span);span=0;}
                if(f<-.01)sinking++;
                up+=Max(f,0)*Dx;down+=Max(-f,0)*Dx;
            }
            if(span>0)spans.Add(span);
            abs.Sort();int n=abs.Count;
            double Q(double f)=>abs[(int)Ceiling(f*n)-1];
            file.WriteLine($"{S.Id},{(Vertical?"C":"B")},{Time},{(z+1)*Dz},{n},{umin},{umax},{U[(X/2-1)*Z+z]},{wmin},{wmax},{Q(.5)},{Q(.95)},{Q(.99)},{up},{down},{up-down},{(double)rising/n},{(double)sinking/n},{string.Join('|',spans)},{anom/n}");
        }
    }
}
