using Godot;
using Windward;
using static System.Diagnostics.Stopwatch;
using static Godot.Mathf;

public partial class Island
{
    int reviewFrame,section;
    Transform3D locked;
    readonly string[] comparisons=["original","vibrant","natural","depth","indirect","filmic","agx","linear","sdfgi"];
    void Snapshot(string name)
    {
        using var image=GetViewport().GetTexture().GetImage();
        if(image.SavePng($"{output}/{name}.png")!=Error.Ok)throw new IOException(name);
    }
    // Hold one camera, one pose and one simulation tick for every exposure.
    void ReviewLooks()
    {
        if(reviewFrame==0)
        {
            if(section==0){locked=orbit.Camera.GlobalTransform;timings=new double[180];}
            if(section==comparisons.Length){desk.Select(3);desk.Show(true);}
            else desk.Trial(section);
        }
        if(orbit.Camera.GlobalTransform!=locked)throw new InvalidDataException("camera moved");
        long stamp=GetTimestamp();
        if(section==comparisons.Length)
        {
            desk.Measure();
            if(reviewFrame++==1100){Snapshot("desk");GD.Print("LOOKS PASS");GetTree().Quit();}
            return;
        }
        if(reviewFrame>=120)timings[reviewFrame-120]=(stamp-lastStamp)*1000d/Frequency;
        lastStamp=stamp;
        if(++reviewFrame<300)return;
        Array.Sort(timings);
        GD.Print($"LOOK {comparisons[section]} median={timings[89]:F3} p95={timings[170]:F3} p99={timings[178]:F3}");
        Snapshot(comparisons[section++]);reviewFrame=0;
    }

    readonly string[] gaits=["idle","walk","normal","run","sprint","crouch","jump","walk1x","normal1x"];
    int frameInTest;
    Vector3 lastFoot;
    Vector2 lastScreen;
    double square,slip;
    float slowest,reach,minFoot;
    int plants,arms;
    readonly (Vector3 Position,Vector3 Foot,Transform3D Camera)[] control=new (Vector3,Vector3,Transform3D)[180];
    int warmTicks;
    readonly bool captureActions=OS.GetEnvironment("PW_CLIP")=="1";
    Drive PolishDrive()
    {
        if(captureActions&&warmTicks==0)System.IO.Directory.CreateDirectory(output+"/clip");
        if(warmTicks++<90)return default;
        if(mode=="motion"&&tick>0&&tick%180==0)PrintMotion();
        // 90 Hz physics in all runs. Two seconds per passage.
        section=tick/180;
        frameInTest=tick++%180;
        bool motion=mode=="motion";
        int gait=section/2;
        if(frameInTest==0)
        {
            if(section>=(motion?6:gaits.Length*2))
            {
                GD.Print(mode," PASS");GetTree().Quit();return default;
            }
            tune.Interpolate=!motion||section%2==1;
            tune.Anticipate=section<4||!motion;
            tune.Dynamic=!motion;
            if(gait==7)tune.WalkRate=1;
            if(gait==8)tune.NormalRate=1;
            motor.Place(motion&&section>=2?new(-4,.02f,10):Motor.Spawn);
            if(!motion)tune.Distance=3.45f;
            Home();
            if(!motion){orbit.Yaw=1.22f;orbit.Pitch=7;}
            timings=new double[8000];samples=0;square=slip=0;slowest=10;minFoot=10;
            maxStep=reach=0;plants=arms=0;lastStamp=0;
        }
        if(motion)return new(section<2?Vector2.Up:new Vector2(1,-1).Normalized());
        if(section%2==1&&frameInTest is 66 or 84)motor.Scout.Punch();
        // Keep the world direction constant while the view shows the side of the fist.
        var axis=gait==0?Vector2.Zero:Vector2.Up.Rotated(orbit.Yaw);
        return new(axis,Walk:gait is 1 or 7,Run:gait==3,Sprint:gait==4,Jump:gait==6&&frameInTest==54,Crouch:gait==5);
    }
    void ReviewMotion()
    {
        if(tick==0)return;
        bool motion=mode=="motion";
        if(section>=(motion?6:gaits.Length*2))return;
        var scout=motor.Scout;
        var screen=orbit.Camera.UnprojectPosition(motor.Presented);
        var foot=scout.Foot;
        long now=GetTimestamp();
        if(!motion)
        {
            if(section%2==0)control[frameInTest]=(motor.Position,foot,orbit.Camera.GlobalTransform);
            else
            {
                var reference=control[frameInTest];
                if(motor.Position.DistanceTo(reference.Position)>.0001f||foot.DistanceTo(reference.Foot)>.0001f||
                    !reference.Camera.IsEqualApprox(orbit.Camera.GlobalTransform))
                    throw new InvalidDataException($"movement changed {section} frame={frameInTest} root={motor.Position.DistanceTo(reference.Position)} foot={foot.DistanceTo(reference.Foot)}");
                if(scout.Striking){arms|=scout.StrikeSide>0?1:2;reach=Max(reach,scout.Reach);}
                if(frameInTest==85||frameInTest==117)Snapshot($"{gaits[section/2]}-{frameInTest}");
                if(captureActions&&section<14&&frameInTest%3==0)
                {
                    using var frame=GetViewport().GetTexture().GetImage();
                    int number=section/2*60+frameInTest/3;
                    if(frame.SaveJpg($"{output}/clip/{number:D4}.jpg",.95f)!=Error.Ok)throw new IOException("clip");
                }
            }
        }
        if(frameInTest>=55&&lastStamp>0&&samples<timings.Length)
        {
            slowest=Min(slowest,motor.Pace);
            timings[samples++]=(now-lastStamp)*1000d/Frequency;
            float change=screen.DistanceTo(lastScreen);
            square+=change*change;maxStep=Max(maxStep,change);
            minFoot=Min(minFoot,foot.Y);
            if(foot.Y<.13f&&lastFoot.Y<.13f)
            {
                slip+=Abs(foot.Z-lastFoot.Z);plants++;
            }
        }
        lastScreen=screen;lastFoot=foot;lastStamp=now;
        if(motion)return;
        if(frameInTest!=179)return;
        if(section%2==1&&(arms!=3||reach<.44f||scout.Striking))throw new InvalidDataException("chain");
        GD.Print($"ACTION {gaits[section/2]} layer={section%2} rate={scout.Playback:F3} arms={arms} reach={reach:F3} minFoot={minFoot:F3} contacts={plants} meanFootDzMm={1000*slip/Max(1,plants):F2}");
    }
    void PrintMotion()
    {
        if(samples==0||slowest<3.48f)throw new InvalidDataException($"route {section} speed {slowest}");
        Array.Sort(timings,0,samples);
        GD.Print($"MOTION {section} cap={Engine.MaxFps} n={samples} median={timings[samples/2]:F3} p95={timings[(int)(samples*.95)]:F3} rmsPx={Math.Sqrt(square/samples):F4} maxPx={maxStep:F4} speed={slowest:F3}");
    }
}
