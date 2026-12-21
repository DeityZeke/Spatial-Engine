global using static System.Math;
global using static System.Diagnostics.Stopwatch;
global using System.Text.Json;

// Slot i is x*nz+z, positive east and upward faces. Last air cell fixes the gauge.
// Solve for the pressure impulse per density. Blocked cells have identity rows.
sealed class Pressure
{
    readonly int count, radius, stride;
    readonly double[] l;
    public long Bytes=>8L*l.Length;
    readonly SectionGrid grid;
    public Pressure(SectionGrid a)
    {
        if(!a.Terrain)throw new ArgumentException("Band factor requires connected columns with a common lid");
        grid=a;
        count=a.N-1;
        radius=a.Z;
        stride=radius+1;
        l=new double[checked(count*stride)];
        void Link(int i,int j,double h)
        {
            double g=1/(h*h);
            l[i*stride+radius]+=g;
            if(j==count)return;
            l[j*stride+radius]+=g;
            l[j*stride+radius+i-j]=-g;
        }
        for(int i=0;i<count;i++)
        {
            if(!a.Air(i)) l[i*stride+radius]=1;
            if(a.East(i)) Link(i,i+a.Z,a.Dx);
            if(a.Up(i)) Link(i,i+1,a.Dz);
        }
        for(int i=0;i<count;i++)
        {
            int lo=Max(0,i-radius),row=i*stride+radius-i;
            for(int j=lo;j<=i;j++)
            {
                int other=j*stride+radius-j;
                double sum=l[row+j];
                for(int k=lo;k<j;k++)sum-=l[row+k]*l[other+k];
                l[row+j]=i==j?Sqrt(sum):sum/l[other+j];
            }
        }
    }
    // Pressure impulse per density, no normal flux. Last cell is the gauge.
    internal void SolveVelocity(double[] east,double[] up,double[] rhs,double[] phi)
    {
        for(int i=0;i<grid.N;i++)phi[i]=rhs[i]=-grid.Div(east,up,i);
        Solve(phi);
    }
    public double Project(double[] east,double[] up,double[] rhs,double[] phi)
    {
        int n=grid.N,z=grid.Z;
        if(east.Length!=n||up.Length!=n||rhs.Length!=n||phi.Length!=n||
            east==up||east==rhs||east==phi||up==rhs||up==phi||rhs==phi)throw new ArgumentException("workspace");
        for(int i=0;i<n;i++)
            if(!double.IsFinite(east[i]+up[i])||(!grid.East(i)&&east[i]!=0)||(!grid.Up(i)&&up[i]!=0))
                throw new ArgumentException("invalid provisional face");
        SolveVelocity(east,up,rhs,phi);
        for(int i=0;i<n;i++)
        {
            if(grid.East(i))east[i]+=(phi[i]-phi[i+z])/grid.Dx;
            if(grid.Up(i))up[i]+=(phi[i]-phi[i+1])/grid.Dz;
        }
        double residual=0;
        for(int i=0;i<n;i++)residual=Max(residual,Abs(grid.Div(east,up,i)));
        return residual;
    }
    internal void Solve(double[] rhs)
    {
        rhs[count]=0;
        for(int i=0;i<count;i++)
        {
            int d=i*stride+radius;
            double f=rhs[i];
            for(int j=Max(0,i-radius);j<i;j++)f-=rhs[j]*l[d+j-i];
            rhs[i]=f/l[d];
        }
        for(int i=count-1;i>=0;i--)
        {
            int d=i*stride+radius;
            double f=rhs[i]/=l[d];
            for(int j=Max(0,i-radius);j<i;j++)rhs[j]-=l[d+j-i]*f;
        }
    }
}
