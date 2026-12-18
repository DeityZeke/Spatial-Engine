using N=Spatial.Next;
namespace Baseline;
static partial class Program
{
    static N.OccupancyWorld Lane(N.Travel mode,int n)
    {
        var w=new N.OccupancyWorld(mode);
        for(int i=0;i<n;i++)w.Set(new(16*i,16,0),N.PointOccupancy.Occupied);
        w.Set(new(4096,0,0),N.PointOccupancy.Occupied);
        w.Publish();
        return w;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Footprint(N.Travel mode,int n)
    {
        long before=Heap();
        var w=Lane(mode,n);
        long bytes=Heap()-before;
        Log(new{kind="optional",mode=mode.ToString(),n,bytes,w.Acquire().Measure().SummarySlots});
        GC.KeepAlive(w);
    }

    static void Options(bool measure)
    {
        N.GridBounds bounds=new(new(-65536,-65536,-65536),new(131072,65536,65536));
        foreach(var mode in Enum.GetValues<N.Travel>())
        foreach(int n in new[]{1,4096})
        {
            if(measure){Footprint(mode,n);continue;}
            var w=Lane(mode,n);
            var view=w.Acquire();
            var scene="posts"+n;
            string model=mode.ToString();
            Pair(scene,model,"build",()=>Lane(mode,n).Acquire().Revision);
            foreach(int x in new[]{-2,0,4095})
            {
                var ray=new N.VoxelRay(new(x,.5,.5),new(1,0,0),4100);
                Check(view.Cast(bounds,ray).Candidate?.Cell.X==4096,"far hit");
                Pair(scene,model,"from"+x,()=>(long)view.Cast(bounds,ray).Proof);
            }
            var q=new N.GridPoint(0,0,0);
            bool on=false;
            N.OccupancyView first=view;
            void Flip()
            {
                w.Set(q,(on=!on)?N.PointOccupancy.Occupied:N.PointOccupancy.Empty);
                first=w.Publish();
            }
            // Include publication in this case to avoid millions of untimed reset allocations.
            Pair(scene,model,"editFirst",()=>{Flip();return (long)first.GetCell(q);});
            Pair(scene,model,"repeat",()=>(long)view.GetCell(q));
            Check(view.GetCell(q)==N.PointOccupancy.Empty,"prior view");
        }
    }
}
