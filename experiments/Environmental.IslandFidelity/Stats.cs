using static System.Diagnostics.Stopwatch;
namespace IslandLab;
sealed partial class Atmosphere
{
    readonly int LayerCount;
    public readonly long FactorTicks;
    public long SubTicks,EvapTicks;
    public double DragImpulse,DragEnergy;
    public Stats? Trace {get;set;}
    public long FactorBytes=>lid.Bytes;
    public double Divergence(int i)=>div[i]/dx;
}
struct SurfaceFlux {public double Sun, Loss, Sensible, Evap, Rain;}
struct Transfer {public double Form,Reverse,Rain,Heat,Vapour,Cloud,Rise,Sink;}
sealed class Stats(Scene s,bool detailed=false)
{
    public readonly SurfaceFlux[] Surface=new SurfaceFlux[s.Area];
    public readonly Transfer[] Air=new Transfer[s.Count];
    public readonly bool Detailed=detailed;
    public long Bisections,Cloudy,Saturated,Positive,Negative,Falling,AdjustTicks,PositiveTicks,NegativeTicks,FallTicks;
    public void Slab(int j,double dt,double absorbed,double cooling,double sensible)
    {
        ref var p=ref Surface[j];
        p.Sun+=dt*absorbed;p.Loss+=dt*cooling;p.Sensible+=dt*sensible;
    }
    public void Phase(int i,double a,double old,long stamp)
    {
        long elapsed=Detailed?GetTimestamp()-stamp:0;
        AdjustTicks+=elapsed;
        if(old>0)Cloudy++;
        if(a>0){Positive++;Air[i].Form+=a;PositiveTicks+=elapsed;}
        if(a<0){Negative++;Air[i].Reverse-=a;NegativeTicks+=elapsed;}
        if(old+a>0)Saturated++;
    }
    public void Fall(int i,int j,double fall,double mass,long stamp)
    {
        if(Detailed)FallTicks+=GetTimestamp()-stamp;
        Air[i].Rain+=fall;Surface[j].Rain+=fall*mass;Falling++;
    }
    public void Flux(Atmosphere a,int[] faces,double dt)
    {
        foreach(int i in faces)
        {
            double w=a.W[i]*dt;
            int donor=w>=0?i:i+s.Area;
            ref var f=ref Air[i];
            if(w>0)f.Rise+=w;else f.Sink-=w;
            f.Heat+=w*a.Theta[donor];
            f.Vapour+=w*a.Vapour[donor];
            f.Cloud+=w*a.Cloud[donor];
        }
    }
}
