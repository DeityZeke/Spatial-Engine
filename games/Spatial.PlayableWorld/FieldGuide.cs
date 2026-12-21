using Godot;
using System.Globalization;
using System.Reflection;
using static Godot.Control;

namespace Windward;

internal sealed class FieldGuide
{
    readonly string file;
    readonly CanvasLayer layer=new();
    readonly Tune tune;
    readonly Action home;
    readonly Label stats=new();
    Vector2? lastRoot;
    double sumMotion;
    int rendered;
    readonly List<Action> sync=[];
    readonly PanelContainer panel=new();
    readonly Label title=new();
    readonly VBoxContainer content=new();
    readonly Label guide=new();
    readonly ScrollContainer scroll=new();
    readonly HBoxContainer buttons=new();
    readonly Label status=new();
    readonly Label movement=new();
    readonly HSlider slowSpeed,normalSpeed;
    public bool Editing=>panel.Visible&&scroll.Visible;
    public bool Showing=>panel.Visible;
    public bool Diagnostics {get=>stats.Visible;set=>stats.Visible=value;}
    static readonly Color Gold=new("ffc86e");
    static readonly Color Mint=new("80e1c5");

    public FieldGuide(Node owner,Tune tune,Action home,string testDirectory)
    {
        this.tune=tune;this.home=home;
        file=testDirectory==""?"user://ed01-trail.cfg":testDirectory+"/trial.cfg";
        if(testDirectory=="")Load();
        owner.AddChild(layer);
        layer.AddChild(panel);layer.AddChild(stats);
        panel.Visible=stats.Visible=false;
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        panel.OffsetLeft=-425;panel.OffsetRight=-20;panel.OffsetTop=22;panel.OffsetBottom=-22;
        panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new("102334f4"),CornerRadiusTopLeft=16,CornerRadiusBottomLeft=16,
            CornerRadiusTopRight=16,CornerRadiusBottomRight=16,ContentMarginLeft=20,
            ContentMarginRight=20,ContentMarginTop=18,ContentMarginBottom=18});
        stats.Position=new(20,20);stats.AddThemeStyleboxOverride("normal",new StyleBoxFlat{
            BgColor=new("102334df"),ContentMarginLeft=15,ContentMarginTop=12,ContentMarginRight=15,ContentMarginBottom=12});
        var stack=new VBoxContainer();panel.AddChild(stack);
        stack.AddThemeConstantOverride("separation",12);
        stack.AddChild(new Label{Text="W I N D W A R D    /    0 B",Modulate=Gold});
        title.AddThemeFontSizeOverride("font_size",26);stack.AddChild(title);
        movement.Modulate=Mint;stack.AddChild(movement);
        stack.AddChild(guide);
        guide.Text="WASD       Move relative to camera\nMouse      Look around\nWheel       Zoom\nHome        Reset camera\n\nAlt             Slow walk\nShift          Run\nShift + W   Hold 0.8 s to sprint\nSpace       Jump\nCtrl            Crouch\nLeft click   Punch / chain\n\nB      Build    ·    E      Use    ·    F9      Save\nTab   Kits     ·    1–9   Pieces\nArrows / PgUp / PgDn   Adjust\nCtrl / Alt    10 mm / 1 mm\nL   Align     Ctrl+Z / Y   Undo / redo\n\nF1              Field guide\nF2              Diagnostics\nF3              Live tuning\nF4              Free flight / return\nF5              Return to trailhead\nF6              Rendering & atmosphere\nF8 / I          Spatial inspection\nEsc            Pause / resume\n\nFlight         WASD · E up · Q down\n                  Shift for fast flight\nB in flight   Space / Ctrl for height\n\nWorkshop cellar\nGo inside, turn left and follow the\nsteps beside the west wall.";
        stack.AddChild(scroll);
        scroll.SizeFlagsVertical=SizeFlags.ExpandFill;
        scroll.HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled;
        content.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        scroll.AddChild(content);
        Section("CAMERA");
        Slider("Distance",nameof(Tune.Distance),1.5f,5);
        Slider("Pivot height",nameof(Tune.Pivot),1,2);
        Slider("Shoulder",nameof(Tune.Shoulder),-.6f,.6f);
        Slider("Field of view",nameof(Tune.Fov),42,80,1);
        Slider("Default pitch",nameof(Tune.Pitch),-10,30,.5f);
        Slider("Look X",nameof(Tune.X),.02f,.45f,.005f);
        Slider("Look Y",nameof(Tune.Y),.02f,.45f,.005f);
        Slider("Follow",nameof(Tune.Follow),8,60,1);
        Slider("Vertical follow",nameof(Tune.Lift),4,45,1);
        Slider("Arm recovery",nameof(Tune.Recover),2,18,.5f);
        Toggle("Invert vertical",nameof(Tune.Invert));
        Toggle("Recenter after 2 s",nameof(Tune.Recenter));
        Toggle("Speed framing",nameof(Tune.Dynamic));
        Toggle("Interpolate character and camera",nameof(Tune.Interpolate));
        Toggle("Predict lateral obstructions",nameof(Tune.Anticipate));
        Section("MOVEMENT SPEED   /   m/s");
        normalSpeed=Slider("Normal · WASD",nameof(Tune.Normal),1,6,.1f);
        slowSpeed=Slider("Slow walk · Alt",nameof(Tune.Walk),.5f,3,.1f);
        Slider("Run · Shift",nameof(Tune.Run),2,9,.1f);
        Slider("Sprint · Shift+W",nameof(Tune.Sprint),3,12,.1f);
        Section("ANIMATION   /   PLAYBACK MULTIPLIER");
        Slider("Normal · WASD",nameof(Tune.NormalRate),.75f,1.4f);
        Slider("Slow walk · Alt",nameof(Tune.WalkRate),.75f,1.4f,.005f);
        Slider("Run",nameof(Tune.RunRate),.75f,1.4f);
        Slider("Sprint",nameof(Tune.SprintRate),.75f,1.4f);
        Slider("Crouch",nameof(Tune.SneakRate),.75f,1.4f);
        Section("MOVEMENT RESPONSE");
        Slider("Acceleration",nameof(Tune.Accel),5,60,1);
        Slider("Braking",nameof(Tune.Brake),5,70,1);
        Slider("Turning",nameof(Tune.Turn),3,36,1);
        Slider("Jump",nameof(Tune.Jump),2,10,.1f);
        Slider("Gravity",nameof(Tune.Gravity),6,32,.5f);
        Slider("Step height",nameof(Tune.Step),.05f,.36f);
        Slider("Slope limit",nameof(Tune.Slope),34,58,1);
        Slider("Floor snap",nameof(Tune.Snap),.1f,.5f);
        stack.AddChild(buttons);
        void Add(string text,Action action)
        {
            var b=new Button{Text=text,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            b.Pressed+=action;buttons.AddChild(b);
        }
        Add("Save",Save);Add("Load",()=>{Load();Refresh();home();});
        Add("Defaults",()=>{
            var fresh=new Tune();
            foreach(var f in typeof(Tune).GetFields())f.SetValue(tune,f.GetValue(fresh));
            Refresh();home();status.Text="Defaults restored · Save to keep";
        });
        status.Modulate=Mint;stack.AddChild(status);
        var close=new Button{Text="Back to trail     Esc"};close.Pressed+=()=>Open("");stack.AddChild(close);
        Refresh();
    }
    void Section(string name)
    {
        content.AddChild(new Label{Text=name,Modulate=Mint,CustomMinimumSize=new(0,34)});
    }
    HSlider Slider(string label,string key,float min,float max,float step=.01f)
    {
        var field=typeof(Tune).GetField(key)!;
        var line=new HBoxContainer{CustomMinimumSize=new(0,34)};
        content.AddChild(line);
        line.AddChild(new Label{Text=label,CustomMinimumSize=new(131,0)});
        var bar=new HSlider{MinValue=min,MaxValue=max,Step=step,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter};
        line.AddChild(bar);
        var text=new Label{CustomMinimumSize=new(62,0),HorizontalAlignment=HorizontalAlignment.Right};
        line.AddChild(text);
        void Set(double v)
        {
            text.Text=v.ToString("0.###",CultureInfo.InvariantCulture);
            field.SetValue(tune,(float)v);
        }
        bar.ValueChanged+=v=>{Set(v);if(key==nameof(Tune.Pitch))home();};
        sync.Add(()=>{bar.SetValueNoSignal((float)field.GetValue(tune)!);Set(bar.Value);});
        return bar;
    }
    void Toggle(string label,string key)
    {
        var f=typeof(Tune).GetField(key)!;
        var option=new CheckButton{Text=label};content.AddChild(option);
        option.Toggled+=v=>f.SetValue(tune,v);
        sync.Add(()=>option.SetPressedNoSignal((bool)f.GetValue(tune)!));
    }
    void Refresh(){foreach(var action in sync)action();}
    void Save()
    {
        using var config=new ConfigFile();
        foreach(var f in typeof(Tune).GetFields())
            config.SetValue("trail",f.Name,f.FieldType==typeof(bool)?Variant.From((bool)f.GetValue(tune)!):Variant.From((float)f.GetValue(tune)!));
        status.Text=config.Save(file)==Error.Ok?"Saved to this device":"Could not save settings";
    }
    void Load()
    {
        using var config=new ConfigFile();
        if(config.Load(file)!=Error.Ok){status.Text="No saved settings yet";return;}
        foreach(var f in typeof(Tune).GetFields())
        {
            if(!config.HasSectionKey("trail",f.Name))continue;
            var value=config.GetValue("trail",f.Name);
            if(f.FieldType==typeof(bool))f.SetValue(tune,value.AsBool());
            else if(float.IsFinite(value.AsSingle()))f.SetValue(tune,value.AsSingle());
        }
        status.Text="Loaded local settings";
    }
    public void TestSpeeds(float normal,float walk)
    {
        normalSpeed.Value=normal;
        slowSpeed.Value=walk;
    }
    public void TestSettings()
    {
        tune.Run=6.3f;tune.Invert=true;tune.NormalRate=1.19f;Save();
        tune.Run=4;tune.Invert=false;tune.NormalRate=1;Load();Refresh();
        if(!Mathf.IsEqualApprox(tune.Run,6.3f)||!tune.Invert||!Mathf.IsEqualApprox(tune.NormalRate,1.19f))
            throw new InvalidDataException("settings");
        tune.Run=5.5f;tune.Invert=false;tune.NormalRate=1.12f;Refresh();
    }
    public void Open(string page)
    {
        panel.Visible=page!=""&&(!Showing||title.Text!=page);
        title.Text=page;
        bool editing=page=="Live tuning";
        guide.Visible=!editing;movement.Visible=scroll.Visible=buttons.Visible=status.Visible=editing;
        if(editing)Refresh();
        Input.MouseMode=Showing?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
    }
    public void Update(Motor m,Orbit o)
    {
        if(Editing)movement.Text=o.Free?"Free flight · F4 to return after closing":$"{m.Gait}    ·    {m.Pace:F2} m/s";
        if(!Diagnostics)return;
        var foot=o.Camera.UnprojectPosition(m.Presented);
        float height=(foot.Y-o.Camera.UnprojectPosition(m.Presented+Vector3.Up*1.8f).Y)
            /o.Camera.GetViewport().GetVisibleRect().Size.Y;
        stats.Text=$"{Engine.GetFramesPerSecond()} FPS  ·  {Performance.GetMonitor(Performance.Monitor.TimeProcess)*1000:F2} ms  ·  physics {Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess)*1000:F2} ms\n"+
            $"XYZ   {m.Position.X:F1}   {m.Position.Y:F1}   {m.Position.Z:F1}  ·  {m.Pace:F1} m/s\n"+
            $"{m.Scout.State} ×{m.Scout.Playback:F2}  ·  {(m.Body.IsOnFloor()?"Ground":"Air")}  ·  {(o.Free?"Free flight":o.Blocked?"Blocked":"Clear")}\n"+
            $"Root Δ RMS {Math.Sqrt(sumMotion/Math.Max(1,rendered)):F3} px/frame   ·   {(tune.Interpolate?"Interpolated":"Physics")}\n"+
            $"Arm {o.Length:F2} m   ·   {o.Camera.Fov:F0}°   ·   projected {height:P0}";
        sumMotion=0;rendered=0;
    }
    public void Sample(Motor m,Orbit o)
    {
        if(!Diagnostics||o.Free){lastRoot=null;return;}
        var root=o.Camera.UnprojectPosition(m.Presented);
        if(lastRoot is Vector2 previous){sumMotion+=previous.DistanceSquaredTo(root);rendered++;}
        lastRoot=root;
    }
}
