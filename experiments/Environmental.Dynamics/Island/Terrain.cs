namespace IslandLab;

enum Cover { Ocean, Sand, Soil, Grove, Rock, Lake }
readonly record struct Slab(double Capacity, double Absorption, double Exchange, double Wetness, double Store)
{
    public double Flux(double initial, double watts, double seconds) => initial + watts * seconds / Capacity;
}

record Scene(string Name, string Land = "island", int N = 32, int Layers = 6, int Width = 24000,
    int Dt = 12, bool Moist = false, bool Rain = false, bool Lift = true, bool Sun = true,
    long East = 0, long North = 0, int Ceiling=1800, bool Resample=false, bool Spread=false,
    bool Sponge=false, double RH=.76, double Offset=132, double Contrast=0)
{
    public int Area => N * N;
    public int Count => Area * Layers;
    public double Dx => (double)Width / N;
    public double Dz => (double)Ceiling / Layers;
    public int Index(double x, double y)
    {
        double half=Width*.5;
        int i=ObservationAxis.Cell(x,East-half,East+half,Dx,N);
        int j=ObservationAxis.Cell(y,North-half,North+half,Dx,N);
        return i<0||j<0 ? -1 : j*N+i;
    }
}

static class Terrain
{
    // J/m²/K, absorbed fraction, W/m²/K, moisture efficiency, kg/m².
    public static readonly Slab[] Surface =
    [
        new(12e6,.92,18,1,3000), new(.85e6,.66,12,.10,4), new(1.45e6,.79,14,.26,30),
        new(1.9e6,.84,21,.62,65), new(1.1e6,.72,13,.04,3), new(6e6,.90,16,1,1500)
    ];
    public static readonly (string Name, int X, int Y)[] Sites =
    [
        ("Open ocean",-9900,375),("Nearshore",-7860,375),("West beach",-6350,375),
        ("Lowland",-4875,375),("West slope",-2625,375),("Summit",-1125,375),
        ("Valley",1125,-1125),("Lake",2625,1125),("Lakeshore",4125,1125)
    ];
    static double Sq(double x) => x*x;
    static double Hill(double x,double y,double w,double h) => Math.Exp(-Sq(x/w)-Sq(y/h));
    public static (Cover Type, int Bottom) At(Scene s, int i)
    {
        double x = (i % s.N + .5 - s.N * .5) * s.Dx / 1000;
        double y = (i / s.N + .5 - s.N * .5) * s.Dx / 1000;
        if (s.Land == "ocean") return (Cover.Ocean,0);
        if (s.Land == "land") return (Cover.Soil,0);
        if (s.Land is "coast" or "mirror")
            return ((x < 0) == (s.Land == "coast") ? Cover.Ocean : Cover.Soil,0);

        double a = Math.Atan2(y,x);
        double r = Math.Sqrt(Sq(x/7.3)+Sq(y/6.3)) /
            (1+.08*Math.Sin(3*a+.1)+.06*Math.Cos(5*a)+.045*Math.Sin(9*a));
        if (r >= 1) return (Cover.Ocean,0);
        if (s.Land != "ridge" && Sq((x-2.65)/1.36)+Sq((y-1.05)/1.12) < 1)
            return (Cover.Lake,0);
        double height = (980*Hill(x+1.1-.23*Math.Sin(y),y-.2,1.68,4.45)
            + 535*Hill(x-3.65,y+2,1.14,2.2) + 405*Hill(x-.6,y+3.2,2.1,1)
            - 220*Hill(x-1.1,y+1.05,1,1.45))*Math.Min(1,(1-r)*4);
        Cover type = r>.87 ? Cover.Sand : height>500 ? Cover.Rock :
            (height>120 || y < -.6 || y>2) ? Cover.Grove : Cover.Soil;
        return (type, s.Land == "flat" ? 0 : (int)(s.Resample ? Math.Round(Math.Max(0,height)/s.Dz) :
            Math.Round(Math.Max(0,height)/300)*300/s.Dz));
    }
}
