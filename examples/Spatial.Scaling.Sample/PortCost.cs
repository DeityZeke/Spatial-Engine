using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    sealed class PortTotals
    {
        public long Elapsed,Setup,Create,Thermal,Wind,Interior,Boundary,Projection,Lift,Bind,Source,Advance,
            Publish,Read,Reverse,Close,Map,Edit,Steps,PeakCall,PeakSetup,PeakReverse,PeakClose;
        public double Checksum;
        public int Trials;

        internal void Measure(string mode,int width=32)
        {
            long start=Stopwatch.GetTimestamp();
            var o=new Opening(mode,width);
            var e=o.Heat;var f=e.Field;
            Create+=o.CreateTicks;
            Thermal+=o.ThermalTicks;
            long t=Stopwatch.GetTimestamp();
            f.RegisterSource(1,Opening.Heater,3000);
            Source+=Stopwatch.GetTimestamp()-t;
            for(int i=0;i<50;i++)
            {
                long command=Stopwatch.GetTimestamp();
                if(i==5)
                {
                    f.RemoveSource(1);
                    Source+=Stopwatch.GetTimestamp()-command;
                }
                if(i is 0 or 20 or 40)
                {
                    if(i==40)
                    {
                        o.Edit(true);
                        Edit+=o.EditTicks;Map+=o.MapTicks;
                    }
                    o.Prepare(i<20?1:-1,i==40);
                    long now=Stopwatch.GetTimestamp();
                    if(i==0){Setup+=now-start;PeakSetup=Math.Max(PeakSetup,now-start);}
                    if(i==20){Reverse+=now-command;PeakReverse=Math.Max(PeakReverse,now-command);}
                    if(i==40){Close+=now-command;PeakClose=Math.Max(PeakClose,now-command);}
                    if(o.Air is {} a)
                    {
                        Wind+=a.WindTicks;
                        Interior+=a.PartitionTicks;
                        Boundary+=a.BoundaryTicks;
                        Projection+=a.ProjectionTicks;
                        Lift+=a.LiftTicks;
                        Bind+=o.BindTicks;
                    }
                }
                t=Stopwatch.GetTimestamp();
                Steps+=o.Advance(.2);
                long p=Stopwatch.GetTimestamp();
                var view=f.Publish();
                long r=Stopwatch.GetTimestamp();
                Checksum+=view.Sample(new(1.5,.5,.5));
                long end=Stopwatch.GetTimestamp();
                Advance+=p-t;Publish+=r-p;Read+=end-r;
                PeakCall=Math.Max(PeakCall,end-command);
            }
            Wind+=e.WeatherTicks;
            if(mode=="T3") Interior+=e.FaceTicks;
            Elapsed+=Stopwatch.GetTimestamp()-start;
            Trials++;
            if(Math.Abs(f.SimulationSeconds-10)>1e-8 || f.SourceCount!=0 || !double.IsFinite(Checksum))
                throw new InvalidOperationException("Incomplete timing replay");
        }
    }
    static void PortTime(string name)
    {
        int round=name[^1]-'1';
        List<object> rows=[];
        string[][] orders=[["Fine","Mixed","Duplicate"],["Mixed","Duplicate","Fine"],["Duplicate","Fine","Mixed"]];
        void Window(string key,int pass,int count)
        {
            string mode=key=="Duplicate"?"Fine":key;
            var t=new PortTotals();
            var gc=Enumerable.Range(0,3).Select(GC.CollectionCount).ToArray();
            var pause=GC.GetTotalPauseDuration();
            long cpu=Host.TotalProcessorTime.Ticks;
            long alloc=GC.GetAllocatedBytesForCurrentThread();
            for(int j=0;j<count;j++) t.Measure(mode);
            alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
            cpu=Host.TotalProcessorTime.Ticks-cpu;
            for(int j=0;j<3;j++) gc[j]=GC.CollectionCount(j)-gc[j];
            rows.Add(new{key,pass,t,cpu,alloc,gc,pause=(GC.GetTotalPauseDuration()-pause).Ticks});
            PortBudget(t.Steps);
        }
        foreach(string key in orders[round]) Window(key,-2,1);
        foreach(string key in orders[round].Reverse()) Window(key,-1,4);
        for(int pass=0;pass<6;pass++)
        {
            var sequence=orders[(round+pass)%3];
            foreach(var key in pass<3?sequence.AsEnumerable():sequence.Reverse()) Window(key,pass,12);
            Save(name,new{rows,portSteps,Stopwatch.Frequency});
        }
        Console.WriteLine($"{name} {rows.Count} windows, {portSteps} steps");
    }
}
