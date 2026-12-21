sealed partial class Slice
{
    public double K=>S.Coefficient;
    public long ViscousTicks,ThermalTicks,RetryTicks;
    public double Diff600,Diff1200,InternalHeat,InternalMix;
    public double Weight(double dt)=>2*K*dt*(1/(Dx*Dx)+1/(Dz*Dz));

    // Dual graph on open parallel faces for momentum, primal graph for heat.
    // Scratch is dead between predict and pressure, and again after transport.
    public enum Field { Thermal,Horizontal,Vertical }
    internal void Diffuse(double[] values,Field field,double dt,ref Ledger ledger)
    {
        if(!(dt>0&&Weight(dt)<=.85))throw new ArithmeticException("diffusion step");
        bool thermal=field==Field.Thermal;
        bool Open(int i)=>field switch{Field.Horizontal=>East(i),Field.Vertical=>Up(i),_=>Air(i)};
        double Value(int i)=>thermal?values[i]-Base(i%Z):values[i];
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
                ledger.Viscous+=Diff(values[i],old);
                if(field==Field.Horizontal)ledger.MixX+=delta[i];
                else ledger.MixZ+=delta[i];
            }
        }
    }
}
