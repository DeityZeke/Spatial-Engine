global using static SpatialLab.PointOccupancy;
using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly string[] Extra=["single","brick64","spread64","wall64","room","door"];
    static PointOccupancy[] Map(string scene)
    {
        if(!Extra.Contains(scene))return Truth(scene);
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            bool wall=x is 0 or 15||y is 0 or 15||z is 0 or 15;
            bool hit=scene switch{
                "single"=>i==0,"brick64"=>x<4&&y<4&&z<4,"spread64"=>(x|y|z)%4==0,
                "wall64"=>x<8&&y<8&&z==0,"room"=>wall,
                _=>wall&&!(x==0&&z==7&&y is >=1 and <5)};
            return hit?Occupied:Empty;
        }).ToArray();
    }
    static void Timed(string scene,string m,string op,int n,Func<long> fn,bool duplicate,Action? reset=null)
    {
        Add(scene,m,op,n,fn,reset);
        if(duplicate)Add(scene,m+"-dup",op,n,fn,reset);
    }
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    internal static readonly Spatial.Next.GridBounds World=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    internal static Spatial.Next.VoxelRay ToNext(VoxelRay r)=>new(new(r.Origin.X,r.Origin.Y,r.Origin.Z),new(r.Direction.X,r.Direction.Y,r.Direction.Z),r.MaxParameter);
    static long Live(){GC.Collect();GC.WaitForPendingFinalizers();return GC.GetTotalMemory(true);}
    static IEnumerable<GridPoint> SandboxCells(GridBounds b){
        for(long z=b.Min.Z;z<b.Max.Z;z++)
        for(long y=b.Min.Y;y<b.Max.Y;y++)
        for(long x=b.Min.X;x<b.Max.X;x++)
            if(SandboxWorld.Seed(new(x,y,z)))yield return new(x,y,z);
    }

    static void Sample(string scene,string m,Func<long> action,int count)
    {
        var ticks=new long[count];
        long loh=Loh(),ws=Host.WorkingSet64;
        var cpu=Host.TotalProcessorTime;
        var pause=GC.GetTotalPauseDuration();
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        long b=Bytes(),start=Now();
        for(int k=0;k<count;k++){long t=Now();sink^=action();ticks[k]=Now()-t;}
        long elapsed=Now()-start,traffic=Bytes()-b;
        double ms=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        Array.Sort(ticks);
        Log(new{kind="synchronous",scene,m,count,elapsed,traffic,ms,ws,after=Host.WorkingSet64,loh,lastLoh=Loh(),
            pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,gen0=GC.CollectionCount(0)-g0,
            gen1=GC.CollectionCount(1)-g1,gen2=GC.CollectionCount(2)-g2,
            p50=ticks[count/2],p95=ticks[(count*95-1)/100],p99=ticks[(count*99-1)/100],max=ticks[^1]});
    }
    static void Register(string id){
        switch(id){
            case "bulk":Bulk();break;
            case "queries":Queries();break;
            case "local":Local();break;
            case "edits":Edits();break;
            case "construct":Construct();break;
            case "rays":Rays();break;
            case "index":Index();break;
            case "play": Play();break;
            case "terrain": Integration();break;
            case "environment": Thermal();EnvironmentReads();break;
            case "memory":Memory();break;
            case "exceptionOwnership": ExceptionOwnership();break;
            case "lifetime": Lifetime();break;
            case "extent": Extent();break;
            case "sustained": Sustained();break;
            default:throw new ArgumentException(id);
        }
    }
}
