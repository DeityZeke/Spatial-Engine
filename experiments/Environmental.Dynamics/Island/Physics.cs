using static IslandLab.Exchange;
namespace IslandLab;

sealed partial class Atmosphere
{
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
            double transfer=Exchange.Sensible(slab,Ground[j],SurfaceReference(Bottom[j]*dz),air);
            Ground[j]=slab.Flux(Ground[j],input-cooling-transfer,dt);
            for(int h=0;h<LayerCount;h++) Theta[i+h*m]+=transfer*dt/(mass*Cp*LayerCount);
            if(Trace!=null) Trace.Slab(j,dt,input,cooling,transfer);
            Sensible+=transfer*dt/m;
            Loss+=cooling*dt/m;
            Reflected+=(beam-input)*dt/m;
        }
    }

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
            if(Vapour.Length==0){ e+=mass*(Cp*Theta[i]);continue; }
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
            if(!(speed<=50 && t>=230 && t<=355 && (Vapour.Length==0 || (Vapour[i]>=-1e-12 && Cloud[i]>=-1e-12 &&
                Tag[i]>=-1e-12 && Tag[i]<=Vapour[i]+Cloud[i]+1e-12)) && double.IsFinite(Pressure[i])))
                throw new ArithmeticException($"Air at {Time} cell {i} speed {speed} K {t}");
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
            if(Vapour.Length!=0&&i<floor[j]) MaxLeak=Max(MaxLeak,Abs(Vapour[i])+Abs(Cloud[i]));
        }
        return MaxLeak;
    }
}
