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

    sealed class Consumption
    {
        public long Worst,Update,Updates,Setup,Source,Publish,Read,Steps,Trials,Reverse,Close,WorstClose,Bind,
            Wind,Partition,Projection,Transfer;
        public double Sum;
        public Consumption Data()=>this;
        void Account(PortAir a)
        {
            Wind+=a.WindTicks;Partition+=a.PartitionTicks+a.BoundaryTicks;
            Projection+=a.ProjectionTicks;Transfer+=a.LiftTicks;
        }
        internal void Run(string lane)
        {
            int d=lane[1]=='R'?0:lane[1]-'0';
            if(lane[0]=='P') Pulse(d);
            else Room(d,lane[0] switch{'A'=>24,'S'=>1,'M'=>10,_=>100});
            Trials++;
            if(!double.IsFinite(Sum)) throw new ArithmeticException();
        }
        void Room(int d,int count)
        {
            bool adaptive=count==24;
            long start=Stamp();
            var air=Channel(32,Math.Min(2,d));
            Account(air);
            var h=ChannelHeat(air,adaptive?4:1,false);
            long b=Stamp();
            var flow=new PortConsumer(air).Room(d==3);
            h.Bind(flow,1);
            Bind+=Stamp()-b;
            if(!adaptive) h.Heater(1,new(-2,2,2),800);
            long ready=Stamp();
            Setup+=ready-start;Worst=Math.Max(Worst,ready-start);
            for(int i=0;i<count;i++)
            {
                long t=Stamp();
                if(adaptive) AirStimulus(h,flow,i);
                long u=Stamp();
                h.Advance(adaptive?1:.1);
                long p=Stamp();
                var v=h.Publish();
                long r=Stamp();
                Sum+=v.Sample(new(6,2,2))+v.Joules(new(4,-16,-16),new(64,16,16));
                long end=Stamp();
                Source+=u-t;Update+=p-u;Publish+=r-p;Read+=end-r;
                Worst=Math.Max(Worst,end-t);Updates++;
            }
            if(!adaptive && h.Bindings!=1 || h.Steps>10000 || Math.Abs(h.Residual)>h.Tolerance)
                throw new InvalidOperationException("Unmatched channel");
            Steps+=h.Steps;
        }
        void Pulse(int d)
        {
            long start=Stamp();
            var o=new ThroughPort(d);
            var f=o.Field;
            long t=Stamp();
            f.RegisterSource(1,Opening.Heater,3000);
            Source+=Stamp()-t;
            for(int i=0;i<50;i++)
            {
                long command=Stamp();
                if(i==5){f.RemoveSource(1);Source+=Stamp()-command;}
                if(i is 0 or 20 or 40)
                {
                    if(i==40) o.Fixture.Edit(true);
                    o.Prepare(i<20?1:-1,i==40);
                    long now=Stamp();
                    if(i==0){Setup+=now-start;Worst=Math.Max(Worst,now-start);}
                    if(i==20) Reverse+=now-command;
                    if(i==40){Close+=now-command;WorstClose=Math.Max(WorstClose,now-command);}
                    Account(o.Air);
                    Bind+=o.Consumer.BindTicks;
                }
                t=Stamp();
                Steps+=o.Advance(.2);
                long p=Stamp();
                var view=f.Publish();
                long r=Stamp();
                Sum+=view.Sample(new(1.5,.5,.5));
                long end=Stamp();
                Update+=p-t;Publish+=r-p;Read+=end-r;
                Worst=Math.Max(Worst,end-command);Updates++;
            }
        }
    }

    static void TransferTime(string name)
    {
        int worker=name[^1]-'1';
        var lanes=(from scenario in new[]{"A","P","S","M","L"}
            from key in scenario=="A"?"0R123":"0R12" select scenario+key).ToArray();
        string Lane(int i,int w)=>lanes[((w%2==0?i:lanes.Length-1-i)+worker*6+w)%lanes.Length];
        List<object> warm=[],rows=[];
        for(int i=0;i<lanes.Length;i++)
        {
            string lane=Lane(i,0);
            List<double> trials=[];
            long start=Stamp();
            bool stable=false;
            while(trials.Count<20 && Stopwatch.GetElapsedTime(start).TotalSeconds<10)
            {
                long t=Stamp();
                new Consumption().Run(lane);
                trials.Add(Stopwatch.GetElapsedTime(t).TotalMilliseconds);
                if(trials.Count>=4 && trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min())
                { stable=true;break; }
            }
            warm.Add(new{lane,trials,stable});TransferBudget();
        }
        for(int w=0;w<5;w++)
        for(int i=0;i<lanes.Length;i++)
        {
            string lane=Lane(i,w);
            var run=new Consumption();
            var cpu=Host.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long before=GC.GetAllocatedBytesForCurrentThread(),t=Stamp();
            do run.Run(lane);
            while(run.Trials<2000 && Stamp()-t<Stopwatch.Frequency/10);
            long ticks=Stamp()-t,bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            rows.Add(new{lane,w,i,ticks,bytes,cpuMs,pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,
                g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,
                lohAfterLastGC=RoomLoh(),run=run.Data()});
            TransferBudget();
        }
        Save(name,new{warm,rows,Stopwatch.Frequency,Host.PeakWorkingSet64,
            Environment.Version,System.Runtime.GCSettings.IsServerGC});
        Console.WriteLine($"TRANSFER TIMING PASS {name}");
    }
}
