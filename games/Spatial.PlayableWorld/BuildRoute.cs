using Godot;
using Windward;
using static Windward.Part;
using static Godot.Mathf;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    Drive buildDrive;
    IEnumerator<int>? scenario;
    int waitFrames,shotFrame;
    readonly bool film=OS.GetEnvironment("PW_CLIP")=="1";
    void BuildFrame()
    {
        try
        {
            if(scenario==null)
            {
                scenario=(mode switch{
                    "buildSurveyPaced" or "buildSurveyUnlimited"=>SurveyMetrics(),
                    "buildSurveyLong"=>SurveyLong(),"buildSurveyScale"=>ContributorCosts(),
                    "buildSurveyHeatShort" or "buildSurveyHeatEdit" or "buildSurveyWind" or "buildSurveyIsolated" or "buildSurveyBaseline" or "buildSurveyHeatTime" or "buildSurveyHeatLong"=>HeatMetrics(),
                    "buildSurveyHeatChecks"=>HeatChecks(),"buildSurveyHeatRestore"=>RestoreHeat(false),
                    "buildSurveyHeatDamaged"=>RestoreHeat(true),
                    "buildSurveyHeat"=>HeatRoute(),
                    "buildSurveyUX"=>SurveyUx(),
                    "buildSurveyChecks"=>SurveyChecks(),
                    "buildSurvey"=>SurveyTrail(),"buildSurveyRestore"=>SurveyRestore(),
                    "buildTour"=>Tour(),"buildRestore"=>Restored(),"buildScale"=>ScaleCases(),
                    "buildStairs"=>StairTrial(),"buildVillage"=>VillageTrial(),_=>Benchmarks()
                }).GetEnumerator();
                if(film)System.IO.Directory.CreateDirectory(output+"/frames");
            }
            if(film&&++shotFrame%2==0)
            {
                using var image=GetViewport().GetTexture().GetImage();
                Need(image.SaveJpg($"{output}/frames/{shotFrame/2:D4}.jpg",.91f)==Error.Ok,"frame");
            }
            if(--waitFrames>0)return;
            if(!scenario.MoveNext()){GD.Print(mode+" PASS");GetTree().Quit();return;}
            waitFrames=scenario.Current;
        }
        catch(Exception ex){GD.PrintErr(ex);GetTree().Quit(1);}
    }
    void Press(Key key,bool shift=false,bool ctrl=false,bool alt=false)
    {
        using var e=new InputEventKey{PhysicalKeycode=key,Pressed=true,ShiftPressed=shift,CtrlPressed=ctrl,AltPressed=alt};
        _Input(e);
    }
    void Click()
    {
        using var e=new InputEventMouseButton{ButtonIndex=MouseButton.Left,Pressed=true};
        _Input(e);
    }
    void Pick(Part part)
    {
        var t=bench!.Tool;
        for(int i=0;i<Joinery.Pages.Length;i++)
        {
            int index=Array.IndexOf(Joinery.Pages[t.Page],part);
            if(index>=0){Press(Key.Key1+index);return;}
            Press(Key.Tab);
        }
        throw new InvalidDataException("Missing kit "+part);
    }
    IEnumerable<int> Go(float x,float z)
    {
        for(int i=0;i<600;i++)
        {
            var d=new Vector2(x-motor.Position.X,z-motor.Position.Z);
            if(d.Length()<.115f)break;
            buildDrive=new(d.Normalized().Rotated(orbit.Yaw),Run:d.Length()>2);
            yield return 1;
        }
        buildDrive=default;yield return 20;
        Need(new Vector2(x-motor.Position.X,z-motor.Position.Z).Length()<.32f,$"walk to {x},{z} stopped at {motor.Position}");
    }
    IEnumerable<int> Aim(Vector3 point,int frames=18)
    {
        for(int i=0;i<frames;i++)
        {
            Vector3 v=point-orbit.Camera.GlobalPosition;
            float yaw=Atan2(-v.X,-v.Z);
            orbit.Yaw=LerpAngle(orbit.Yaw,yaw,.46f);
            orbit.Pitch=Clamp(Lerp(orbit.Pitch,RadToDeg(Asin(-v.Normalized().Y)),.46f),-56,71);
            yield return 1;
        }
    }
    IEnumerable<int> PlaceFromView(Part k,float x,float y,float z,int angle=0,string? shot=null)
    {
        var b=bench!;
        Pick(k);
        Vector3 p=new(x,y,z);
        float lift=k switch{Foundation=>-.18f,Door=>1.3f,Shutter or InfillPanel=>1.5f,_=>0};
        foreach(int f in Aim(p+Vector3.Up*lift,32))yield return f;
        bool Matches()=>b.Proposed.P.DistanceTo(p)<.012f&&(k is Stud or Foundation or Ceiling||
            b.Proposed.Angle==angle||k is Beam or Wall or InfillPanel&&b.Proposed.Angle%1800==angle%1800);
        for(int i=0;i<32&&!Matches()&&b.Tool.Joined;i++)
        {
            Press(Key.Q);yield return 2;
        }
        GD.Print($"place {k} {b.Proposed.P} yaw {b.Proposed.Angle} candidates {b.Tool.Candidates} {b.Reason}");
        if(!Matches()||b.Reason!="")Snapshot("miss");
        Need(Matches()&&b.Reason=="",$"aim {k} at {p} {angle} from {motor.Position}");
        if(shot!=null)Snapshot(shot);
        long rev=b.World.Revision;Click();yield return 12;
        Need(b.World.Revision>rev,"click "+k);
    }
    IEnumerable<int> Tour()
    {
        var b=bench!;
        Need(b.World.Pieces.Count==0,"use a new test directory");
        yield return 50;
        foreach(int f in Go(-9,15.7f))yield return f;
        orbit.Yaw=-Pi/2;
        foreach(int f in Go(7,15.7f))yield return f;
        orbit.Yaw=0;orbit.Pitch=16;yield return 28;
        Press(Key.B);Press(Key.M);yield return 2;
        foreach(int f in PlaceFromView(Foundation,7,.18f,10,shot:"grid"))yield return f;
        foreach(int f in PlaceFromView(Foundation,9,.18f,10,shot:"joint"))yield return f;
        foreach(int f in PlaceFromView(Foundation,7,.18f,12))yield return f;
        foreach(int f in PlaceFromView(Foundation,9,.18f,12))yield return f;
        Press(Key.B);yield return 24;Snapshot("stone");
        Press(Key.B);Press(Key.M);Press(Key.M);
        Pick(Stud);Press(Key.Pageup);yield return 12;
        Need(b.Reason!="","floating preview");Snapshot("unsupported");Press(Key.X);
        foreach(int f in PlaceFromView(Stud,6,.18f,9))yield return f;
        foreach(int f in PlaceFromView(Stud,8,.18f,9))yield return f;
        foreach(int f in PlaceFromView(Beam,7,2.58f,9))yield return f;
        foreach(int f in Aim(new(6,1.85f,9)))yield return f;
        Press(Key.B);yield return 20;Snapshot("frame");Press(Key.B);yield return 14;
        foreach(int f in PlaceFromView(InfillPanel,7,.18f,9))yield return f;
        foreach(int f in PlaceFromView(Wall,9,.18f,9,1800))yield return f;
        foreach(int x in new[]{6,10})
        foreach(int z in new[]{10,12})
            foreach(int f in PlaceFromView(Wall,x,.18f,z,x==6?2700:900))yield return f;
        Press(Key.B);yield return 22;Snapshot("partial");Press(Key.B);
        foreach(int x in new[]{7,9})foreach(int z in new[]{10,12})
            foreach(int f in PlaceFromView(Ceiling,x,2.78f,z))yield return f;
        foreach(int f in PlaceFromView(WindowBay,9,.18f,13))yield return f;
        foreach(int f in PlaceFromView(Shutter,9,.18f,13))yield return f;
        foreach(int f in PlaceFromView(Doorway,7,.18f,13))yield return f;
        foreach(int f in PlaceFromView(Door,7,.18f,13))yield return f;
        Press(Key.B);
        foreach(int f in Aim(new(8,1.25f,13)))yield return f;
        yield return 72;Snapshot("closed");
        foreach(int f in Aim(new(9,1.5f,13)))yield return f;
        Press(Key.E);yield return 42;Snapshot("window");
        Need(b.World.Pieces.Values.Any(m=>m.Data.Kind==Shutter&&m.Data.Open),"window open");
        foreach(int f in Aim(new(8.4f,1.5f,13.7f),45))yield return f;
        Press(Key.E);yield return 36;
        Need(!b.World.Pieces.Values.Any(m=>m.Data.Kind==Shutter&&m.Data.Open),"window closed");
        foreach(int f in Aim(new(7,1.12f,13)))yield return f;
        Press(Key.E);yield return 48;Snapshot("door");
        Need(b.World.Pieces.Values.Any(m=>m.Data.Kind==Door&&m.Data.Open),"door open");
        foreach(int f in Go(7,10.6f))yield return f;
        orbit.Yaw=-Pi/2;orbit.Pitch=4;yield return 40;Snapshot("interior");
        foreach(int f in Go(9,10.6f))yield return f;
        foreach(int f in Go(7,10.6f))yield return f;
        foreach(int f in Go(7,15.7f))yield return f;
        foreach(int f in Aim(new(6.48f,1.13f,13.65f),45))yield return f;
        Press(Key.E);yield return 36;
        Need(!b.World.Pieces.Values.Any(m=>m.Data.Kind==Door&&m.Data.Open),"door closed");
        foreach(int f in Aim(new(9,1.6f,13),30))yield return f;
        Press(Key.B);Press(Key.Delete);yield return 20;
        Need(!b.World.Pieces.Values.Any(m=>m.Data.Kind==Shutter),"remove");
        Snapshot("remove");Press(Key.Z,ctrl:true);yield return 15;
        Need(b.World.Pieces.Values.Any(m=>m.Data.Kind==Shutter),"undo");
        Press(Key.B);
        foreach(int f in Go(7,14))yield return f;
        foreach(int f in Aim(new(7,1.12f,13),30))yield return f;
        Click();yield return 36;
        Need(b.World.Pieces.Values.Single(m=>m.Data.Kind==Door).Data.Wear==12,"one impact per punch");
        foreach(int f in Go(7,15.7f))yield return f;
        foreach(int f in Aim(new(8,1.25f,13),30))yield return f;
        Press(Key.F9);yield return 30;Snapshot("saved");
        GD.Print($"Saved {b.World.Pieces.Count} pieces");
    }
    IEnumerable<int> Restored()
    {
        yield return 20;
        Need(bench!.World.Pieces.Count==34&&bench.World.Pieces.Values.Single(m=>m.Data.Kind==Door).Data.Wear==12,"world restore");
        motor.Place(new(7,.03f,15.7f));Home();
        foreach(int f in Aim(new(8,1.25f,13),50))yield return f;
        Snapshot("restored");GD.Print($"Restored {bench.World.Pieces.Count} pieces");
        Press(Key.B);Pick(Foundation);Press(Key.V);
        for(int i=0;i<3;i++)Press(Key.G);
        Press(Key.T);Press(Key.R);Press(Key.Right,alt:true);
        foreach(int f in Aim(new(4,0,12),56))yield return f;
        Need(bench.Tool.Trim.X==.001f&&bench.Proposed.Angle==450&&bench.Reason=="","freeform "+bench.Reason);
        Snapshot("freeform");Click();yield return 15;Press(Key.B);yield return 65;Snapshot("rotated");
        Need(bench.World.Pieces.Count==35,"freeform click");
        Press(Key.B);Press(Key.Z,ctrl:true);yield return 3;Need(bench.World.Pieces.Count==34,"freeform undo");
        Press(Key.B);Press(Key.F9);
    }
}
