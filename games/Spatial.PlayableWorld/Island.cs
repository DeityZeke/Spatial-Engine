using Godot;
using Windward;

public partial class Island : Node3D
{
    Motor motor=null!;
    readonly Orbit orbit=new();
    readonly Tune tune=new();
    FieldGuide guide=null!;
    float runTime;
    double lastStats;
    bool jumping;

    static readonly StringName West="trail_left",East="trail_right",North="trail_forward",South="trail_back",
        Fast="trail_run",Slow="trail_walk",Low="trail_crouch",Up="flight_up",Down="flight_down";

    public override void _Ready()
    {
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
        Bind("trail_home",Key.Home);
        Bind("flight_up",Key.E);
        Bind("flight_down",Key.Q);
        foreach(var (name,button) in new[]{("trail_in",MouseButton.WheelUp),("trail_out",MouseButton.WheelDown)})
        {
            InputMap.AddAction(name);
            InputMap.ActionAddEvent(name,new InputEventMouseButton{ButtonIndex=button});
        }

        _=new Landscape(this);
        motor=new Motor(this);
        AddChild(orbit.Camera);
        guide=new FieldGuide(this,tune,Home,mode==""?"":output);
        Home();
        if(mode=="")Input.MouseMode=Input.MouseModeEnum.Captured;
    }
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
        jumping=false;
    }

    public override void _Input(InputEvent e)
    {
        if(mode!=""&&mode!="checks")return;
        if(e is InputEventMouseMotion mouse)
        {
            if(!guide.Showing&&mode=="")orbit.Look(mouse.ScreenRelative,tune);
            return;
        }
        if(e.IsActionPressed("trail_pause"))guide.Open(guide.Showing?"":"Paused");
        else if(e.IsActionPressed("trail_help"))guide.Open("Field guide");
        else if(e.IsActionPressed("trail_stats"))guide.Diagnostics=!guide.Diagnostics;
        else if(e.IsActionPressed("trail_tune"))guide.Open("Live tuning");
        else if(e.IsActionPressed("trail_reset"))Respawn();
        else if(e.IsActionPressed("trail_home")){tune.Distance=3.05f;Home();}
        else if(guide.Showing)return;
        else if(e.IsActionPressed("trail_flight"))Flight();
        else if(e.IsActionPressed("trail_jump")&&!orbit.Free)jumping=true;
        else if(e.IsActionPressed("trail_in"))tune.Distance=Mathf.Max(1.5f,tune.Distance-.2f);
        else if(e.IsActionPressed("trail_out"))tune.Distance=Mathf.Min(5,tune.Distance+.2f);
    }
    Vector2 Axis()=>Input.GetVector(West,East,North,South);
    public override void _PhysicsProcess(double delta)
    {
        motor.Scout.Paused=guide.Showing&&!guide.Editing;
        if(guide.Showing&&!guide.Editing){jumping=false;return;}
        bool fast=Input.IsActionPressed(Fast);
        var axis=Axis();
        runTime=fast&&axis.Y<-.4f?runTime+(float)delta:0;
        Drive drive=new(axis,Input.IsActionPressed(Slow),fast,runTime>.8f,jumping,Input.IsActionPressed(Low));
        if(mode=="checks")drive=Checks();
        else if(mode!="")drive=Exercise();
        jumping=false;
        if(orbit.Free&&motor.Body.IsOnFloor())
            motor.Scout.Animate(0,0,true,motor.Low,(float)delta);
        else motor.Step(orbit.Free?default:drive,orbit.MovementYaw(drive.Axis),tune,(float)delta);
        if(motor.Position.Y< -5||(motor.Position.Y< -1.15f&&motor.Position.Length()>32))Respawn();
    }
    public override void _Process(double delta)
    {
        if(guide.Showing&&!guide.Editing)return;
        var axis=Axis();
        var flight=new Vector3(axis.X,Input.GetAxis(Down,Up),axis.Y).LimitLength()*(Input.IsActionPressed(Fast)?23:7);
        orbit.Update(motor,tune,(float)delta,flight);
        lastStats+=delta;
        if(lastStats>.15){lastStats=0;guide.Update(motor,orbit);}
        if(mode!=""&&mode!="checks")Record();
    }
}
