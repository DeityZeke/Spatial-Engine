using System.Diagnostics;
using Spatial.Next;
using static Spatial.Next.PointOccupancy;

// Baseline-only attribution build. Each mark closes an exclusive interval.
static class Phases
{
    static readonly long[] Time=new long[18],Bytes=new long[18],Calls=new long[18];
    static long last,allocated;
    internal static void Start(){
        allocated=GC.GetAllocatedBytesForCurrentThread();last=Stopwatch.GetTimestamp();
    }
    internal static void Mark(int i){
        long t=Stopwatch.GetTimestamp(),b=GC.GetAllocatedBytesForCurrentThread();
        Time[i]+=t-last;Bytes[i]+=b-allocated;Calls[i]++;
        last=t;allocated=b;
    }
    static void Main(string[] args){
        using var file=new StreamWriter(args[0]);
        file.WriteLine("batch,phase,count,nsPerPublication,bytesPerPublication");
        var world=new OccupancyWorld();
        var keys=Layouts.Make("sheet",65536).Select(Layouts.Cell).ToArray();
        Start();for(int i=0;i<100000;i++)Mark(0);
        Console.WriteLine($"Empty mark {Time[0]*1e9/Stopwatch.Frequency/100000} ns");
        foreach(var p in keys)world.Set(p,Occupied);
        world.Publish();
        string[] labels=["stage","scratch","partition","oldLookup","freeze","same","allocateView","outerClone","record","sort","sizeLeaf","newLeaf","orderedMerge","bulkTail","account","cleanup","release","return"];
        foreach(int n in new[]{1,8,256,1024}){
            int repeats=n>32?256:4096;
            for(int j=-256;j<repeats;j++){
                if(j==0){Array.Clear(Time);Array.Clear(Calls);Array.Clear(Bytes);}
                Start();
                for(int i=0;i<n;i++){
                    var p=keys[(i*7919)&65535];
                    world.Set(p with {X=p.X+1},(j&1)==0?Occupied:Empty);
                }
                Mark(0);
                world.Publish();
                Mark(17);
            }
            for(int i=0;i<labels.Length;i++)
                file.WriteLine($"{n},{labels[i]},{Calls[i]},{Time[i]*1e9/Stopwatch.Frequency/repeats},{Bytes[i]/(double)repeats}");
        }
    }
}
