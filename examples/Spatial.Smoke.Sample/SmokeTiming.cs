using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{

    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static long Loh()
    {
        var info=GC.GetGCMemoryInfo();
        return info.GenerationInfo.Length>3?info.GenerationInfo[3].SizeAfterBytes:0;
    }
    sealed class Totals
    {
        public long Setup,Register,Move,Remove,Plume,Layer,Redistribute,Fade,Publish,Point,Region,Worst,PeakStep;
        public int Trials;
        public double Sum;
        public long Steps;
        public object? Sample;
        public void Run(SmokeMode mode,bool trace=false)
        {
            long t=Stamp();
            var f=new SmokeField(mode,diagnostics:trace);
            long r=Stamp();
            Setup+=r-t;Worst=Math.Max(Worst,r-t);
            Source(f);Register+=Stamp()-r;
            for(int k=0;k<48;k++)
            {
                t=Stamp();
                if(k==24){Source(f,9);Move+=Stamp()-t;}
                if(k==32){Off(f);Remove+=Stamp()-t;}
                if(k==40) f.Decay=1;
                long start=Stamp();
                f.Advance(.25);
                long p=Stamp();
                PeakStep=Math.Max(PeakStep,p-start);
                if(k<16) Plume+=p-start;
                else if(k<32) Layer+=p-start;
                else if(k<40) Redistribute+=p-start;
                else Fade+=p-start;
                var v=f.Publish();
                long b=Stamp();
                v.Read(new(1,28,1),out var cell);
                Sum+=cell.Concentration;
                long q=Stamp();
                Sum+=v.Quantity(new(-8,24,-8),new(8,32,8));
                long end=Stamp();
                Publish+=b-p;Point+=q-b;Region+=end-q;Worst=Math.Max(Worst,end-t);
                if(trace) Audit(v);
            }
            Trials++;Steps+=f.Steps;
            if(trace) Sample=new{f.Ticks,f.Evaluations,f.Transfers,f.PeakRecords,f.PeakEdges,f.Splits,f.Merges,
                f.LastStep,f.PeakSites,f.EdgeCapacityBytes,f.ScratchBytes,ledger=f.Publish().Ledger};
        }
    }
    static void Timing()
    {
        int worker=task[^1]-'1';
        string lanes="0123R";
        char Lane(int i,int w)=>lanes[((w%2==0?i:4-i)+2*worker+w)%5];
        SmokeMode Mode(char c)=>c=='R'?0:(SmokeMode)(c-'0');
        List<object> warm=[],rows=[],details=[];
        for(int i=0;i<5;i++)
        {
            char key=Lane(i,0);
            List<double> trials=[];
            bool stable=false;
            long a=Stamp();
            while(trials.Count<20 && Stopwatch.GetElapsedTime(a).TotalSeconds<10)
            {
                long t=Stamp();
                new Totals().Run(Mode(key));
                trials.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                if(trials.Count>=4 && trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min()){stable=true;break;}
            }
            warm.Add(new{key,trials,stable});
            Guard();
        }
        for(int w=0;w<5;w++)
        for(int i=0;i<5;i++)
        {
            char key=Lane(i,w);
            var m=Mode(key);
            var total=new Totals();
            var pause=GC.GetTotalPauseDuration();var cpu=Host.TotalProcessorTime;
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            long bytes=Bytes(),t=Stamp();
            do total.Run(m);
            while(Stamp()-t<Stopwatch.Frequency/10);
            long elapsed=Stamp()-t,allocated=Bytes()-bytes;
            rows.Add(new{w,i,key,total,elapsed,allocated,cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c,
                pauses=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=Loh()});
            Guard();
        }
        foreach(char key in lanes)
        {
            var run=new Totals();run.Run(Mode(key),true);
            details.Add(new{key,run});
        }
        Save(new{warm,rows,details,phases=Enum.GetNames<SmokeField.Phase>(),System.Runtime.GCSettings.IsServerGC,Environment.Version});
    }
}
