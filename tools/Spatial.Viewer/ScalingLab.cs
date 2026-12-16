using Godot;
using SpatialLab.Downstream;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using System.IO;
using System.Text.Json;
using Point = System.Numerics.Vector3;
using Spec = SpatialLab.Scaling.Case;
using Timer = System.Diagnostics.Stopwatch;

internal partial class ScalingLab : Control
{
    private static readonly Color Ink=new("ecf5f8"),Soft=new("a3b9cd"),Sea=new("5ad9bc"),
        Gold=new("ffce72"),Blue=new("68b5ff"),Coral=new("ff806e"),
        Line=new("294053"),Bg=new("091420"),Panel=new("102334");
    private static readonly string[] Names=["Posts","Checker","Channel","Aligned","Staggered","Forest","Clearing"];
    private static readonly string[] Layouts=["Adaptive","U1  Fine","U2  Direct"];
    private static readonly string[] Policies=["Raw","Smooth","One-sided"];
    private static readonly Rect2 Map=new(52,240,916,348), Graph=new(52,694,916,136);
    private Vector2 Origin=>(Size-new Vector2(1440,930)*ScaleFactor)/2;
    private float ScaleFactor=>Math.Min(Size.X/1440,Size.Y/930);
    private int scene=5,depth,density=1,width,gap=1,layout,policy=1,cursor,step;
    private bool fine,route,paused,busy;
    private double elapsed;
    private World world=null!;
    private Solve run=null!;
    private ImageTexture map=null!;
    private Spec C=>world.C;
    private float Pitch=>(float)C.Pitch;
    private int Y=>scalar && scene==0?5:scalar && scene==5?10:(int)(3/Pitch);
    private const int Count=96,History=16;
    private readonly Point[,] trails=new Point[Count,History];
    private readonly int[] ages=new int[Count];
    private long reads,fallbacks;
    private string? folder;
    private int frame;
    private long previous;
    private readonly List<object> records=[],performance=[];
    private readonly List<double> intervals=[];
    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        TextureFilter=TextureFilterEnum.Nearest;
        folder=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--scaling-check="))?.Split('=',2)[1];
        if(folder!=null) scene=0;
        f2=OS.GetCmdlineUserArgs().Contains("--f2");
        scalar=f2 || OS.GetCmdlineUserArgs().Contains("--scalar");
        if(scalar) scene=0;
        Rebuild();
    }
    private void Rebuild()
    {
        int l=64<<depth;
        Spec c=new(Names[scene],"posts",32,16,l,Spacing:16>>density,Count:1+2*density,
            Size:1+width,Gap:1+gap,Pitch:fine ? .5 : 1,AlignPosts:true);
        world=scalar?ScalarWorld():new(scene switch
        {
            1=>c with{Kind="checker",Width=16,Size=1<<width,Restricted=true},
            2=>c with{Thickness=l/2},
            3 or 4=>c with{Rows=l/16,Interval=12,Distribution=scene==3?"aligned":"stagger"},
            5 or 6=>c with{Kind="forest",Form=1+width,ForestEnd=scene==5?l:l/2,Clearing=l/2},
            _=>c
        });
        run=scalar?new Solve(world,"E",layout==0?"A":"U2",spread:Reach[reach],filter:(ScalarFilter)filter,divisor:strength==0?0:Divisors[strength],
            windows:f2?Modes[windows]:WindowMode.FXA,profile:f2):
            new(world,route?"R":"E",new[]{"A","U1","U2"}[layout]);
        using var image=Image.CreateEmpty(C.L,C.W,false,Image.Format.Rgba8);
        for(int k=0;k<C.L;k++) for(int x=0;x<C.W;x++)
        {
            var a=run.Data[(k*C.H+Y)*C.W+x];
            float v=a.Velocity.Z;
            image.SetPixel(k,x,a.State==AirState.Solid?Coral:v<=1?
                new Color("10162b").Lerp(new("206584"),v):new Color("206584").Lerp(Sea,Math.Min(1,v-1)));
        }
        map?.Dispose();
        map=ImageTexture.CreateFromImage(image);
        cursor=C.L-1;
        Reset();
    }
    private void Reset()
    {
        sampleTicks=reads=fallbacks=step=0;
        elapsed=0;
        Array.Clear(ages);
        for(int i=0;i<Count;i++) Emit(i,true);
        QueueRedraw();
    }
    private void Emit(int i,bool scatter)
    {
        var v=run.View!;
        float x=(i%32+.5f)*C.W/32;
        float z=scatter?((i*37)%Count+.5f)*C.L/Count:.5f;
        for(int j=0;j<C.L;j++)
        {
            var p=new Point(x,Y+.5f,z);
            if(v.Sample(p).State>AirState.Solid){trails[i,step%History]=p;ages[i]=1;return;}
            z=(z+1)%C.L;
        }
        ages[i]=0;
    }
    private void Animate()
    {
        step++;
        var v=run.View!;
        for(int i=0;i<Count;i++)
        {
            var p=trails[i,(step-1)%History];
            if(ages[i]==0){Emit(i,true);continue;}
            long t=scalar?Timer.GetTimestamp():0;
            var q=p+Sampling.Read(v,p,policy,ref reads,ref fallbacks)/(30*Pitch);
            if(scalar) sampleTicks+=Timer.GetTimestamp()-t;
            if(q.Z>=C.L || WindTracks.Sweep(v,p,q)<=AirState.Solid){Emit(i,false);continue;}
            trails[i,step%History]=q;
            ages[i]=Math.Min(History,ages[i]+1);
        }
        QueueRedraw();
    }
    public override async void _Process(double delta)
    {
        if(busy) return;
        if(folder==null)
        {
            if(paused) return;
            elapsed+=Math.Min(.1,delta);
            while(elapsed>=1d/30){elapsed-=1d/30;Animate();}
            return;
        }
        bool rendered=DisplayServer.GetName()!="headless";
        long now=Timer.GetTimestamp();
        if(frame>=30) intervals.Add(Timer.GetElapsedTime(previous,now).TotalMilliseconds);
        previous=now;
        if(frame%2==0) Animate();
        if(++frame<150) return;
        busy=true;
        if(intervals.Count!=120 || run.Probe.Rows.Count!=C.L || ages.Max()!=History) throw new InvalidDataException();
        records.Add(new{scene,C.Name,run.Probe.Hash,run.Work.PeakBeams,step,reads,fallbacks,
            tracks=Enumerable.Range(0,Count).Select(i=>trails[i,step%History]).ToArray()});
        if(rendered)
        {
            performance.Add(new{C.Name,intervals=intervals.ToArray(),median=intervals.Order().ElementAt(60)});
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var capture=GetViewport().GetTexture().GetImage();
            if(capture.SavePng(Path.Combine(folder,C.Name+".png"))!=Error.Ok) throw new IOException();
        }
        if(scalar && ++shot<Shots.Length)
        {
            (scene,reach)=Shots[shot];frame=0;intervals.Clear();
            Rebuild();busy=false;return;
        }
        if(!scalar && ++scene<Names.Length)
        {
            frame=0;intervals.Clear();
            depth=scene==6?2:0;
            fine=scene==1; layout=scene==2?2:scene==3?1:0;
            route=scene==3;policy=scene%3;
            Rebuild();busy=false;return;
        }
        string mode=rendered?"rendered":"headless";
        File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(records,new JsonSerializerOptions{IncludeFields=true}));
        if(rendered) File.WriteAllText(Path.Combine(folder,"frames.json"),JsonSerializer.Serialize(performance));
        GD.Print("SCALING PASS "+mode);
        GetTree().Quit();
    }
    private static Rect2 Button(int i)=>new(36+i%8*172,80+i/8*48,163,39);
    public override void _GuiInput(InputEvent e)
    {
        if(folder!=null || e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        var p=(click.Position-Origin)/ScaleFactor;
        if(SwitchLab.HasPoint(p))
        {
            scalar=!scalar;fine=route=false;layout=scene=0;policy=1;width=0;Rebuild();AcceptEvent();return;
        }
        if(Graph.HasPoint(p))
        {
            cursor=Math.Clamp((int)((p.X-Graph.Position.X)*C.L/Graph.Size.X),0,C.L-1);
            paused=true; QueueRedraw();AcceptEvent();return;
        }
        for(int i=0;i<16;i++)
        {
            if(!Button(i).HasPoint(p)) continue;
            AcceptEvent();
            if(scalar && i is not (7 or 8)){ScalarButtons(i);return;}
            switch(i)
            {
                case <7: scene=i;if(i<5)width%=3;break;
                case 7: QueueFree();return;
                case 8: paused=!paused;QueueRedraw();return;
                case 9: if(scene==1)return;density=(density+1)%3;break;
                case 10: width=(width+1)%(scene>=5?4:3);break;
                case 11: if(scene is 1 or >=5)return;gap=(gap+1)%3;break;
                case 12: depth=(depth+1)%3;break;
                case 13: fine=!fine;break;
                case 14: route=!route;break;
                case 15: layout=(layout+1)%3;break;
            }
            Rebuild();return;
        }
        if(new Rect2(1030,778,340,48).HasPoint(p)){policy=(policy+1)%(scalar?2:3);Reset();}
        if(new Rect2(1030,837,340,48).HasPoint(p)){cursor=C.L-1;QueueRedraw();}
        AcceptEvent();
    }
    private void Text(float x,float y,string label,int size,Color color)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),label,HorizontalAlignment.Left,-1,size,color);
    private Vector2 Pos(Point p)=>Map.Position+Map.Size*new Vector2(p.Z/C.L,p.X/C.W);
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),Bg);
        DrawSetTransform(Origin,0,Vector2.One*ScaleFactor);
        Text(36,53,"Wind scaling",34,Ink);
        Text(300,49,scalar?(f2?"SPATIAL LAB    /    4B-F2":"SPATIAL LAB    /    4B-F"):"SPATIAL LAB    /    4B-S",16,Sea);
        DrawRect(SwitchLab,Line);
        Text(574,48,scalar?"Return to scaling":"Scalar recovery lab",18,Sea);
        Text(940,49,$"{C.Width} × {C.Height} × {C.Length} m     /     {Pitch:g} m cells     /     +Z   →",18,Soft);
        string[] labels=[..Names,"Home",paused?"Resume":"Pause",scene>=5?$"Spacing   {C.Spacing} m":scene==1?"—":$"Posts   {C.Count}",
            scene>=5?$"Form   F{C.Form}":$"Width   {C.Size} m",scene is 1 or >=5?"—":$"Gap   {C.Gap} m",
            $"Depth   {C.Length} m",$"Pitch   {Pitch:g} m",route?"R   Redirect":"E   Recovery",Layouts[layout]];
        if(scalar) labels=[..ScalarNames,"Home",paused?"Resume":"Pause",
            reach==0?"Recovery off":$"Reach   {Reach[reach]} m",$"Strength   1/{Divisors[strength]}",
            f2?$"Windows   {Modes[windows]}":$"Filter   {(ScalarFilter)filter}",Policies[policy],"Reset E16","Try 3 m",Layouts[layout]];
        for(int i=0;i<labels.Length;i++)
        {
            var b=Button(i);
            bool highlight=i==scene || i==8;
            DrawRect(b,highlight?Sea:labels[i]=="—"?Panel:Line);
            Text(b.Position.X+15,b.Position.Y+26,labels[i],16,highlight?Bg:Ink);
        }
        DrawRect(new(36,190,948,702),Panel);
        DrawRect(new(1004,190,400,702),Panel);
        Text(52,222,$"Plan slice   /   y = {(Y+.5f)*Pitch:g} m",18,Ink);
        Text(410,222,"Still",16,Soft);Text(480,222,"1 m/s",16,Blue);Text(578,222,"2+ m/s",16,Sea);
        Text(700,222,"Solid",16,Coral);Text(790,222,"Tracer paths",16,Gold);
        DrawTextureRect(map,Map,false);
        for(int i=0;i<Count;i++)
        {
            for(int j=1;j<ages[i];j++)
            {
                var a=Pos(trails[i,(step+History-j)%History]);
                var b=Pos(trails[i,(step+History-j+1)%History]);
                DrawLine(a,b,new Color(Gold,1-j/(float)History),2);
            }
            if(ages[i]>0) DrawCircle(Pos(trails[i,step%History]),2.6f,Gold);
        }
        for(int x=1;x<C.W;x+=Math.Max(1,C.W/8)) for(int k=1;k<C.L;k+=Math.Max(1,C.L/24))
        {
            var v=run.Data[(k*C.H+Y)*C.W+x].Velocity;
            var from=Pos(new(x+.5f,0,k+.5f));
            var dir=new Vector2(v.Z,v.X).LimitLength(2);
            var to=from+dir*8;
            DrawLine(from,to,new Color(Ink,.55f),1.2f);
            DrawLine(to,to-dir.Rotated(.65f)*3,Ink);
        }
        if(scalar) Counters(run.Work);else Text(52,623,"Horizontal velocity    /    96 projected tracers    /    0.5 s history",16,Soft);
        Text(52,670,layout==2?"Uniform lanes":"Active beams after merging",21,Ink);
        Text(632,668,"Click graph to inspect a plane",16,Sea);
        DrawRect(Graph,Bg);
        var w=run.Work;
        var r=run.Probe.Rows[cursor];
        Vector2 Chart(int k)=>Graph.Position+Graph.Size*new Vector2((k+.5f)/C.L,
            1-run.Probe.Rows[k].Active/(float)w.PeakBeams);
        for(int k=1;k<C.L;k++) DrawLine(Chart(k-1),Chart(k),Sea,2);
        float marker=Chart(cursor).X;
        DrawLine(new(marker,240),new(marker,588),Gold,2);
        DrawLine(new(marker,694),new(marker,830),Gold,2);
        DrawCircle(Chart(cursor),5,Ink);
        Text(52,866,"0 m",16,Soft);Text(320,866,$"Plane end   {(cursor+1)*Pitch:g} m      /      {r.Active/(double)run.Probe.Initial:F2}× inlet",17,Gold);
        Text(885,866,$"{C.Length} m",16,Soft);
        Text(1030,227,"Selected plane",22,Ink);
        void Row(int y,string name,string value){Text(1030,y,name,16,Soft);Text(1250,y,value,17,Ink);}
        Row(266,"Inlet",run.Probe.Initial.ToString("N0"));
        Row(300,"Active",r.Active.ToString("N0"));
        Row(334,"Peak to here",r.Peak.ToString("N0"));
        Row(368,"Splits / merges",$"{r.Splits} / {r.Merges}");
        Row(402,"Unit coverage",$"{(double)r.Units/(C.W*C.H):P1}");
        Row(436,"Uniform wind",$"{(double)r.Uniform/(C.W*C.H):P1}");
        Text(1030,486,"Complete field",22,Ink);
        Row(525,"Geometry queries",w.Queries.ToString("N0"));
        Row(559,"Neighbor checks",w.NeighborChecks.ToString("N0"));
        Row(593,"Exchange transfers",w.Exchanges.ToString("N0"));
        Row(627,"Preparation + probes",$"{run.Ms:F2} ms");
        Row(661,"Scratch",$"{run.Scratch/1024d:F1} KiB");
        Row(695,"Retained",$"{run.View!.PayloadBytes/1048576d:F2} MiB");
        Row(729,"Tracer fallbacks",fallbacks.ToString("N0"));
        DrawRect(new(1030,778,340,48),Line);DrawRect(new(1030,837,340,48),Line);
        Text(1050,809,"Sampling     /     "+Policies[policy],18,Sea);
        Text(1050,868,"Jump to outlet",18,Ink);
    }
}
