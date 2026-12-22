using System.Numerics;
using Dynamics.Motion;
using Dynamics.Energy;
using static System.Math;
using Field = Dynamics.Motion.PrescribedVelocity;

static void Check(bool pass, string name)
{
    if (!pass) throw new InvalidDataException(name);
}
static void Reject<T>(Action call) where T : Exception
{
    try { call(); } catch (T) { return; }
    throw new Exception("expected " + typeof(T));
}

Vector3 mean = new(-1, 2, 3), amplitude = new(4, -2, 1);
foreach (Vector3 v in new[] { Vector3.Zero, mean, new(float.Epsilon, 0, -float.MaxValue) })
{
    Check(Field.Constant(v).Sample(double.MaxValue, -2, 3, double.MinValue) == v, "constant");
    Check(Field.Procedural(v, default, 1, 1, 7).Sample(-8, 1, 5, -1) == v, "zero amplitude");
}
var world = Axes.WorldPosition(-1.0000000001, 4, -3);
Check(world == (-1.0000000001, -3, -4) &&
    Axes.DomainPosition(world.X, world.Y, world.Z) == (-1.0000000001, 4, -3), "position");
Check(Axes.WorldVelocity(-1,-3,2) == mean && Axes.DomainVelocity(mean) == (-1,-3,2), "velocity");
var waves = Field.Procedural(mean, amplitude, .25, .5, 0);
var frozen = Field.Procedural(mean, amplitude, .25, 0, 0);
var flat = Field.Procedural(mean, amplitude, 0, .5, 0);
Check(waves.Sample(-1, 100, 0, 0) == new Vector3(-5, 2, 3) &&
    waves.Sample(0, 0, 0, .5) == new Vector3(-5, 2, 3) &&
    frozen.Sample(0, 0, 0, 8.25) == new Vector3(-1, 0, 4) &&
    flat.Sample(123, 0, -20, 0) == new Vector3(-1, 0, 4), "quarter cycles");
var reference = Enumerable.Range(0, 512).Select(i => waves.Sample(i*.001,0,-5,i*.007)).ToArray();
Parallel.For(0, 32768, j => {
    int i = j%512;
    Check(waves.Sample(i*.001,0,-5,i*.007) == reference[i], "parallel");
    Check(frozen.Sample(0,0,0,j) == flat.Sample(0,0,0,0), "independent");
});
foreach (var seed in new[] { int.MinValue, -7, 0, 113, int.MaxValue })
{
    double phase = ((2654435761L * seed) & 0xffffffffL) / 4294967296d;
    var v = Field.Procedural(mean, amplitude, 1, 1, seed).Sample(double.MaxValue, 2, -double.MaxValue, double.MaxValue);
    Check(v == new Vector3((float)(4*Sin(Tau*phase)-1),(float)(2-2*Cos(Tau*phase)),(float)(3+Cos(Tau*phase))),"phase");
}
var high = Field.Procedural(mean, amplitude, 2, 2, 0);
double edge = double.MaxValue/2;
high.Sample(edge, 0, -edge, edge);
Reject<ArgumentOutOfRangeException>(() => high.Sample(BitIncrement(edge),0,0,0));
Reject<ArgumentOutOfRangeException>(() => high.Sample(0,0,0,BitIncrement(edge)));
Reject<ArgumentOutOfRangeException>(() => Field.Procedural(new(float.MaxValue),new(float.MaxValue),0,0,0));
Reject<ArgumentOutOfRangeException>(() => Field.Constant(new(float.NaN)));
Reject<InvalidOperationException>(() => default(Field).Sample(0,0,0,0));
foreach (var bad in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
{
    Reject<ArgumentOutOfRangeException>(() => Field.Procedural(mean, amplitude, bad, 0, 0));
    Reject<ArgumentOutOfRangeException>(() => Field.Procedural(mean, amplitude, 0, bad, 0));
    if (!double.IsFinite(bad))
    {
        Reject<ArgumentOutOfRangeException>(() => waves.Sample(0,bad,0,0));
        Reject<ArgumentOutOfRangeException>(() => Field.Constant(mean).Sample(0,0,0,bad));
    }
}
Console.WriteLine("PASS prescribed, ENU, phase boundaries and 32768 parallel comparisons");

HeatBalance start = new(270,310);
var insulated = new HeatPair(10,30,0,0,0);
Check(insulated.SupportsStep(double.MaxValue) && insulated.Step(start,10,0,0,0)==start,"insulated");
Check(insulated.Step(start,2,20,30,0)==new HeatBalance(274,312,100),"both sources");
var pulse = insulated.Step(start,.4,0,0,0);
pulse = insulated.Step(pulse,.2,8000,0,0);
pulse = insulated.Step(pulse,.4,0,0,0);
Check(pulse.SuppliedJ==1600 && pulse.A==430,"off at both observations");
Console.WriteLine($"PASS 0 and 1 s off, pulse [0.4,0.6) {pulse.SuppliedJ} J");

foreach (double cb in new[] { 10d,30d })
{
    var pair = new HeatPair(10,cb,2,0,0);
    double equilibrium=(10*270+cb*310)/(10+cb);
    double exact=equilibrium+(270-equilibrium)*Exp(-2*(.1+1/cb)*5);
    double last=double.PositiveInfinity;
    foreach (double dt in new[] { .5,.25,.125 })
    {
        var state=start;
        for(int i=0;i<5/dt;i++) state=pair.Step(state,dt,0,0,0);
        double error=Abs(state.A-exact), residual=pair.StoredJ(state)-pair.StoredJ(start);
        Check(last>3.9*error && Abs(residual)<1e-8 && Abs(10*(state.A-start.A)-state.IntoAJ)<1e-8,"transient");
        Console.WriteLine($"C_b={cb} dt={dt} transient K error={error:R} residual J={residual:R}");
        last=error;
    }
    var longRun=start;
    for(int i=0;i<100000;i++) longRun=pair.Step(longRun,.1,0,0,0);
    Check(Abs(longRun.A-equilibrium)+Abs(longRun.B-equilibrium)<1e-9,"equilibrium");
    Check(pair.Step(new(300,300),1,0,0,0)==new HeatBalance(300,300),"equal");
    Check(pair.Step(new(300,BitIncrement(300)),1,0,0,0).IntoAJ>0,"tiny transfer");
}
var held=start;
foreach (var pair in new[] {new HeatPair(10,1e9,2,0,0),new HeatPair(1e9,10,0,0,2),new HeatPair(10,2,0,2,0)})
{
    foreach(double dt in new[]{BitDecrement(1),1d}) {
        Check(pair.SupportsStep(dt),"preflight");
        pair.Step(start,dt,0,0,0);
    }
    foreach(double dt in new[]{BitIncrement(1),0,-1,double.NaN,double.PositiveInfinity}){
        Check(!pair.SupportsStep(dt),"invalid preflight");
        Reject<ArgumentOutOfRangeException>(()=>held=pair.Step(start,dt,0,0,0));
    }
}
foreach (double bad in new[]{-1,double.NaN,double.PositiveInfinity})
{
    Reject<ArgumentOutOfRangeException>(()=>new HeatPair(bad,10,1,1,1));
    Reject<ArgumentOutOfRangeException>(()=>new HeatPair(10,10,1,bad,1));
    Reject<ArgumentOutOfRangeException>(()=>held=insulated.Step(new(300,bad),1,0,0,0));
    Reject<ArgumentOutOfRangeException>(()=>held=insulated.Step(start,1,0,bad,0));
    Reject<ArgumentOutOfRangeException>(()=>held=insulated.Step(start,1,0,0,bad));
}
Reject<ArgumentOutOfRangeException>(()=>held=insulated.Step(start with {IntoAJ=double.NaN},1,0,0,0));
Reject<ArithmeticException>(()=>held=insulated.Step(start,2,double.MaxValue,0,0));
Check(held==start,"failed assignment");

var changing = start;
double analytical=start.A;
foreach (var (k,t,power) in new[]{(2,320,100),(1,250,0),(3,350,0)})
{
    var pair=new HeatPair(10,30,0,k,0);
    double target=t+(double)power/k;
    analytical=target+(analytical-target)*Exp(-k*.1);
    var previous=changing;
    for(int i=0;i<100;i++) changing=pair.Step(changing,.01,power,0,t);
    Check(Abs(changing.A-analytical)<.0001 && changing.B==310 &&
        Sign(changing.ReservoirJ-previous.ReservoirJ)==Sign(t-previous.A) &&
        Abs(pair.StoredJ(changing)-pair.StoredJ(start)-changing.SuppliedJ-changing.ReservoirJ)<1e-8,"reservoir segment");
}
Console.WriteLine("PASS equilibrium, reversal, conductance boundaries, preflight and failure atomicity");

var room = new HeatPair(282204,282204,160,105,135);
HeatBalance Continue(HeatBalance s,int first,int end,int cadence)
{
    for(int i=first;i<end;i++){
        double watts=i<12000?8000:i<18000?3000:0;
        s=room.Step(s,.1,.22*watts,.78*watts,283.15);
        if(cadence>0 && i%cadence==0) Check(double.IsFinite(room.StoredJ(s)),"observe");
    }
    return s;
}
HeatBalance initial=new(283.15,283.15);
var saved=Continue(initial,0,12000,10);
var final=Continue(saved,12000,36000,1);
var residualJ=room.StoredJ(final)-room.StoredJ(initial)-final.SuppliedJ-final.ReservoirJ;
Check(final==Continue(initial,0,36000,0) && saved.SuppliedJ==9600000 && final.SuppliedJ==11400000 &&
    final.ReservoirJ<0 && Abs(residualJ)<.1,"replay");
// Stored PW x ED.0A LayeredAir history, docs/evidence/pwed.0a/cost.txt.
Check(final==new HeatBalance(289.2318352682083,289.042587152966,11400000,-8020770.095055887,1984752.4111082198),
    "historical workshop");
Console.WriteLine($"PASS replay {final} residual J={residualJ:R}");
