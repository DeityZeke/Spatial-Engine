enum Scheme { T0,T1,T2 }

// One owner per scalar. Speed samples are never interpreted as transport without a face contract.
sealed class Scalar
{
    readonly ScalarFlux flux;
    readonly double[] values;
    public ReadOnlySpan<double> Values=>values;
    public long StateBytes=>8L*values.Length;
    public long ScratchBytes=>StateBytes+flux.ExtraBytes;
    public Scalar(SectionGrid grid,ReadOnlySpan<double> initial,Scheme scheme,double? referenceGradient=null)
    {
        if(initial.Length!=grid.N)throw new ArgumentException("scalar shape");
        for(int i=0;i<grid.N;i++)
            if(!double.IsFinite(initial[i])||(!grid.Air(i)&&initial[i]!=0))throw new ArgumentException("initial support");
        values=initial.ToArray();
        flux=new(grid,values,new double[grid.N],scheme,referenceGradient);
    }
    public void Advance(Movement movement)=>movement.Apply(flux);
}

// Bind one scalar and its increment scratch. The section reuses scratch after pressure.
// T1 requires a constant vertical reference gradient in scalar units per metre.
sealed class ScalarFlux
{
    internal readonly SectionGrid Grid;
    readonly int N,Z,method;
    readonly double Dx,Dz,gradient,density,capacity;
    readonly bool Trace;
    readonly double[] T,delta;
    readonly double[] ax=[],az=[],plus=[],minus=[];
    public long ExtraBytes=>32L*ax.Length;
    public long Proposals,Limited,Blocked,BuildTicks,ApplyTicks;
    public double C300,C600,C1200,GrossCorrection;
    internal void ResetMeasurements()
    {
        Proposals=Limited=Blocked=BuildTicks=ApplyTicks=0;
        C300=C600=C1200=GrossCorrection=0;
    }

    internal ScalarFlux(SectionGrid grid,double[] values,double[] increment,Scheme scheme,double? referenceGradient,
        bool trace=false,double density=1,double capacity=1)
    {
        if(scheme is <Scheme.T0 or >Scheme.T2||(scheme==Scheme.T1)!=referenceGradient.HasValue||
            !double.IsFinite(referenceGradient??0)||values.Length!=grid.N||increment.Length!=grid.N||values==increment)
            throw new ArgumentException("scalar scheme or workspace");
        Grid=grid;N=grid.N;Z=grid.Z;Dx=grid.Dx;Dz=grid.Dz;
        T=values;delta=increment;method=(int)scheme;gradient=referenceGradient??0;
        Trace=trace;this.density=density;this.capacity=capacity;
        if(method==0)return;
        ax=new double[N];az=new double[N];plus=new double[N];minus=new double[N];
    }
    bool East(int i)=>Grid.East(i);
    bool Up(int i)=>Grid.Up(i);

    // Called after validation by Movement. The atmosphere keeps its fused donor/observer loop.
    internal void Advance(double[] u,double[] w,double dt)
    {
        Array.Clear(delta);
        for(int i=0;i<N;i++)
        {
            if(u[i]!=0)PairFlux.Move(T,delta,i,i+Z,u[i]*(dt/Dx));
            if(w[i]!=0)PairFlux.Move(T,delta,i,i+1,w[i]*(dt/Dz));
        }
        if(method!=0)Reconstruct(u,w,dt);
        for(int i=0;i<N;i++)T[i]+=delta[i];
    }
    double Slope(int i,int stride)
    {
        if(!Grid.Centered(i,stride))return 0;
        double a=T[i]-T[i-stride],b=T[i+stride]-T[i];
        if(a*b<=0)return 0;
        return CopySign(Min(.5*Abs(a+b),2*Min(Abs(a),Abs(b))),a);
    }
    double Offer(int i,int stride,double f)
    {
        int j=i+stride;
        double q=.5*Abs(f)*(method==1 ? gradient*Dz : (1-Abs(f))*Slope(f>0?i:j,stride));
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
        double heat=increment*density*capacity*Dx*Dz;
        GrossCorrection+=Abs(heat);
        if(j!=i+1)return;
        double h=(i%Z+1)*Dz;
        if(h==300)C300+=heat;
        if(h==600)C600+=heat;
        if(h==1200)C1200+=heat;
    }
    internal void Reconstruct(double[] U,double[] W,double dt)
    {
        long start=Trace?GetTimestamp():0;
        Array.Clear(plus);Array.Clear(minus);
        for(int i=0;i<N;i++)
        {
            ax[i]=method==2&&U[i]!=0?Offer(i,Z,U[i]*(dt/Dx)):0;
            az[i]=W[i]!=0?Offer(i,1,W[i]*(dt/Dz)):0;
        }
        long mid=Trace?GetTimestamp():0;
        for(int i=0;i<N;i++)
        {
            if(plus[i]==0&&minus[i]==0)continue;
            double lo=T[i],hi=T[i],lowState=T[i]+delta[i];
            void Include(int j){lo=Min(lo,T[j]);hi=Max(hi,T[j]);}
            if(Grid.Terrain)
            {
                int x=i/Z,z=i-x*Z;
                if(x+1<Grid.X&&z>=Grid.Floor(x+1))Include(i+Z);
                if(x>0&&z>=Grid.Floor(x-1))Include(i-Z);
                if(z+1<Z)Include(i+1);
                if(z>Grid.Floor(x))Include(i-1);
            }
            else
            {
                if(East(i))Include(i+Z);
                if(i>=Z&&East(i-Z))Include(i-Z);
                if(Up(i))Include(i+1);
                if(i%Z>0&&Up(i-1))Include(i-1);
            }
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

}
