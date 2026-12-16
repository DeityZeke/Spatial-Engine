using Godot;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using System.IO;
using System.Text.Json;
using Clock=System.Diagnostics.Stopwatch;
using V=Godot.Vector3;

internal sealed partial class WindWebLab : Control
{
    private static readonly string[] Names=["Wall","Nested","Posts","Checker","Ordinary","Sparse","Dense","Empty","Repeat"];
    private static readonly string[] Fixtures=["wall","nested","posts","checker","ordinary","sparse","dense","empty64","repeat"];
    private static readonly string[] Layers=["Edges","Vertices","Footprints","Refinement","Splits","Merges","Interrupt","Recovery","Blocked","Exchange","Routes","Wind","Tracers"];
    private readonly bool[] layers=[true,false,false,true,true,true,false,false,false,false,true,false,true];
    private static readonly int[] Directions=[1,-1,3,-3];
    private static readonly Color Bg=new("08131f"),Ink=new("ebf5ff"),Soft=new("a2b8ce"),Panel=new("112337"),
        Slate=new("203951"),Mint=new("5be2c7"),Pink=new("fc86ca"),Gold=new("ffce76"),Blue=new("639ffe"),
        Coral=new("ff816b"),Green=new("83e498");
    private readonly Rect2 view=new(26,152,1000,594);
    private readonly SubViewport viewport=new(){OwnWorld3D=true,Size=new(1000,594),RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
    private readonly Camera3D camera=new(){Projection=Camera3D.ProjectionType.Orthogonal,Far=2000};
    private readonly MeshInstance3D lines=new(),solids=new(),highlight=new(),particles=new();
    private WebBuild source=null!;
    private WindWeb web=null!;
    private WindBox B=>web.Box;
    private V focus;
    private float yaw=.48f,pitch=.4f,zoom;
    private int fixture,d=16,axis,mode,color,selected=-1,depth,slice=-1,step,child;
    private bool raw,edited,paused,isolate;
    private readonly List<int> visible=[],incoming=[],outgoing=[];
    private double buildMs,drawMs,time;
    private string? folder;
    private int frame,shot;
    private string? exported;
    private int finest;
    private double ratio;
    private bool busy;
    private readonly List<object> evidence=[],render=[];
    private string[] shots=["Empty","Nested","Wall","Closed","Posts","Recombined","Checker","Original","Sparse","Dense","Branch","Inspector","Raw","Condensed","Exchange","Opposing"];
    private Vector2 Origin=>(Size-new Vector2(1440,930)*ScaleFactor)/2;
    private float ScaleFactor=>Math.Min(Size.X/1440,Size.Y/930);
    private V Center=>new(B.Length*.5f,B.Height*.5f,B.Width*.5f);
    private V PositionOf(Site p)=>new(p.K,p.Y+p.Side*.5f,p.X+p.Side*.5f);
    private static Rect2 Button(int i)=>new(26+i%10*139.5f,64+i/10*41,133,34);
    private static Rect2 Toggle(int i)=>new(26+i%7*144,797+i/7*40,136,32);
    private static Rect2 Action(int i)=>new(1044+i%3*124,792+i/3*40,118,32);

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        folder=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--web-check="))?.Split('=',2)[1];
        AddChild(viewport);
        viewport.AddChild(new WorldEnvironment{Environment=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new Color("0b1c2e")}});
        viewport.AddChild(camera);
        mist.MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,Transparency=BaseMaterial3D.TransparencyEnum.Alpha};
        viewport.AddChild(mist);
        foreach(var node in new[]{lines,solids,highlight,particles})
        {
            node.MaterialOverride=new StandardMaterial3D{ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
                NoDepthTest=node==highlight,Transparency=node==solids?BaseMaterial3D.TransparencyEnum.Alpha:BaseMaterial3D.TransparencyEnum.Disabled};
            viewport.AddChild(node);
        }
        normalized=OS.GetCmdlineUserArgs().Contains("--normalized");
        if(normalized)
        {
            shots=["G1-full","G1-dense","G1-blocks","G1-graph","G1-direct","G1-weather","G1-calm","G1-door","G1-error","G1-forest","G1-smoke"];
            fixture=4;
        }
        if(normalized && OS.GetCmdlineUserArgs().Contains("--eligibility"))
        {
            authority=compare=true;axis=3;mode=2;speed=.25f;Choose(5);
            shots=["A0","A1","A2","MinusX","MinusZ","Expiry","Eligible","Calm","Door","E3","Pair","Variable","Gust"];
        }
        if(OS.GetCmdlineUserArgs().Contains("--directional")) StartDirections();
        if(folder!=null) SetupShot();else Build();
    }
    private void Build()
    {
        inspected=-1;
        var s=directional?DirectionScene():pairFixture?Eligibility.Pair(d,edited):WebFixtures.Make(Fixtures[fixture],edited,Directions[axis]);
        long t=Clock.GetTimestamp();
        source=s.Solve(d);
        web=new(source,raw:raw);
        buildMs=Clock.GetElapsedTime(t).TotalMilliseconds;
        finest=8;
        for(int i=0;i<web.Spans;i++) finest=Math.Min(finest,web.Point(web.Edge(i).A).Side);
        ratio=(double)source.Log!.Counts.Take(5).Sum()/web.Spans;
        exported=null;
        focus=Center;
        pitch=fixture is 0 or 2 or 8?.62f:.41f;
        yaw=fixture==0?-.55f:.46f;
        float wide=B.Length*Mathf.Cos(yaw)+B.Width*Mathf.Abs(Mathf.Sin(yaw));
        float high=B.Height*Mathf.Cos(pitch)+Mathf.Sin(pitch)*(B.Length*Mathf.Abs(Mathf.Sin(yaw))+B.Width*Mathf.Cos(yaw));
        zoom=1.12f*Math.Max(high,wide*view.Size.Y/view.Size.X);
        step=B.Length;
        slice=fixture switch{0=>5,2 or 5 or 6 or 8=>3,4=>10,3=>8,_=>-1};
        selected=-1; isolate=false;
        mist.Visible=normalized && smoke;
        if(pairFixture) slice=0;
        if(directional){slice=fixture==0?8:fixture==2?3:10;BindDirection();}
        if(normalized) BindWeather();
        ResetTracers();
        Aim();
        DrawScene();
    }
    private void Aim()
    {
        pitch=Math.Clamp(pitch,-1.48f,1.48f);
        camera.Size=zoom;
        camera.Position=focus+new V(Mathf.Sin(yaw)*Mathf.Cos(pitch),Mathf.Sin(pitch),Mathf.Cos(yaw)*Mathf.Cos(pitch))*300;
        camera.LookAt(focus);
        QueueRedraw();
    }
    private void Pick(Vector2 p)
    {
        float best=13;
        int chosen=-1;
        foreach(int id in visible)
        {
            var link=web.Edge(id);
            var u=camera.UnprojectPosition(PositionOf(web.Point(link.A)));
            var v=camera.UnprojectPosition(PositionOf(web.Point(link.B)));
            var diff=v-u;
            float dist=(p-u-diff*Math.Clamp((p-u).Dot(diff)/Math.Max(.001f,diff.LengthSquared()),0,1)).Length();
            if(dist<best){best=dist;chosen=id;}
        }
        SelectEdge(chosen);
    }
    private void SelectEdge(int id)
    {
        selected=id;incoming.Clear();outgoing.Clear();
        if(id>=0)
        {
            var link=web.Edge(id);
            for(int i=0;i<web.Edges;i++)
            {
                var e=web.Edge(i);
                if(e.B==link.A) incoming.Add(i);
                if(e.A==link.B) outgoing.Add(i);
            }
        }
        else isolate=false;
        DrawScene();
    }
    private void Follow(List<int> set)
    {
        if(set.Count!=0) SelectEdge(set[child%set.Count]);
    }
    private void Click(int i)
    {
        switch(i)
        {
            case <9: fixture=i;edited=raw=false;axis=depth=mode=0;Build();return;
            case 9: QueueFree();return;
            case 10: d=19-d; Build();return;
            case 11: raw=!raw; Build();return;
            case 12: mode=(mode+1)%4;break;
            case 13: color=(color+1)%4;break;
            case 14: depth=(depth+1)%5;break;
            case 15: slice=slice<0?B.Height/2:-1;break;
            case 16: if(fixture is 0 or 1 or 2 or 4){edited=!edited;Build();}return;
            case 17: if(fixture==4){axis=(axis+1)%4;Build();}return;
            case 18: paused=!paused;break;
            case 19: edited=raw=paused=false;axis=color=mode=depth=0;d=16;Build();return;
        }
        DrawScene();
    }
    public override void _GuiInput(InputEvent input)
    {
        if(folder!=null) return;
        if(directional && input is InputEventMouseMotion slide && slide.ButtonMask.HasFlag(MouseButtonMask.Left))
        {
            DirectionInput((slide.Position-Origin)/ScaleFactor,true);return;
        }
        if(normalized && input is InputEventMouseMotion drag && drag.ButtonMask.HasFlag(MouseButtonMask.Left) &&
            SliderArea.HasPoint((drag.Position-Origin)/ScaleFactor)){WeatherClick((drag.Position-Origin)/ScaleFactor);return;}
        if(input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Right))
        { yaw-=motion.Relative.X*.008f;pitch+=motion.Relative.Y*.008f;Aim();return; }
        if(input is not InputEventMouseButton {Pressed:true} m) return;
        var p=(m.Position-Origin)/ScaleFactor;
        if(m.ButtonIndex==MouseButton.Left)
        {
            if(directional){DirectionInput(p,false);return;}
            if(!normalized && DirectionEntry.HasPoint(p)){StartDirections();Build();return;}
        }
        if(authority && m.ButtonIndex==MouseButton.Left && view.HasPoint(p)){InspectAt(p-view.Position);return;}
        if(normalized && WeatherClick(p)) return;
        if(Toggle(13).HasPoint(p)){normalized=!normalized;Build();return;}
        if(view.HasPoint(p))
        {
            if(!normalized && m.ButtonIndex==MouseButton.Left) Pick(p-view.Position);
            if(m.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                int sign=m.ButtonIndex==MouseButton.WheelUp?1:-1;
                if(m.ShiftPressed){slice=Math.Clamp(slice+sign,-1,B.Height-1);DrawScene();}
                else if(m.CtrlPressed){step=Math.Clamp(step+sign,1,B.Length);DrawScene();}
                else {zoom=Math.Clamp(zoom*(sign==1?.84f:1.19f),1,260);Aim();}
            }
            return;
        }
        for(int i=0;i<20;i++) if(Button(i).HasPoint(p)){Click(i);return;}
        for(int i=0;i<Layers.Length;i++) if(Toggle(i).HasPoint(p)){layers[i]=!layers[i];DrawScene();return;}
        for(int i=0;i<6;i++) if(Action(i).HasPoint(p))
        {
            if(i==0) Follow(incoming);
            if(i==1) Follow(outgoing);
            if(i==2){child++;QueueRedraw();}
            if(i==3 && selected>=0){isolate=!isolate;DrawScene();}
            if(i==4 && selected>=0)
            {
                var e=web.Edge(selected);
                focus=(PositionOf(web.Point(e.A))+PositionOf(web.Point(e.B)))/2;
                zoom=Math.Clamp((PositionOf(web.Point(e.A))-PositionOf(web.Point(e.B))).Length()*1.5f,6,48);Aim();
            }
            if(i==5) SelectEdge(-1);
            return;
        }
    }

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if(folder==null && input is InputEventKey {Pressed:true,Echo:false,Keycode:Key.O})
        {
            var file="wind-web-"+System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".obj";
            Export(ProjectSettings.GlobalizePath("user://"+file));
            exported="Saved in user://   "+file;
            QueueRedraw();GetViewport().SetInputAsHandled();
        }
    }
    private void Export(string file)
    {
        using var writer=new StreamWriter(file);
        writer.WriteLine("# Wind web in world metres. Full topology, one-based OBJ indices.");
        for(int i=0;i<web.Vertices;i++)
        {
            var s=web.Point(i);
            var v=B.World(new(B.X+s.X+s.Side*.5f,B.Y+s.Y+s.Side*.5f,B.Inlet+s.K));
            writer.WriteLine($"# site {i} side {s.Side} flags {web.Flags[i]}");
            writer.WriteLine(FormattableString.Invariant($"v {v.X} {v.Y} {v.Z}"));
        }
        Mark? prior=null;
        for(int i=0;i<web.Edges;i++)
        {
            var e=web.Edge(i);
            if(prior!=web.Roles[i]){prior=web.Roles[i];writer.WriteLine("g "+prior);}
            writer.WriteLine($"l {e.A+1} {e.B+1}");
        }
    }

    private void SetupShot()
    {
        if(directional){DirectionShot();return;}
        if(authority){AuthorityShot();return;}
        if(normalized){WeatherShot();return;}
        fixture=shot switch{0=>7,1=>1,4 or 5=>2,6=>3,7 or 15=>4,8=>5,9=>6,_=>0};
        axis=shot==15?1:0;raw=shot==12;edited=shot==3;
        d=shot is 5 or 8?3:16;
        layers[1]=shot is 1 or 12 or 13;
        layers[2]=shot is 0 or 1 or 5;
        layers[9]=shot==14;
        mode=shot is 10 or 12 or 13?1:0;
        Build();
        if(shot is 10 or 11)
        {
            var index=Array.IndexOf(web.Roles,Mark.Split);
            SelectEdge(index);
            if(shot==10){isolate=true;focus=PositionOf(web.Point(web.Edge(index).A))-V.Right*2;zoom=8;Aim();DrawScene();}
        }
        if(shot==14){slice=5;DrawScene();}
        if(shot==2 && DisplayServer.GetName()!="headless") Export(Path.Combine(folder!,"Wall.obj"));
    }
    public override async void _Process(double delta)
    {
        if(busy) return;
        if(folder==null)
        {
            float Move(Key a,Key b)=>(Input.IsPhysicalKeyPressed(a)?1:0)-(Input.IsPhysicalKeyPressed(b)?1:0);
            V offset=new(Move(Key.D,Key.A),Move(Key.E,Key.Q),Move(Key.S,Key.W));
            if(offset!=V.Zero){focus+=camera.Basis*offset*(float)delta*zoom;Aim();}
            if(!paused && (time+=delta)>=1d/30){time-=1d/30;time=Math.Min(time,.1);WeatherStep();Advance();}
            return;
        }
        if(frame%2==0){WeatherStep();Advance();}
        if(++frame<(directional?60:normalized && smoke?72:10)) return;
        busy=true;
        bool rendered=DisplayServer.GetName()!="headless";
        if(directional) evidence.Add(new{bearing,readerD,probe=FormatWind(directionView.Sample(probeD).Velocity),tickD});
        if(normalized) evidence.Add(new{candidate,weatherKind,speed,builds,changes,hits,samples,error,differences,queryCount});
        evidence.Add(new{scene=shots[shot],d,raw,web.Vertices,web.Edges,web.Spans,web.Payload,selected,
            shown=visible.Count,source.Work.Splits,source.Work.Merges});
        if(rendered)
        {
            await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            using var image=GetViewport().GetTexture().GetImage();
            if(image.SavePng(Path.Combine(folder,shots[shot]+".png"))!=Error.Ok) throw new IOException();
            render.Add(new{scene=shots[shot],buildMs,drawMs,objects=Performance.GetMonitor(Performance.Monitor.ObjectCount),
                draws=Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
                memory=Performance.GetMonitor(Performance.Monitor.RenderVideoMemUsed)});
        }
        if(++shot<shots.Length){frame=0;SetupShot();busy=false;return;}
        string label=rendered?"rendered":"headless";
        File.WriteAllText(Path.Combine(folder,label+".json"),JsonSerializer.Serialize(evidence));
        if(rendered) File.WriteAllText(Path.Combine(folder,"renderer.json"),JsonSerializer.Serialize(render));
        GD.Print($"WEB PASS {label}");GetTree().Quit();
    }
}
