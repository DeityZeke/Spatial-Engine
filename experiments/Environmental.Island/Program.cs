using IslandLab;
using static System.Math;
using System.Diagnostics;

var clock=Stopwatch.StartNew();
string dir=args.Length>1 ? args[1] : "artifacts/ed0";
Directory.CreateDirectory(dir);
if(args.Length==0) throw new ArgumentException("Specify a lane");
switch(args[0])
{
    case "clock": ManualClock(); break;
    case "dry": Checks.Dry(); break;
    case "water": Checks.Water(); break;
    case "readers": Checks.Readers(); break;
    case "series": Recorder.Run(dir); break;
    case "cost": Costs.Run(dir,int.Parse(args[2])); break;
    case "pack": Pack.Write(dir,args[2]); break;
    default: throw new ArgumentException(args[0]);
}
Console.WriteLine($"PASS {args[0]} wall={clock.Elapsed.TotalSeconds:F3}s");

static void ManualClock()
{
    var scene=new Scene("Island",Moist:true,Rain:true);
    var a=new Atmosphere(scene);
    Console.WriteLine("Paused between commands. step | hour | day | reset | quit");
    while(true)
    {
        Console.WriteLine($"+{a.Time}s, {a.Steps} steps, max {a.MaxSpeed:G6} m/s, deposited {a.Deposited:G6} mm");
        switch(Console.ReadLine()?.Trim().ToLowerInvariant())
        {
            case null or "quit": return;
            case "reset": a=new Atmosphere(scene); break;
            case "step" when a.Time<259200: a.Step(259200-a.Time); break;
            case "hour": a.Advance(Min(259200,a.Time+3600)); break;
            case "day": a.Advance(Min(259200,a.Time+86400)); break;
            default: Console.WriteLine("Use step, hour, day, reset or quit. Limit 72 hours."); break;
        }
    }
}

namespace IslandLab
{
    static partial class Checks
    {
        public static void Need(bool yes,string name)
        {
            if(!yes) throw new InvalidDataException(name);
        }

        public static void Dry()
        {
            foreach(var s in Terrain.Surface)
            {
                double t=s.Flux(293,500,3600);
                double analytic=(double)(293m+1800000m/(decimal)s.Capacity);
                Need(t>293 && Abs(t-analytic)<1e-9 && Abs(s.Flux(t,-500,3600)-293)<1e-9 &&
                    Abs((t-293)*s.Capacity-1800000)<1e-5,"slab");
                Console.WriteLine($"slab {s.Capacity} J/m2/K, +1.8MJ/m2 rise={t-293:F7} K");
            }
            var pulse=Atmosphere.Pulse();
            Need(Abs(pulse.Mass-1)<1e-10 && pulse.Minimum>=-1e-12 && Abs(pulse.Centroid-22)<1e-8 &&
                Abs(pulse.Spread-Sqrt(9.6))<1e-8,"pulse");
            Console.WriteLine($"tracer mass, centroid, sigma, min {pulse}");
            foreach(string land in new[]{"neutral","land","ocean"})
            {
                var a=new Atmosphere(new(land,land=="neutral"?"ocean":land,16,Sun:land!="neutral"));
                double start=a.Air(0), ground=a.Ground[0];
                a.Advance(21600);
                double noon=a.Ground[0];
                a.Advance(43200);
                double dusk=a.Ground[0];
                a.Advance(86400);
                Console.WriteLine($"{land} start {ground} noon {noon} dusk {dusk} end {a.Ground[0]} peak {a.MaxSpeed} E {a.MaxEnergyError:E3}");
                Need(a.MaxSpeed<1e-8 && (land!="neutral" ? noon>ground && a.Ground[0]<dusk :
                    Abs(a.Ground[0]-ground)<1e-8 && Abs(a.Air(0)-start)<1e-8),"neutral or slab cycle");
            }
            var west=new Atmosphere(new("west","coast"));
            var east=new Atmosphere(new("east","mirror"));
            var disabled=new Atmosphere(new("disabled","coast",Lift:false));
            foreach(var a in new[]{west,east,disabled}) a.Advance(21600);
            double error=0;
            for(int i=0;i<west.S.Count;i++)
            {
                int j=i+31-2*(i%32);
                error=Max(error,Max(Abs(west.X(i)+east.X(j)),Abs(west.Air(i)-east.Air(j))));
                error=Max(error,Max(Abs(west.Y(i)-east.Y(j)),Abs(west.Z(i)-east.Z(j))));
                if(i<1024) error=Max(error,Abs(west.Ground[i]-east.Ground[j]));
            }
            Console.WriteLine($"noon mirror error {error:E4}, west low {west.U[15]}, high {west.U[5135]}, peak {west.MaxSpeed}, no buoyancy {disabled.MaxSpeed} residual {west.WorstResidual:E4}");
            Need(error<.01 && disabled.MaxSpeed<1e-7 && west.Blocked()==0,"mirror or no buoyancy");
            var mountain=new Atmosphere(new("terrain"));
            mountain.Advance(3600);
            Need(mountain.Blocked()==0,"dry terrain leak");
            Console.WriteLine($"dry ridge blocked {mountain.MaxLeak} speed {mountain.MaxSpeed} cfl {mountain.MaxCfl}");
        }
        public static void Water()
        {
            var slab=Terrain.Surface[0];
            double e=Atmosphere.Evaporate(slab,3,298,0,.005,4,12);
            Need(e>0 && e<=3 && Atmosphere.Evaporate(slab,0,298,0,.005,4,12)==0 &&
                Abs((298-e*Atmosphere.Latent/slab.Capacity-298)*slab.Capacity+e*Atmosphere.Latent)<1e-6,"evaporation");
            double q=Atmosphere.Saturation(280,1000)+.003;
            double a=Atmosphere.Adjust(280,1000,q,0);
            double t=280+a*Atmosphere.Latent/Atmosphere.Cp;
            double diff=q-a-Atmosphere.Saturation(t,1000);
            double b=Atmosphere.Adjust(300,500,.002,.001);
            double r=Atmosphere.Fall(a,12);
            Need(a>.00025 && Abs(diff)<1e-8 && b==-.001 && Abs((t-280)*Atmosphere.Cp-a*Atmosphere.Latent)<1e-8 &&
                r>0 && r<a && Abs((q-a)+(a-r)+r-q)<1e-12 && Atmosphere.Fall(.0002,12)==0,"wet transfer");
            Console.WriteLine($"evap {e} kg/m2, condense {a} kg/kg, RH residual {diff:E4}, reevap {-b}, fall {r}");
            var test=new Atmosphere(new("wet",Moist:true));
            test.Advance(3600);
            Need(test.Blocked()==0 && test.Evaporated>0,"wet blocked");
            Console.WriteLine($"wet ridge blocked {test.MaxLeak}, evaporation {test.Evaporated} kg/m2 water residual {test.MaxWaterError:E4}");
        }
    }
}
