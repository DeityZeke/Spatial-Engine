namespace Rooms;

readonly record struct State(double A,double B,double ContrastA,double ContrastB,
    double MassA,double MassB,double LowB,double Speed,double PressureSpan);

struct Exchange
{
    // Per step, positive direction from A to B. Gross entries are magnitudes.
    public double Forward,Back,High,Low,HeatAB,HeatBA,Conduct,SmokeAB,SmokeBA;
    public readonly double Energy=>HeatAB-HeatBA+Conduct;
    public readonly double Mass=>SmokeAB-SmokeBA;
    public void Accumulate(in Exchange x)
    {
        Forward+=x.Forward; Back+=x.Back; High+=x.High; Low+=x.Low;
        HeatAB+=x.HeatAB; HeatBA+=x.HeatBA; Conduct+=x.Conduct;
        SmokeAB+=x.SmokeAB; SmokeBA+=x.SmokeBA;
    }
}

interface Pair
{
    Exchange Step(int width,double watts,double rate);
    State Read();
    long Payload {get;}
    int Sweeps=>0;
    long Bytes=>0;
    double Divergence=>0;
}

sealed class Resolved : Pair
{
    readonly Block a,b;
    readonly bool split,reverse;
    readonly int n,b0,scale;
    readonly double dt,h,capacity;
    readonly record struct Port(int Left,int Right,bool High);
    readonly Port[] ports;
    int count,previous=-1;
    public int Sweeps {get;private set;}
    public long Bytes {get;private set;}
    public double Divergence {get;private set;}
    public long Payload=>a.Payload+(split?b.Payload:0)+12L*ports.Length;

    public Resolved(bool partition,double step,bool mirror=false,int cellsPerMetre=4,double warm=0)
    {
        split=partition; reverse=mirror; scale=cellsPerMetre;
        n=3*scale; dt=step; h=1.0/scale; capacity=1206*h*h*h;
        a=new(split?n:2*n,5*scale/2,2*scale,h,dt);
        b=split?new(n,a.Y,a.Z,h,dt):a;
        b0=split?0:n;
        ports=new Port[2*scale*scale];
        if(warm!=0)
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            for(int x=0;x<n;x++) a.T[a.At(x,y,z)]=warm;
    }

    void Change(int width)
    {
        previous=width;
        // Width is specified in half metres. Deleted faces cannot retain normal momentum.
        int span=width*scale/2;
        a.Configure(0,n,span);
        if(split) b.Configure(n,n,span);
        if(split)
            for(int p=0;p<count;p++)
            {
                int i=ports[p].Right-1;
                b.U[i]=b.NextU[i]=0;
            }
        count=0;
        for(int z=scale/2;z<scale/2+span;z++)
        for(int y=0;y<2*scale;y++)
            ports[count++]=new(a.At(n-1,y,z),b.At(b0,y,z),y>=scale);
    }

    // Cross-domain stencil inputs. Include the low-z tangential edge of the aperture.
    void MomentumBoundary()
    {
        for(int p=0;p<count;p++)
        {
            var (i,j,_)=ports[p];
            a.U[i+1]=b.U[j];
            a.V[i+1]=b.V[j];
            a.W[i+1]=b.W[j];
            b.U[j-1]=a.U[i];
            b.V[j-1]=a.V[i];
            b.W[j-1]=a.W[i];
            if(p<2*scale) a.W[i+1-a.Plane]=b.W[j-b.Plane];
        }
        if(count>0) Bytes+=8L*(6*count+2*scale);
    }

    void PressureBoundary()
    {
        for(int p=0;p<count;p++)
        {
            var (i,j,_)=ports[p];
            a.P[i+1]=b.P[j];
            b.P[j-1]=a.P[i];
        }
        Bytes+=16L*count;
    }

    void Project()
    {
        a.BeginPressure();
        if(split)
        {
            for(int p=0;p<count;p++) b.NextU[ports[p].Right-1]=a.NextU[ports[p].Left];
            Bytes+=8L*count;
            b.BeginPressure();
            PressureBoundary();
        }
        // Both sealed incompressible volumes must have zero net volume rate.
        // Relax the constant pressure difference mode after each colour pair.
        for(Sweeps=1;Sweeps<=400;Sweeps++)
        {
            double err=0;
            for(int color=0;color<2;color++)
            {
                err=Math.Max(err,a.Relax(color));
                if(split)
                {
                    err=Math.Max(err,b.Relax(color));
                    PressureBoundary();
                }
            }
            if(count!=0)
            {
                double mean=0;
                for(int p=0;p<count;p++)
                {
                    int i=ports[p].Left;
                    mean+=a.NextU[i]+a.P[i]-a.P[i+1];
                }
                mean/=count;
                b.Shift(b0,mean);
                err=Math.Max(err,Math.Abs(mean));
                if(split)
                {
                    Bytes+=8;
                    // Apply the same shift to cached east samples without resending the strip.
                    for(int p=0;p<count;p++) a.P[ports[p].Left+1]+=mean;
                }
            }
            if(err<2e-8) break;
        }
        if(Sweeps>400) throw new InvalidDataException("pressure cap");
        a.Correct();
        if(split)
        {
            b.Correct();
            for(int p=0;p<count;p++) b.U[ports[p].Right-1]=a.U[ports[p].Left];
            Bytes+=8L*count;
        }
    }

    public Exchange Step(int width,double watts,double rate)
    {
        Bytes=0;
        if(width!=previous) Change(width);
        if(split) MomentumBoundary();
        a.Predict();
        if(split) b.Predict();
        Project();
        Divergence=a.TransferInterior();
        if(split) Divergence=Math.Max(Divergence,b.TransferInterior());
        if(!(Divergence<=1e-5)) throw new InvalidDataException("divergence");
        Exchange result=default;
        for(int p=0;p<count;p++)
        {
            var (i,j,high)=ports[p];
            double volume=a.U[i]*dt*h*h;
            double energy=1206*volume*(volume>0?a.T[i]:b.T[j]);
            double diffusion=1206*.01*dt*h*(a.T[i]-b.T[j]);
            double smoke=volume/(h*h*h)*(volume>0?a.M[i]:b.M[j]);
            a.Heat[i]-=(energy+diffusion)/capacity;
            b.Heat[j]+=(energy+diffusion)/capacity;
            a.Mass[i]-=smoke;
            b.Mass[j]+=smoke;
            if(high) result.High+=volume;
            else result.Low+=volume;
            if(volume>0)
            {
                result.Forward+=volume;
                result.HeatAB+=energy;
                result.SmokeAB+=smoke;
            }
            else
            {
                result.Back-=volume;
                result.HeatBA-=energy;
                result.SmokeBA-=smoke;
            }
            result.Conduct+=diffusion;
        }
        // Two B donor values and two paired deltas, conceptual packed traffic.
        if(split) Bytes+=32L*count;
        var owner=reverse?b:a;
        for(int z=scale/2;z<scale*3/2;z++)
        for(int x=scale/2;x<scale*3/2;x++)
        {
            int i=owner.At(reverse?b0+n-1-x:x,0,z);
            owner.Heat[i]+=watts*dt/(scale*scale*capacity);
            owner.Mass[i]+=rate*dt/(scale*scale);
        }
        a.Apply();
        if(split) b.Apply();
        return result;
    }

    // Diagnostic only. Visit the two layouts in the same physical order.
    public ulong Fields(StreamWriter? section,int second)
    {
        ulong hash=14695981039346656037UL;
        void Mix(double value)=>hash=unchecked((hash^BitConverter.DoubleToUInt64Bits(value))*1099511628211UL);
        for(int z=0;z<a.Z;z++)
        for(int y=0;y<a.Y;y++)
        for(int x=0;x<2*n;x++)
        {
            var owner=x<n?a:b;
            int i=owner.At(x<n?x:b0+x-n,y,z);
            Mix(owner.P[i]); Mix(owner.T[i]); Mix(owner.M[i]);
            Mix(owner.U[i]); Mix(owner.V[i]); Mix(owner.W[i]);
            if(section!=null && z==scale-1)
            {
                double u=(owner.U[i]+owner.U[i-1])/2,v=(owner.V[i]+owner.V[i-owner.Row])/2;
                section.WriteLine($"{second},{x},{y},{owner.T[i]:G7},{owner.M[i]:G7},{u:G7},{v:G7}");
            }
        }
        return hash;
    }

    public State Read()
    {
        double peak=0,lo=double.PositiveInfinity,hi=double.NegativeInfinity;
        (double mean,double contrast,double mass,double lower) ReadRoom(Block room,int start)
        {
            double sum=0,diff=0,m=0,low=0;
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            for(int x=start;x<start+n;x++)
            {
                int i=room.At(x,y,z);
                double lower=Math.Clamp(a.Y*.5-y,0,1);
                sum+=room.T[i];
                diff+=(1-2*lower)*room.T[i];
                m+=room.M[i];
                low+=lower*room.M[i];
                peak=Math.Max(peak,Math.Max(Math.Abs(room.U[i]),Math.Max(Math.Abs(room.V[i]),Math.Abs(room.W[i]))));
                lo=Math.Min(lo,room.P[i]);
                hi=Math.Max(hi,room.P[i]);
            }
            return (sum/(n*a.Y*a.Z),2*diff/(n*a.Y*a.Z),m,low);
        }
        var left=ReadRoom(a,0);
        var right=ReadRoom(b,b0);
        return new(left.mean,right.mean,left.contrast,right.contrast,left.mass,right.mass,right.lower,
            peak,count==0?double.NaN:(hi-lo)*1.2*h/dt);
    }
}
