using Godot;
using Windward;
using static Godot.Mathf;
using static System.Diagnostics.Stopwatch;

// Opt-in rendered exercise. Movement uses the ordinary motor. Relocations separate fixtures.
public partial class Island
{
    readonly string mode=OS.GetEnvironment("PW_TEST"),output=OS.GetEnvironment("PW_DIR");
    int tick,videoFrame;
    long lastStamp,bytesBefore;
    TimeSpan gcBefore;
    int gen0,gen1,gen2;
    double[] timings=[];
    int samples;
    float minArm=10,maxStep,previousArm,highest;
    bool entered,cellar,climbed,left,obstructed,recovered,flightReturned,low,jumped;
    Vector3 flightStart;
    double physics;
    int lastShot=-1;
    static int Tick(float time)=>RoundToInt(time*90);

    float speedStart;
    Drive Checks(Drive live)
    {
        tick++;
        void KeyPress(Key key)
        {
            using var ev=new InputEventKey{PhysicalKeycode=key,Pressed=true};
            _Input(ev);
        }
        void Check(bool condition,string label)
        {
            if(condition)return;
            GD.PrintErr("Failed ",label," at ",motor.Position);GetTree().Quit(1);
        }
        if(tick==10)
        {
            KeyPress(Key.F1);Check(guide.Showing,"guide");KeyPress(Key.Escape);
            KeyPress(Key.F2);Check(guide.Diagnostics,"diagnostics");KeyPress(Key.F2);
            KeyPress(Key.F3);Check(guide.Editing,"tune");guide.TestSettings();KeyPress(Key.F3);
            KeyPress(Key.F6);Check(desk.Open,"render");desk.Check();KeyPress(Key.F6);
            using var click=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
            _Input(click);Check(motor.Scout.Striking,"punch");
            KeyPress(Key.F4);Check(orbit.Free,"flight");KeyPress(Key.F4);
            using var wheel=new InputEventMouseButton{ButtonIndex=MouseButton.WheelUp,Pressed=true};
            _Input(wheel);Check(tune.Distance<3,"zoom");
            orbit.Look(new(5000,5000),tune);
            Check(orbit.Pitch==72&&motor.Facing==0,"orbit");
            KeyPress(Key.Home);Check(tune.Distance==3.05f&&orbit.Pitch==7.5f,"home");
            motor.Place(new(10,.03f,-4));Home();
        }
        if(tick>=10&&tick<180)return new(Vector2.Up);
        if(tick==180)
        {
            Check(motor.Position.Z< -9,"pump house");motor.Place(new(1,.02f,13));Home();
        }
        if(tick>=180&&tick<267)return new(Vector2.Up);
        if(tick==267)
        {
            Check(motor.Position.Y>.29f&&motor.Position.Z<10.5f,"small steps");
            tune.Recenter=true;
            motor.Place(new(13,.02f,5));Home();
        }
        if(tick>=267&&tick<565)return new(Vector2.Right);
        if(tick==565)
        {
            Check(motor.Position.Y>2&&Abs(motor.Position.Z-5)<.3f&&Abs(orbit.Yaw)>1,"east slope and recenter");motor.Place(new(0,-7,0));
        }
        if(tick==570)
        {
            tune.Recenter=false;
            Check(motor.Position.DistanceTo(Motor.Spawn)<.1f,"fall recovery");
            KeyPress(Key.F5);Check(motor.Position==Motor.Spawn,"reset");
            KeyPress(Key.F3);
            SetKey(Key.W,true);
        }
        // Exercise the actual slider signals and physical key bindings. Leave W
        // held while changing the speeds, then measure one second after settling.
        static void SetKey(Key key,bool pressed)
        {
            using var ev=new InputEventKey{PhysicalKeycode=key,Keycode=key,Pressed=pressed};
            Input.ParseInputEvent(ev);
            Input.FlushBufferedEvents();
        }
        if(tick>=570&&tick<1170)
        {
            int trial=(tick-570)/120,frame=(tick-570)%120;
            if(frame==0)
            {
                if(trial==2)SetKey(Key.Alt,true);
                if(trial==4)SetKey(Key.Alt,false);
                guide.TestSpeeds(trial==4?2:3.5f,trial%2==0?.5f:3);
            }
            if(frame==29)speedStart=motor.Position.Z;
            if(frame==119)
            {
                float distance=speedStart-motor.Position.Z;
                float expected=trial switch {0 or 1=>3.5f,2=>.5f,3=>3,_=>2};
                GD.Print($"F3 trial {trial} {motor.Gait} normal={tune.Normal:F1} walk={tune.Walk:F1} distance={distance:F3} m in 1 s");
                Check(Abs(distance-expected)<.01f,"live speed");
            }
            return live;
        }
        if(tick==1170)
        {
            SetKey(Key.W,false);
            KeyPress(Key.F3);
            GD.Print("Controls, settings, pump house, steps, east slope and recovery checked");
            GetTree().Quit();
        }
        return default;
    }

    Drive Exercise()
    {
        tick++;
        if(tick==1)
        {
            GD.Print($"PW {mode} {DisplayServer.WindowGetSize()} {RenderingServer.GetVideoAdapterName()}");
            timings=new double[60000];
        }
        float t=tick/90f;
        Vector2 forward=Vector2.Up;
        Drive To(float x,float z,bool walk=false)
        {
            Vector2 offset=new(x-motor.Position.X,z-motor.Position.Z);
            return new(offset.Length()<.14f?Vector2.Zero:offset.Normalized().Rotated(orbit.Yaw),walk);
        }
        void Set(Vector3 p,float yaw=0)
        {
            motor.Place(p,yaw);Home();previousArm=0;
        }

        if(t<2)return default;
        if(t<3.45f)return new(forward,Walk:true);
        if(t<5.1f)return new(forward,Run:true);
        if(t<7.35f)return To(-9,-4.83f);
        entered|=motor.Position.Z< -4;
        if(t<8.8f)return To(-12,-4.83f);
        if(t<11.7f)
        {
            orbit.Pitch=16;
            return To(-12,-12.36f);
        }
        cellar|=motor.Position.Y< -2.8f&&motor.Position.Z< -11;
        if(t<13.3f)
        {
            orbit.Yaw=Pi*SmoothStep(11.7f,13.3f,t);
            orbit.Pitch=16*(1-SmoothStep(11.7f,13.3f,t));
            return default;
        }
        if(t<16.25f)return To(-12,-4.86f);
        climbed|=motor.Position.Y>-.1f&&motor.Position.Z> -5.5f;
        if(t<17.65f)return To(-9,-4.86f);
        if(t<19.6f)return To(-9,1);
        left|=motor.Position.Z>0;
        if(tick==Tick(19.6f))Set(new(3,.02f,5),-Pi/2);
        if(t<21.5f)return new(forward,Sprint:true);
        if(tick==Tick(21.5f))Set(new(4,.02f,5));
        if(t<23)
        {
            if(motor.Body.Velocity.Y>0.1f&&motor.Scout.State!="Jump")throw new InvalidDataException("takeoff interrupted");
            highest=Max(highest,motor.Position.Y);
            jumped|=motor.Position.Z<1.5f&&highest>.8f;
            return new(forward,Jump:tick==Tick(21.92f));
        }
        if(tick==Tick(23))Set(new(-8.25f,.02f,-8));
        if(t<24.8f)
        {
            orbit.Yaw=Pi/2*SmoothStep(23.5f,24.8f,t);
            return default;
        }
        if(tick==Tick(24.8f))Set(new(-6,.02f,-4.62f));
        if(t<25.8f){obstructed|=orbit.Blocked;return default;}
        if(t<27.3f)return new(forward);
        recovered|=!orbit.Blocked&&orbit.Length>2.85f;
        if(tick==Tick(27.3f))Set(new(-5.5f,-2.98f,-8));
        if(t>=28.32f&&t<28.42f)low|=motor.Low;
        if(t<29)return new(forward,Crouch:t<28.24f);

        if(tick==Tick(29)){Respawn();flightStart=motor.Position;Flight();}
        if(t<30)
        {
            orbit.Camera.GlobalPosition=new(20,26,38);
            orbit.Pitch=33;orbit.Yaw=.44f;return default;
        }
        if(tick==Tick(30)){Flight();guide.Open("Live tuning");}
        if(t<31)flightReturned=!orbit.Free&&motor.Position.DistanceTo(flightStart)<.15f;
        if(tick==Tick(31))guide.Open("");
        if(tick==Tick(31.1f))Set(new(9,.02f,17),-.36f);
        if(t<31.1f)return default;
        if(t<33)return new(forward,Walk:true);
        if(tick==Tick(33))Set(new(3,.02f,11));
        if(t<34.5f)
        {
            orbit.Yaw=Pi*.5f;orbit.Pitch=10;return new(Vector2.Right,Run:true);
        }
        if(tick==Tick(34.5f))Set(new(-9,.01f,11));
        orbit.Yaw=Pi*.5f;
        return new(Vector2.Zero,Crouch:true);
    }

    void Record()
    {
        if(mode=="shots")
        {
            void Photo(float time,string name)
            {
                if(tick<Tick(time)||tick>Tick(time)+2||lastShot>=Tick(time))return;
                lastShot=Tick(time);
                if(name=="standing")
                {
                    var screen=GetViewport().GetVisibleRect().Size;
                    GD.Print($"footprint top {orbit.Camera.UnprojectPosition(motor.Position+Vector3.Up*1.81f)/screen} foot {orbit.Camera.UnprojectPosition(motor.Position)/screen}");
                }
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(output+"/"+name+".png")!=Error.Ok)throw new IOException(name);
            }
            Photo(1.55f,"standing");Photo(5.32f,"approach");Photo(6.88f,"doorway");Photo(7.23f,"inside");
            Photo(10.05f,"stairs");Photo(11.6f,"cellar");Photo(15.1f,"ascent");Photo(19.44f,"exit");
            Photo(20.48f,"sprint");Photo(22.25f,"jump");Photo(24.5f,"interior");Photo(25.57f,"wall");
            Photo(28.39f,"crouch");Photo(29.6f,"overview");Photo(30.77f,"tuning");
            Photo(32.58f,"walking");Photo(33.8f,"side");Photo(34.93f,"low");
        }
        if(mode=="video"&&++videoFrame%2==0)
        {
            using var image=GetViewport().GetTexture().GetImage();
            if(image.SaveJpg($"{output}/clip/{videoFrame/2:D4}.jpg",.93f)!=Error.Ok)throw new IOException("video");
        }
        if(tick>90&&tick<Tick(34.5f))
        {
            long now=GetTimestamp();
            if(lastStamp==0)
            {
                bytesBefore=GC.GetTotalAllocatedBytes();
                gcBefore=GC.GetTotalPauseDuration();gen0=GC.CollectionCount(0);gen1=GC.CollectionCount(1);gen2=GC.CollectionCount(2);
            }
            else if(samples<timings.Length)
            {
                timings[samples++]=(now-lastStamp)*1000d/Frequency;
                physics+=Performance.GetMonitor(Performance.Monitor.TimePhysicsProcess)*1000;
            }
            lastStamp=now;
            if(!orbit.Free)
            {
                minArm=Min(minArm,orbit.Length);
                if(previousArm>0)maxStep=Max(maxStep,Abs(previousArm-orbit.Length));
                previousArm=orbit.Length;
            }
        }
        if(tick<Tick(35))return;
        long allocated=GC.GetTotalAllocatedBytes()-bytesBefore;
        var pause=GC.GetTotalPauseDuration()-gcBefore;
        Array.Sort(timings,0,samples);
        double Q(double q)=>timings[(int)System.Math.Ceiling(samples*q)-1];
        GD.Print($"FRAMES {samples} median={Q(.5):F3} p95={Q(.95):F3} p99={Q(.99):F3} max={Q(1):F3} physics={physics/samples:F3} alloc={allocated} gc={GC.CollectionCount(0)-gen0}/{GC.CollectionCount(1)-gen1}/{GC.CollectionCount(2)-gen2} pause={pause.TotalMilliseconds:F3}");
        GD.Print($"CHECK entered={entered} cellar={cellar} climbed={climbed} left={left} blocked={obstructed} recovered={recovered} flight={flightReturned} jump={jumped} crouched={low} min={minArm:F2} maxChange={maxStep:F2}");
        GetTree().Quit(entered&&cellar&&climbed&&left&&obstructed&&recovered&&flightReturned&&jumped&&low?0:1);
    }
}
