sealed partial class Slice
{
    // Limit antidiffusive exchanges against simultaneous outgoing and
    // incoming corrections. delta is still the uncommitted donor increment.
    double[] ax=[],az=[],plus=[],minus=[];
    public long ExtraBytes=>32L*ax.Length;
    public long Proposals,Limited,Blocked,BuildTicks,ApplyTicks;
    public double Diff300,C300,C600,C1200,GrossCorrection;
    public Plane LowPlane;
    void InitializeTransfer()
    {
        if(S.FixedLand)
            for(int x=0;x<X;x++)if(Abs(Local(x))>12000)Input[x]=0;
        if(S.Method==0)return;
        ax=new double[N];az=new double[N];plus=new double[N];minus=new double[N];
    }
    void ObserveLower(int i,double dt)
    {
        if(tw[i]==0||(i%Z+1)*Dz!=300)return;
        int j=tw[i]>0?i:i+1;
        LowPlane.Add(tw[i]*Dx*dt,T[j],T[j]-Base(j%Z));
    }
    double Slope(int i,int stride)
    {
        if(stride==1 ? i%Z<=Floor[i/Z]||!Up(i) : i<Z||!East(i-Z)||!East(i))return 0;
        double a=T[i]-T[i-stride],b=T[i+stride]-T[i];
        if(a*b<=0)return 0;
        return CopySign(Min(.5*Abs(a+b),2*Min(Abs(a),Abs(b))),a);
    }
    double Offer(int i,int stride,double f)
    {
        int j=i+stride;
        double q=.5*Abs(f)*(S.Method==1 ? S.Slope*.001*Dz : (1-Abs(f))*Slope(f>0?i:j,stride));
        if(q>0){minus[i]+=q;plus[j]+=q;}
        else{plus[i]-=q;minus[j]-=q;}
        return q;
    }
    void Exchange(int i,int j,double q)
    {
        double ratio=q>0?Min(minus[i],plus[j]):Min(plus[i],minus[j]);
        double increment=ratio*q;
        delta[i]-=increment;delta[j]+=increment;
        if(!Trace)return;
        Proposals++;
        if(ratio<1)Limited++;
        if(ratio==0)Blocked++;
        double heat=increment*Rho*Cp*Dx*Dz;
        GrossCorrection+=Abs(heat);
        if(j!=i+1)return;
        double h=(i%Z+1)*Dz;
        if(h==300)C300+=heat;
        if(h==600)C600+=heat;
        if(h==1200)C1200+=heat;
    }
    void Reconstruct(double dt)
    {
        long start=Trace?GetTimestamp():0;
        Array.Clear(plus);Array.Clear(minus);
        for(int i=0;i<N;i++)
        {
            ax[i]=S.Method==2&&U[i]!=0?Offer(i,Z,U[i]*(dt/Dx)):0;
            az[i]=W[i]!=0?Offer(i,1,W[i]*(dt/Dz)):0;
        }
        long mid=Trace?GetTimestamp():0;
        for(int i=0;i<N;i++)
        {
            if(plus[i]==0&&minus[i]==0)continue;
            double lo=T[i],hi=T[i],lowState=T[i]+delta[i];
            void Include(int j){lo=Min(lo,T[j]);hi=Max(hi,T[j]);}
            if(East(i))Include(i+Z);
            if(i>=Z&&East(i-Z))Include(i-Z);
            if(Up(i))Include(i+1);
            if(i%Z>Floor[i/Z])Include(i-1);
            if(plus[i]>0)plus[i]=Min(1,Max(0,hi-lowState)/plus[i]);
            if(minus[i]>0)minus[i]=Min(1,Max(0,lowState-lo)/minus[i]);
        }
        for(int i=0;i<N;i++)
        {
            if(ax[i]!=0)Exchange(i,i+Z,ax[i]);
            if(az[i]!=0)Exchange(i,i+1,az[i]);
        }
        if(Trace){BuildTicks+=mid-start;ApplyTicks+=GetTimestamp()-mid;}
    }

    internal void Prescribed(double dt)
    {
        Ledger ledger=new();
        RequireSolenoidal(dt);
        Transport(dt,ref ledger);
    }
    void RequireSolenoidal(double dt)
    {
        U.CopyTo(tu,0);W.CopyTo(tw,0);
        if(Boundary(dt)>.85||WorstDiv>1e-10)throw new ArithmeticException("prescribed velocity");
    }
}
