using Spatial.Activity;
using Spatial.Next;

var world=new OccupancyWorld();
world.Set(new(4,0,4),PointOccupancy.Nonresident);
var field=new Plume(new(256,4,world.Publish()))
{
    Access=Acquisition.Neighborhood,
    Application=Execution.Mask,
    Publishing=Publication.Pages
};
var dry=field.Publish();
var point=new Cell(16,0,16);
world.Set(new(4,0,4),PointOccupancy.Empty);
field.Replace(world.Publish());
field.Set(1,point,2);
field.Step();
var old=field.Publish();
field.Provider=p=>new(.5,0,1.8);
field.Remove(1);
field.Step();
if(dry.Read(point)!=null||old.Read(point)!=.05||!(field.Publish().Read(point.Move(1,1))>0))
    throw new InvalidOperationException();
var loaded=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetName().Name!)
    .Where(n=>n.StartsWith("Spatial.")).Order().ToArray();
if(!loaded.SequenceEqual(new[]{"Spatial.Activity","Spatial.Core.Next"}))throw new InvalidOperationException();
Console.WriteLine("PASS standalone observation "+string.Join(", ",loaded));
