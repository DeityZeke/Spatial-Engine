sealed partial class Slice
{
    // C solves -laplacian(phi)=-div(v*). B integrates independent cut corrections.
    void Solve()
    {
        if(Vertical)
        {
            for(int i=0;i<N;i++)phi[i]=delta[i]=-Div(tu,tw,i);
            factor!.Solve(phi);
        }
        else
        {
            phi[0]=0;
            for(int x=0;x<X-1;x++)
            {
                double sum=0;
                int k=Max(Floor[x],Floor[x+1]);
                for(int z=k;z<Z;z++)sum+=tu[x*Z+z];
                delta[x]=sum/(Z-k);
                phi[x+1]=phi[x]+delta[x]*Dx;
            }
        }
    }
    void Correct(double dt,ref Ledger l)
    {
        double mean=0;
        for(int i=0;i<N;i++)
        {
            if(!Air(i))continue;
            int x=i/Z;
            if(East(i))
            {
                double a=tu[i];
                tu[i]+=Vertical?(phi[i]-phi[i+Z])/Dx:-delta[x];
                if(Trace){l.Projection+=Diff(tu[i],a);l.ConstraintX+=tu[i]-a;}
            }
            if(Vertical&&Up(i))
            {
                double a=tw[i];tw[i]+=(phi[i]-phi[i+1])/Dz;
                if(Trace){l.Projection+=Diff(tw[i],a);l.ConstraintZ+=tw[i]-a;}
            }
            mean+=P[i]=Rho*(Vertical?phi[i]/dt:head[i]+phi[x]/dt);
        }
        for(int i=0;i<N;i++)if(Air(i))P[i]-=mean/Active;
        if(!Vertical)
        {
            for(int x=0;x<X;x++)
            {
                double y=0,cut=0;
                for(int z=Floor[x];z<Z;z++)
                {
                    int i=x*Z+z;
                    y-=(tu[i]-Left(tu,i))*Dz/Dx;
                    cut+=tu[i];
                    tw[i]=z==Z-1?0:y;
                    if(Trace){l.Diagnosis+=Diff(tw[i],W[i]);l.ConstraintZ+=tw[i]-W[i];}
                }
                WorstPressure=Max(WorstPressure,Abs(cut)*dt/Dx);
                WorstDiv=Max(WorstDiv,Abs(y)*dt/Dz);
            }
        }
        else if(Trace)
        {
            // Apply the operator independently, including the removed gauge row.
            for(int i=0;i<N;i++)if(Air(i))
            {
                double r=-delta[i];
                if(East(i))r+=(phi[i]-phi[i+Z])/(Dx*Dx);
                if(i>=Z&&East(i-Z))r+=(phi[i]-phi[i-Z])/(Dx*Dx);
                if(Up(i))r+=(phi[i]-phi[i+1])/(Dz*Dz);
                if(i>0&&Up(i-1))r+=(phi[i]-phi[i-1])/(Dz*Dz);
                WorstPressure=Max(WorstPressure,Abs(r)*dt);
            }
        }
    }
    public void Project(double[] a,double[] b)
    {
        a.CopyTo(tu,0);b.CopyTo(tw,0);
        Ledger l=new(); Solve();Correct(1,ref l);
        tu.CopyTo(a,0);tw.CopyTo(b,0);
    }
    double Boundary(double dt)
    {
        double max=0;
        for(int i=0;i<N;i++)
        {
            if((!East(i)&&tu[i]!=0)||(!Up(i)&&tw[i]!=0))throw new ArithmeticException("wall");
            WorstDiv=Max(WorstDiv,Abs(Div(tu,tw,i))*dt);
            max=Max(max,dt*((Max(0,tu[i])+Max(0,-Left(tu,i)))/Dx+
                (Max(0,tw[i])+Max(0,-Below(tw,i)))/Dz));
        }
        return max;
    }
}
