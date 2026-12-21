using Godot;
using Windward;

public partial class Island : Node3D
{
    Motor motor=null!;
    readonly Orbit orbit=new();
    readonly Tune tune=new();
    Survey? survey;
    Label? heatClock;
    int shownSpeed=-1;
    void AirClock(RoomChannel heat)
    {
        int value=survey?.Active==true&&!survey.Hidden||guide.Showing||desk.Open?1:heat.Run.State.Paused?0:heat.Run.State.Speed;
        if(value==shownSpeed)return;
        shownSpeed=value;
        if(value==1&&heatClock==null)return;
        if(heatClock==null)
        {
            var layer=new CanvasLayer{Layer=5};AddChild(layer);
            heatClock=new(){Position=new(28,335),MouseFilter=Control.MouseFilterEnum.Ignore};
            heatClock.AddThemeColorOverride("font_color",new("ffda89"));
            heatClock.AddThemeFontSizeOverride("font_size",19);
            heatClock.AddThemeConstantOverride("outline_size",6);
            layer.AddChild(heatClock);
        }
        heatClock.Visible=value!=1;
        heatClock.Text=value==0?"ENVIRONMENT   PAUSED":$"ENVIRONMENT   {value}×";
    }
    FieldGuide guide=null!;
    LightDesk desk=null!;
    Landscape island=null!;
    Workbench? bench;
    bool BuildTest=>mode.StartsWith("build",StringComparison.Ordinal);
    float runTime;
    double lastStats;
    bool jumping;

    static readonly StringName West="trail_left",East="trail_right",North="trail_forward",South="trail_back",
        Fast="trail_run",Slow="trail_walk",Low="trail_crouch",Up="flight_up",Down="flight_down";

    public override void _Ready()
    {
        // Scripted replays drive the same input handler explicitly. Ignore
        // unrelated desktop clicks and wheel events while a route is running.
        if(mode!="")SetProcessInput(false);
        if(BuildTest&&(string.IsNullOrWhiteSpace(output)||!Path.IsPathFullyQualified(output)||
            Path.GetFullPath(output).StartsWith(ProjectSettings.GlobalizePath("user://").TrimEnd('/','\\'),StringComparison.OrdinalIgnoreCase)))
        {
            GD.PrintErr("Use a separate absolute PW_DIR outside user data");GetTree().Quit(1);return;
        }
        static void Bind(string name,Key key)
        {
            if(InputMap.HasAction(name))return;
            InputMap.AddAction(name);
            InputMap.ActionAddEvent(name,new InputEventKey{PhysicalKeycode=key});
        }
        Bind("trail_left",Key.A);
        Bind("trail_right",Key.D);
        Bind("trail_forward",Key.W);
        Bind("trail_back",Key.S);
        Bind("trail_run",Key.Shift);
        Bind("trail_walk",Key.Alt);
        Bind("trail_crouch",Key.Ctrl);
        Bind("trail_jump",Key.Space);
        Bind("trail_pause",Key.Escape);
        Bind("trail_help",Key.F1);
        Bind("trail_stats",Key.F2);
        Bind("trail_tune",Key.F3);
        Bind("trail_flight",Key.F4);
        Bind("trail_reset",Key.F5);
        Bind("trail_render",Key.F6);
        Bind("trail_home",Key.Home);
        Bind("flight_up",Key.E);
        Bind("flight_down",Key.Q);
        foreach(var (name,button) in new[]{("trail_in",MouseButton.WheelUp),("trail_out",MouseButton.WheelDown)})
        {
            InputMap.AddAction(name);
            InputMap.ActionAddEvent(name,new InputEventMouseButton{ButtonIndex=button});
        }

        // Historical routes have fixed waypoint deadlines at the PW.0A.1 speeds.
        if(mode!=""&&!mode.StartsWith("build",StringComparison.Ordinal))
        {
            tune.Walk=1.4f;tune.Normal=3.5f;tune.NormalRate=1.12f;
        }
        island=new Landscape(this);
        motor=new Motor(this);
        AddChild(orbit.Camera);
        guide=new FieldGuide(this,tune,Home,mode==""?"":output);
        desk=new LightDesk(this,island,motor.Scout,mode==""?"":output);
        Home();
        if(mode!=""&&!BuildTest)
        {
            var scene=Settlement.New(island,false);
            new Yard(this).Refresh(new([],scene.Pieces.Values.Select(m=>m.Data).ToArray()));
        }
        if(mode==""||BuildTest)
        {
            string path=mode==""?ProjectSettings.GlobalizePath("user://windward-ed01.bin"):
                Path.Combine(output,"exercise.bin");
            bool inspect=mode==""||mode.StartsWith("buildSurvey",StringComparison.Ordinal);
            bool heat=inspect&&mode is not ("buildSurveyBaseline" or "buildSurveyWind");
            bool wind=inspect&&mode is not ("buildSurveyBaseline" or "buildSurveyIsolated");
            bench=new Workbench(this,motor,orbit.Camera,island,path,inspect||mode=="buildVillage",inspect,heat,wind);
            if(inspect)survey=new(this,orbit.Camera,bench,motor);
            if(mode=="buildChecks")
            {
                try{BuildChecks();GetTree().Quit();}
                catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
            }
        }
        if(mode=="")Input.MouseMode=Input.MouseModeEnum.Captured;
    }
    public override void _ExitTree()=>bench?.Save();
    void Home()=>orbit.Reset(motor,tune);
    void Respawn(){motor.Place(Motor.Spawn);Home();runTime=0;jumping=false;}
    void Flight()
    {
        if(orbit.Free)Home();
        else
        {
            orbit.Free=true;
            if(motor.Body.IsOnFloor())motor.Body.Velocity=Vector3.Zero;
        }
        if(bench!=null)bench.Flying=orbit.Free;
        jumping=false;
    }

    public override void _Input(InputEvent e)
    {
        if(mode!=""&&mode!="checks"&&!BuildTest)return;
        if(!desk.Open&&!guide.Showing&&survey!=null)
        {
            if(survey.Editing)
            {
                survey.InputEvent(e);
                if(!survey.Editing)GetViewport().SetInputAsHandled();
                return;
            }
            if(survey.Cursor&&survey.PointerInput(e,out bool handled))
            {
                if(handled)GetViewport().SetInputAsHandled();
                return;
            }
            if(survey.InputEvent(e)){GetViewport().SetInputAsHandled();return;}
        }
        if(e.IsActionPressed("trail_render"))
        {
            if(guide.Showing)guide.Open("");
            desk.Show(!desk.Open);bench?.Hide(desk.Open);jumping=false;return;
        }
        if(desk.Open)
        {
            if(e.IsActionPressed("trail_pause")){desk.Show(false);bench?.Hide(false);}
            else if(e is InputEventKey{Pressed:true,Echo:false} key)
            {
                if(key.PhysicalKeycode==Key.F7)desk.Compare();
                if(key.PhysicalKeycode==Key.Tab){desk.HidePanel();GetViewport().SetInputAsHandled();}
            }
            return;
        }
        if(e is InputEventMouseMotion mouse)
        {
            if(!guide.Showing&&mode=="")orbit.Look(mouse.ScreenRelative,tune);
            return;
        }
        bool builderInput=!orbit.Free||bench?.Active==true||e is InputEventKey{PhysicalKeycode:Key.B};
        if(!guide.Showing&&builderInput&&bench?.InputEvent(e)==true){GetViewport().SetInputAsHandled();return;}
        if(e.IsActionPressed("trail_pause"))guide.Open(guide.Showing?"":"Paused");
        else if(e.IsActionPressed("trail_help"))guide.Open("Field guide");
        else if(e.IsActionPressed("trail_stats"))guide.Diagnostics=!guide.Diagnostics;
        else if(e.IsActionPressed("trail_tune"))guide.Open("Live tuning");
        else if(e.IsActionPressed("trail_reset"))Respawn();
        else if(e.IsActionPressed("trail_home")){tune.Distance=3.05f;Home();}
        else if(guide.Showing)return;
        else if(e.IsActionPressed("trail_flight")){bench?.Close();Flight();}
        else if(e.IsActionPressed("trail_jump")&&!orbit.Free)jumping=true;
        else if(!orbit.Free&&e is InputEventMouseButton{ButtonIndex:MouseButton.Left,Pressed:true})motor.Scout.Punch();
        else if(e.IsActionPressed("trail_in"))tune.Distance=Mathf.Max(1.5f,tune.Distance-.2f);
        else if(e.IsActionPressed("trail_out"))tune.Distance=Mathf.Min(5,tune.Distance+.2f);
    }
    Vector2 Axis()=>Input.GetVector(West,East,North,South);
    public override void _PhysicsProcess(double delta)
    {
        if(mode=="looks"&&tick>=90)return;
        if(desk.Open||guide.Showing&&!guide.Editing||survey?.Editing==true||survey?.Cursor==true){jumping=false;return;}
        bool fast=Input.IsActionPressed(Fast);
        var axis=Axis();
        runTime=fast&&axis.Y<-.4f?runTime+(float)delta:0;
        Drive drive=new(axis,Input.IsActionPressed(Slow),fast,runTime>.8f,jumping,Input.IsActionPressed(Low));
        if(mode=="checks")drive=Checks(drive);
        else if(mode=="looks"){tick++;drive=default;}
        else if(mode=="motion"||mode=="actions")drive=PolishDrive();
        else if(BuildTest)drive=buildDrive;
        else if(mode!="")drive=Exercise();
        jumping=false;
        if(orbit.Free&&motor.Body.IsOnFloor())
            motor.Hold();
        else motor.Step(orbit.Free?default:drive,orbit.MovementYaw(drive.Axis),tune,(float)delta);
        if(motor.Position.Y< -5||(motor.Position.Y< -1.15f&&motor.Position.Length()>32))Respawn();
    }
    public override void _Process(double delta)
    {
        if(!guide.Showing&&!desk.Open)bench?.Advance(delta);
        if(bench?.Heat is {} heat)AirClock(heat);
        bool building=bench?.Active==true;
        if(survey?.Active==true)survey.Suspend(desk.Open||guide.Showing);
        if(survey?.Editing==true)return;
        bench?.Hide(desk.Open||guide.Showing||orbit.Free&&!building);
        if(mode=="looks"&&tick>=90){ReviewLooks();return;}
        if(desk.Open){desk.Measure();return;}
        if(guide.Showing&&!guide.Editing)return;
        var axis=Axis();
        float vertical=building?Input.GetAxis("trail_crouch","trail_jump"):Input.GetAxis(Down,Up);
        var flight=new Vector3(axis.X,vertical,axis.Y).LimitLength()*(Input.IsActionPressed(Fast)?23:7);
        if(BuildTest||survey?.Cursor==true)flight=Vector3.Zero;
        motor.Present(tune,(float)delta);
        island.Tide((float)delta);
        orbit.Update(motor,tune,(float)delta,flight,bench?.Active==true);
        if((!orbit.Free||building)&&!guide.Showing)bench?.Update((float)delta,motor.Scout.Impact,orbit.Free);
        if(!guide.Showing&&survey?.Active==true)survey.Update((float)delta);
        guide.Sample(motor,orbit);
        lastStats+=delta;
        if(lastStats>.15){lastStats=0;guide.Update(motor,orbit);}
        if(BuildTest&&mode!="buildChecks")BuildFrame();
        else if(mode=="motion"||mode=="actions")ReviewMotion();
        else if(mode!=""&&mode!="checks"&&mode!="looks"&&!BuildTest)Record();
    }
}
