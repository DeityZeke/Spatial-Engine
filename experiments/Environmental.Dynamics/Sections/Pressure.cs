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
    public Pressure(Slice a)
    {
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
