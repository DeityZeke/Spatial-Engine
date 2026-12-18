using Godot;
using ModuleExample;
using SpatialLab.Smoke;
using SpatialLab.Thermal;
using Mode = ModuleExample.Input;
using System.Text.Json;
using Watch = System.Diagnostics.Stopwatch;

public partial class ModuleLab : Control
{
    static readonly Color Background=new("081925"), Panel=new("102938"), Border=new("234456"),
        TextColor=new("edf6fb"), Muted=new("9ebdcc"), Aqua=new("59e0c5"), Gold=new("ffc47c");
    readonly List<(Rect2 Area,Action Callback)> controls=[];
    Room control=null!, active=null!;
    SmokeView? held;
    ThermalView? heldHeat;
    Mode velocity=Mode.Observed, temperature=Mode.Observed;
    bool checking, clean, play, evolve=true, skip=true;
    double elapsed, micros;
    long allocated;
    int rate=1;

    public override void _Ready()
    {
        Reset();
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--module-check="));
        if(arg!=null){checking=true;Replay(arg.Split('=',2)[1]);}
        else play=true;
    }

    void Reset()
    {
        control=new(false);
        active=new(skip){CarrierEnabled=true};
        held=null;heldHeat=null;play=false;elapsed=0;allocated=0;micros=0;
    }

    void Tick()
    {
        if(active.Step>=200){play=false;return;}
        control.Tick(Mode.None,Mode.None,true,evolve);
        long before=GC.GetAllocatedBytesForCurrentThread(),start=Watch.GetTimestamp();
        active.Tick(velocity,temperature,true,evolve);
        micros=Watch.GetElapsedTime(start).TotalMicroseconds;
        allocated=GC.GetAllocatedBytesForCurrentThread()-before;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if(!play || checking)return;
        elapsed+=delta*rate;
        for(int i=0;i<4 && elapsed>=.025;i++){elapsed-=.025;Tick();}
    }

    void Door(){var open=!active.DoorOpen;control.Door(open);active.Door(open);}
    void Source(){var on=!active.Source;control.SetSource(on);active.SetSource(on);}
    void Hold()
    {
        if(held!=null){held=null;heldHeat=null;return;}
        held=active.Plume;heldHeat=active.Heat.Acquire();
    }

    public override void _GuiInput(InputEvent e)
    {
        if(checking || e is not InputEventMouseButton {Pressed:true} click)return;
        foreach(var button in controls) if(button.Area.HasPoint(click.Position))
        {button.Callback();QueueRedraw();return;}
    }

    void Label(string text,int x,int y,int size,Color color) =>
        DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Left,-1,size,color);

    void Button(string text,int x,int y,int width,Action callback,bool selected=false)
    {
        Rect2 box=new(x,y,width,34);
        controls.Add((box,callback));
        DrawRect(box,selected?Aqua:Border);
        DrawString(ThemeDB.FallbackFont,new(x,y+23),text,HorizontalAlignment.Center,width,14,selected?Background:TextColor);
    }

    void Plot(SmokeView plume,ThermalView heat,int left,string title)
    {
        const int top=244, pitch=13;
        Label(title,left,top-31,18,TextColor);
        Label($"{plume.Seconds:F3} s",left+337,top-31,15,Aqua);
        double peak=0;
        for(int x=0;x<32;x++)
        for(int y=0;y<32;y++)
        {
            int px=left+x*pitch,py=top+(31-y)*pitch;
            var support=plume.Read(new(x-16,y,1),out var cell);
            var t=heat.Sample(new((x-15.5)*.25,(y+.5)*.25,.375));
            float heatRatio=(float)Math.Clamp((t-20)/18,0,1);
            var color=new Color("112f42").Lerp(new("cd693c"),heatRatio);
            if(support==Coverage.Solid)color=new("547082");
            else
            {
                peak=Math.Max(peak,cell.Concentration);
                float f=(float)Math.Clamp(Math.Log(1+cell.Concentration*120)/6,0,1);
                color=color.Lerp(new("e4f9ff"),f);
            }
            DrawRect(new(px,py,pitch,pitch),color);
        }
        for(int i=0;i<=8;i++)
        {
            DrawLine(new(left+i*52,top),new(left+i*52,top+416),new(1,1,1,.09f));
            DrawLine(new(left,top+i*52),new(left+416,top+i*52),new(1,1,1,.09f));
        }
        Label($"Mass   {plume.Ledger.Current:F4}     Peak   {peak:F3}     Heat r{heat.Revision}",left,top+447,15,Muted);
    }

    public override void _Draw()
    {
        controls.Clear();
        DrawRect(new(0,0,1440,930),Background);
        Label("MODULE LAB",32,40,22,Aqua);
        Label("Independent owners   /   workshop section",217,40,20,TextColor);
        Button(clean?"Diagnostics":"Clean view",1266,15,140,()=>clean=!clean,clean);
        if(clean) DrawSetTransform(new(64,-152),0,new(1.36f,1.36f));
        Plot(held??control.Plume,heldHeat??control.Heat.Acquire(),36,held==null?"Intrinsic smoke":"Retained observation");
        Plot(active.Plume,active.Heat.Acquire(),488,"Selected influences");
        if(clean){DrawSetTransform(default);return;}
        string[] names=["Off","Zero","Fixed","Live","Missing","Stale"];
        foreach(bool isWind in new[]{true,false})
        {
            int y=isWind?74:118;
            Label(isWind?"Velocity":"Temperature",35,y+23,16,Muted);
            for(int i=0;i<names.Length;i++)
            {
                Mode mode=(Mode)i;
                Button(names[i],177+i*119,y,110,()=>{if(isWind)velocity=mode;else temperature=mode;},
                    mode==(isWind?velocity:temperature));
            }
        }
        Button(play?"Pause":"Run",934,74,106,()=>{if(active.Step>=200)Reset();play=!play;},play);
        Button("Step",1049,74,108,()=>{play=false;Tick();});
        Button("Reset",1166,74,109,Reset);
        Button(rate+"×",1284,74,121,()=>rate=rate==1?2:1);
        Button(active.DoorOpen?"Close door":"Open door",934,118,134,Door);
        Button("Emitter",1078,118,103,Source,active.Source);
        Button(held==null?"Hold frame":"Release",1191,118,107,Hold,held!=null);
        Button("Heat",1308,118,97,()=>evolve=!evolve,evolve);
        DrawRect(new(938,185,467,537),Panel);
        var v=active.Plume; var h=active.Heat.Acquire();var s=active.Smoke;
        Label("PUBLISHED STATE",962,219,16,Aqua);
        string[] values=[
            $"Occupancy   r{active.Geometry.Acquire().Revision}    /    door {(active.DoorOpen?"open":"shut")}",
            $"Wind   {active.WindState}     {active.Speed:F1} m/s     r{active.Air.Revision}",
            $"Wind age   {(active.Air.Source==0?"—":(active.Step-active.Air.Tick)+" ticks")}     rays   {active.Queries}",
            $"Heat   {active.HeatState}    r{h.Revision}    age   {active.Step-active.LastHeatStep} ticks",
            $"Smoke   r{active.Publications}    /    {s.Records:N0} records",
            $"Samples    velocity {s.Samples:N0}     heat {s.TemperatureReads:N0}",
            $"Edges + scratch    {(s.EdgeCapacityBytes+s.ScratchBytes)/1024d:F1} KiB",
            $"Exterior steps skipped    {s.ExteriorStepsSkipped}",
            $"Smoke residual    {v.Ledger.Residual:E2}",
            $"Heat residual    {h.Measure().ResidualJ:E2} J",
            $"Duct L / R    {active.DuctLeft:F2}    /    {active.DuctRight:F2} °C",
            $"Last active step    {micros:F0} µs    {allocated/1024d:F1} KiB"
        ];
        for(int i=0;i<values.Length;i++)Label(values[i],962,256+i*36,16,i is 8 or 9?Gold:TextColor);
        Button("Skip empty exterior",35,749,190,()=>{skip=!skip;s.SkipEmptyExterior=skip;},skip);
        Button("Balanced duct",237,749,173,()=>active.CarrierEnabled=!active.CarrierEnabled,active.CarrierEnabled);
        Label("Separate two-cell heat transfer test driven by the selected speed",427,772,15,Muted);
        Label("8 m section     /     Pale smoke     •     Orange warmth     •     Slate solids     /     Log concentration",36,829,16,Gold);
        Label("40 Hz smoke    ·    20 Hz heat    ·    10 Hz live wind    /    Controls apply on the next step. Reset after 5 s.",36,862,16,Muted);
        Label("Provider switches change observations. Physical DLL isolation is tested separately.",36,894,15,Muted);
    }

    async void Replay(string folder)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            var rows=new List<object>();
            for(int i=0;i<8;i++)
            {
                if(i==0){velocity=Mode.None;temperature=Mode.None;}
                if(i==1)velocity=Mode.Prescribed;
                if(i==2){velocity=Mode.None;temperature=Mode.Observed;}
                if(i==3){velocity=Mode.Observed;Hold();}
                if(i==4)Door();
                if(i==5){Door();temperature=Mode.None;Source();}
                if(i==6){velocity=Mode.Stale;temperature=Mode.Missing;Hold();}
                if(i==7){velocity=Mode.Observed;clean=true;}
                for(int j=0;j<16;j++)Tick();
                var p=active.Plume;var h=active.Heat.Acquire();
                if(Math.Abs(p.Ledger.Residual)>1e-8 || h.Measure().AbsoluteErrorJ>1e-8 ||
                    i==4 && active.Speed!=0 || i==5 && active.Speed!=2)throw new InvalidDataException("Module replay");
                rows.Add(new{i,active.Step,active.Speed,active.Queries,active.WindState,active.HeatState,p.Ledger,
                    warm=h.Measure(),control=control.Plume.Ledger,held=held?.Seconds,active.DuctRight,
                    profile=p.Cells.ToArray().Sum(c=>c.Mass*(c.P.X+31*c.P.Y+127*c.P.Z))});
                QueueRedraw();
                if(!rendered)continue;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(folder,$"scene-{i}.png"))!=Error.Ok)throw new IOException();
            }
            string mode=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(rows));
            GD.Print("MODULE PASS "+mode);
            GetTree().Quit();
        }
        catch(Exception e){ GD.PushError(e.ToString());GetTree().Quit(1); }
    }
}
