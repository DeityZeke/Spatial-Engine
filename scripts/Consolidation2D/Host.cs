global using Spatial.Activity;
global using SpatialLab.Smoke;
global using N=Spatial.Next;
namespace Baseline;

static partial class Program
{
    static void Register(string id)
    {
        switch(id)
        {
            case "profile":Profile();break;
            case "proof":Proof();break;
            case "access":Access();break;
            case "contact":Contact();break;
            case "workshop":Workshop();break;
            case "density":Density();break;
            case "operation":Operation();break;
            case "publish":Publish();break;
            case "memory":Memory();break;
            case "paced":Paced();break;
            case "tail":Tail();break;
            case "secondary":Secondary();break;
            case "review":Review();break;
            case "clear":Clear();break;
            default:throw new ArgumentException(id);
        }
    }
    static void Trial(string scene,string model,string op,Func<long> job,int n=1,Action? reset=null)
    {
        Add(scene,model,op,n,job,reset);
        Add(scene,model+"-dup",op,n,job,reset);
    }
    static readonly Cell Origin=new(18,3,18);
    static N.OccupancyWorld Shells(int count,int offset=16)
    {
        var world=new N.OccupancyWorld();
        for(int j=0;j<count;j++)
        for(int x=0;x<8;x++)for(int y=0;y<8;y++)
        {
            int lo=j*10+offset;
            foreach(int k in new[]{0,7})
            {
                world.Set(new(lo+x,k,y),N.PointOccupancy.Occupied);
                world.Set(new(lo+k,y,x),N.PointOccupancy.Occupied);
                world.Set(new(lo+x,y,k),N.PointOccupancy.Occupied);
            }
        }
        world.Publish();return world;
    }
    static void Profile()
    {
        foreach(int count in new[]{0,1,16,256})
        {
            var v=Shells(count).Acquire();
            var pop=v.Measure().Population;
            var trace=new Spatial.Activity.Trace();
            var f=new Plume(new(4096,4,v)){Diagnostics=trace};
            f.Set(1,Origin,2);
            List<Cell> points=[];
            int ceiling=0;
            for(int i=0;i<12;i++)
            {
                f.Step();ceiling+=trace.Ceiling;
                points.AddRange(trace.Queries.Where(p=>p.Y>=0).Select(p=>new Cell(p.X/4,p.Y/4,p.Z/4)));
            }
            Log(new{kind="request",count,ceiling,f.Inspections,f.Transfers,requests=points.Count,
                unique=points.Distinct().Count(),roots=points.Select(p=>p.Key(16)).Distinct().Count(),
                words=points.Select(p=>p.Key(4)).Distinct().Count(),partitionZero=pop[0],
                hot=points.GroupBy(p=>p).Max(g=>g.Count())});
        }
    }
}
