using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Refinement;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Runtime.CompilerServices;

internal static partial class Program
{
    private sealed class Meter
    {
        readonly TimeSpan cpu=Host.TotalProcessorTime,pause=GC.GetTotalPauseDuration();
        readonly int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        readonly long bytes=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
        internal object Stop()
        {
            var wall=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;
            var cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            Host.Refresh();
            return new{wall,cpuMs,allocated,live=GC.GetTotalMemory(false),peakProcess=Host.PeakWorkingSet64,
                loh=GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes,
                gen0=GC.CollectionCount(0)-g0,gen1=GC.CollectionCount(1)-g1,gen2=GC.CollectionCount(2)-g2,
                pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds};
        }
    }

    // Serial tiles share a root grid. Reconstruct the exact peak of the equivalent
    // block-major schedule by accumulating each tile's delta in fixed inlet order.
    sealed class Station
    {
        public long Active,PeakDelta,Records,Visits,BeamVisits,Queries,Fine,Terminal,Open,Units,Splits,Ticks;
    }
    static object Structural(World s)
    {
        var meter=new Meter();
        long start=Stopwatch.GetTimestamp();
        var c=s.C;
        int blocks=c.L/16,initial=c.W*c.H/256;
        Check(c.Pitch==1 && c.W%16==0 && c.H%16==0 && c.L%16==0,"root alignment");
        var stations=Enumerable.Range(0,blocks).Select(_=>new Station()).ToArray();
        var history=new Counts[blocks];
        var times=new long[blocks];
        var run=new Traversal(512);
        long visits=0;
        for(int x=0;x<c.W;x+=16) for(int y=0;y<c.H;y+=16)
        {
            var region=new Corridor(4,blocks){Offset=new(x+32,y-16,16)};
            if(visits+blocks*4681L>64000000 || Stopwatch.GetElapsedTime(start).TotalSeconds>60)
                throw new Limit($"structural time or work reserve, {visits} visits at {x},{y}");
            long t=Stopwatch.GetTimestamp();
            var end=run.Run(s.Geometry,region,2,checkpoints:history,clock:times);
            visits+=end.Visits;
            for(int i=0;i<blocks;i++)
            {
                var r=stations[i]; var b=history[i];
                var before=i==0?1:history[i-1].Active;
                r.PeakDelta=Math.Max(r.PeakDelta,r.Active-(i==0?x/16*(c.H/16)+y/16:stations[i-1].Active-before)+b.BlockPeak-before);
                r.Active+=b.Active; r.Records+=b.Generated; r.Visits+=b.Visits;
                r.BeamVisits+=b.BeamVisits; r.Queries+=b.Queries; r.Fine+=b.Reads; r.Terminal+=b.Terminals;
                r.Open+=b.Open;r.Units+=b.OpenUnits;r.Splits+=b.Splits;r.Ticks+=times[i]-t;
            }
        }
        var costs=meter.Stop();
        long peak=initial;
        var rows=stations.Select((r,i)=>{
            long incoming=i==0?initial:stations[i-1].Active;
            peak=Math.Max(peak,incoming+r.PeakDelta);
            Check(r.Active+r.Terminal==initial+3*r.Splits && r.Open>=r.Active &&
                r.Records==initial+4*r.Splits && peak>=r.Active,"S ledger");
            return new{metres=16*(i+1),incoming,r.Active,peak,r.Records,r.BeamVisits,r.Visits,r.Queries,r.Fine,
                r.Terminal,r.Open,r.Units,r.Splits,fragmentation=r.Active+r.Terminal-initial,ms=Ms(r.Ticks)};
        }).ToArray();
        long projected=s.Cells.Select(p=>(p.X,p.Y)).Distinct().LongCount();
        Check(rows[^1].Open==c.W*c.H-projected,"S independent projection");
        return new{mode="S",initial,peak,projected,costs,rows,arena=run.CapacityBytes,
            buffers=run.CapacityBytes+blocks*(Unsafe.SizeOf<Counts>()+8L)};
    }

    static double Ms(long ticks)=>ticks*1000d/Stopwatch.Frequency;
    static object EnvironmentRow(World s,string mode,string layout,int slab,Solve? data,out Solve sol)
    {
        var meter=new Meter();
        sol=new Solve(s,mode,layout,slab,reference:data?.View==null?null:data.Data);
        var costs=meter.Stop();
        var w=sol.Work;
        var p=sol.Probe;
        if(data!=null)
        {
            Match(w,data.Work,false);
            Check(p.Hash==data.Probe.Hash,"full coverage "+s.C.Name);
        }
        var rows=p.Rows;
        var c=s.C;
        int exit=Math.Min(c.L-1,c.Distance(s.End)-1);
        int recovery=-1;
        for(int k=c.L-1;k>exit && rows[k].Active==p.Initial && rows[k].Uniform==c.W*c.H;k--)
            recovery=k-exit;
        var sample=Stopwatch.GetTimestamp();
        double? checksum=slab==0?sol.Consume():null;
        double? sampleMs=slab==0?Stopwatch.GetElapsedTime(sample).TotalMilliseconds:null;
        double? gap=null,bypass=null,over=null,openingMean=null;
        bool? symmetric=null;
        if(slab==0 && c.Kind is "posts" or "checker")
        {
            gap=bypass=over=0;
            double left=(c.Width-c.Count*c.Size-(c.Count-1)*c.Gap)/2;
            double sum=0;
            int open=0;
            int k=(int)Math.Floor(8/c.Pitch);
            symmetric=true;
            for(int y=0;y<c.H;y++) for(int x=0;x<c.W;x++)
            {
                var a=sol.Data[(k*c.H+y)*c.W+x];
                if(a.State==AirState.Solid) continue;
                var v=a.Velocity.Z;
                var area=c.Pitch*c.Pitch;
                double u=(x+.5)*c.Pitch;
                if(c.Half && (y+.5)*c.Pitch>=c.Height/2d) over+=v*area;
                else if(c.Kind=="checker")
                {
                    if(c.Restricted || (u>=8 && u<24 && y>=8 && y<24)) gap+=v*area; else bypass+=v*area;
                }
                else if(u<left || u>=c.Width-left) bypass+=v*area;
                else gap+=v*area;
                if(Math.Abs(v-sol.Data[(k*c.H+y)*c.W+c.W-1-x].Velocity.Z)>1e-5) symmetric=false;
                sum+=v;open++;
            }
            openingMean=open>0?sum/open:0;
            if(c.Name=="posts") Check(symmetric==true && gap==64,"post symmetry");
        }
        Check(w.Classified==c.Cells && w.Unresolved==0,"proof coverage");
        Check(w.OutletBeams==p.Initial+3*(w.Splits-w.Merges),"E ledger");
        if(c.Kind=="empty") Check(w.Splits==0 && w.Recovery==0 && rows.All(r=>r.Uniform==c.W*c.H),"empty baseline");
        return new{mode,layout,slab,costs,sol.Ms,sol.PublishMs,sol.Scratch,retained=sol.View?.PayloadBytes??0,
            sampleMs,checksum,sol.Balance,p.Initial,w.PeakBeams,w.OutletBeams,w.Splits,w.Merges,w.BeamPlanes,
            generated=p.Initial+4*w.Splits,w.Visits,w.Queries,w.FineReads,w.Lookups,w.NeighborChecks,w.Candidates,w.Edges,
            w.Exchanges,w.Adjusted,recoveryUpdates=w.Recovery,w.Live,w.Cut,w.Expired,w.Gaps,w.Cells,w.Classified,w.Unresolved,w.Cancellation,w.Transferred,w.Supplied,w.Damped,w.Capacity,w.Inaccessible,
            w.Prescribed,w.Outlet,w.Sends,w.Writes,w.CueWrites,w.MixingPlanes,w.Expanded,w.Starts,w.Resets,
            recovery,gap,bypass,over,symmetric,openingMean,hash=p.Hash.ToString("X16"),
            reach=sol.Options.Reach,cue=sol.Options.Upstream,spread=sol.Options.Spread,
            evidence=Ms(w.EvidenceTicks),routing=Ms(w.RoutingTicks),mix=Ms(w.MixTicks),split=Ms(p.SplitTicks),
            merge=Ms(w.MergeTicks),init=Ms(w.InitializeTicks),continuationWrites=Ms(w.WriteTicks),
            observation=Ms(p.ObserverTicks),rows};
    }

    static void Screen(Case c,string modes,bool stream=false,bool forceDense=false)
    {
        List<object> trials=[];
        object? geometry=null;
        string? failure=null;
        try
        {
            var timer=new Meter();
            var s=new World(c);
            geometry=new{s.GenerationMs,s.OccupancyMs,s.Trees,occupied=s.Cells.Count,s.Bricks,s.Attempts,s.Estimate,
                inlet=c.Width*c.Height,costs=timer.Stop()};
            if(modes.Contains('S')) trials.Add(Structural(s));
            int slab=stream?16:0;
            if(modes.Contains('R')) trials.Add(EnvironmentRow(s,"R","A",slab,null,out _));
            if(modes.Contains('I')) trials.Add(EnvironmentRow(s,"I","A",slab,null,out _));
            if(modes.Contains('E'))
            {
                trials.Add(EnvironmentRow(s,"E","A",slab,null,out var a));
                if(modes.Contains('F')) trials.Add(EnvironmentRow(s,"E","U1",slab,a,out _));
                if(modes.Contains('U')) trials.Add(EnvironmentRow(s,"E","U2",slab,a,out _));
                if(forceDense) trials.Add(EnvironmentRow(s,"E","A",0,a,out _));
                if(modes.Contains('T'))
                {
                    var before=a.View!;
                    s.Toggle(false);
                    var remove=EnvironmentRow(s,"E","A",0,null,out var changed);
                    double removeMs=s.EditMs;
                    var point=s.Trunks[s.Trunks.Count/2];
                    Check(before.Geometry.GetCell(point)==PointOccupancy.Occupied &&
                          changed.View!.Geometry.GetCell(point)==PointOccupancy.Empty,"held");
                    s.Toggle(true);
                    var restore=EnvironmentRow(s,"E","A",0,a,out _);
                    trials.Add(new{mode="edit",removeMs,restoreMs=s.EditMs,remove,restore});
                }
            }
        }
        catch(Limit ex){failure=ex.Message;}
        Save(c.Name,new{c,geometry,trials,failure,World.Budget});
        Console.WriteLine($"{c.Name} {trials.Count} {failure??"ok"}");
    }
}
