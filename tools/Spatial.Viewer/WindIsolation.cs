using System.Diagnostics;
using System.Text.Json;
using Godot;
using SpatialLab;

internal partial class WindRecoveryLab
{
    private bool local,isolate;
    private int isolationStage,frameIndex,cap;
    private const int Settle=30, Frames=120;
    private string isolationName="";
    private long gridCost,particleCost,hudCost,priorScript,priorPause;
    private ulong priorPhysics;
    private long? priorCpu;
    private Rid viewport;
    private readonly List<object> isolationFrames=new(2000);
    private int builds;
    private long rebuildTicks;
    private bool ReplayOnly=>isolationName is "replay" or "batched";

    private void ConfigureIsolation(string[] args)
    {
        string? arg=args.FirstOrDefault(a=>a.StartsWith("--isolate="));
        if(arg==null) return;
        isolationName=arg.Split('=')[1];
        isolate=true;
        batch=true;
        fixture=3;
        isolationStage=ReplayOnly?6:0;
        cap=isolationName=="free"?0:60;
        Engine.MaxFps=cap;
        viewport=GetViewport().GetViewportRid();
        RenderingServer.ViewportSetMeasureRenderTime(viewport,true);
    }

    private void IsolateFrame(double delta)
    {
        long now=Stopwatch.GetTimestamp();
        long pauses=GC.GetTotalPauseDuration().Ticks;
        var cpu=SandboxWindowsTiming.ReadThread().Cpu100Ns;
        ulong physics=Engine.GetPhysicsFrames();
        if(frameIndex>0 && (ReplayOnly || frameIndex>Settle))
        {
            isolationFrames.Add(new{stage=isolationStage,frameIndex,interval=now-prior,script=priorScript,
                delta,threadCpu100ns=cpu-priorCpu,physics=physics-priorPhysics,
                gridCost,particleCost,hudCost,builds,rebuildTicks,step=run.Step,
                pause100ns=pauses-priorPause,draws=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
                process=Performance.GetMonitor(Performance.Monitor.TimeProcess),
                physicsTime=Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess),
                setup=RenderingServer.GetFrameSetupTimeCpu(),
                renderCpu=RenderingServer.ViewportGetMeasuredRenderTimeCpu(viewport),
                renderGpu=RenderingServer.ViewportGetMeasuredRenderTimeGpu(viewport)});
        }
        if(frameIndex==(ReplayOnly?1920:Settle+Frames))
        {
            if(isolationStage==6)
            {
                var report=new{isolationName,cap,actualCap=Engine.MaxFps,vsync=DisplayServer.WindowGetVsyncMode().ToString(),
                    timer=SandboxWindowsTiming.ReadTimer(),size=Size.ToString(),Stopwatch.Frequency,
                    renderer=RenderingServer.GetCurrentRenderingMethod(),isolationFrames,latency,run.AcceptedInvalid};
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,isolationName+".json"),JsonSerializer.Serialize(report));
                waiting=true;
                GD.Print("ISOLATION PASS "+isolationName);
                GetTree().Quit();
                return;
            }
            isolationStage++;
            frameIndex=0;
            reverse=false;
            Reset();
            // Start each moving stage with the same population, close once during measurement.
            if(isolationStage>=4) Move(810);
        }
        prior=now;
        priorPhysics=physics;
        priorPause=pauses;
        priorCpu=cpu;
        particleCost=gridCost=hudCost=0;
        int edits=latency.Count;
        long start=Stopwatch.GetTimestamp();
        if(frameIndex==0 && ReplayOnly) Check();
        if(isolationStage==3)
        {
            if(frameIndex==75) Edit(1);
            run.Step+=2;
        }
        if(isolationStage>=4) Move(run.Step+2);
        builds=latency.Count-edits;
        rebuildTicks=builds>0?Stopwatch.GetTimestamp()-start:0;
        if(isolationStage is 1 or >=4) QueueRedraw();
        frameIndex++;
        priorScript=Stopwatch.GetTimestamp()-start;
    }
}
