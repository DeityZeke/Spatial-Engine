extern alias immediate;
using System.Diagnostics;
using System.Runtime;
using IslandLab;
using OldIsland=immediate::IslandLab.Atmosphere;
using OldFrame=immediate::IslandLab.Frame;
using OldSlice=immediate::Slice;

static partial class Compare
{
    static immediate::Case Baseline(Case s)=>System.Text.Json.JsonSerializer.Deserialize<immediate::Case>(
        System.Text.Json.JsonSerializer.Serialize(s))!;
    enum Lane { Frozen, Direct, Point, Mask, Minimal }
    sealed record Job(string Id,Case? Section=null,bool C=true,bool Wet=false,bool Trace=false,
        int Seconds=1800,int Frames=1,int Readers=128,int Remote=0,long Shift=0,int Fields=0)
    {
        public bool Island=>Section==null&&Fields==0;
    }
    static IEnumerable<Job> Jobs()
    {
        Case p=new("pulse");
        yield return new("B",p,false);
        foreach(int t in new[]{0,1,2})
        foreach(int m in new[]{0,1,2,3})
            if(t==0||m==3)yield return new($"T{t}M{m}",p with{Method=t,Mode=m});
        yield return new("Coast",p with{Kind="coast",Flux=80,Mode=3});
        yield return new("Ridge",p with{Kind="ridge"});
        yield return new("Extent",p with{Extent=48000});
        foreach(long shift in new[]{1L<<34,-(1L<<34)})
            yield return new(shift>0?"East":"West",p with{Origin=shift},Shift:shift);
        yield return new("Remote",p,Remote:1024);
        yield return new("Wider",p with{Width=48000,Extent=48000});
        yield return new("Deeper",p with{Lid=3600});
        yield return new("Finer",p with{Dx=187.5,Dz=75});
        yield return new("Demand",p,Readers:32768);
        yield return new("History",p,Frames:12);
        yield return new("Trace0",p,Trace:true);
        yield return new("Trace1",p with{Method=1,Mode=3},Trace:true);
        yield return new("TraceDry",Trace:true,Seconds:900);
        yield return new("TraceWet",Wet:true,Trace:true,Seconds:900);
        yield return new("Trace2",p with{Method=2,Mode=3},Trace:true);
        yield return new("Dry",Seconds:3600);
        yield return new("Wet",Wet:true,Seconds:3600);
        foreach(int n in new[]{1,2,4,8})yield return new("Passive"+n,Fields:n,Seconds:0,Frames:0,Readers:0);
    }

    static readonly Process Self=Process.GetCurrentProcess();
    static long Alloc()=>GC.GetAllocatedBytesForCurrentThread();
    static double Ms(long ticks)=>ticks*1000d/Frequency;
    static long Cpu()=>Self.TotalProcessorTime.Ticks;
    sealed class Row
    {
        public double TotalMs,WorkflowWithEditMs,CpuMs,RegisterMs,PublishSpatialMs,DiscoverMs,ConvertMs,InitMs,FactorMs,
            AdvanceMs,StepUs,CellStepNs,HourMs,PublishMs,ReadMs,ReadNs,AcquireNs,EditMs,RecompileMs,
            EditInitMs,PrepareMs,InvalidateMs,ReprepareMs,P50Us,P95Us,P99Us,MaxUs,
            PredictMs,PressureMs,SolveMs,CorrectMs,BoundaryMs,TransportMs,BuildMs,ApplyMs,SurfaceMs,
            ThermalMixMs,ViscousMs,RetryMs,WaterMs,EvapMs,AuditMs,PauseMs,
            AllocB,SpatialAllocB,InitAllocB,AdvanceAllocB,PublishAllocB,ReadAllocB,ReuseAllocB,EditAllocB,
            StateB,ScratchB,FactorB,MeshB,HistoryB,PreparedB,SpatialB,GeometryB,TemporaryB,HeldSpatialUpperB,
            RetainedB,Gen0,Gen1,Gen2,Active,Steps,Retries,Solves,Reads,Roots,Remote,Seconds,Frames,Consumers,
            Cfl,Div,Pressure,HeatError,EnergyError,WaterError,Input,Peak,Min,KE,Precip,Checksum;
        long start,bytes,cpu,pause;
        int g0,g1,g2;
        public void Begin()
        {
            g0=GC.CollectionCount(0);g1=GC.CollectionCount(1);g2=GC.CollectionCount(2);
            pause=GC.GetTotalPauseDuration().Ticks;cpu=Cpu();bytes=Alloc();start=GetTimestamp();
        }
        public void End()
        {
            TotalMs=Ms(GetTimestamp()-start);AllocB=Alloc()-bytes;CpuMs=(Cpu()-cpu)/1e4;
            PauseMs=(GC.GetTotalPauseDuration().Ticks-pause)/1e4;
            Gen0=GC.CollectionCount(0)-g0;Gen1=GC.CollectionCount(1)-g1;Gen2=GC.CollectionCount(2)-g2;
        }
        public void Finish(long[] samples)
        {
            WorkflowWithEditMs=TotalMs+EditMs+RecompileMs+EditInitMs;
            StepUs=AdvanceMs*1e3/Steps;CellStepNs=StepUs*1e3/Active;
            if(Seconds>0)HourMs=AdvanceMs*3600/Seconds;
            if(Consumers>0)ReadNs=ReadMs*1e6/Consumers;
            if(samples.Length>0)
            {
                Array.Sort(samples,0,(int)Steps);
                double Q(double q)=>Ms(samples[(int)Ceiling(q*Steps)-1])*1e3;
                P50Us=Q(.5);P95Us=Q(.95);P99Us=Q(.99);MaxUs=Q(1);
            }
            RetainedB=StateB+ScratchB+MeshB+FactorB+HistoryB+PreparedB+SpatialB+GeometryB;
        }
    }
    static Row Measure(Job job,Lane lane,Grid grid,int[] heights)
    {
        // Physical inputs (including independent raster fixture) exist before the timer.
        bool historical=lane==Lane.Frozen,spatial=lane is Lane.Point or Lane.Mask,mask=lane==Lane.Mask;
        bool trace=job.Trace;
        var s=job.Section;
        var prior=s==null?null:Baseline(s);
        Scene scene=new("A",Moist:job.Wet,Rain:job.Wet);
        immediate::IslandLab.Scene archivedScene=new("A",Moist:job.Wet,Rain:job.Wet);
        Row r=new(){Seconds=job.Seconds,Frames=job.Frames,Consumers=job.Readers*job.Frames,Remote=spatial?job.Remote:0};
        long[] samples=trace?new long[job.Seconds*4]:[];
        object[] held=new object[job.Frames];
        OldIsland? oi=null;Atmosphere? island=null;OldSlice? os=null;Slice? section=null;
        OccupancyWorld? world=null;OccupancyView? view=null;Columns? cache=null;ColumnGeometry? geometry=null;
        r.Begin();
        long b=Alloc(),t=GetTimestamp();
        if(spatial)
        {
            world=Register(grid,heights,job.Remote);
            r.RegisterMs=Ms(GetTimestamp()-t);t=GetTimestamp();
            view=world.Publish();
            r.PublishSpatialMs=Ms(GetTimestamp()-t);
            cache=new Columns();
            geometry=cache.Acquire(view,grid,mask);
            r.DiscoverMs=Ms(cache.DiscoveryTicks);r.ConvertMs=Ms(cache.ConversionTicks);
            r.Reads=cache.Reads;r.GeometryB=geometry.Bytes;r.TemporaryB=cache.TemporaryBytes;
            r.SpatialAllocB=Alloc()-b;
        }
        b=Alloc();t=GetTimestamp();
        if(s==null)
        {
            if(historical)oi=new(archivedScene);
            else island=new(scene,geometry,lane==Lane.Minimal);
        }
        else if(historical)os=new(prior!,job.C,trace);
        else section=new(s,job.C,trace,geometry);
        r.InitMs=Ms(GetTimestamp()-t);r.InitAllocB=Alloc()-b;
        int sample=0;
        double check=0;
        for(int frame=0;frame<held.Length;frame++)
        {
            int target=job.Seconds*(frame+1)/held.Length;
            b=Alloc();t=GetTimestamp();
            if(!trace)
            {
                if(os!=null)os.Advance(target);
                else if(section!=null)section.Advance(target);
                else if(oi!=null)oi.Advance(target);
                else island!.Advance(target);
            }
            else if(s==null)
            {
                while((oi?.Time??island!.Time)<target)
                {
                    long stamp=GetTimestamp();
                    if(oi!=null)oi.Step(target-oi.Time);else island!.Step(target-island.Time);
                    samples[sample++]=GetTimestamp()-stamp;
                }
            }
            else
            {
                while((os?.Time??section!.Time)<target)
                {
                    long stamp=GetTimestamp();
                    if(os!=null)os.Step(target-os.Time);else section!.Step(target-section.Time);
                    samples[sample++]=GetTimestamp()-stamp;
                }
            }
            r.AdvanceMs+=Ms(GetTimestamp()-t);r.AdvanceAllocB+=Alloc()-b;
            b=Alloc();t=GetTimestamp();
            object f=held[frame]=os!=null?os.Publish():section!=null?section.Publish():
                oi!=null?new OldFrame(oi):new IslandLab.Frame(island!);
            r.PublishMs+=Ms(GetTimestamp()-t);r.PublishAllocB+=Alloc()-b;
            b=Alloc();t=GetTimestamp();
            for(int j=0;j<job.Readers;j++)
            {
                double x=(j%31-15)*750;
                check+=f switch
                {
                    immediate::Frame q=>q.Read(prior!,x+s!.Origin,1650),
                    Frame q=>q.Read(s!,x+s!.Origin,1650),
                    OldFrame q=>q.Sample(x,0,1650,target)!.Value.AirC,
                    IslandLab.Frame q=>q.Sample(x,0,1650,target)!.Value.AirC,
                    _=>throw new Exception()
                };
            }
            r.ReadMs+=Ms(GetTimestamp()-t);r.ReadAllocB+=Alloc()-b;
        }
        r.End();
        r.Checksum=check;
        if(s==null)
        {
            r.Active=oi?.Active??island!.Active;r.Steps=oi?.Steps??island!.Steps;
            r.Solves=oi?.Solves??island!.Solves;r.Retries=r.Solves-r.Steps;
            r.StateB=oi?.StateBytes??island!.StateBytes;r.ScratchB=oi?.ScratchBytes??island!.ScratchBytes;
            r.FactorB=oi?.FactorBytes??island!.FactorBytes;r.MeshB=(oi?.MeshBytes??island!.MeshBytes)-r.FactorB;
            r.HistoryB=held.Length*(held[0] is OldFrame old?old.Bytes:((IslandLab.Frame)held[0]).Bytes);
            r.FactorMs=Ms(oi?.FactorTicks??island!.FactorTicks);
            r.PredictMs=Ms(oi?.MomentumTicks??island!.MomentumTicks);
            r.PressureMs=Ms(oi?.PressureTicks??island!.PressureTicks);
            r.SolveMs=Ms(oi?.SubTicks??island!.SubTicks);
            r.TransportMs=Ms(oi?.TransportTicks??island!.TransportTicks);
            r.SurfaceMs=Ms(oi?.ThermalTicks??island!.ThermalTicks);
            r.BoundaryMs=Ms(oi?.BoundaryTicks??island!.BoundaryTicks);
            r.WaterMs=Ms(oi?.MoistureTicks??island!.MoistureTicks);
            r.EvapMs=Ms(oi?.EvapTicks??island!.EvapTicks);
            r.AuditMs=Ms(oi?.AuditTicks??island!.AuditTicks);
            r.Div=oi?.WorstResidual??island!.WorstResidual;r.Cfl=oi?.MaxCfl??island!.MaxCfl;
            r.EnergyError=oi?.MaxEnergyError??island!.MaxEnergyError;r.WaterError=oi?.MaxWaterError??island!.MaxWaterError;
            r.Peak=oi?.MaxSpeed??island!.MaxSpeed;r.Min=(oi?.Theta??island!.Theta).Min();
            r.Precip=oi?.Deposited??island!.Deposited;r.Input=oi?.Solar??island!.Solar;
        }
        else
        {
            int n=grid.X*grid.Z;
            r.Active=os?.Active??section!.Active;r.Steps=os?.Steps??section!.Steps;
            r.Retries=os?.Retries??section!.Retries;r.Solves=job.C?r.Steps+r.Retries:0;
            r.FactorB=os?.FactorBytes??section!.FactorBytes;
            r.StateB=8L*(4*n+2*grid.X);r.MeshB=4L*grid.X;r.HistoryB=held.Length*8L*(4*n+grid.X);
            r.ScratchB=(os?.Logical??section!.Logical)-r.FactorB-r.StateB-r.MeshB;
            r.FactorMs=Ms(os?.Setup??section!.Setup);
            r.PredictMs=Ms(os?.PredictTicks??section!.PredictTicks);
            r.SolveMs=Ms(os?.SolveTicks??section!.SolveTicks);
            r.CorrectMs=Ms(os?.CorrectTicks??section!.CorrectTicks);
            r.BoundaryMs=Ms(os?.BoundaryTicks??section!.BoundaryTicks);
            r.TransportMs=Ms(os?.TransportTicks??section!.TransportTicks);
            r.BuildMs=Ms(os?.BuildTicks??section!.BuildTicks);r.ApplyMs=Ms(os?.ApplyTicks??section!.ApplyTicks);
            r.SurfaceMs=Ms(os?.SurfaceTicks??section!.SurfaceTicks);
            r.ThermalMixMs=Ms(os?.ThermalTicks??section!.ThermalTicks);r.ViscousMs=Ms(os?.ViscousTicks??section!.ViscousTicks);
            r.RetryMs=Ms(os?.RetryTicks??section!.RetryTicks);r.AuditMs=Ms(os?.AuditTicks??section!.AuditTicks);
            r.Div=os?.WorstDiv??section!.WorstDiv;r.Pressure=os?.WorstPressure??section!.WorstPressure;
            r.Cfl=os?.MaxCfl??section!.MaxCfl;r.HeatError=os?.PeakHeatError??section!.PeakHeatError;
            r.EnergyError=os?.PeakEnergyError??section!.PeakEnergyError;
            r.Input=os?.External??section!.External;r.KE=os?.KE??section!.KE;
            var w=os?.W??section!.W;r.Peak=w.Max();r.Min=w.Min();
        }
        if(spatial)
        {
            // Distinct extra workflows, outside Total. Reuse the immutable publication, then hold
            // both versions across one fresh initialization. Never migrate a live pressure state.
            var c=view!.Measure();
            r.Roots=c.Regions;r.SpatialB=c.DirectoryBytes+c.Payload+c.Coverage;
            b=Alloc();t=GetTimestamp();
            for(int j=0;j<4096;j++)Need(cache!.Acquire(world!.Acquire(),grid,mask)==geometry,"stale");
            r.AcquireNs=Ms(GetTimestamp()-t)*1e6/4096;r.ReuseAllocB=Alloc()-b;
            b=Alloc();t=GetTimestamp();
            world!.Set(grid.Origin,PointOccupancy.Occupied);
            var next=world.Publish();
            r.EditMs=Ms(GetTimestamp()-t);t=GetTimestamp();
            var changed=cache!.Acquire(next,grid,mask);
            r.RecompileMs=Ms(GetTimestamp()-t);t=GetTimestamp();
            object fresh=s==null?new Atmosphere(scene,changed):new Slice(s,job.C,trace,changed);
            r.EditInitMs=Ms(GetTimestamp()-t);r.EditAllocB=Alloc()-b;
            var nc=next.Measure();
            r.HeldSpatialUpperB=r.SpatialB+nc.DirectoryBytes+nc.Payload+nc.Coverage;
            Need(changed.Height(0)==1&&geometry!.Height(0)==0,"edit");
            GC.KeepAlive(fresh);GC.KeepAlive(view);
        }
        GC.KeepAlive(held);GC.KeepAlive(world);GC.KeepAlive(section);GC.KeepAlive(island);
        r.Finish(samples);return r;
    }

    static Row Scalar(Job job,Pass pass)
    {
        var (initial,u,w)=Inputs(job.Fields);
        var r=new Row{Active=u.Length,Steps=160};
        r.Begin();
        long b=Alloc(),t=GetTimestamp();
        var p=new Passive(64,64,initial,u,w);
        r.InitMs=Ms(GetTimestamp()-t);r.InitAllocB=Alloc()-b;
        t=GetTimestamp();
        if(pass>=Pass.Prepared){p.Prepare();r.PrepareMs=Ms(GetTimestamp()-t);}
        b=Alloc();t=GetTimestamp();
        for(int i=0;i<80;i++)p.Advance(pass);
        r.AdvanceMs=Ms(GetTimestamp()-t);r.AdvanceAllocB=Alloc()-b;
        for(int j=0;j<u.Length;j++){u[j]=-u[j];w[j]=-w[j];}
        t=GetTimestamp();p.Supply(u,w);r.InvalidateMs=Ms(GetTimestamp()-t);
        t=GetTimestamp();
        if(pass>=Pass.Prepared){p.Prepare();r.ReprepareMs=Ms(GetTimestamp()-t);}
        b=Alloc();t=GetTimestamp();
        for(int i=0;i<80;i++)p.Advance(pass);
        r.AdvanceMs+=Ms(GetTimestamp()-t);r.AdvanceAllocB+=Alloc()-b;
        r.End();
        r.StateB=p.StateBytes;r.ScratchB=p.ScratchBytes;r.PreparedB=p.PreparedBytes;
        for(int k=0;k<job.Fields;k++)for(int j=0;j<u.Length;j++)r.Checksum+=p.Field(k)[j]*(j+1);
        r.Finish([]);return r;
    }
    static void Timing(string dir,int worker)
    {
        long start=GetTimestamp();
        Console.WriteLine($"{Environment.OSVersion} {Environment.Version} {Environment.ProcessorCount} CPUs {Frequency} Hz server={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} budget={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        using var log=File.CreateText($"{dir}/w{worker}.csv");
        var fields=typeof(Row).GetFields();
        log.WriteLine("worker,rep,order,job,lane,"+string.Join(",",fields.Select(f=>f.Name)));
        var jobs=Jobs().ToArray();
        for(int rep=-1;rep<=3;rep++)
        for(int j=0;j<jobs.Length;j++)
        {
            int index=(j+worker*5+(rep+1)*7)%jobs.Length;
            var job=jobs[index];
            Grid map=default;
            int[] heights=[];
            if(job.Section is Case s)
            {
                map=new(new(job.Shift,0,0),(int)(s.Width/s.Dx),1,(int)(s.Lid/s.Dz),s.Dx,s.Dz);
                heights=new int[map.X];
                if(s.Kind=="ridge")
                    for(int x=0;x<map.X;x++)
                        heights[x]=(int)Round(Max(0,600*(1-Abs((x+.5)*s.Dx-s.Width*.5-3000)/1500))/s.Dz,MidpointRounding.AwayFromZero);
            }
            else if(job.Island)
            {
                Scene scene=new("A");
                map=new(new(),scene.N,scene.N,scene.Layers,scene.Dx,scene.Dz);
                heights=Enumerable.Range(0,scene.Area).Select(i=>Terrain.At(scene,i).Item2).ToArray();
            }
            int lanes=job.Id=="Dry"?5:4;
            double[]? expected=null;
            for(int i=0;i<lanes;i++)
            {
                int k=(i+index+worker+rep+1)%lanes;
                string name=job.Fields>0?((Pass)k).ToString():((Lane)k).ToString();
                Row r=job.Fields>0?Scalar(job,(Pass)k):Measure(job,(Lane)k,map,heights);
                log.WriteLine($"{worker},{rep},{i},{job.Id},{name},"+string.Join(",",fields.Select(f=>f.GetValue(r))));
                double[] values=[r.Active,r.Steps,r.Solves,r.Retries,r.Checksum,r.Peak,r.Min,r.KE,r.Input,r.Cfl,r.Div,r.Pressure,r.HeatError,r.EnergyError,r.WaterError,r.Precip];
                expected??=values;
                Same(values,expected,job.Id+" output");
                Need(GetElapsedTime(start).TotalSeconds<890,"worker limit");
            }
            log.Flush();
        }
        OperationsTiming(dir,worker);
        Attribution(dir,worker);
        Console.WriteLine($"elapsed={GetElapsedTime(start).TotalSeconds} cpu={Self.TotalProcessorTime.TotalSeconds} peakWorkingSet={Self.PeakWorkingSet64} peakPrivatePaged={Self.PeakPagedMemorySize64} totalAlloc={GC.GetTotalAllocatedBytes()}");
    }
}
