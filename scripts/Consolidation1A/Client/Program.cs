using SpatialLab;
using System.Reflection;
using System.Numerics;
#if SMOKE || SMOKEW || SMOKET || SMOKEBOTH
using SpatialLab.Smoke;
#endif

// Each symbol is compiled into a fresh directory. Private cases are inspection only.
var lattice=new DomainLattice(5,5,5,5);
string Loaded()=>string.Join(" ",AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetName().Name!)
    .Where(n=>n.StartsWith("Spatial.")||n.Contains("Godot")).Order());
void Require(bool ok){if(!ok)throw new InvalidOperationException(args[0]);}
Console.WriteLine($"begin {args[0]} loaded=[{Loaded()}]");
long bytes=GC.GetAllocatedBytesForCurrentThread();
#if ADDRESS
var signed=new DomainLattice(5,4,5,7);
var id=signed.Resolve(new(-.001,2,3),3);
Require(signed.TryGetParent(id,out var parent)&&signed.GetFinestBounds(id).Min.X==-4&&parent.Depth==2);
var custom=new Dictionary<CellAddress,int>{{id,7}};
Require(custom[signed.ResolveFinest(new(-1,2,0),3)]==7);
try{signed.ResolveFinest(new(1L<<51,0,0),3);Require(false);}catch(ArgumentOutOfRangeException){}
Console.WriteLine($"custom {id} count={custom.Count}");
#elif OCC
foreach(var profile in Enum.GetValues<OccupancyProfile>())
{
    var world=new OccupancyWorld(lattice,profile);var old=world.Acquire();
    GridPoint p=new(-1,0,0);world.StageCell(p,true);var current=world.Publish();
    Require(old.GetCell(p)==PointOccupancy.Empty&&current.GetCell(p)==PointOccupancy.Occupied);
    Console.WriteLine($"{profile} {current.Revision}");
}
#elif WIND
var field=new SpatialLab.Wind.WindField(lattice,SpatialLab.Wind.WindSource.Constant(Vector3.UnitX),3);
Require(field.Evaluate(new(-.5,1,1),0)==Vector3.UnitX);
#elif FLOW
var flow=new SpatialLab.Flow.FlowField(SpatialLab.Flow.FlowSource.Uniform(lattice,Vector3.UnitZ),3,5,4);
Require(flow.Sample(new(-2,1,1))==Vector3.UnitZ);
#elif HEAT
var heat=new SpatialLab.Thermal.ThermalField(new SpatialLab.Thermal.ThermalGrid(new(-4,0,-4),8,8,8));
DomainPoint pt=new(.5,1,.5);var ambient=heat.Acquire();heat.RegisterSource(2,pt,1000);
heat.Advance(.1);var warm=heat.Publish();
Require(warm.Sample(pt)>ambient.Sample(pt)&&warm.Measure().AbsoluteErrorJ<1e-8);
#elif SMOKE || SMOKEW || SMOKET || SMOKEBOTH
var smoke=new SmokeField(SmokeMode.Adaptive,policy:Condensation.Profile);
var previous=smoke.Publish();
#if SMOKEW || SMOKEBOTH
smoke.Bind(Discharge.Passive,[new(1,Surface.West,0,-4,8),new(2,Surface.East,0,-4,8)]);
Require(smoke.Acquire(new Draft(smoke.Support)));
#endif
#if SMOKET || SMOKEBOTH
smoke.ObserveTemperature(new LocalHeat());
#endif
smoke.Set(1,new(0,1,0),2);smoke.Advance(.25);var view=smoke.Publish();
Require(previous.Ledger.Current==0&&view.Ledger.Current>0&&Math.Abs(view.Ledger.Residual)<1e-9);
Require((smoke.TemperatureReads>0)==(smoke.Temperature!=null)&&(smoke.Samples>0)==(smoke.Drift!=null));
Console.WriteLine($"records={smoke.Records} temperatureReads={smoke.TemperatureReads} windReads={smoke.Samples} exterior={view.Ventilation?.ExteriorMass.Length??0}");
#elif PRIVATE
Console.WriteLine(typeof(SpatialLab.AssociationItemIndex));
Console.WriteLine(typeof(SpatialLab.Scaling.PortProjection));
#elif OBJECTS || BALANCE
var binary=Assembly.LoadFrom(Path.GetFullPath(args[1]));
Type Get(string s)=>binary.GetType("SpatialLab."+s,true)!;
#if OBJECTS
var item=Get("WorkloadItem");var items=Array.CreateInstance(item,2);
for(int i=0;i<2;i++)items.SetValue(Activator.CreateInstance(item,new GridPoint(10-9*i,0,0),1),i);
var index=Get("AssociationItemIndex");
var writer=index.GetConstructors().Single().Invoke([items,Enum.Parse(Get("AssociationLayout"),"Terminals"),null,4,true]);
for(int i=0;i<2;i++)index.GetMethod("Add")!.Invoke(writer,[i]);
index.GetMethod("Finish")!.Invoke(writer,null);
List<int> ids=[];
index.GetMethod("Nearest")!.Invoke(writer,[default(GridPoint),1,ids,Activator.CreateInstance(Get("ItemQueryWork"))]);
Require(ids.Count==1&&ids[0]==1);Console.WriteLine($"internal={index.IsNotPublic}, nearest={ids[0]}");
#else
var link=Get("Scaling.PortLink");var links=Array.CreateInstance(link,3);
object Edge(int a,int b,double g,double q)=>Activator.CreateInstance(link,a,b,g,q)!;
links.SetValue(Edge(0,-1,0,-2),0);links.SetValue(Edge(1,-1,0,2),1);links.SetValue(Edge(0,1,1,0),2);
var projection=Get("Scaling.PortProjection");
var result=projection.GetMethod("Balance",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,[2,links,1400,null]);
Require(Math.Abs((double)link.GetProperty("Q")!.GetValue(links.GetValue(2))!-2)<1e-9);
Console.WriteLine($"internal={projection.IsNotPublic} {result}");
#endif
#else
#error Specify Trial
#endif
Console.WriteLine($"PASS {args[0]} scopedBytesIncludingJitAndLogging={GC.GetAllocatedBytesForCurrentThread()-bytes} loaded=[{Loaded()}]");
#if SMOKEW || SMOKEBOTH
sealed class Draft(object support):SmokeDrift(support,2)
{
    public override double Normal(Site p,int axis,int w,int h)=>axis!=0?0:
        2d*Math.Max(0,Math.Min(4,p.Z+w)-Math.Max(-4,p.Z))/w*Math.Max(0,Math.Min(8,p.Y+h)-p.Y)/h;
}
#endif
#if SMOKET || SMOKEBOTH
sealed class LocalHeat():SmokeTemperature(60)
{
    public override double? Sample(double x,double y,double z)=>y<1?60:20;
}
#endif
