using static System.Math;
namespace IslandLab;
static class Scalar
{
    public static readonly double Sun=900*Cos(.35)/PI;
    public static readonly double Balanced=Sun*Enumerable.Range(0,1024)
        .Average(i=>Terrain.Surface[(int)Terrain.At(new("A"),i).Type].Absorption);
    public static void Run(string dir)
    {
        using var f=new StreamWriter(Path.Combine(dir,"scalar.csv"));
        f.WriteLine("material,capacity,absorption,offset,slope,absorbedW,meanAnomaly,min,max,tauDays,dayOneK");
        void Model(string name,double cap,double abs,double offset,double slope)
        {
            // Solve one full period using the exact exponential for each 60 s midpoint forcing.
            double decay=Exp(-60*slope/cap);
            double Day(double t,out double min,out double max,out double avg)
            {
                min=1e6;max=-1e6;avg=0;
                for(int i=0;i<1440;i++)
                {
                    double input=900*Cos(.35)*Max(0,Sin((i+.5)*PI/720))*abs;
                    t=decay*t+(1-decay)*(input-offset)/slope;
                    min=Min(t,min);max=Max(t,max);avg+=t/1440;
                }
                return t;
            }
            double first=Day(0,out _,out _,out _);
            double initial=first/(1-Pow(decay,1440));
            double end=Day(initial,out var low,out var high,out var mean);
            Checks.Need(Abs(end-initial)<1e-8 && Abs(mean-(Sun*abs-offset)/slope)<.0001,"scalar");
            f.WriteLine($"{name},{cap},{abs},{offset},{slope},{Sun*abs},{mean},{low},{high},{cap/slope/86400},{first}");
        }
        foreach(var c in Enum.GetValues<Cover>())
        {
            var slab=Terrain.Surface[(int)c];
            Model(c.ToString(),slab.Capacity,slab.Absorption,132,6);
        }
        double capacity=Enumerable.Range(0,1024).Average(i=>Terrain.Surface[(int)Terrain.At(new("A"),i).Type].Capacity);
        foreach(var (factor,albedo,offset,slope) in new[]{(1d,1d,132d,6d),(2,1,132,6),(1,.9,132,6),(1,1,132,9),(1,1,Balanced,6)})
            Model("aggregate",capacity*factor,albedo*Balanced/Sun,offset,slope);
        using var col=new StreamWriter(Path.Combine(dir,"column.csv"));
        col.WriteLine("z,T,theta,p,pHydrostatic,density,qSat,qReference,dryLiftT");
        double lapse=Atmosphere.Gravity/Atmosphere.Cp-.003;
        for(int z=0;z<=6000;z+=75)
        {
            double t=293.15-lapse*z,pressure=101325*Pow(t/293.15,9.81/(287.05*lapse));
            double e=611.2*Exp(17.67*(t-273.15)/(t-29.65));
            double background=101325*Exp(-z/8400d);
            Checks.Need(Abs(.622*e/(background-e)-Atmosphere.Saturation(t,z))<1e-12,"pressure column");
            col.WriteLine($"{z},{t},{.003*z},{background},{pressure},{pressure/(287.05*t)},{Atmosphere.Saturation(t,z)},{.622*e/(pressure-e)},{293.15-9.81*z/1005}");
        }
    }
}
