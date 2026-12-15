using Godot;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using V = System.Numerics.Vector3;

internal partial class WindRecoveryLab : Control
{
    private static readonly string[] Names=["Free wall","Duct","Three posts","Workshop"];
    private static readonly string[] Approach=["A3","Early 1","Early 2","Blend 2"];
    private static readonly Color Ink=new("e9f4fa"), Muted=new("9db9cf"), Water=new("62e3d1"), Amber=new("ffd185");
    private readonly GradientTexture2D puff=new()
    {
        Width=64,Height=64,Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(1,.5f),
        Gradient=new Gradient { Offsets=[0,1],Colors=[Colors.White,new Color(1,1,1,0)] }
    };
    private WindScene scene=null!;
    private SandboxWorld? room;
    private WindTracks run=null!;
    private V[,] trails=null!;
    private int fixture=2, approach=3, span=16, door, stage, worker;
    private bool smooth, smoke, pause, reverse, manual, verify, batch, waiting;
    private float speed=1;
    private double elapsed;
    private string folder="";
    private long prior;
    private bool batchTrails;
    private Vector2[] trailSegments=[];
    private Color[] trailColors=[];
    private readonly List<double> frames=[];
    private readonly List<object> results=[], latency=[];
    private float Zoom=>Math.Min(Size.X/1440,Size.Y/930);
    private Vector2 Origin=>(Size-new Vector2(1440,930)*Zoom)/2;
    private int Layer=>fixture switch { 2=>3,3=>1,_=>0 };
    private int Obstacle=>fixture==3?(reverse?21:10):reverse?39:8;
    private SweepOptions Options=>new(approach is 1 or 2?BeamLayout.Fine:BeamLayout.Merge,
        Upstream:Math.Min(approach,2),BlendOnly:approach==3,Spread:span,Exterior:fixture is 0 or 2)
        { Local=local && approach is not (1 or 2) };

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        var args=OS.GetCmdlineUserArgs();
        local=args.Contains("--local-wind");
        batchTrails=args.Contains("--batch-trails");
        if(batchTrails)
        {
            trailSegments=new Vector2[238];
            trailColors=new Color[119];
        }
        folder=args.FirstOrDefault(s=>s.StartsWith("--wind-output="))?[14..]??"";
        verify=args.Contains("--check-recovery");
        batch=int.TryParse(args.FirstOrDefault(s=>s.StartsWith("--paced="))?[8..],out worker);
        if(batch) { Engine.MaxFps=60; fixture=3; }
        if(verify) Configure();
        ConfigureIsolation(args);
        Reset();
    }
    private void Reset()
    {
        if (!batch) latency.Clear();
        run=new(1024){Interpolate=smooth,Record=verify||batch};
        trails=new V[1024,120];
        elapsed=0;
        manual=false;
        door=0;
        room=fixture==3?new SandboxWorld(new SandboxSize(64,32,64)):null;
        room?.Door(false);
        Build();
        prior=Stopwatch.GetTimestamp();
        QueueRedraw();
    }

    private GridPoint Original(int x,int y,int z)=>new(reverse?7-z:z-24,y+1,x-12);
    private void Build()
    {
        if(fixture==3)
        {
            // Exact reindexing of one retained workshop publication, including the side and rear windows.
            var source=room!.View;
            scene=new(new(0,0,22,9,32),speed);
            for(int z=0;z<32;z++) for(int y=0;y<9;y++) for(int x=0;x<22;x++)
            {
                var cell=source.GetCell(Original(x,y,z));
                if(cell==PointOccupancy.Nonresident) throw new InvalidOperationException("Unresolved workshop");
                if(cell==PointOccupancy.Occupied) scene.Put(x,y,z,true);
            }
        }
        else
        {
            var b=fixture switch {0=>new WindBox(-5,-5,11,11,48),1=>new WindBox(-3,-3,7,7,48),_=>new WindBox(0,0,32,8,48)};
            scene=new(b,speed);
            for(int y=b.Y;y<b.Y+b.Height;y++) for(int x=b.X;x<b.X+b.Width;x++)
            {
                bool occupied=fixture==2?x is 11 or 12 or 15 or 16 or 19 or 20 || door==1 && x is 13 or 14:
                    Math.Abs(x)<=3 && Math.Abs(y)<=3 && (door==1 || x!=0 || y!=0);
                if(occupied) scene.Put(x,y,Obstacle,true);
            }
        }
        scene.Publish();
        scene.Bind(Options);
        if(!scene.View.Resolved) throw new InvalidOperationException("Incomplete response");
    }

    private void Edit(int action)
    {
        long start=Stopwatch.GetTimestamp();
        var held=scene.View;
        V probe=new(fixture==3?10.5f:.5f,Layer+.5f,Obstacle+.5f);
        var old=held.Sample(probe);
        if(action==3)
        {
            reverse=!reverse;
            for(int i=0;i<run.Count;i++)
            {
                ref var p=ref run.Points[i];
                p.Position.Z=scene.Box.Length-p.Position.Z;
                for(int j=0;j<120;j++) trails[i,j].Z=scene.Box.Length-trails[i,j].Z;
            }
        }
        else
        {
            door=action;
            if(room!=null)
            {
                room.Door(action==1);
                if(action==2) room.Edit([new SandboxBlockEdit(new(-14,2,-2),true)]);
            }
        }
        long geometry=Stopwatch.GetTimestamp();
        Build();
        long done=Stopwatch.GetTimestamp();
        if(held.Sample(probe)!=old) throw new InvalidOperationException("Historical response changed");
        run.EditAt=run.Step;
        latency.Add(new {run.Step,action,geometry=geometry-start,rebuild=done-geometry,scene.Last!.PrepareTicks,scene.Last.PublishTicks});
        if(verify||batch) Check();
    }

    private void Check()
    {
        if(fixture!=3) return;
        double flow=0,interior=0,exterior=0,leak=0,windows=0;
        int area=0;
        for(int z=0;z<32;z++) for(int y=0;y<9;y++) for(int x=0;x<22;x++)
        {
            var p=Original(x,y,z);
            var a=scene.At(x,y,z);
            if((a.State==AirState.Solid)!=(room!.View.GetCell(p)==PointOccupancy.Occupied))
                throw new InvalidOperationException("Slice mismatch");
            if(a.State==AirState.Solid) continue;
            if(SandboxWorld.DoorCell(p)) { flow+=a.Velocity.Z; area++; }
            if(p.X==-2 && p.Y is 4 or 5 && p.Z is 1 or 2) windows+=a.Velocity.Z;
            if(p.X==-10 && SandboxWorld.Workshop(p) && p.Y<8) interior+=a.Velocity.Z;
            if(p.X==-20) exterior+=a.Velocity.Z;
            for(int d=0;d<6;d++)
            {
                int t=d%2==0?-1:1;
                if(scene.At(x+(d<2?t:0),y+(d/2==1?t:0),z+(d>=4?t:0)).State==AirState.Solid)
                    leak+=Math.Max(0,t*a.Velocity[d/2]);
            }
        }
        if(area!=(door==1?0:door==2?5:6) || leak>1e-6 || (!reverse && area>0 && flow==0) ||
            (reverse && windows==0) || !scene.View.Resolved) throw new InvalidOperationException($"Workshop area={area} flow={flow} leak={leak} windows={windows}");
        results.Add(new {run.Step,door,reverse,area,flow=reverse?-flow:flow,interior,exterior,
            windows=reverse?-windows:windows,leak,run.Count,run.Attempts});
    }

    private void Move(int target)
    {
        while(run.Step<target)
        {
            if(!manual)
            {
                if(run.Step==960) Edit(1);
                if(run.Step==1440) Edit(0);
                if(fixture==3)
                {
                    if(run.Step==1920) Edit(2);
                    if(run.Step==2400) Edit(0);
                    if(run.Step==2880) Edit(3);
                }
            }
            if(fixture<2 && !reverse && run.Count<750) run.Release(fixture==1);
            else if(run.Step%120==0)
            {
                var box=scene.Box;
                for(int x=box.X;x<box.X+box.Width && run.Count<run.Points.Length;x++)
                {
                    V p=new(x+.5f,Layer+.5f,Math.Max(.5f,Math.Min(Obstacle-4.5f,fixture==3?3.5f:48)));
                    if(scene.View.Sample(p).State>AirState.Solid) run.Emit(p,"line");
                }
            }
            run.Advance(scene);
            if(run.Step%6==0)
                for(int i=0;i<run.Count;i++) trails[i,run.Step/6%120]=run.Points[i].Position;
        }
    }

    private static readonly (int Scene,int Mode,int Range,bool Smooth,bool Smoke,int Frame,string Key)[] Shots=[
        (0,0,0,false,false,840,"wall-raw"),(0,0,0,true,false,840,"wall-interpolated"),
        (0,3,16,true,true,900,"wall-smoke"),(1,3,16,false,false,900,"duct"),
        (2,0,0,false,false,900,"posts-control"),(2,3,16,false,false,900,"posts"),
        (2,3,16,true,true,900,"posts-smoke"),(3,3,16,false,false,900,"workshop-open"),
        (3,3,16,false,false,1320,"workshop-closed"),(3,3,16,false,false,1830,"workshop-reopened"),
        (3,3,16,false,false,2160,"workshop-partial"),(3,3,16,false,false,3700,"workshop-reversed")];

    private void Configure()
    {
        var f=Shots[stage];
        (fixture,approach,span,smooth,smoke,reverse)=(f.Scene,f.Mode,f.Range,f.Smooth,f.Smoke,false);
    }
    public override async void _Process(double delta)
    {
        if(waiting) return;
        if(isolate) { IsolateFrame(delta); return; }
        if(verify || batch)
        {
            if(run.Step==0) Check();
            if(batch)
            {
                long now=Stopwatch.GetTimestamp();
                frames.Add(Stopwatch.GetElapsedTime(prior,now).TotalMilliseconds);
                prior=now;
            }
            Move(batch?run.Step+2:Shots[stage].Frame);
            QueueRedraw();
            if(batch && run.Step<3840) return;
            if(verify && DisplayServer.GetName()!="headless")
            {
                waiting=true;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder,Shots[stage].Key+".png"))!=Error.Ok)
                    throw new IOException();
                waiting=false;
            }
            if(run.AcceptedInvalid!=0) throw new InvalidOperationException("Movement failed");
            results.Add(new {fixture,run.Step,run.Count,run.Attempts,run.AcceptedInvalid,
                checksum=run.Points.Sum(p=>p.Position.X+2*p.Position.Y+3*p.Position.Z)});
            if(verify && ++stage<Shots.Length) { Configure(); Reset(); return; }
            string name=batch?$"paced-{worker}":DisplayServer.GetName()=="headless"?"headless":"rendered";
            File.WriteAllText(Path.Combine(folder,name+".json"),JsonSerializer.Serialize(new {
                Stopwatch.Frequency,results,frames,changes=batch?latency:null}));
            GD.Print($"RECOVERY PASS {name}");
            waiting=true;
            GetTree().Quit();
            return;
        }
        if(!pause)
        {
            if(run.Step>=3840){reverse=false;Reset();}
            elapsed+=Math.Min(delta,.25)*120;
            int steps=(int)elapsed;
            elapsed-=steps;
            Move(Math.Min(run.Step+steps,3840));
            QueueRedraw();
        }
    }

    private static Rect2 Button(int i)=>new(36+i%7*196,88+i/7*49,184,41);
    public override void _GuiInput(InputEvent e)
    {
        if(verify || batch || e is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        for(int i=0;i<14;i++)
        {
            if(!Button(i).HasPoint((click.Position-Origin)/Zoom)) continue;
            switch(i)
            {
                case 0: fixture=(fixture+1)%4; reverse=false; Reset(); break;
                case 1: approach=(approach+1)%4; Reset(); break;
                case 2: span=span==16?0:span==0?8:16; Reset(); break;
                case 3: smooth=!smooth; Reset(); break;
                case 4: smoke=!smoke; break;
                case 5: manual=true; Edit(3); break;
                case 6: speed=speed==2?.5f:speed*2; Reset(); break;
                case 7: manual=true; Edit(door==1?0:1); break;
                case 8: if(fixture==3) {manual=true; Edit(2);} break;
                case 9: pause=!pause; break;
                case 10: pause=true; Move(Math.Min(run.Step+12,3840)); break;
                case 11: reverse=false; Reset(); break;
                case 12: var lab=new DownstreamLab(); GetParent().AddChild(lab); lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); QueueFree(); break;
                case 13: QueueFree(); break;
            }
            QueueRedraw();
            AcceptEvent();
            return;
        }
    }

    private void Caption(float x,float y,string text,int size,Color color) =>
        DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Left,-1,size,color);

    public override void _Draw()
    {
        long begin=isolate?Stopwatch.GetTimestamp():0;
        if(isolate && isolationStage is 0 or 2 or 3) return;
        DrawRect(new(Vector2.Zero,Size),new("091524"));
        DrawSetTransform(Origin,0,Vector2.One*Zoom);
        if(!isolate || isolationStage>=5)
        {
            Caption(36,53,"Wind recovery",33,Ink);
            Caption(335,49,Options.Local?"SPATIALLAB   /   4B-D   LOCAL":"SPATIALLAB   /   4B",17,Water);
            Caption(900,49,$"{(manual?"Manual":"Replay")}     {run.Step/120d:00.0} s   /   32 s       {(door==1?"Closed":door==2?"Partial":"Open")}     ·     {(pause?"Paused":"Live")}",19,Ink);
            string[] labels=[Names[fixture]+"   ›",Approach[approach]+"   ›",span==0?"Spread off":$"Spread   {span} m",
                smooth?"Interpolated":"Raw cells",smoke?"Smoke":"Streaklines",
                fixture==3?(reverse?"Wind   −X":"Wind   +X"):(reverse?"Wind   −Z":"Wind   +Z"),
                $"Speed   {speed} m/s",door==1?"Reopen":"Close gap",fixture==3?"Block jamb":"Workshop only",
                pause?"Play":"Pause","Step   0.1 s","Restart","4A reference","Back"];
            for(int i=0;i<labels.Length;i++)
            {
                var b=Button(i);
                DrawRect(b,i==0?Water:new Color("20384e"));
                DrawString(ThemeDB.FallbackFont,b.Position+new Vector2(0,27),labels[i],HorizontalAlignment.Center,b.Size.X,17,
                    i==0?new("0c202a"):i==8 && fixture!=3?Muted:Ink);
            }
        }
        long hudEnd=isolate?Stopwatch.GetTimestamp():0;
        var box=scene.Box;
        float dx=1328f/box.Length,dy=Math.Min(45,524f/box.Width);
        Vector2 Screen(V p)=>new(700+(reverse?-1:1)*(p.Z-box.Length*.5f)*dx,498-(p.X-box.X-box.Width*.5f)*dy);
        if(!isolate || isolationStage>=5)
        {
            Caption(36,218,fixture==3?"Workshop    /    horizontal slice at 2.5 m":Names[fixture]+"    /    horizontal slice",21,Ink);
            Caption(852,216,"Still",16,Muted);
            Caption(945,216,"Prevailing",16,Water);
            Caption(1084,216,"Fast",16,Amber);
            Caption(1175,216,reverse?"←   Upstream right":"Upstream left   →",17,Ink);
        }
        double max=0,flow=0;
        if(!isolate || isolationStage!=4)
        {
            for(int x=box.X;x<box.X+box.Width;x++) for(int k=0;k<box.Length;k++)
            {
                var a=scene.At(x,Layer,k);
                var v=a.Velocity;
                float scale=v.Z/speed;
                var color=scale<=1?new Color("112035").Lerp(new("13505b"),scale):
                    new Color("176578").Lerp(new("ac6539"),Math.Min(1,(scale-1)*.65f));
                var c=Screen(new(x+.5f,Layer+.5f,k+.5f));
                if(isolate && isolationStage==1)
                {
                    if(a.State==AirState.Solid) DrawRect(new(c-new Vector2(dx,dy)/2,new(dx-.75f,dy-.75f)),new("8b9ca9"));
                    continue;
                }
                DrawRect(new(c-new Vector2(dx,dy)/2,new(dx-.75f,dy-.75f)),a.State==AirState.Solid?new("8b9ca9"):color);
                if(k==Obstacle) flow+=v.Z;
                max=Math.Max(max,v.Length());
                if(smoke || a.State==AirState.Solid) continue;
                var dir=new Vector2((reverse?-1:1)*v.Z,-v.X);
                if(dir.Length()<.02f) { DrawCircle(c,1.4f,Muted); continue; }
                var u=dir.Normalized();
                var l=Math.Min(dx,dy)*Math.Min(.42f,.26f*dir.Length()/speed);
                var tip=c+u*l;
                DrawLine(c-u*l,tip,new Color(Water,.62f),1.25f,true);
                for(int sign=-1;sign<=1;sign+=2) DrawLine(tip,tip-u.Rotated(sign*.55f)*3,Water,1,true);
            }
        }
        int flying=0;
        long gridEnd=isolate?Stopwatch.GetTimestamp():0;
        if(!isolate || isolationStage is 4 or 6)
        {
            for(int i=0;i<run.Count;i++)
            {
                var p=run.Points[i];
                if(!p.Active) continue;
                flying++;
                if(Math.Abs(p.Position.Y-Layer-.5f)>.5f) continue;
                var start=Screen(p.Position);
                int length=Math.Min(119,run.Step/6-(p.Born+5)/6);
                int segments=0;
                for(int j=0;j<length;j++)
                {
                    var old=trails[i,(run.Step/6+120-j)%120];
                    if(Math.Abs(old.Y-Layer-.5f)>.5f) break;
                    var end=Screen(old);
                    float alpha=1-j/120f;
                    if(smoke) DrawTextureRect(puff,new Rect2(start-Vector2.One*10,Vector2.One*20),false,new Color("e7f3ff",.115f*alpha));
                    else if(batchTrails)
                    {
                        trailSegments[segments*2]=start;
                        trailSegments[segments*2+1]=end;
                        trailColors[segments++]=new Color(Amber,.21f*alpha);
                    }
                    else DrawLine(start,end,new Color(Amber,.21f*alpha),1.4f,true);
                    start=end;
                }
                if(segments>0) DrawMultilineColors(trailSegments.AsSpan(0,2*segments),trailColors.AsSpan(0,segments),1.4f,true);
                if(!smoke) DrawCircle(Screen(p.Position),2.7f,Amber);
            }
        }
        long tracksEnd=isolate?Stopwatch.GetTimestamp():0;
        if(!isolate || isolationStage>=5)
        {
            DrawRect(new(36,783,1358,83),new("15283c"));
            string[] titles=["Peak in slice","At obstacle / slice","Released","In flight","Blocked steps","Exact merges"];
            string[] values=[$"{max:F2} m/s",$"{flow:F2} m³/s",run.Count.ToString(),flying.ToString(),run.Attempts.ToString(),scene.Last!.Merges.ToString()];
            for(int i=0;i<6;i++) { Caption(52+i*224,810,titles[i],15,Muted); Caption(52+i*224,847,values[i],24,Ink); }
            Caption(36,902,"Cycle scene, approach and spread above.    Gray cells are solid.    Automatic closure at 8 s, reopening at 12 s.    Restart restores replay.",16,Muted);
        }
        if(isolate)
        {
            gridCost=gridEnd-hudEnd;
            particleCost=tracksEnd-gridEnd;
            hudCost=hudEnd-begin+Stopwatch.GetTimestamp()-tracksEnd;
        }
    }
}
