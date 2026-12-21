using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Windward;
using System.Numerics;

static void Check(bool pass,string name)
{
    if(!pass)throw new InvalidDataException(name);
}

Support ready=new(true,true);
var unattended=new EnvironmentRun(true,true,ready);
string digest=SourceReplay.History(unattended);
Check(unattended.WindReads==0&&unattended.State.Energy!.Value.SuppliedJ==18600,"zero sampling / delivered energy");
Console.WriteLine($"PHYSICAL {digest} steps=50 observers=0 windReads={unattended.WindReads}");

foreach(int dt in new[]{100,200})
foreach(int period in new[]{200,500,1000})
{
    var run=new EnvironmentRun(true,false,ready);
    run.Rates(dt,period);
    run.Switch();
    List<long> emitted=[];
    run.Published+=()=>emitted.Add(run.State.Milliseconds);
    for(int j=0;j<300;j++)run.Tick(1d/60);
    Check(emitted.SequenceEqual(Enumerable.Range(1,5000/period).Select(i=>(long)((i*period+dt-1)/dt)*dt))&&
        run.State.Steps==5000/dt&&run.State.Energy!.Value.SuppliedJ==40000,"accepted deadlines");
    Console.WriteLine($"CLOCK step={dt} output={period} emitted={string.Join(',',emitted)}");
    run.Pause(true);
    var saved=run.State;
    run.Tick(1);
    Check(run.State==saved,"paused");
    foreach(var bad in new[]{saved with{Deadline=0},saved with{Support=default},saved with{Pending=double.NaN},
        saved with{Energy=null},saved with{Power=30000},saved with{Weather=default},saved with{Wind=true}})
    {
        try{run.Restore(bad);throw new Exception("accepted incompatible state");}
        catch(InvalidDataException){Check(run.State==saved,"rejection mutated state");}
    }
}
foreach(int speed in new[]{1,5,10,30,60})
{
    var run=new EnvironmentRun(true,true,ready);
    run.Accelerate(speed);run.Tick(.037);
    var continued=new EnvironmentRun(true,true,ready);
    continued.Restore(run.State);
    run.Tick(1);continued.Tick(1);
    Check(run.State==continued.State&&run.State.Steps==(long)(10.37*speed),"speed and fractional restart");
}
foreach(var v in new[]{Vector3.UnitX,Vector3.UnitY,Vector3.UnitZ})
foreach(int sign in new[]{-1,1})
{
    var sample=Velocity.Constant(sign*v).Sample(EnvironmentRun.Station,0);
    var enu=WindAxes.DomainVelocity(sample);
    Check(enu==(sign*v.X,-sign*v.Z,sign*v.Y)&&WindAxes.WorldVelocity(enu.East,enu.North,enu.Up)==sample,"signed basis");
}
var w=new EnvironmentRun(false,true,default);
var first=w.SampleStation();
w.Tick(1);
Check(w.SampleStation()!=first&&w.State.Energy==null,"wind only");
w.Prescribe(new(283.15,false,43));
Check(w.SampleStation().World==new Vector3(-4,0,0),"steady");
var none=new EnvironmentRun(false,false,default);
var initial=none.State;
none.Tick(1);
Check(none.State==initial&&none.WindReads==0,"omitted");
Console.WriteLine("PASS rates, transactional rejection, basis, independent capabilities");

if(args.Length==1)
{
    // Read actual PE metadata without loading Godot or game code into this process.
    string[] expected=["Dynamics","Spatial.Core.Next","Spatial.Objects","Spatial.Volumes","Spatial.Observations","Spatial.PlayableWorld"];
    HashSet<string> seen=[];
    foreach(string path in Directory.EnumerateFiles(args[0],"*.dll",SearchOption.AllDirectories))
    {
        using var stream=File.OpenRead(path);
        using var pe=new PEReader(stream);
        var md=pe.GetMetadataReader();
        string name=md.GetString(md.GetAssemblyDefinition().Name);
        var references=md.AssemblyReferences.Select(h=>md.GetString(md.GetAssemblyReference(h).Name)).ToArray();
        Console.WriteLine($"PE {name} -> {string.Join(", ",references)}");
        Check(seen.Add(name)&&references.All(r=>expected.Contains(r)||r.StartsWith("System.")||
            r is "GodotSharp" or "GodotSharpEditor" or "netstandard" or "mscorlib"),"foreign reference");
    }
    Check(seen.SetEquals(expected),"deployment inventory");
    using var manifest=System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(args[0],"Spatial.PlayableWorld.deps.json")));
    foreach(var lib in manifest.RootElement.GetProperty("libraries").EnumerateObject())
    {
        Console.WriteLine("LIB "+lib.Name);
        Check(lib.Name.Split('/')[0] is "GodotSharp" or "GodotSharpEditor"||expected.Contains(lib.Name.Split('/')[0]),"foreign library");
    }
}
