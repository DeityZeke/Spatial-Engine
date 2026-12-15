using System.Diagnostics;
using System.Numerics;
using SpatialLab;
using SpatialLab.Refinement;

internal static partial class Program
{
    // Diagnostic only. Extend the short empty batches beyond the OS process clock quantum.
    // Compare complete work to replay of the same query addresses without topology updates.
    static void Diagnose()
    {
        List<object> rows=[];
        foreach(int f in new[]{2,4})
        {
            foreach(int blocks in new[]{1,4,16,64,256})
            {
                var s=Scenario.Make("empty",4,blocks);
                var run=new Traversal();
                var view=s.World.Acquire();
                Measure("empty",blocks,f,()=>run.Run(view,s.Space,f).Queries,blocks);
            }
            foreach(var (label,bits) in new[]{("single",6),("single",14),("cluster",6),("scatter",6),("broad",4)})
            {
                Scenario s=Scenario.Make(label,bits);
                var run=new Traversal();
                var view=s.World.Acquire();
                List<Step> log=[];
                var counts=run.Run(view,s.Space,f,log);
                var path=log.Where(e=>e.Kind is not ("launch" or "exit")).Select(e=>(e.U,e.V,e.K,e.Side)).ToArray();
                Check(path.Length==counts.Queries,"trace correspondence");
                long Probe()
                {
                    int hits=0;
                    foreach(var p in path)
                    {
                        var cell=s.Space.Cell(p.U,p.V,p.K);
                        if(p.Side==1)
                            hits+=view.GetCell(cell)==PointOccupancy.Occupied?1:0;
                        else
                        {
                            var addr=view.Lattice.ResolveFinest(cell,bits-BitOperations.Log2((uint)p.Side));
                            hits+=view.Classify(addr).Occupancy==RegionOccupancy.Full?1:0;
                        }
                    }
                    return hits;
                }
                string id=label+"-"+bits;
                Measure("traverse-"+id,counts.Queries,f,()=>run.Run(view,s.Space,f).Terminals,counts.Terminals);
                Measure("queries-"+id,counts.Queries,f,Probe,counts.Terminals);
                if(bits!=14) continue;
                foreach(var shape in s.Shapes.ToArray()) s.Edit(shape,false);
                var clear=s.World.Publish();
                int cycles=0;
                long ticks=0;
                for(int i=0;i<2000;i++){run.Run(view,s.Space,f); run.CollapseClear(clear);}
                long begin=Stopwatch.GetTimestamp();
                do
                {
                    run.Run(view,s.Space,f);
                    long start=Stopwatch.GetTimestamp();
                    var c=run.CollapseClear(clear);
                    ticks+=Stopwatch.GetTimestamp()-start;
                    Check(c.Merges==counts.Splits && c.Active==1,"merge result");
                    cycles++;
                }while(Stopwatch.GetElapsedTime(begin).TotalSeconds<.5);
                rows.Add(new{label="collapse",f,cycles,counts.Splits,ns=ticks*1e9/Stopwatch.Frequency/cycles});
            }
        }
        Save("diagnostic",rows);
        Console.WriteLine($"PASS diagnostic {rows.Count} batches");

        void Measure(string label,long work,int f,Func<long> sample,long expected)
        {
            void Batch()
            {
                long total=0;
                for(int j=0;j<256;j++) total=checked(total+sample());
                Check(total==checked(256*expected),"diagnostic result");
            }
            long start=Stopwatch.GetTimestamp();
            do Batch(); while(Stopwatch.GetElapsedTime(start).TotalSeconds<.15);
            var cpu=Host.TotalProcessorTime;
            int iterations=0;
            start=Stopwatch.GetTimestamp();
            do {Batch(); iterations+=256;} while(Stopwatch.GetElapsedTime(start).TotalSeconds<.5);
            double ns=Stopwatch.GetElapsedTime(start).TotalNanoseconds/iterations;
            rows.Add(new{label,f,work,iterations,ns,cpuNs=(Host.TotalProcessorTime-cpu).TotalNanoseconds/iterations});
        }
    }
}
