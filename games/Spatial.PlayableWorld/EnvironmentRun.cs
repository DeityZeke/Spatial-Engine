using Dynamics.Energy;
using System.Numerics;

namespace Windward;

internal readonly record struct Weather(double ExteriorK,bool Variable,int Seed);
internal readonly record struct VaneReading(Vector3 World,long Milliseconds)
{
    public double Bearing=> (Math.Atan2(World.X,-World.Z)*180/Math.PI+360)%360;
    public string Label=>$"{World.Length():0.0} m/s to {Bearing:000}°  ·  {Milliseconds*.001:0.0}s";
}
internal readonly record struct Support(bool Valid,bool Appliance);
internal readonly record struct RunState(Guid Lifetime,HeatBalance? Energy,Weather Weather,Support Support,
    long Milliseconds,long Steps,double Pending,long Deadline,int StepMs,int PublishMs,
    int Speed,bool Paused,bool Lit,int Power,bool Wind);

// No scene, registration or reader required. The client decides when geometry
// supports the fixed, authored experiment. Unsupported heat is frozen.
internal sealed class EnvironmentRun
{
    internal const double Capacity=234*1.2*1005;
    internal static readonly Position Station=new(-6.8,2.55,.5);
    readonly HeatPair? pair;
    Velocity? velocity;
    public RunState State {get;private set;}
    public long Scheduled,WindReads;
    public event Action? Published;
    public EnvironmentRun(bool heat,bool wind,Support support)
    {
        if(heat)pair=new(Capacity,Capacity,160,105,135);
        State=new(Guid.NewGuid(),heat?new HeatBalance(283.15,283.15):null,new(283.15,true,43),
            support,0,0,0,200,100,200,1,false,false,8000,wind);
        ConfigureWind();
    }
    void ConfigureWind()
    {
        if(!State.Wind)return;
        velocity=State.Weather.Variable
            ? Velocity.Procedural(new(new(3,0,-1),new(1,0,2.8f),.05,.09,State.Weather.Seed))
            : Velocity.Constant(WindAxes.WorldVelocity(-4,0,0));
    }
    public VaneReading SampleStation()
    {
        if(velocity==null)throw new InvalidOperationException();
        WindReads++;
        return new(velocity.Sample(Station,State.Milliseconds*.001),State.Milliseconds);
    }
    public void Prescribe(Weather next)
    {
        if(!(next.ExteriorK is >=233 and <=333))throw new ArgumentOutOfRangeException();
        bool change=State.Weather.Variable!=next.Variable||State.Weather.Seed!=next.Seed;
        State=State with{Weather=next};
        if(change)ConfigureWind();
    }
    public void Edit(Support next)
    {
        State=State with{Support=next,Lit=State.Lit&&next.Appliance&&next.Valid};
        Published?.Invoke();
    }
    public void Reset()
    {
        State=new EnvironmentRun(pair!=null,State.Wind,State.Support).State;
        ConfigureWind();Published?.Invoke();
    }
    public int Delivered=>State.Lit?State.Power:0;
    public void Switch()
    {
        if(pair!=null&&State.Support is {Valid:true,Appliance:true})State=State with{Lit=!State.Lit};
    }
    public void SetPower(int watts)
    {
        if(watts is <0 or >10000)throw new ArgumentOutOfRangeException();
        State=watts==0?State with{Lit=false}:State with{Power=watts};
    }
    public void Pause(bool pause)=>State=State with{Paused=pause};
    public void Accelerate(int speed)
    {
        if(speed is not (1 or 5 or 10 or 30 or 60))throw new ArgumentOutOfRangeException();
        State=State with{Speed=speed};
    }
    public void Rates(int step,int publish)
    {
        if(step is not (100 or 200)||publish is not (200 or 500 or 1000))throw new ArgumentOutOfRangeException();
        State=State with{StepMs=step,PublishMs=publish,Deadline=publish==State.PublishMs?
            State.Deadline:checked(State.Milliseconds+publish)};
        if(!State.Paused)Tick(0);
    }
    public void Restore(RunState s)
    {
        if(s.Lifetime==Guid.Empty||s.Support!=State.Support||s.Wind!=State.Wind||
            s.Energy.HasValue!=(pair!=null)||s.Lit&&(pair==null||!s.Support.Valid||!s.Support.Appliance)||
            s.Speed is not (1 or 5 or 10 or 30 or 60)||s.StepMs is not (100 or 200)||
            s.PublishMs is not (200 or 500 or 1000)||s.Power is <=0 or >10000||
            s.Milliseconds is <0 or >1000000000000||s.Milliseconds%100!=0||
            s.Steps<s.Milliseconds/200||s.Steps>s.Milliseconds/100||
            !(s.Pending>=0&&s.Pending<(s.Paused?200:s.StepMs))||s.Deadline<=s.Milliseconds||
            s.Deadline>s.Milliseconds+s.PublishMs||!(s.Weather.ExteriorK is >=233 and <=333))
            throw new InvalidDataException("Incompatible experiment");
        if(s.Energy is {} e&&(!e.Valid||e.SuppliedJ<0||e.SuppliedJ>s.Milliseconds*10||
            !(Math.Abs(pair!.StoredJ(e)-Capacity*566.3-e.SuppliedJ-e.ReservoirJ)<.1)))
            throw new InvalidDataException("Energy mismatch");
        State=s;ConfigureWind();
    }
    public void Tick(double seconds)
    {
        if(!(seconds is >=0 and <=3600))throw new ArgumentOutOfRangeException();
        if(State.Paused||pair==null&&velocity==null)return;
        double pending=State.Pending+seconds*State.Speed*1000;
        while(pending+1e-8>=State.StepMs)
        {
            var s=State;
            int dt=s.StepMs;
            pending=Math.Max(0,pending-dt);
            long now=checked(s.Milliseconds+dt);
            HeatBalance? energy=s.Energy;
            if(pair!=null&&s.Support.Valid)
                energy=pair.Step(energy!.Value,dt*.001,Delivered*.22,Delivered*.78,s.Weather.ExteriorK);
            bool due=now>=s.Deadline;
            State=s with{Energy=energy,Milliseconds=now,Steps=s.Steps+1,Pending=pending,
                Deadline=due?checked(s.Deadline+s.PublishMs):s.Deadline};
            if(due){Scheduled++;Published?.Invoke();}
        }
        State=State with{Pending=pending};
    }
}
