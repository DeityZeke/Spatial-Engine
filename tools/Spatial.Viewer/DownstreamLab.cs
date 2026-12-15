using Godot;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Diagnostics;
using System.Text.Json;
using System.IO;
using V = System.Numerics.Vector3;

internal partial class DownstreamLab : Control
{
    private readonly GradientTexture2D puff=new()
    {
        Width=64, Height=64, Fill=GradientTexture2D.FillEnum.Radial,
        FillFrom=new(.5f,.5f), FillTo=new(1,.5f),
        Gradient=new Gradient { Offsets=[0,.35f,1], Colors=[Colors.White,new Color(1,1,1,.45f),new Color(1,1,1,0)] }
    };
    private WindScene scene=null!;
    private WindTracks run=null!;
    private readonly V[,] history=new V[512,120];
    private readonly Color ink=new("e6f2f7"), muted=new("95afc2"), cyan=new("59e3cd"), gold=new("ffbf68");
    private bool smoke, paused, interpolate, duct, auto=true, verify, batch, capture;
    private int variant, worker, pass;
    private double carry;
    private string output="";
    private long previous;
    private readonly List<double> frames=[];
    private readonly List<object> results=[], changes=[];
    private static readonly int[] Targets=[948,972,1428,1452,1920,2880,3840];
    private static readonly string[] Modes=["A3", "Early 1", "Early 2", "Early 3", "Early 4", "Blend 2"];
    private SweepOptions Options => new(BeamLayout.Fine,Upstream:variant==5 ? 2 : variant,BlendOnly:variant==5);

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        var args=OS.GetCmdlineUserArgs();
        output=args.FirstOrDefault(a=>a.StartsWith("--wind-output="))?[14..]??"";
        verify=args.Contains("--wind-verify");
        batch=int.TryParse(args.FirstOrDefault(a=>a.StartsWith("--wind-worker="))?[14..],out worker);
        if(batch) { Engine.MaxFps=60; smoke=worker%2==0; }
        capture=verify && DisplayServer.GetName()!="headless";
        Reset();
    }

    private void Reset()
    {
        scene=WindScene.Wall(duct?3:5);
        scene.Bind(Options);
        run=new(){Interpolate=interpolate};
        carry=0;
        Array.Clear(history);
        frames.Clear(); changes.Clear();
        previous=Stopwatch.GetTimestamp();
        QueueRedraw();
    }

    private void Toggle()
    {
        long start=Stopwatch.GetTimestamp();
        scene.Toggle();
        long geom=Stopwatch.GetTimestamp();
        scene.Bind(Options);
        changes.Add(new {run.Step,geometry=geom-start,scene.Last!.PrepareTicks,scene.Last.PublishTicks,
            response=Stopwatch.GetTimestamp()-geom});
    }

    private void Move(int target)
    {
        while(run.Step<target)
        {
            if(auto && run.Step is 960 or 1440) Toggle();
            run.Release(duct);
            run.Advance(scene);
            if(run.Step%4==0)
                for(int i=0;i<run.Count;i++) history[i,(run.Step/4)%120]=run.Points[i].Position;
        }
    }

    private int targetIndex;
    private bool waiting;
    public override async void _Process(double delta)
    {
        if(waiting) return;
        if(batch)
        {
            long tick=Stopwatch.GetTimestamp();
            frames.Add(Stopwatch.GetElapsedTime(previous,tick).TotalMilliseconds);
            previous=tick;
        }
        if(verify)
        {
            Move(Targets[targetIndex++]);
            QueueRedraw();
            if(capture && run.Step<3840)
            {
                waiting=true;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                string tag=smoke?"smoke":"paths";
                if(GetViewport().GetTexture().GetImage().SavePng(Path.Combine(output,$"{variant}-{tag}-{run.Step}.png"))!=Error.Ok)
                    throw new IOException("Wind capture");
                waiting=false;
            }
        }
        else if(!paused)
        {
            if(run.Step==3840) Reset();
            carry+=Math.Min(delta,.25)*120;
            int steps=batch?2:(int)carry;
            carry-=steps;
            Move(Math.Min(3840,run.Step+steps));
            QueueRedraw();
        }
        if((verify||batch) && run.Step==3840)
        {
            results.Add(new {variant,smoke,run.Count,run.Samples,run.Attempts,run.AcceptedClosed,
                checksum=run.Points.Sum(p=>p.Position.X+2*p.Position.Y+3*p.Position.Z),
                frames=batch?frames.ToArray():null,changes=batch?changes.ToArray():null});
            bool ok=run.Count==512 && run.AcceptedClosed==0 && changes.Count==2;
            if(!ok) { GD.PushError("Wind replay mismatch"); GetTree().Quit(1); return; }
            if(++pass<(verify?4:2))
            {
                targetIndex=0;
                variant=pass>=2 ? 2 : 0;
                smoke=!smoke;
                Reset();
                return;
            }
            string file=batch?$"render-{worker}":capture?"rendered":"headless";
            File.WriteAllText(Path.Combine(output,file+".json"),JsonSerializer.Serialize(new {Stopwatch.Frequency,results}));
            GD.Print($"DOWNSTREAM PASS {file}");
            waiting=true;
            GetTree().Quit();
        }
    }

    private float Zoom => Math.Min(Size.X/1440,Size.Y/930);
    private Vector2 Origin => (Size-new Vector2(1440,930)*Zoom)/2;
    private static Rect2 ButtonBox(int i) => new(36+i*152,106,142,42);

    public override void _GuiInput(InputEvent input)
    {
        if(batch||verify || input is not InputEventMouseButton {Pressed:true, ButtonIndex:MouseButton.Left} click) return;
        Vector2 p=(click.Position-Origin)/Zoom;
        if(new Rect2(595,33,286,48).HasPoint(p))
        {
            var lab=new WindRecoveryLab();
            GetParent().AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            QueueFree();
            return;
        }
        for(int i=0;i<9;i++)
        {
            if(!ButtonBox(i).HasPoint(p)) continue;
            switch(i)
            {
                case 0: variant=(variant+1)%Modes.Length; Reset(); break;
                case 1: smoke=!smoke; break;
                case 2: interpolate=!interpolate; Reset(); break;
                case 3: duct=!duct; Reset(); break;
                case 4: auto=false; Toggle(); break;
                case 5: paused=!paused; break;
                case 6: paused=true; Move(Math.Min(3840,run.Step+12)); break;
                case 7: auto=true; Reset(); break;
                case 8: QueueFree(); break;
            }
            QueueRedraw();
            AcceptEvent();
        }
    }

    private void LabelAt(float x,float y,string label,int size,Color c) =>
        DrawString(ThemeDB.FallbackFont,new(x,y),label,HorizontalAlignment.Left,-1,size,c);
    private void Panel(Rect2 rect) { DrawRect(rect,new("112336")); DrawRect(rect,new("293e51"),false,1); }
    private void Arrow(Vector2 p, Vector2 d)
    {
        if(d.LengthSquared()<.01f) { DrawCircle(p,2,new Color(muted,.4f)); return; }
        var tip=p+d;
        DrawLine(p,tip,cyan,2,true);
        DrawLine(tip,tip-d.Normalized().Rotated(.55f)*6,cyan,2,true);
        DrawLine(tip,tip-d.Normalized().Rotated(-.55f)*6,cyan,2,true);
    }

    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),new("091524"));
        DrawSetTransform(Origin,0,Vector2.One*Zoom);
        LabelAt(36,37,"SPATIALLAB     /     SANDBOX  4A",15,cyan);
        LabelAt(34,81,"Downstream wind",35,ink);
        DrawRect(new Rect2(595,33,286,48),new Color("20384e"));
        LabelAt(618,65,"4B   Wind recovery   →",20,cyan);
        LabelAt(990,43,$"{run.Step/120d:00.0} s    /    32 s           {(auto?"AUTO   8 s close   ·   12 s open":"MANUAL DOOR")}",17,muted);
        LabelAt(990,79,$"Inflow   +Z   1 m/s         {(scene.Closed?"SEALED":"OPEN")}     /     {(paused?"PAUSED":"LIVE")}",18,scene.Closed?gold:cyan);
        string[] labels=[Modes[variant]+"   ›",smoke?"Smoke":"Streaklines",interpolate?"Interpolated":"Raw cells",duct?"Duct":"Free wall",
            scene.Closed?"Open gap":"Close gap",paused?"Play":"Pause","Step 0.1 s","Replay","Back"];
        for(int i=0;i<labels.Length;i++)
        {
            var rect=ButtonBox(i);
            DrawRect(rect,i==0?cyan:new Color("20384e"));
            DrawString(ThemeDB.FallbackFont,rect.Position+new Vector2(0,27),labels[i],HorizontalAlignment.Center,rect.Size.X,17,i==0?new("0c202a"):ink);
        }
        Panel(new(36,175,562,582)); Panel(new(614,175,788,582));
        LabelAt(58,211,"Wall front",24,ink);
        LabelAt(253,209,"X / Y     ·     final turning layer",16,muted);
        LabelAt(638,211,"Along the flow",24,ink);
        LabelAt(963,209,"Z / X     ·     center slice     →",16,muted);
        Vector2 front=new(317,482);
        Vector2 Side(V p)=>new(652+p.Z*42,482-(p.X-.5f)*42);
        for(int x=scene.Box.X;x<scene.Box.X+scene.Box.Width;x++)
        {
            for(int y=scene.Box.Y;y<scene.Box.Y+scene.Box.Height;y++)
            {
                var v=scene.At(x,y,7).Velocity;
                var p=front+new Vector2(x,-y)*43;
                bool wall=scene.At(x,y,8).State==AirState.Solid;
                DrawRect(new(p-new Vector2(21,21),new(42,42)),wall?new("263c51"):new("0d3038"));
                if(v.Z>0) DrawCircle(p,3+v.Z*2,cyan);
                else if(v==default) DrawCircle(p,4,gold);
                else Arrow(p-new Vector2(v.X,-v.Y)*4,new Vector2(v.X,-v.Y)*10);
            }
            for(int z=0;z<17;z++)
            {
                var p=Side(new(x+.5f,.5f,z+.5f));
                var cell=scene.At(x,0,z);
                DrawRect(new(p-new Vector2(20.5f,20.5f),new(41,41)),cell.State==AirState.Solid ?
                    new("60798d") : cell.Velocity.Z>1 ? new("164651") : new("0e1f30"));
                if(!smoke) Arrow(p-new Vector2(6,0),new Vector2(cell.Velocity.Z,-cell.Velocity.X)*8);
            }
        }
        int active=0,through=0,bypass=0;
        for(int i=0;i<run.Count;i++)
        {
            var pt=run.Points[i];
            if(pt.Passage>0) { if(pt.Exterior) bypass++; else through++; }
            if(!pt.Active) continue;
            active++;
            if(Math.Abs(pt.Position.Y-.5f)>.5f) continue;
            var now=Side(pt.Position);
            int samples=Math.Min(119,run.Step/4-(pt.Born+3)/4);
            for(int j=0;j<samples;j++)
            {
                var prior=history[i,(run.Step/4-j+120)%120];
                if(Math.Abs(prior.Y-.5f)>.5f) break;
                var before=Side(prior);
                float opacity=1-j/120f;
                if(smoke)
                {
                    float radius=11+8*(1-opacity);
                    DrawTextureRect(puff,new Rect2(now-Vector2.One*radius,Vector2.One*radius*2),false,
                        new Color("def3ff",.043f*opacity));
                }
                else DrawLine(now,before,new Color(gold,.36f*opacity),1.6f,true);
                now=before;
            }
            if(!smoke) DrawCircle(Side(pt.Position),3,gold);
        }
        LabelAt(61,740,"●  Through plane      ↗  Turn      ",15,cyan);
        LabelAt(371,740,"●  Still",15,gold);
        LabelAt(640,740,"1 m cells     /     +Z right     /     Y = 0.5 m",15,muted);
        Panel(new(36,772,1366,100));
        string[] titles=["Gap speed","Released","In flight","Through gap","Bypass","Blocked steps"];
        string[] values=[$"{scene.At(0,0,7).Velocity.Z:0.00} m/s",run.Count.ToString(),active.ToString(),through.ToString(),bypass.ToString(),run.Attempts.ToString()];
        for(int i=0;i<6;i++) { LabelAt(60+i*222,805,titles[i],16,muted); LabelAt(60+i*222,847,values[i],27,ink); }
        LabelAt(36,907,"Cycle the first control to compare upstream distances.   Door edits keep particles in flight.   Replay restores automatic timing.",16,muted);
    }
}
