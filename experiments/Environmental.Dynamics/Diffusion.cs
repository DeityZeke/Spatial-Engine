enum Field { Thermal,Horizontal,Vertical }

// Shared capacity is one externally owned increment array. Only bind it while other stages are idle.
sealed class Diffusion
{
    readonly SectionGrid grid;
    readonly double K,slope,Rho,Cp;
    readonly double[] delta;
    readonly bool Trace;
    public double Diff300,Diff600,Diff1200,InternalMix;
    internal void ResetMeasurements()=>Diff300=Diff600=Diff1200=InternalMix=0;
    public Diffusion(SectionGrid support,double coefficient,double slopePerKm,double[] scratch,
        bool trace=false,double density=1,double capacity=1)
    {
        if(!support.Terrain||scratch.Length!=support.N||!(coefficient>=0&&double.IsFinite(coefficient+slopePerKm)))
            throw new ArgumentException("diffusion support or coefficient");
        grid=support;K=coefficient;slope=slopePerKm;delta=scratch;Trace=trace;Rho=density;Cp=capacity;
    }
    public double Weight(double dt)=>2*K*dt*(1/(grid.Dx*grid.Dx)+1/(grid.Dz*grid.Dz));
    // Dual graph on open parallel faces for momentum, primal graph for heat.
    // Scratch is dead between predict and pressure, and again after transport.
    internal void Apply(double[] values,Field field,double dt,ref Ledger ledger)
    {
        if(values==delta||values.Length!=grid.N||field is <Field.Thermal or >Field.Vertical||
            !(dt>0&&Weight(dt)<=.85))throw new ArithmeticException("diffusion step");
        int Z=grid.Z,N=grid.N;
        double Dx=grid.Dx,Dz=grid.Dz;
        bool thermal=field==Field.Thermal;
        bool Open(int i)=>field switch{Field.Horizontal=>grid.East(i),Field.Vertical=>grid.Up(i),_=>grid.Air(i)};
        double Value(int i)=>thermal?values[i]-slope*.001*((i%Z+.5)*Dz):values[i];
        void Pair(int i,int j,double fraction)
        {
            double q=(Value(i)-Value(j))*fraction;
            delta[i]-=q;
            delta[j]+=q;
            if(thermal&&Trace)
            {
                double joules=q*Rho*Cp*Dx*Dz;
                InternalMix+=Abs(joules);
                if(j==i+1)
                {
                    double z=(i%Z+1)*Dz;
                    if(z==300)Diff300+=joules; if(z==600)Diff600+=joules;
                    if(z==1200)Diff1200+=joules;
                }
            }
        }
        Array.Clear(delta);
        double rx=K*dt/(Dx*Dx),rz=K*dt/(Dz*Dz);
        for(int i=0;i<N;i++)if(Open(i))
        {
            if(i+Z<N&&Open(i+Z))Pair(i,i+Z,rx);
            if(i%Z+1<Z&&Open(i+1))Pair(i,i+1,rz);
        }
        for(int i=0;i<N;i++)
        {
            double old=values[i];
            values[i]+=delta[i];
            if(!thermal&&Trace)
            {
                ledger.Viscous+=(.5*(values[i]-old)*(values[i]+old));
                if(field==Field.Horizontal)ledger.MixX+=delta[i];
                else ledger.MixZ+=delta[i];
            }
        }
    }
}
