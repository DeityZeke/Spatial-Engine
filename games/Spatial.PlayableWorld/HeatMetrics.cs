using Godot;
using Windward;
using static Windward.Part;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    IEnumerable<int> HeatMetrics()
    {
        var b=bench!;var w=b.World;var m=b.Map!;var s=survey!;var h=b.Heat;
        var mesh=s.heatMesh;
        int Find(Part part,int x)=>w.Pieces.Values.Single(a=>a.Data.Kind==part&&a.Data.X==x&&a.Data.Z==-4000).Data.Id;
        int door=Find(Door,-9000),window=Find(Casement,-13000),panel=Find(InfillPanel,-11000);
        bool shortRun=mode=="buildSurveyHeatShort";
        bool sustained=shortRun||mode=="buildSurveyHeatLong";
        GD.Print($"DISPLAY {DisplayServer.WindowGetSize()} {RenderingServer.GetVideoAdapterName()} cap={Engine.MaxFps} vsync={DisplayServer.WindowGetVsyncMode()} pieces={w.Pieces.Count}");
        if(sustained)foreach(int f in Go(-9,3))yield return f;
        else LookFrom(new(-8,2,-6),new(-7,1.2f,-11));
        yield return 80;
        string[] names=mode=="buildSurveyIsolated"?["off","active"]:mode=="buildSurveyHeatEdit"?["active","overlay","slice","edits","hinges"]:h==null?["baseline"]:sustained?["sustained"]:
            ["off","active","overlay","slice","body","pins4","pins16","pins64","pins256","history","combined","edits","hinges","outside","held","save"];
        foreach(string name in names)
        {
            if(name is "active" or "sustained")h!.Run.Switch();
            if(name is "overlay" or "sustained")s.Toggle();
            bool combined=sustained||name=="combined";
            s.Surface=combined?Tint.Material:Tint.None;
            s.Grid=s.Regions=s.Collision=combined;
            s.ShowHeat(s.Active&&name!="body");
            s.Plane=name=="slice"?2:0;
            s.Open(name switch{"body"=>8,"history"=>12,"held"=>11,_=>-1});
            s.heldAir=name=="held"?h!.Current:null;
            int count=name.StartsWith("pins")?int.Parse(name[4..]):combined?16:name is "history" or "outside" or "edits" or "hinges"?4:0;
            s.Markers=count>0;
            s.comparison.Clear();
            while(m.Probes.Count>count)m.DropProbe(m.Probes.Count-1);
            while(m.Probes.Count<count)
            {
                int j=m.Probes.Count;
                m.AddProbe(new(-9+j%8*.4f,1+j%3,-9-j/8*.1f),"Air "+j);
            }
            for(int j=0;j<count;j++)
            {
                m.Edit(j,m.Probes[j] with{Interval=100,X=name=="outside"?20000:-9000+j%8*400});
                if(j<4)s.comparison.Add(m.Probes[j].Id);
            }
            s.Dirty();
            long entry=mesh.PrepareTicks+mesh.SubmitTicks;
            yield return 1;
            double first=Micros(mesh.PrepareTicks+mesh.SubmitTicks-entry);
            yield return 35;
            long capture=b.Journal?.CaptureTicks??0,serialize=b.Journal?.SerializeTicks??0,io=b.Journal?.IoTicks??0,
                saves=b.Journal?.Writes??0,wind=b.Run?.WindReads??0;
            long view=m.View.Revision,steps=b.Run?.State.Steps??0,pubs=h?.Pubs??0,reads=h?.Reads??0,
                valid=h?.Validations??0,resolves=h?.Resolutions??0,tick=b.AdvanceTicks,pub=h?.PublishTicks??0,
                support=h?.SupportTicks??0,read=h?.ReadTicks??0,check=h?.ValidationTicks??0,rebuild=h?.Builds??0,
                colors=mesh.ColorsChanged,meshCount=mesh.Builds,prep=mesh.PrepareTicks,submit=mesh.SubmitTicks,
                ui=s.UiTicks,refresh=s.Refreshes,markers=s.MarkerDraws,probes=m.MeasureTicks,samples=m.SampleCount,
                mapPub=m.PublicationTicks,construction=b.ConstructionSaveTicks,inspection=m.SaveTicks,thermal=b.SaveTicks;
            List<double> frames=new(5000),visible=new(700),edits=new(60);
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2),changes=0;
            float distance=0;
            long shown=s.MeasuredAt;
            void Draw()
            {
                if(shown==s.MeasuredAt)return;
                shown=s.MeasuredAt;
                visible.Add(Micros(GetTimestamp()-shown)/1000);
            }
            RenderingServer.FramePostDraw+=Draw;
            long bytes=Allocated(),begin=GetTimestamp();
            double duration=shortRun?15:sustained?60:2;
            while((GetTimestamp()-begin)/(double)Frequency<duration)
            {
                var pos=motor.Position;
                long frame=GetTimestamp();
                double sec=(frame-begin)/(double)Frequency;
                var before=GC.CollectionCount(0);
                long sa=b.ConstructionSaveTicks,si=m.SaveTicks,se=b.SaveTicks,a=b.AdvanceTicks,
                    p=h?.PublishTicks??0,geo=s.PrepareTicks,mask=mesh.PrepareTicks,sent=s.SubmitTicks+mesh.SubmitTicks,ed=w.PublicationTicks;
                if(sustained)
                {
                    float dz=((int)(sec/3)%2==0?-.8f:3)-pos.Z;
                    buildDrive=Math.Abs(dz)<.15?default:new(new Vector2(0,Math.Sign(dz)).Rotated(orbit.Yaw));
                    orbit.Yaw=.17f*Mathf.Sin((float)sec);
                }
                if((sustained||name is "edits" or "hinges" or "save")&&sec>changes*(sustained?1.5:.25))
                {
                    long stamp=GetTimestamp();
                    if(name=="save")b.Save(true);
                    else
                    {
                        if(name=="hinges")Accept(w.Toggle(changes%4<2?door:window,pos));
                        else if(sustained&&changes%4 is 0 or 3)Accept(w.Toggle(door,pos));
                        else if(changes%2==(sustained?1:0))Accept(w.Remove(panel));
                        else Accept(w.History(true,pos));
                        Need(h!.Acquire(out _)!=null,"incompatible after edit");
                        edits.Add(Micros(GetTimestamp()-stamp)/1000);
                    }
                    changes++;
                }
                yield return 1;
                distance+=pos.DistanceTo(motor.Position);
                double elapsed=Micros(GetTimestamp()-frame)/1000;
                frames.Add(elapsed);
                if(sustained&&(elapsed>25||si!=m.SaveTicks||se!=b.SaveTicks||before!=GC.CollectionCount(0)))
                    GD.Print($"EVENT t={sec:F3} frameMs={elapsed:F2} gc={GC.CollectionCount(0)-before} constructionSaveUs={Micros(b.ConstructionSaveTicks-sa):F1} inspectionUs={Micros(m.SaveTicks-si):F1} airSaveUs={Micros(b.SaveTicks-se):F1} advanceUs={Micros(b.AdvanceTicks-a):F1} publishUs={Micros(h!.PublishTicks-p):F1} surveyUs={Micros(s.PrepareTicks-geo):F1} maskUs={Micros(mesh.PrepareTicks-mask):F1} constructionPubUs={Micros(w.PublicationTicks-ed):F1} submitUs={Micros(s.SubmitTicks+mesh.SubmitTicks-sent):F1}");
            }
            long alloc=Allocated()-bytes;
            RenderingServer.FramePostDraw-=Draw;
            if(mode=="buildSurveyIsolated")Need(h!.Reads==0&&h.Validations==0&&b.Run!.WindReads==0,"unattended");
            if(mode=="buildSurveyWind")Need(b.Run!.State.Energy==null&&h==null&&b.Run.WindReads>0,"wind alone");
            if(mode=="buildSurveyBaseline")Need(b.Run==null&&h==null&&b.Vane==null,"spatial only");
            if(edits.Count==0)Need(view==m.View.Revision,"registry churn");
            if(sustained)Need(changes==(shortRun?10:40)&&distance>(shortRun?10:40),"exercise");
            string Dist(List<double> values)=>values.Count==0?"-":Stats(values.ToArray());
            int n=frames.Count;
            double Per(long? ticks)=>Micros(ticks??0)/n;
            GD.Print($"FRAME {name} n={n} ms={Dist(frames)} max={frames.Max():F2} slow25={frames.Count(x=>x>25)} slow50={frames.Count(x=>x>50)} wind={b.Run?.WindReads-wind} saves={b.Journal?.Writes-saves} captureUs={Per(b.Journal?.CaptureTicks-capture):F3} serializeUs={Per(b.Journal?.SerializeTicks-serialize):F3} ioUs={Per(b.Journal?.IoTicks-io):F3} metres={distance:F1} B={alloc/n} gc={GC.CollectionCount(0)-g0}/{GC.CollectionCount(1)-g1}/{GC.CollectionCount(2)-g2} heap={GC.GetTotalMemory(false)} "+
                $"steps={b.Run?.State.Steps-steps} pubs={h?.Pubs-pubs} registry={edits.Count} revisionDelta={m.View.Revision-view} support={h?.Builds-rebuild} reads={h?.Reads-reads} checks={h?.Validations-valid} bindings={h?.Resolutions-resolves} samples={m.SampleCount-samples} "+
                $"advanceUs={Per(b.AdvanceTicks-tick):F3} publishUs={Per(h?.PublishTicks-pub):F3} supportUs={Per(h?.SupportTicks-support):F3} checkUs={Per(h?.ValidationTicks-check):F3} readUs={Per(h?.ReadTicks-read):F3} probeUs={Per(m.MeasureTicks-probes):F3} uiUs={Per(s.UiTicks-ui):F3} "+
                $"firstMeshUs={first:F1} prepUs={Per(mesh.PrepareTicks-prep):F3} submitUs={Per(mesh.SubmitTicks-submit):F3} meshes={mesh.Builds-meshCount} colours={mesh.ColorsChanged-colors} survey={s.Refreshes-refresh} markers={s.MarkerDraws-markers} "+
                $"volumeUs={Per(m.PublicationTicks-mapPub):F2} saveUs={Per(b.ConstructionSaveTicks-construction+m.SaveTicks-inspection+b.SaveTicks-thermal):F2} airSaveUs={Per(b.SaveTicks-thermal):F2} editMs={Dist(edits)} drawnMs={Dist(visible)}");
        }
    }
}
