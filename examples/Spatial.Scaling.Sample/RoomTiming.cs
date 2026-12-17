using static SpatialLab.Scaling.HeaterRoom;
using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static long Stamp()=>Stopwatch.GetTimestamp();
    static long RoomLoh()
    {
        var info=GC.GetGCMemoryInfo().GenerationInfo;
        return info.Length>3?info[3].SizeAfterBytes:0;
    }
    sealed class RoomTrial
    {
        internal long Worst,Update,Updates,Construct,Source,Publish,Point,Region;
        internal long Steps,Trials;
        internal double Sum;
        internal readonly long[] Ticks=new long[8];
        internal RoomHeat Last=null!;
        internal object Data()=>new{Worst,Update,Updates,Construct,Source,Publish,Point,Region,Steps,Trials,Sum,Ticks};

        internal void Run(int mode,bool trace)
        {
            long start=Stamp();
            var h=Create(mode,trace);
            long ready=Stamp();
            Worst=Math.Max(Worst,ready-start);
            Construct+=ready-start;
            h.Heater(1,First,0);
            Source+=Stamp()-ready;
            for(int i=0;i<24;i++)
            {
                if(i is 0 or 6 or 12)
                {
                    long s=Stamp();
                    if(i==12) h.Remove(1);
                    else h.Heater(1,i==0?First:Second,800);
                    Source+=Stamp()-s;
                }
                long t=Stamp();
                h.Advance(1);
                long end=Stamp();
                Update+=end-t;Updates++;
                Worst=Math.Max(Worst,end-t);
                var observation=h.Publish();
                long p=Stamp();
                Publish+=p-end;
                Worst=Math.Max(Worst,p-end);
                Sum+=observation.Sample(First);
                long q=Stamp();
                Point+=q-p;
                Sum+=observation.Joules(default,new(8,8,8));
                Region+=Stamp()-q;
            }
            if(trace)
                for(int i=0;i<Ticks.Length;i++) Ticks[i]+=h.Ticks[i];
            Last=h;Steps+=h.Steps;Trials++;
        }
    }

    static void RoomTime(string name)
    {
        int worker=name[^1]-'1';
        string[] lanes=["C0","C1","C2","C3","C4","D4"];
        string Lane(int i,int w)=>lanes[((w%2==0?i:5-i)+worker*2+w)%6];
        List<object> warm=[],rows=[],diagnostics=[];
        for(int i=0;i<6;i++)
        {
            string lane=Lane(i,0);
            List<double> trials=[];
            long start=Stamp();
            bool stable=false;
            while(trials.Count<20 && Stopwatch.GetElapsedTime(start).TotalSeconds<10)
            {
                long t=Stamp();
                new RoomTrial().Run(lane[1]-'0',false);
                trials.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                if(trials.Count>=4 && trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min())
                { stable=true;break; }
            }
            warm.Add(new{lane,trials,stable});RoomBudget();
        }
        for(int w=0;w<5;w++)
        for(int i=0;i<6;i++)
        {
            string lane=Lane(i,w);
            var run=new RoomTrial();
            var cpu=Host.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long before=GC.GetAllocatedBytesForCurrentThread(),t=Stamp();
            do run.Run(lane[1]-'0',false);
            while(Stamp()-t<Stopwatch.Frequency/10);
            long ticks=Stamp()-t,bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            rows.Add(new{lane,w,i,ticks,bytes,cpuMs,pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,
                g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,
                lohAfterLastGC=RoomLoh(),run=run.Data()});
            VerifyRoom(run.Last);RoomBudget();
        }
        for(int m=0;m<5;m++)
        {
            var run=new RoomTrial();
            run.Run(m,true);
            diagnostics.Add(new{m,run=run.Data(),detail=Detail(run.Last)});
            RoomBudget();
        }
        Save(name,new{warm,rows,diagnostics,phases=Enum.GetNames<RoomHeat.Phase>(),Stopwatch.Frequency,
            Host.PeakWorkingSet64,Environment.Version,System.Runtime.GCSettings.IsServerGC});
        Console.WriteLine($"ROOM TIMING PASS {name}");
    }
}
