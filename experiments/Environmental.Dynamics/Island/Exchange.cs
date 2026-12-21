namespace IslandLab;

// Same wet compatibility constants as the original island. No atmospheric state or grid required.
static class Exchange
{
    const double Rho=Atmosphere.Rho,Latent=Atmosphere.Latent,Cp=Atmosphere.Cp;
    public static (double East,double North,double Up) SolarVector(double seconds)
    {
        double hour=seconds*2*PI/86400;
        return (Cos(hour),-Sin(hour)*Sin(.35),Sin(hour)*Cos(.35));
    }


    public static double Sensible(Slab slab,double ground,double reference,double anomaly)
        =>slab.Exchange*(ground-reference-anomaly);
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


}
