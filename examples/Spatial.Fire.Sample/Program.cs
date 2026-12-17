using SpatialLab;
using SpatialLab.Smoke;
using SpatialLab.Thermal;

var origin=new DomainPoint(.125,1.375,.125);
var geometry=new OccupancyWorld(new(4,4,4,4));
var air=new ThermalMaterial(1000,100);
var heat=new RefinedThermalField(new(new(-4,0,-4),2,2,2,4),geometry.Publish(),air,air);
var smoke=new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile);
smoke.Bind(Discharge.Passive,[new(0,Surface.West,0,-4,8),new(1,Surface.East,4,-4,8)]);
var draft=new Stream(smoke.Support);
var start=smoke.Publish();
var cold=heat.Publish();
int records=smoke.Records;
heat.SetRefined(origin,true);
Require(heat.LeafCount>cold.LeafCount&&smoke.Records==records);
smoke.Acquire(draft);
heat.RegisterSource(1,origin,40000);
smoke.Set(2,new(0,5,0),2);
for(int i=0;i<20;i++)
{
    smoke.ObserveTemperature(new Read(heat.Acquire()));
    for(int j=0;j<4;j++)smoke.Advance(.025);
    heat.Advance(.1);heat.Publish();
    if(i==9)heat.RemoveSource(1);
    if(i==14)smoke.Remove(2);
}
var result=smoke.Publish();var warm=heat.Acquire();
Require(start.Ledger.Current==0&&cold.Sample(origin)==20&&warm.Sample(origin)>20);
Require(result.Ledger.Residual is > -1e-8 and < 1e-8&&Math.Abs(result.Ledger.Emitted-3)<1e-8);
Require(warm.InjectedJ==40000&&warm.Measure().AbsoluteErrorJ<1e-6);
Require(smoke.Records!=records&&warm.LeafCount==cold.LeafCount+63&&smoke.Drift==draft);
smoke.Bind(Discharge.Sealed,[]);
Require(!smoke.Acquire(draft)&&smoke.Drift==null);
smoke.ObserveTemperature(null);
double escaped=smoke.WallExit;
smoke.Advance(.1);
Require(smoke.WallExit==escaped&&result.Ledger.Escaped==escaped);
Console.WriteLine($"PASS public binaries, {warm.LeafCount} heat records, {result.Cells.Length} smoke records, {warm.InjectedJ} J and {result.Ledger.Emitted:G5} U");

static void Require(bool value,[System.Runtime.CompilerServices.CallerLineNumber]int line=0)
{
    if(!value)throw new InvalidOperationException("Integration check "+line);
}
sealed class Read(RefinedThermalView view):SmokeTemperature(view.Measure().MaxCelsius)
{
    public override double? Sample(double x,double y,double z)=>y>=8?null:view.Sample(new(x,y,z));
}
sealed class Stream(object token):SmokeDrift(token,4)
{
    public override double Normal(Site face,int axis,int w,int h)=>axis==0?
        4d*Math.Max(0,Math.Min(4,face.Z+w)-Math.Max(-4,face.Z))/w*
        Math.Max(0,Math.Min(8,face.Y+h)-Math.Max(4,face.Y))/h:0;
}
