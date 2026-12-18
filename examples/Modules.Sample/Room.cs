using System.Numerics;
using SpatialLab;
using SpatialLab.Smoke;
using SpatialLab.Thermal;
using SpatialLab.Wind;
using Spatial.Carrier;

namespace ModuleExample;

public enum Input { None, Zero, Prescribed, Observed, Missing, Stale }

// The application owns interpretation of the support window and the age budget.
public readonly record struct Reading(long Source, long Revision, int Tick, double? Value)
{
    public Input Status(int now, int maxAge)
    {
        if (Source == 0) return Input.None;
        if (Tick > now || now - Tick > maxAge) return Input.Stale;
        if (Value is not double v || !double.IsFinite(v)) return Input.Missing;
        return v == 0 ? Input.Zero : Input.Observed;
    }
}

public sealed class Draft(object support, double speed) : SmokeDrift(support, Math.Abs(speed))
{
    // Restrict horizontal motion to the two-metre opening, averaging partial faces.
    public override double Normal(Site p, int axis, int width, int height) => axis == 0 ?
        speed * Math.Max(0, Math.Min(4, p.Z + width) - Math.Max(-4, p.Z)) / width *
        Math.Max(0, Math.Min(8, p.Y + height) - p.Y) / height : 0;
}

public sealed class Degrees(ThermalView view) : SmokeTemperature(100)
{
    public override double? Sample(double x, double y, double z) =>
        x >= -4 && x < 4 && y >= 0 && y < 8 && z >= -4 && z < 4 ? view.Sample(new(x,y,z)) : null;
}

public sealed class ConstantDegrees(double c) : SmokeTemperature(c)
{
    public override double? Sample(double x, double y, double z) => MaximumCelsius;
}

// Independent two-unit-volume calorimeter. Unit heat capacity per volume. Fixed inlet temperature.
public static class Duct
{
    public static BalancedFlux Air(double q) => new(2,
        [new(0,-1,0,-q), new(1,-1,0,q), new(0,1,1,0)]);

    public static (double Left, double Right, double Net) Advance(BalancedFlux flux,
        double left, double right, double inlet, double dt)
    {
        var f = flux.Faces;
        if (flux.CellCount != 2 || f.Length != 3 || f[0].A != 0 || f[0].B != -1 ||
            f[1].A != 1 || f[1].B != -1 || f[2].A != 0 || f[2].B != 1 ||
            f[0].Rate > 0 || f[1].Rate < 0 || f[2].Rate < 0 ||
            !(dt >= 0 && dt * Math.Max(f[1].Rate, f[2].Rate) <= 1))
            throw new ArgumentException("Expected a stable left-to-right duct");
        double into = -dt * f[0].Rate * inlet, across = dt * f[2].Rate * left, exit = dt * f[1].Rate * right;
        return (left + into - across, right + across - exit, into - exit);
    }
}

// An explicit application sequence, shared by the client tests, the replay and the viewer.
public sealed class Room
{
    public readonly DomainLattice Grid = new(5,5,5,5);
    public readonly OccupancyWorld Geometry;
    public readonly SmokeField Smoke;
    public readonly ThermalField Heat;
    readonly WindField wind;
    public bool DoorOpen { get; private set; } = true;
    public bool Source { get; private set; }
    public int Step { get; private set; }
    public Reading Air { get; private set; }
    public Input WindState { get; private set; }
    public Input HeatState { get; private set; }
    public long Queries { get; private set; }
    public long WindRevision { get; private set; }
    public double Speed { get; private set; }
    public int LastHeatStep { get; private set; }
    public long Publications { get; private set; }
    public SmokeView Plume { get; private set; }
    public bool CarrierEnabled { get; set; }
    public double DuctLeft { get; private set; } = 60;
    public double DuctRight { get; private set; } = 20;
    public double DuctNet { get; private set; }

    public Room(bool skip = false)
    {
        Geometry = new(Grid,OccupancyProfile.Compact);
        wind = new(Grid,WindSource.Constant(new Vector3(2,0,0)),5);
        for (int z=-4; z<4; z++)
            for (int y=0; y<8; y++)
                if (y>=2 || z is < -1 or >= 1) Geometry.StageCell(new(1,y,z),true);
        var geometry = Geometry.Publish();
        Heat = new(new ThermalGrid(new(-4,0,-4),8,8,8),geometry,new(1000,100),new(2000,20));
        Smoke = new(SmokeMode.Adaptive,occupancy:geometry,policy:Condensation.Profile)
            { SkipEmptyExterior = skip };
        Smoke.Bind(Discharge.Passive,[new(1,Surface.West,0,-4,8),new(2,Surface.East,0,-4,8)]);
        SetSource(true);
        Plume = Smoke.Publish();
    }

    public void SetSource(bool enabled)
    {
        if (enabled == Source) return;
        if (enabled)
        {
            Heat.RegisterSource(7,new(-.5,.5,.5),12000);
            Smoke.Set(7,new(-2,1,1),2);
        }
        else { Heat.RemoveSource(7); Smoke.Remove(7); }
        Source = enabled;
    }

    public void Door(bool open)
    {
        if (open == DoorOpen) return;
        for (int y=0; y<2; y++)
            for (int z=-1; z<1; z++) Geometry.StageCell(new(1,y,z),!open);
        var observation = Geometry.Publish();
        Smoke.Replace(observation);
        Heat.BindGeometry(observation);
        Heat.Publish();
        DoorOpen = open;
        Air = default;
    }

    public void Tick(Input velocity, Input temperature, bool publish = true, bool evolveHeat = true)
    {
        // Refresh on demand at 10 Hz, or immediately after a provider or geometry change.
        if (velocity == Input.Observed)
        {
            if (Air.Source != 1 || Step - Air.Tick >= 4)
            {
                WindRevision++;
                var shelter = new WindShelter(wind,Geometry.Acquire(),new(8),new(0));
                var answer = shelter.Sample(new(2.5,.5,.5),Step*.025);
                Air = new(1,WindRevision,Step,answer.Evidence.HasUnresolvedGeometry ? null : answer.Velocity.X);
                Queries++;
            }
        }
        else Air = velocity switch
        {
            Input.None => default, Input.Zero => new(2,1,Step,0),
            Input.Prescribed => new(2,2,Step,1.5), Input.Missing => new(2,3,Step,null),
            _ => new(2,4,Step-8,1.5)
        };
        WindState = Air.Status(Step,3);
        Speed = WindState == Input.Observed ? Air.Value!.Value : 0;
        Smoke.Acquire(Speed > 0 ? new Draft(Smoke.Support, Speed) : null, Speed > 0);

        // Smoke reads the previous committed heat observation. Heat steps at 20 Hz.
        HeatState = temperature == Input.Observed && Step - LastHeatStep > 2 ? Input.Stale : temperature;
        Smoke.ObserveTemperature(HeatState switch
        {
            Input.Observed => new Degrees(Heat.Acquire()),
            Input.Prescribed => new ConstantDegrees(60),
            Input.Zero => new ConstantDegrees(0),
            _ => null
        });
        if (CarrierEnabled)
        {
            var next = Duct.Advance(Duct.Air(Speed),DuctLeft,DuctRight,20,.025);
            DuctLeft = next.Left;
            DuctRight = next.Right;
            DuctNet += next.Net;
        }
        Smoke.Advance(.025);
        Step++;
        if (evolveHeat && Step % 2 == 0)
        {
            Heat.Advance(.05);
            Heat.Publish();
            LastHeatStep = Step;
        }
        if (publish) { Plume = Smoke.Publish(); Publications++; }
    }
}
