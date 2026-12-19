using Godot;
using Windward;
using static Windward.Part;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    static double Micros(long ticks)=>ticks*1e6/Frequency;
    static long Allocated()=>GC.GetAllocatedBytesForCurrentThread();
    static string Stats(double[] values)
    {
        Array.Sort(values);
        return $"{values[values.Length/2]:F3}/{values[(int)(values.Length*.95)]:F3}/{values[(int)(values.Length*.99)]:F3}";
    }
    IEnumerable<int> ScaleCases()
    {
        yield return 3;
        string file=Path.Combine(output,"scale.bin");
        foreach(var (n,offset) in new[]{(0,0),(38,0),(100,50),(1000,50),(1000,3000),(10000,50)})
        {
            var w=new Building(null);
            if(n>0)Workbench.Cottage(w);
            var bytes=Allocated();long start=GetTimestamp();
            for(int i=38;i<n;i++)
                Accept(w.Place(Piece.At(Foundation,new(offset+i%100*3,.18f,40+i/100*3))));
            long build=GetTimestamp()-start,allocated=Allocated()-bytes;
            Need(w.Pieces.Count==n,"scale count");
            var target=new Vector3(9,.18f,1);
            var feet=new Vector3(8,0,3);
            Joinery tool=new();
            var times=new double[1000];
            var actions=new double[200];
            for(int i=-100;i<times.Length;i++)
            {
                if(i==0)bytes=Allocated();
                var point=target+Right*Mathf.Sin(i*.1f)*.7f;
                start=GetTimestamp();
                var p=tool.Find(w,point,feet+Vector3.Up*3,Vector3.Down,feet);
                var result=w.Preview(w.Plan(p,Framing.Optional),feet);
                if(i>=0)times[i]=Micros(GetTimestamp()-start);
                Need(result=="","moving preview "+result);
            }
            var previewB=Allocated()-bytes;
            long pub=w.PublicationTicks;
            for(int i=0;i<actions.Length;i++)
            {
                start=GetTimestamp();
                Accept(w.Place(Piece.At(Foundation,target)));
                Accept(w.Remove(w.NextId-1));
                actions[i]=Micros(GetTimestamp()-start);
            }
            pub=w.PublicationTicks-pub;
            start=GetTimestamp();w.Save(file);double save=Micros(GetTimestamp()-start);
            bytes=Allocated();start=GetTimestamp();
            var r=Building.Load(file,null);
            double load=Micros(GetTimestamp()-start);long loadB=Allocated()-bytes;
            Need(r.Pieces.Count==n&&r.Cells==w.Cells,"scale reload");
            var census=w.Observation.Measure();
            GD.Print($"SCALE count={n} offset={offset} local={tool.Local} sites={tool.Candidates} previewUs={Stats(times)} previewB={previewB/1000} pairUs={Stats(actions)} publishUs={Micros(pub)/400:F2} cells={w.Cells} occupiedPayload={census.Payload} directoryB={census.DirectoryBytes} saveB={new FileInfo(file).Length} saveMs={save/1000:F2} loadMs={load/1000:F2} loadB={loadB} distantBuildMs={Micros(build)/1000:F2} distantAlloc={allocated}");
            yield return 1;
        }
    }

    IEnumerable<int> Benchmarks()
    {
        var b=bench!;var w=b.World;var view=b.View;
        Need(w.Pieces.Count==0,"fresh benchmark directory");
        motor.Place(new(5.5f,.02f,5));Home();orbit.Yaw=.39f;
        GD.Print($"Render {DisplayServer.WindowGetSize()} {RenderingServer.GetVideoAdapterName()} cap={Engine.MaxFps}");
        int door=0;
        foreach(string name in new[]{"empty","cottage","idle","moving","edits","hinge","yard"})
        {
            if(name=="cottage")
            {
                Workbench.Cottage(w,-4);
                door=w.Pieces.Values.Single(m=>m.Data.Kind==Door).Data.Id;
            }
            if(name=="idle"){Press(Key.B);orbit.Pitch=21;}
            if(name=="edits")Press(Key.B);
            if(name=="yard")
            {
                // A second, denser, visible workload. Uses the clear eastern plot.
                for(int x=4;x<=12;x+=2)for(int z=9;z<=15;z+=2)
                {
                    Accept(w.Place(Piece.At(Foundation,new(x,.18f,z),0,Stock.Stone)));
                    Accept(w.Place(Piece.At(x==8?Doorway:x%4==0?WindowBay:Wall,new(x,.18f,z-1))));
                }
                motor.Place(new(8,.03f,21));Home();orbit.Pitch=19;
            }
            long settle=GetTimestamp();
            yield return 60;
            while(GetTimestamp()-settle<Frequency)yield return 1;
            if(name=="cottage"||name=="yard")
            {
                Snapshot(name);yield return 20;
            }
            int frames=Engine.MaxFps==60?180:500;
            var samples=new double[frames];var added=new List<double>();var removed=new List<double>();
            long postDraw=0;
            void Painted()=>postDraw=GetTimestamp();
            if(name=="edits")RenderingServer.FramePostDraw+=Painted;
            long prior=b.Evaluations,cost=b.EvaluationTicks,pub=w.PublicationTicks;
            long visual=view.VisualTicks,collision=view.CollisionTicks;
            int built=view.Built,g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long bytes=Allocated();
            for(int i=0;i<frames;i++)
            {
                long start=GetTimestamp();
                bool edit=i%6==0&&name=="edits";
                if(name=="moving")orbit.Yaw=.52f*Mathf.Sin(i*.04f);
                if(edit)
                {
                    if(i%12==0)Accept(w.Place(Piece.At(Foundation,new(5,.18f,3.5f))));
                    else Accept(w.Remove(w.NextId-1));
                }
                if(name=="hinge"&&i%18==0)Accept(w.Toggle(door,motor.Position));
                yield return 1;
                samples[i]=Micros(GetTimestamp()-start)/1000;
                if(edit)
                {
                    Need(postDraw>start,"missing draw boundary");
                    (i%12==0?added:removed).Add(Micros(postDraw-start)/1000);
                }
            }
            if(name=="edits")RenderingServer.FramePostDraw-=Painted;
            long alloc=Allocated()-bytes;
            string events=added.Count==0?"":$" addMs={Stats(added.ToArray())} removeMs={Stats(removed.ToArray())}";
            GD.Print($"FRAME {name} n={frames} count={w.Pieces.Count} ms={Stats(samples)} managedB={alloc} gc={GC.CollectionCount(0)-g0}/{GC.CollectionCount(1)-g1}/{GC.CollectionCount(2)-g2} evals={b.Evaluations-prior} previewUsPerFrame={Micros(b.EvaluationTicks-cost)/frames:F2} rebuilt={view.Built-built} publicationUs={Micros(w.PublicationTicks-pub):F2} collisionUs={Micros(view.CollisionTicks-collision):F2} visualUs={Micros(view.VisualTicks-visual):F2}"+events);
            if(name=="moving"){orbit.Yaw=0;orbit.Pitch=16;}
        }
    }
}
