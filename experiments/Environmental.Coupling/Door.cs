namespace Rooms;

readonly record struct Port(int I,int J,int Color,bool High);

// One oriented tree edge. The west room owns the shared normal velocity.
sealed class Door(int l,int r,Zone a,Zone b,int x,int y,int start,int columns)
{
    public readonly int L=l,R=r;
    public readonly Port[] Faces=new Port[32];
    public int Count;
    public Exchange Flux;
    public double PeakNormal;
    public int Mask(int width)=>((1<<Math.Min(width*2,columns))-1)<<start;

    public void Change(int width)
    {
        for(int p=0;p<Count;p++)
        {
            int j=Faces[p].J;
            if(a!=b) b.U[j-1]=b.NextU[j-1]=0;
        }
        Count=0;
        for(int z=start;z<start+Math.Min(width*2,columns);z++)
        for(int h=0;h<8;h++)
            Faces[Count++]=new(a.At(x+11,h,z),b.At(y,h,z),(11+h+z)&1,h>=4);
    }

    public void PredictHalo()
    {
        for(int p=0;p<Count;p++)
        {
            var (i,j,_,_)=Faces[p];
            a.U[i+1]=b.U[j]; a.V[i+1]=b.V[j]; a.W[i+1]=b.W[j];
            b.U[j-1]=a.U[i]; b.V[j-1]=a.V[i]; b.W[j-1]=a.W[i];
            if(p<8) a.W[i+1-a.Plane]=b.W[j-b.Plane];
        }
    }

    public void Normal(bool predicted)
    {
        var u=predicted?a.NextU:a.U;
        var v=predicted?b.NextU:b.U;
        for(int p=0;p<Count;p++) v[Faces[p].J-1]=u[Faces[p].I];
    }

    public void Copy(int color)
    {
        for(int p=0;p<Count;p++)
        {
            var (i,j,c,_)=Faces[p];
            if(color<0||color!=c) a.P[i+1]=b.P[j];
            if(color<0||color==c) b.P[j-1]=a.P[i];
        }
    }

    // Only the owner and its own copy of the halo are read.
    public double Mean(bool final)
    {
        double sum=0;
        for(int p=0;p<Count;p++)
        {
            int i=Faces[p].I;
            sum+=final?a.U[i]:a.NextU[i]+a.P[i]-a.P[i+1];
        }
        return sum/Count;
    }

    public void Shift(double west,double east)
    {
        for(int p=0;p<Count;p++)
        {
            a.P[Faces[p].I+1]+=east;
            if(west!=0) b.P[Faces[p].J-1]+=west;
        }
    }

    // S policies do not request the current neighbor pressure. Project only
    // the agreed final normal face onto zero total throughflow before transport.
    public void BalanceNormal()
    {
        double mean=Mean(true);
        for(int p=0;p<Count;p++) a.U[Faces[p].I]-=mean;
    }

    public void Transfer()
    {
        const double dt=.1,h=.25,capacity=1206*h*h*h;
        Exchange e=default;
        PeakNormal=0;
        for(int p=0;p<Count;p++)
        {
            var (i,j,_,high)=Faces[p];
            PeakNormal=Math.Max(PeakNormal,Math.Abs(a.U[i]));
            double volume=a.U[i]*dt*h*h;
            double energy=1206*volume*(volume>0?a.T[i]:b.T[j]);
            double diffusion=1206*.01*dt*h*(a.T[i]-b.T[j]);
            double smoke=volume/(h*h*h)*(volume>0?a.M[i]:b.M[j]);
            a.Heat[i]-=(energy+diffusion)/capacity;
            b.Heat[j]+=(energy+diffusion)/capacity;
            a.Mass[i]-=smoke;
            b.Mass[j]+=smoke;
            if(high) e.High+=volume;
            else e.Low+=volume;
            if(volume>0)
            {
                e.Forward+=volume; e.HeatAB+=energy; e.SmokeAB+=smoke;
            }
            else
            {
                e.Back-=volume; e.HeatBA-=energy; e.SmokeBA-=smoke;
            }
            e.Conduct+=diffusion;
        }
        Flux=e;
    }
}
