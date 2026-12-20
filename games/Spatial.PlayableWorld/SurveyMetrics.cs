using Godot;
using Windward;
using static Windward.Part;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    IEnumerable<int> SurveyMetrics()
    {
        var b=bench!;var s=survey!;var m=b.Map!;var w=b.World;
        GD.Print($"SURVEY {DisplayServer.WindowGetSize()} {RenderingServer.GetVideoAdapterName()} cap={Engine.MaxFps} pieces={w.Pieces.Count}");
        int Find(Part k,int x)=>w.Pieces.Values.Single(item=>item.Data.Kind==k&&item.Data.X==x*1000&&item.Data.Z==-4000).Data.Id;
        int wall=Find(InfillPanel,-11),door=Find(Door,-9),window=Find(Casement,-13);
        LookFrom(new(-10,2,2),new(-10,1.2f,-4));
        using var process=System.Diagnostics.Process.GetCurrentProcess();
        float yaw=orbit.Yaw;
        yield return 80;
        foreach(string name in new[]{"off","compact","expanded","material","durability","support","identity","collision","published","fine",
            "regions","overlap","body","pins1","pins16","pins64","pins256","pinned","combined","building","hinges","ui"})
        {
            if(name=="compact")s.Toggle();
            s.Detail=name=="expanded";
            s.Surface=name switch{
                "material" or "combined" or "building"=>Tint.Material,"durability"=>Tint.Durability,
                "support"=>Tint.Support,"identity"=>Tint.Identity,_=>Tint.None};
            s.Collision=name is "collision" or "combined";
            s.Grid=name is "published" or "fine" or "combined" or "building" or "hinges";
            s.Mode=name=="fine"?GridMode.Overlap:GridMode.Published;
            s.Resolution=3;
            s.Regions=name is "regions" or "overlap" or "combined" or "building" or "hinges";
            s.Open(name=="overlap"?7:name=="body"||name.StartsWith("pins")?8:name=="ui"?0:-1);
            s.SetCursor(name=="ui");
            s.Markers=name.StartsWith("pins")||name is "combined" or "hinges" or "pinned";
            s.comparison.Clear();
            int desired=name.StartsWith("pins")?int.Parse(name[4..]):name=="combined"?16:name=="pinned"?4:name=="hinges"?1:0;
            while(m.Probes.Count>desired)m.DropProbe(m.Probes.Count-1);
            while(m.Probes.Count<desired)
            {
                int i=m.Probes.Count;
                m.AddProbe(new(-14+i%16*.6f,1,-8+i/16*.65f),"Pin "+i);
                m.Edit(i,m.Probes[i] with{Interval=100});
            }
            if(name=="pinned")foreach(var p in m.Probes)s.comparison.Add(p.Id);
            if(name=="hinges")m.Edit(0,m.Probes[0] with{X=-9000,Y=1400,Z=-3965});
            if(name=="building")Press(Key.B);
            if(name=="hinges")Press(Key.B);
            long entry=s.PrepareTicks+s.SubmitTicks+s.UiTicks+s.ObservationTicks+s.MarkerTicks;
            s.Dirty();
            yield return 1;
            double firstUs=Micros(s.PrepareTicks+s.SubmitTicks+s.UiTicks+s.ObservationTicks+s.MarkerTicks-entry);
            yield return 29;
            int frames=0;
            List<double> samples=new(12000),markerLatency=new(32);
            long mark=s.MarkerChangedAt;
            int edits=0,interactions=0;
            List<double> latency=new(12);
            long changedAt=0,previous=0;
            void Draw()
            {
                if(s.MarkerChangedAt!=mark)
                {
                    mark=s.MarkerChangedAt;markerLatency.Add(Micros(GetTimestamp()-mark)/1000);
                }
                if(changedAt>0&&s.Refreshes>previous)
                {
                    latency.Add(Micros(GetTimestamp()-changedAt)/1000);
                    changedAt=0;
                }
            }
            RenderingServer.FramePostDraw+=Draw;
            long measure=m.MeasureTicks,marker=s.MarkerTicks,ui=s.UiTicks,draws=s.MarkerDraws;
            long prep=s.PrepareTicks,sub=s.SubmitTicks,obs=s.ObservationTicks,refresh=s.Refreshes,
                pub=m.PublicationTicks,q=m.QueryTicks,queries=m.Queries,taken=m.SampleCount,spatial=w.PublicationTicks;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            var cpu=process.TotalProcessorTime;
            long alloc=Allocated();
            long begin=GetTimestamp();
            while(GetTimestamp()-begin<Frequency*3)
            {
                long start=GetTimestamp();
                double elapsed=(start-begin)/(double)Frequency;
                orbit.Yaw=yaw+.19f*Mathf.Sin((float)elapsed*2.4f);
                if(name=="ui"&&elapsed>=interactions*.1)Tap(s.Buttons[++interactions%2==0?"layer1":"layer3"]);
                if(edits<12&&elapsed>=edits*.25&&name is "durability" or "building" or "hinges")
                {
                    int i=edits++*15;
                    previous=s.Refreshes;changedAt=start;
                    if(name=="hinges")Accept(w.Toggle(i%30==0?door:window,motor.Position));
                    else if(i%30!=0)Accept(w.History(true,motor.Position));
                    else Accept(name=="building"?w.Remove(wall):w.Hit(wall));
                }
                yield return 1;
                samples.Add(Micros(GetTimestamp()-start)/1000);frames++;
            }
            long bytes=Allocated()-alloc;
            var cpuMs=(process.TotalProcessorTime-cpu).TotalMilliseconds;
            RenderingServer.FramePostDraw-=Draw;
            bool edit=name is "durability" or "building" or "hinges";
            Need(latency.Count==(edit?12:0),"updated draw");
            string delay=markerLatency.Count==0?"-":Stats(markerLatency.ToArray());
            string response=edit?Stats(latency.ToArray()):"-";
            GD.Print($"METRIC {name} n={frames} ms={Stats(samples.ToArray())} firstUs={firstUs:F1} cpuMs={cpuMs/frames:F3} observeUs={Micros(s.ObservationTicks-obs)/frames:F2} "+
                $"prepUs={Micros(s.PrepareTicks-prep)/frames:F2} submitUs={Micros(s.SubmitTicks-sub)/frames:F2} rebuilds={s.Refreshes-refresh} "+
                $"sampleUs={Micros(m.MeasureTicks-measure)/frames:F2} markerUs={Micros(s.MarkerTicks-marker)/frames:F2} uiUs={Micros(s.UiTicks-ui)/frames:F2} markerDraws={s.MarkerDraws-draws} markerMs={delay} changes={markerLatency.Count} "+
                $"queries={m.Queries-queries} queryUs={Micros(m.QueryTicks-q)/Math.Max(m.Queries-queries,1):F3} samples={m.SampleCount-taken} "+
                $"volumeEditUs={Micros(m.PublicationTicks-pub)/12:F2} occupancyEditUs={Micros(w.PublicationTicks-spatial)/12:F2} visibleMs={response} "+
                $"managedB={bytes/frames} gc={GC.CollectionCount(0)-g0}/{GC.CollectionCount(1)-g1}/{GC.CollectionCount(2)-g2} "+
                $"heap={GC.GetTotalMemory(false)} candidates={s.Candidates} parts={s.Pieces} cells={s.Cells} areas={s.Volumes} pins={s.Pins} vertices={s.Vertices}");
        }
    }
}
