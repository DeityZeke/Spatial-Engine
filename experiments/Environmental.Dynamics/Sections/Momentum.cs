sealed partial class Slice
{
    // Exact split increments for accepted predictions only.
    static double Diff(double a,double b)=>.5*(a-b)*(a+b);
    void Momentum(int i,int j,double f)
    {
        PairFlux.Advect(u,du,i,j,f);
        if(Vertical)PairFlux.Advect(w,dw,i,j,f);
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
}
