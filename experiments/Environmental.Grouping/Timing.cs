using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

static partial class Lab
{
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static double Us(long ticks)=>ticks*1e6/Frequency;
    static void Timings(int worker)
    {
        string Flag(string key)=>Environment.GetEnvironmentVariable("DOTNET_"+key)??Environment.GetEnvironmentVariable("COMPlus_"+key)??"default";
        File.WriteAllText(Path.Combine(root,"host.txt"),$"{Environment.Version} {Environment.OSVersion} {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")} cores={Environment.ProcessorCount} serverGC={System.Runtime.GCSettings.IsServerGC} tiering={Flag("TieredCompilation")} pgo={Flag("TieredPGO")} disasm={Flag("JitDisasm")} frequency={Frequency}");
        using var graph=Csv("graph","kind,n,local,repeat,passes,ms,nsEdit,bytes,checksum");
        using var times=Csv("runtime","scene,strategy,repeat,batch,ms,replayMs,allocated,gen0,gen1,gen2,checksum");
        using var phases=Csv("phases","scene,strategy,setupUs,setupB,prepareUs,prepareB,advanceUs,advanceB,viewUs,viewB,viewPayload,steps,p50Us,p99Us,editPeakUs,totalMs");

        foreach(var c in Streams())
        for(int j=0;j<2;j++)
        {
            bool local=(worker+j)%2==1;
            var g=c.Create(local);
            var initial=(int[])g.Label.Clone();
            int passes=1;
            for(int rep=-1;rep<3;)
            {
                long b=Bytes(),start=GetTimestamp(),sum=0;
                for(int p=0;p<passes;p++)
                {
                    // Reverse the edits to restore the identical input for the next pass.
                    foreach(int k in c.Events){g.Set(k,!g.Open[k]);sum+=g.Label[g.Links[k].B];}
                    for(int i=c.Events.Length-1;i>=0;i--)
                    {
                        int k=c.Events[i];g.Set(k,!g.Open[k]);sum+=g.Label[g.Links[k].B];
                    }
                }
                double ms=Us(GetTimestamp()-start)/1000;
                long bytes=Bytes()-b;
                Assert(initial.AsSpan().SequenceEqual(g.Label),"restore graph");
                if(ms<15){passes=checked(passes*2);continue;}
                graph.WriteLine($"{c.Kind},{c.N},{local},{rep++},{passes},{ms},{ms*1e6/(passes*2*c.Events.Length)},{bytes},{sum/passes}");
            }
        }

        var scenes=Scene.All().Where(s=>s.Name is not ("baseline" or "reversal" or "impulse" or "chain")).ToArray();
        string[] methods=["Common","Aligned","Independent","Sleep","Incremental"];
        for(int rep=-1;rep<3;rep++)
        for(int j=0;j<scenes.Length;j++)
        {
            var s=scenes[(j+worker*3+rep+1)%scenes.Length];
            string[] labels=s.Historical!=null?[..methods,"Historical"]:methods;
            for(int k=0;k<labels.Length;k++)
            {
                string label=labels[(k+worker+rep+1)%labels.Length];
                Strategy? mode=label=="Historical"?null:Enum.Parse<Strategy>(label);
                int count=0,g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                long b=Bytes(),start=GetTimestamp();
                double checksum=0,ms;
                do
                {
                    checksum+=Run(s,mode,null);count++;
                    ms=Us(GetTimestamp()-start)/1000;
                }while(ms<15);
                long alloc=Bytes()-b;
                times.WriteLine($"{s.Name},{label},{rep},{count},{ms},{ms/count},{(double)alloc/count},{GC.CollectionCount(0)-g0},{GC.CollectionCount(1)-g1},{GC.CollectionCount(2)-g2},{checksum/count}");
                if(rep==2&&mode!=null)Run(s,mode,phases);
            }
        }
    }

    // Complete serial application. Setup, edits, convergence, transfer, snapshot
    // publication and one delayed reader. Instrumented phase pass is separate.
    static double Run(Scene s,Strategy? strategy,StreamWriter? phases)
    {
        bool trace=phases!=null;
        double[] intervals=trace?new double[s.Steps]:[];
        long b=trace?Bytes():0,start=trace?GetTimestamp():0;
        World? w=strategy is {} policy?new World(s,policy):null;
        Solve? historical=w==null?new Solve(s.Count,Mode.Exact):null;
        long init=trace?GetTimestamp()-start:0,initB=trace?Bytes()-b:0;
        long prep=0,prepB=0,advance=0,advanceB=0,publish=0,publishB=0;
        double checksum=0,editMax=0;
        View? held=null;
        for(int i=0;i<s.Steps;i++)
        {
            long t=trace?GetTimestamp():0;
            if(trace)b=Bytes();
            if(w!=null)
            {
                if(trace)
                {
                    w.Prepare(s.Changes[i]);
                    long next=GetTimestamp();prep+=next-t;prepB+=Bytes()-b;b=Bytes();
                    w.Advance(s.Input[i]);
                    advance+=GetTimestamp()-next;advanceB+=Bytes()-b;
                }
                else w.Step(s,i);
            }
            else historical!.Step(s.Input[i]);
            if(i%10==0||i==s.Steps-1)
            {
                long next=trace?GetTimestamp():0;
                if(trace)b=Bytes();
                if(held!=null)checksum+=held.Read(0,26)+held.Read(1,470);
                held=w!=null?new View(w,i+1):new View(historical!,s.Input[i],i+1);
                if(trace){publish+=GetTimestamp()-next;publishB+=Bytes()-b;}
            }
            if(trace)
            {
                intervals[i]=Us(GetTimestamp()-t);
                if(s.Changes[i].Length!=0)editMax=Max(editMax,intervals[i]);
            }
        }
        checksum+=held!.Read(0,26)+held.Read(1,470);
        if(trace)
        {
            double total=Us(GetTimestamp()-start)/1000;
            Array.Sort(intervals);
            phases!.WriteLine($"{s.Name},{strategy},{Us(init)},{initB},{Us(prep)},{prepB},{Us(advance)},{advanceB},{Us(publish)},{publishB},{held.Payload},{s.Steps},{intervals[s.Steps/2]},{intervals[(int)Ceiling(.99*s.Steps)-1]},{editMax},{total}");
        }
        return checksum;
    }
}
