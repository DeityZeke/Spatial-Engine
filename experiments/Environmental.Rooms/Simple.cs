namespace Rooms;

// Two mixed donors per room ordered lower then upper. Mixed mode projects both
// donors back to their room mean. No pressure iteration or retained momentum.
sealed class Simple(string mode,double dt,bool reverse=false):Pair
{
    const double Volume=7.5;
    readonly double[] t=new double[4],m=new double[4];
    public long Payload=>64;
    double speed;
    public State Read()=>new(.5*(t[0]+t[1]),.5*(t[2]+t[3]),t[1]-t[0],t[3]-t[2],m[0]+m[1],m[2]+m[3],m[2],speed,double.NaN);

    public Exchange Step(int width,double watts,double rate)
    {
        Span<double> heat=stackalloc double[4],mass=stackalloc double[4];
        heat.Clear();
        mass.Clear();
        // Integral on each side of a mid-door neutral plane. Density proxy
        // uses the room means, while scalar transport keeps the donor layers.
        double contrast=(t[0]+t[1]-t[2]-t[3])*.5;
        double q=.6*(width*.5)*(2.0/3)*Math.Sqrt(2*9.81*Math.Abs(contrast)/293.15);
        double volume=q*dt;
        int hot=contrast>=0?0:2, cool=2-hot;
        Exchange x=default;
        x.Forward=x.Back=volume;
        x.High=hot==0?volume:-volume;
        x.Low=-x.High;
        speed=width==0?0:q/(width*.5);
        int source=reverse?2:0;
        for(int j=0;j<4;j+=2)
        {
            // Equal vertical counter-transfer represents an unresolved plume
            // and entrainment. Assign a 1 m² passage and a buoyancy velocity scale.
            double mix=mode=="mixed"?0:dt*.6*Math.Sqrt(2*9.81*1.25*Math.Max(t[j]-t[j+1],0)/293.15);
            double fraction=mix/Volume;
            double conduction=dt*.01*6/1.25/Volume;
            if(!(fraction+volume/Volume+conduction<1)) throw new InvalidDataException("layer stability");
            heat[j]-=(fraction+conduction)*(t[j]-t[j+1]);
            heat[j+1]+=(fraction+conduction)*(t[j]-t[j+1]);
            mass[j]-=fraction*(m[j]-m[j+1]);
            mass[j+1]+=fraction*(m[j]-m[j+1]);
        }
        // Upper branch out of hot room, lower return. Internal legs maintain volume.
        Span<int> loop=stackalloc int[]{hot,hot+1,cool+1,cool};
        for(int k=0;k<4;k++)
        {
            int i=loop[k],j=loop[(k+1)%4];
            double temp=volume/Volume*t[i], amount=volume/Volume*m[i];
            heat[i]-=temp; heat[j]+=temp;
            mass[i]-=amount; mass[j]+=amount;
            if(i<2 && j>=2) { x.HeatAB=volume*1206*t[i]; x.SmokeAB=amount; }
            if(i>=2 && j<2) { x.HeatBA=volume*1206*t[i]; x.SmokeBA=amount; }
        }
        // Optimistic instantaneous plume delivery vs matched floor deposition.
        int inlet=source+(mode=="layers"?1:0);
        heat[inlet]+=dt*watts/(1206*Volume);
        mass[inlet]+=dt*rate;
        for(int i=0;i<4;i++)
        {
            t[i]+=heat[i];
            m[i]+=mass[i];
            if(!(t[i]>=-1e-10 && m[i]>=-1e-10)) throw new InvalidDataException("negative layer");
        }
        if(mode=="mixed")
            for(int i=0;i<4;i+=2)
            {
                t[i]=t[i+1]=.5*(t[i]+t[i+1]);
                m[i]=m[i+1]=.5*(m[i]+m[i+1]);
            }
        return x;
    }
}
