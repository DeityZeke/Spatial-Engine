using System.Numerics;
#if HISTORY
using VelocitySource = SpatialLab.Wind.WindSource;
using SpatialLab.Thermal;
#elif BEFORE
using Dynamics.Energy;
using VelocitySource = Velocity;
using Axes = WindAxes;
#else
using Dynamics.Energy;
using Dynamics.Motion;
using VelocitySource = Dynamics.Motion.PrescribedVelocity;
#endif

// One timed invocation returns a deterministic observable result. No I/O in jobs.
public static class Work
{
    static Vector3 mean = new(2,0,-1), amplitude = new(1,0,2);
    static VelocitySource changing = Waves(), steady = VelocitySource.Constant(mean);
    #if !HISTORY
    static VelocitySource created=steady;
#endif
    static readonly int[] order = Enumerable.Range(0,4096).ToArray();
    static VelocitySource Waves() =>
#if BEFORE || HISTORY
        VelocitySource.Procedural(new(mean,amplitude,.02,.1,7));
    static Vector3 Read(VelocitySource f,double x,double y,double z,double t) => f.Sample(new(x,y,z),t);
#else
        VelocitySource.Procedural(mean,amplitude,.02,.1,7);
    static Vector3 Read(VelocitySource f,double x,double y,double z,double t) => f.Sample(x,y,z,t);
#endif
    static long Bits(double v) => BitConverter.DoubleToInt64Bits(v);
    static long Sum(Vector3 v) => Bits(v.X+2d*v.Y+3d*v.Z);
    static long Probes(int n,bool shuffle=false)
    {
        Vector3 sum=default;
        for(int i=0;i<n;i++){
            int j=shuffle?order[i]:i;
            sum+=Read(changing,j*.125,2,j*.25,3);
        }
        return Sum(sum);
    }
    static double Power(int i) => i<12000?8000:i<18000?3000:0;
#if HISTORY
    static long Workshop()
    {
        var owner=new LayeredAir(new(234,234),new(283.15,283.15));
        for(int i=0;i<36000;i++)owner.Advance(100,Power(i));
        var h=owner.State;
        return Bits(h.LowerK+h.UpperK+h.SuppliedJ+h.AmbientJ+h.ToLowerJ);
    }
#else
    static HeatPair closed=new(100,200,15,0,0);
    static HeatPair constructed=closed;
    static double a=100,b=200,k=15,ka=10,kb=5,dt=.25;
    static HeatPair exposed=new(a,b,k,ka,kb);
    static HeatBalance start=new(290,295), initialized;
    static long Sum(HeatBalance h) => Bits(h.A+h.B+h.SuppliedJ+h.ReservoirJ+h.IntoAJ);
    static bool Accept(double seconds)
    {
#if BEFORE
        return seconds>0 && double.IsFinite(seconds) &&
            seconds*(k+ka)<=a*.2 && seconds*(k+kb)<=b*.2;
#else
        return exposed.SupportsStep(seconds);
#endif
    }
    static long Advance(HeatPair pair,double power,double outside,bool varyPower=false,bool varyOutside=false)
    {
        var h=start;
        for(int i=0;i<256;i++)
            h=pair.Step(h,dt,varyPower?i*2:power,0,varyOutside?outside+i*.125:outside);
        return Sum(h);
    }
    static long Workshop()
    {
        var pair=new HeatPair(282204,282204,160,105,135);
        HeatBalance h=new(283.15,283.15);
        for(int i=0;i<36000;i++){
            double w=Power(i);
            h=pair.Step(h,.1,.22*w,.78*w,283.15);
        }
        return Sum(h);
    }
    static long Combined()
    {
        HeatBalance h=start;
        for(int t=0;t<120;t+=2){
            double g=10d+Read(changing,3,2,-4,t).Length();
            var pair=new HeatPair(100,200,15,g,5);
            double step=2;
#if BEFORE
            while(step*(15+g)>20 || step*20>40)step/=2;
#else
            while(!pair.SupportsStep(step))step/=2;
#endif
            for(int i=0;i<2/step;i++)h=pair.Step(h,step,t<40?500:0,0,t<80?280:320);
        }
        return Sum(h);
    }
#endif
    public static Dictionary<string,Func<long>> Cases()
    {
        new Random(315).Shuffle(order);
        var cases=new Dictionary<string,Func<long>>{
            ["Constant"]=()=>Sum(Read(steady,1,2,3,4)),
            ["Procedural"]=()=>Sum(Read(changing,1,2,3,4)),
            ["Population100000"]=()=>Probes(100000),
            ["Workshop36000"]=Workshop
        };
#if !HISTORY
        cases.Add("CreateConstant",()=>{created=VelocitySource.Constant(mean);return 1;});
        cases.Add("CreateProcedural",()=>{created=Waves();return 1;});
        cases.Add("Fixed256",()=>{
            Vector3 sum=default;
            for(int i=0;i<256;i++)sum+=Read(changing,3,2,-4,5);
            return Sum(sum);
        });
        cases.Add("Time256",()=>{
            Vector3 sum=default;
            for(int i=0;i<256;i++)sum+=Read(changing,3,2,-4,i*.01);
            return Sum(sum);
        });
        cases.Add("Large",()=>Sum(Read(changing,-1e14,2,1e13,1e12)));
        cases.Add("Axes",()=>{
            var p=Axes.WorldPosition(1,2,3);
            var v=Axes.DomainVelocity(mean);
            return Bits(p.X+p.Y+p.Z+v.East+v.North+v.Up);
        });
        foreach(int n in new[]{1,16,256,4096})cases.Add("Coherent"+n,()=>Probes(n));
        cases.Add("Shuffled4096",()=>Probes(4096,true));
        cases.Add("Movement256",()=>{
            Vector3 p=default;
            for(int i=0;i<256;i++)p+=.01f*Read(changing,p.X,p.Y,p.Z,i*.01);
            return Sum(p);
        });
        cases.Add("CreateHeat",()=>{constructed=new(a,b,k,ka,kb);return 1;});
        cases.Add("Initial",()=>{initialized=new(a,b);return Sum(initialized);});
        cases.Add("Step",()=>Sum(exposed.Step(start,dt,500,0,280)));
        cases.Add("Preflight",()=>Accept(dt)?1:0);
        cases.Add("Insulated256",()=>Advance(closed,0,0));
        cases.Add("Heating256",()=>Advance(exposed,500,280));
        cases.Add("Cooling256",()=>Advance(exposed,0,280));
        cases.Add("Reservoir256",()=>Advance(exposed,0,280,varyOutside:true));
        cases.Add("Power256",()=>Advance(exposed,0,280,varyPower:true));
        cases.Add("Subdivision",()=>{
            var h=start;
            double step=2;
            while(!Accept(step))step/=2;
            for(int i=0;i<2/step;i++)h=exposed.Step(h,step,500,0,280);
            return Sum(h);
        });
        cases.Add("Accounting",()=>Bits(exposed.StoredJ(start)));
        foreach(int n in new[]{16,256,4096}){
            var systems=Enumerable.Range(0,n).Select(i=>new HeatBalance(290+i*.001,295)).ToArray();
            cases.Add("Systems"+n,()=>{
                long sum=0;
                foreach(var h in systems)sum+=Sum(exposed.Step(h,dt,500,0,280));
                return sum;
            });
        }
        cases.Add("Combined",Combined);
#endif
        return cases;
    }
}
