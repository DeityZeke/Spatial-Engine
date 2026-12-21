using static System.Math;
namespace IslandLab;

sealed partial class Atmosphere
{
    public static (double East,double North,double Up) SolarVector(double seconds)
    {
        double hour=seconds*2*PI/86400;
        return (Cos(hour),-Sin(hour)*Sin(.35),Sin(hour)*Cos(.35));
    }

    void Heat(double dt)
    {
        double beam=S.Sun ? 900*Max(0,SolarVector(Time+.5*dt).Up) : 0;
        Solar+=beam*dt;
        for(int j=0;j<m;j++)
        {
            int i=floor[j];
            var slab=Terrain.Surface[(int)Type[j]];
            double input=Sunlight[j]=beam*slab.Absorption;
            double cooling=S.Sun ? S.Offset+6*(Ground[j]-SurfaceReference(Bottom[j]*dz)) : 0;
            // Extrapolate lowest cell to surface height with the initial lapse.
            double air=Theta[i]-Background(Height(Bottom[j]));
            if(LayerCount==2) air=.5*(air+Theta[i+m]-Background(Height(Bottom[j]+1)));
            double transfer=slab.Exchange*(Ground[j]-SurfaceReference(Bottom[j]*dz)-
                air);
            Ground[j]=slab.Flux(Ground[j],input-cooling-transfer,dt);
            for(int h=0;h<LayerCount;h++) Theta[i+h*m]+=transfer*dt/(mass*Cp*LayerCount);
            if(Trace!=null) Trace.Slab(j,dt,input,cooling,transfer);
            Sensible+=transfer*dt/m;
            Loss+=cooling*dt/m;
            Reflected+=(beam-input)*dt/m;
        }
    }

    // Approximate mixing ratio over liquid. Background pressure in Pa is for saturation only.
    public static double Saturation(double kelvin,double z)
    {
        double c=kelvin-273.15;
        double e=611.2*Exp(17.67*c/(c+243.5));
        return .622*e/(101325*Exp(-z/8400)-e);
    }
    public static double Evaporate(Slab slab,double store,double temp,double z,double q,double wind,double dt)
        => Min(store,dt*slab.Wetness*(.0025+.0009*wind)*Rho*Max(0,Saturation(temp,z)-q));

    // Root of q - amount = qsat(T + Lv amount/cp). Negative amount evaporates cloud.
    public static double Adjust(double temp,double z,double q,double liquid,Stats? stats=null)
    {
        double diff=q-Saturation(temp,z);
        if(diff<=0 && liquid==0) return 0;
        double lo=diff>0?0:-Min(liquid,-diff), hi=diff>0?diff:0;
        if(diff<0 && q-lo<=Saturation(temp+lo*Latent/Cp,z)) return lo;
        if(stats!=null) stats.Bisections+=30;
        for(int k=0;k<30;k++)
        {
            double a=.5*(lo+hi);
            if(q-a>Saturation(temp+a*Latent/Cp,z)) lo=a; else hi=a;
        }
        return (lo+hi)*.5;
    }
    public static double Fall(double liquid,double dt) => Max(0,liquid-.00025)*(1-Exp(-dt/1800));

    void Water(double dt)
    {
        long clock=System.Diagnostics.Stopwatch.GetTimestamp();
        Array.Clear(RainRate);
        for(int j=0;j<m;j++)
        {
            int i=floor[j];
            var slab=Terrain.Surface[(int)Type[j]];
            double speed=Sqrt(X(i)*X(i)+Y(i)*Y(i));
            double q=Vapour[i];
            if(LayerCount==2)
            {
                speed=.5*(speed+Sqrt(X(i+m)*X(i+m)+Y(i+m)*Y(i+m)));
                q=.5*(q+Vapour[i+m]);
            }
            double e=Evaporate(slab,Store[j],Ground[j],Bottom[j]*dz,q,speed,dt);
            Store[j]-=e;
            Ground[j]-=Latent*e/slab.Capacity;
            for(int h=0;h<LayerCount;h++)
            {
                Vapour[i+h*m]+=e/(mass*LayerCount);
                if(Type[j]==Cover.Lake) Tag[i+h*m]+=e/(mass*LayerCount);
            }
            if(Trace!=null) Trace.Surface[j].Evap+=e;
            Evap[j]=e/dt;
            Evaporated+=e/m;
        }
        EvapTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-clock;
        var stats=Trace;
        foreach(int i in cells)
        {
            long stamp=stats?.Detailed==true?System.Diagnostics.Stopwatch.GetTimestamp():0;
            double a=Adjust(Air(i),Height(i/m),Vapour[i],Cloud[i],stats);
            stats?.Phase(i,a,Cloud[i],stamp);
            if(a>0) Condensed+=mass*a/m; else Recycled-=mass*a/m;
            Vapour[i]-=a; Cloud[i]+=a; Theta[i]+=Latent*a/Cp;
            if(!S.Rain || Cloud[i]<=.00025) continue;
            int j=i%m;
            if(stats?.Detailed==true)stamp=System.Diagnostics.Stopwatch.GetTimestamp();
            double fall=Fall(Cloud[i],dt);
            Tag[i]*=1-fall/(Vapour[i]+Cloud[i]);
            Cloud[i]-=fall;
            Store[j]+=fall*mass;
            RainRate[j]+=fall*mass/dt;
            Rainfall[j]+=fall*mass;
            Deposited+=fall*mass/m;
            stats?.Fall(i,j,fall,mass,stamp);
        }
    }

    (double Energy,double Water) Storage()
    {
        double e=0,w=0;
        for(int j=0;j<m;j++)
        {
            e+=(Ground[j]-Reference)*Terrain.Surface[(int)Type[j]].Capacity;
            w+=Store[j];
        }
        foreach(int i in cells)
        {
            e+=mass*(Cp*Theta[i]+Latent*Vapour[i]);
            w+=mass*(Vapour[i]+Cloud[i]);
        }
        return (e/m,w/m);
    }

    public (double DeltaJ,double DeltaWater,double EnergyError,double WaterError) Balance()
    {
        var (e,w)=Storage();
        return (e-initialEnergy,w-initialWater,e-initialEnergy-(Solar-Reflected-Loss),w-initialWater);
    }
    void Audit()
    {
        foreach(int i in cells)
        {
            double speed=Sqrt(X(i)*X(i)+Y(i)*Y(i)+Z(i)*Z(i));
            MaxSpeed=Max(MaxSpeed,speed);
            double t=Air(i);
            if(!(speed<=50 && t>=230 && t<=355 && Vapour[i]>=-1e-12 && Cloud[i]>=-1e-12 &&
                Tag[i]>=-1e-12 && Tag[i]<=Vapour[i]+Cloud[i]+1e-12 && double.IsFinite(Pressure[i])))
                throw new ArithmeticException($"Air at {Time} cell {i} speed {speed} K {t} vapor {Vapour[i]} liquid {Cloud[i]}");
        }
        for(int j=0;j<m;j++)
            if(!(Ground[j]>=230 && Ground[j]<=355 && Store[j]>=-1e-12))
                throw new ArithmeticException($"Surface at {Time} cell {j} K {Ground[j]} water {Store[j]}");
        var b=Balance();
        double scale=Max(1,Solar+Abs(Loss));
        if(S.Name is "Positive" or "Negative")
        {
            scale=Abs(S.Contrast)*.5*(Terrain.Surface[(int)Cover.Ocean].Capacity+Terrain.Surface[(int)Cover.Soil].Capacity);
            if(!(Abs(b.EnergyError)<.001)) throw new ArithmeticException("Closed contrast absolute budget");
        }
        MaxEnergyError=Max(MaxEnergyError,Abs(b.EnergyError)/scale);
        MaxWaterError=Max(MaxWaterError,Abs(b.WaterError)/Max(1,initialWater));
        if(!(WorstResidual<1e-8 && MaxEnergyError<1e-7 && MaxWaterError<1e-8))
            throw new ArithmeticException($"Ledger at {Time} continuity {WorstResidual} energy {MaxEnergyError} water {MaxWaterError}");
    }
    public double Blocked()
    {
        for(int i=0;i<S.Count;i++)
        {
            int j=i%m;
            if(i<floor[j] || j%n==n-1 || i+1<floor[j+1]) MaxLeak=Max(MaxLeak,Abs(U[i]));
            if(i<floor[j] || j>=m-n || i+n<floor[j+n]) MaxLeak=Max(MaxLeak,Abs(V[i]));
            if(i<floor[j] || i>=S.Count-m) MaxLeak=Max(MaxLeak,Abs(W[i]));
            if(i<floor[j]) MaxLeak=Max(MaxLeak,Abs(Vapour[i])+Abs(Cloud[i]));
        }
        return MaxLeak;
    }
    public static (double Mass,double Centroid,double Spread,double Minimum) Pulse()
    {
        double[] q=new double[64], next=new double[64];
        q[6]=1;
        int[] faces=Enumerable.Range(0,63).ToArray();
        for(int j=0;j<40;j++)
        {
            q.CopyTo(next,0);
            Move(faces,1,Enumerable.Repeat(2d,64).ToArray(),.2,q,next);
            (q,next)=(next,q);
        }
        return (q.Sum(),q.Select((v,i)=>i*v).Sum(),Sqrt(q.Select((v,i)=>v*(i-22)*(i-22)).Sum()),q.Min());
    }
}
