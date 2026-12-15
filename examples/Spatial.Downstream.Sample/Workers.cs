using System.Diagnostics;
using System.Numerics;
using System.Runtime;
using System.Runtime.InteropServices;
using SpatialLab.Downstream;
using SpatialLab.Flow;

static partial class Program
{
    static void Worker(string[] args)
    {
        if(args[1]=="diagnostic") { Diagnostic(); return; }
        bool detail=args[2]=="detail";
        foreach(bool edit in detail ? new[]{false,true} : [args[2]=="edit"])
        {
            string label=args[1], mode=edit?"edit":"static";
            var layout=label switch { "N"=>BeamLayout.Split,"M"=>BeamLayout.Merge,_=>BeamLayout.Fine };
            var process=Process.GetCurrentProcess();
            var episodes=new List<object>();
            long fixture=Stopwatch.GetTimestamp();
            var scene=WindScene.Sparse();
            fixture=Stopwatch.GetTimestamp()-fixture;
            for(int e=-3;e<9;e++)
            {
                var ticks=new long[100];
                var edits=new List<object>();
                long propagate=0, published=0, geometry=0;
                long startAlloc=GC.GetAllocatedBytesForCurrentThread();
                int[] collections=[GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2)];
                long cpu=process.TotalProcessorTime.Ticks, pauses=GC.GetTotalPauseDuration().Ticks;
                long start=Stopwatch.GetTimestamp();
                scene.Wind=new();
                WindTracks tracks=new();
                tracks.SheetB();
                DownstreamView? previous=null;
                for(int t=0;t<100;t++)
                {
                    bool toggle=edit && t%10==5;
                    long before=Stopwatch.GetTimestamp();
                    if(toggle)
                    {
                        previous=scene.View;
                        scene.Toggle();
                    }
                    long wind=Stopwatch.GetTimestamp();
                    scene.Bind(new(layout,Detail:detail));
                    var acquired=scene.View;
                    long ready=Stopwatch.GetTimestamp();
                    published+=ready-wind;
                    if(toggle) geometry+=wind-before;
                    if(scene.Last is {} build)
                    {
                        if(!acquired.Resolved) throw new Exception("budget");
                        propagate+=build.PrepareTicks;
                        edits.Add(new {t,geometry=wind-before,response=ready-wind,build.PrepareTicks,build.PublishTicks,
                            work=detail?build:null,acquired.PayloadBytes});
                    }
                    for(int j=0;j<12;j++) tracks.Advance(scene,detail);
                    if(t%10==6) { GC.KeepAlive(previous); previous=null; }
                    ticks[t]=Stopwatch.GetTimestamp()-before;
                }
                long elapsed=Stopwatch.GetTimestamp()-start;
                cpu=process.TotalProcessorTime.Ticks-cpu;
                long allocation=GC.GetAllocatedBytesForCurrentThread()-startAlloc;
                pauses=GC.GetTotalPauseDuration().Ticks-pauses;
                for(int j=0;j<3;j++) collections[j]=GC.CollectionCount(j)-collections[j];
                var mem=GC.GetGCMemoryInfo();
                long live=GC.GetTotalMemory(false);
                episodes.Add(new {e,elapsed,propagate,published,geometry,cpu100ns=cpu,ticks,edits,
                    tracks.SamplingTicks,tracks.MovementTicks,tracks.Samples,tracks.Attempts,allocation,live,
                    collections,pause100ns=pauses,mem.Index,mem.HeapSizeBytes,mem.FragmentedBytes,
                    lohAfter=mem.GenerationInfo[3].SizeAfterBytes,checksum=tracks.Points.Sum(p=>p.Position.Z)});
            }
            Save($"{label}-{mode}-{args[3]}",new {label,mode,round=args[3],detail,
                settings=GC.GetConfigurationVariables(),Environment.ProcessId,Environment.ProcessorCount,RuntimeInformation.FrameworkDescription,
                RuntimeInformation.OSDescription,GCSettings.IsServerGC,fixture,Stopwatch.Frequency,episodes});
        }
    }

    static object Offsets(WindScene s,bool smooth)
    {
        WindTracks t=new(40){Record=true,Interpolate=smooth};
        List<object> initial=[];
        foreach(Vector3 axis in new[]{Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
        foreach(float z in new[]{7.5f,5.5f})
        foreach(Vector3 offset in new[]{default,Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
        {
            var p=new Vector3(.5f,.5f,z)+axis*2+offset*.25f;
            var raw=s.View.Sample(p).Velocity;
            var interpolated=WindTracks.Smooth(s.View,p,raw,out bool fallback);
            initial.Add(new {p,raw,interpolated,fallback});
            t.Emit(p,z==7.5f?"layer":"approach");
        }
        for(int step=0;step<3840;step++) t.Advance(s);
        return new {smooth,initial,t.Points,summary=Summary(t),t.Incidents};
    }

    static void Diagnostic()
    {
        var rows=new List<object>();
        foreach(int variant in new[]{0,1,2,3,4,-2})
        {
            var s=WindScene.Wall();
            var options=new SweepOptions(BeamLayout.Fine,Upstream:Math.Abs(variant),BlendOnly:variant<0);
            var ticks=new long[9];
            for(int j=-1;j<9;j++)
            {
                s.Wind=new();
                s.Bind(options);
                if(j>=0) ticks[j]=s.Last!.PrepareTicks+s.Last.PublishTicks;
            }
            var proof=Inspect(s,"lookahead",options with {Audit=true});
            var work=s.Last!;
            var run=new WindTracks(){Record=true};
            for(int a=0;a<3840;a++){run.Release(false);run.Advance(s);}
            var opening=s.At(0,0,7).Velocity.Z;
            var still=work.Routes.Where(r=>r.Z==7 && s.At(r.X,r.Y,7).State==AirState.Still).ToArray();
            rows.Add(new {variant,ticks,proof,opening,bypass=work.Outlet-opening,still,
                profile=Profile(s,false),summary=Summary(run),run.Incidents});
            if(variant==0) Save("offsets",new[]{Offsets(s,false),Offsets(s,true)});
        }
        var counts=new List<object>();
        foreach(int size in new[]{128,512,2048,8192})
        {
            var s=WindScene.Wall();
            s.Bind(new());
            WindTracks run=new(size);
            var clouds=new List<object>();
            long elapsed=0;
            for(int a=0;a<3840;a++)
            {
                long start=Stopwatch.GetTimestamp();
                run.Release(false); run.Advance(s);
                elapsed+=Stopwatch.GetTimestamp()-start;
                if(a%120==119) clouds.Add(Cloud(run));
            }
            Require(run.Count==size,"count");
            counts.Add(new {size,elapsed,summary=Summary(run),clouds});
        }
        Save("diagnostic",new {Stopwatch.Frequency,rows,counts});
    }
}
