using System.Diagnostics;
using SpatialLab.Smoke;

internal static partial class Program
{
    static void Costs()
    {
        int worker=task[^1]-'1';
        const string order="0123R";
        List<object> rows=[],warm=[],details=[],setup=[];
        var owners=Enumerable.Range(0,4).Select(i=>Lane(i)).ToArray();
        foreach(var owner in owners)Source(owner);
        foreach(int offset in new[]{0,512,1012})
        {
            char Key(int i,int w)=>order[((w%2==0?i:4-i)+worker*2+w)%5];
            for(int j=0;j<4;j++)
            {
                var owner=owners[j];
                long t=Stamp();
                while(owner.Seconds<offset)owner.Advance(.25);
                setup.Add(new{offset,j,ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds,owner.Records});
                Budget();
            }
            double Trial(char key,int window,int i,bool trace=false)
            {
                int lane=key=='R'?0:key-'0';
                long t=Stamp();
                SmokeField? ready=offset==0?null:owners[lane].Restart(trace);
                long restore=Stamp()-t;
                var pause=GC.GetTotalPauseDuration();var cpu=Host.TotalProcessorTime;
                int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
                long alloc=Bytes(),start=Stamp();
                var f=ready??Lane(lane,trace);
                if(ready==null)Source(f);
                long build=Stamp()-start,advance=0,publish=0,point=0,region=0,worst=0,maxStep=0;
                double checksum=0;
                for(int k=0;k<48;k++)
                {
                    long begin=Stamp();
                    f.Advance(.25);
                    long pub=Stamp();
                    var v=f.Publish();
                    long read=Stamp();
                    v.Read(new(1,28,1),out var cell);
                    checksum+=cell.Concentration;
                    long box=Stamp();
                    checksum+=v.Quantity(new(-8,24,-8),new(8,32,8));
                    long end=Stamp();
                    advance+=pub-begin;publish+=read-pub;point+=box-read;region+=end-box;
                    maxStep=Math.Max(maxStep,pub-begin);worst=Math.Max(worst,end-begin);
                }
                long elapsed=Stamp()-start,allocated=Bytes()-alloc;
                double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
                if(window>=0)
                    rows.Add(new{offset,key,i,window,elapsed,cpuMs,restore,build,advance,publish,point,region,
                        maxStep,worst,allocated,g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,
                        g2=GC.CollectionCount(2)-c,pauses=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=Loh(),checksum});
                if(trace)details.Add(new{offset,key,f.Ticks,f.PeakRecords,f.PeakEdges,f.EdgeCapacityBytes,
                    f.Splits,f.Merges,f.Evaluations,f.Steps,residual=Audit(f.Publish()),checksum});
                return elapsed*1000d/Stopwatch.Frequency;
            }
            for(int i=0;i<5;i++)
            {
                char key=Key(i,0);
                List<double> trials=[];
                long a=Stamp();bool stable=false;
                while(trials.Count<20&&Stopwatch.GetElapsedTime(a).TotalSeconds<10)
                {
                    trials.Add(Trial(key,-1,i));
                    if(trials.Count>=4 && trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min()){stable=true;break;}
                }
                warm.Add(new{offset,key,trials,stable});Budget();
            }
            for(int w=0;w<5;w++)for(int i=0;i<5;i++)
            {
                double span=0;
                do span+=Trial(Key(i,w),w,i);while(span<100);
                Budget();
            }
            foreach(char key in order)Trial(key,-1,0,true);
        }
        Archive(new{setup,warm,rows,details,phases=Enum.GetNames<SmokeField.Phase>(),System.Runtime.GCSettings.IsServerGC,Environment.Version});
    }
}
