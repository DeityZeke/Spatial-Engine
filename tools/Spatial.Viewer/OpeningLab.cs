using Godot;
using SpatialLab.Scaling;
using System.Text.Json;

public partial class OpeningLab : Control
{
    internal bool Standalone;
    Opening mixed=null!,fine=null!;
    int tick;
    double clock;
    bool playing,testing;
    readonly Color mint=new("71e3c9"),ink=new("edf5ff"),muted=new("b4cbdc");
    readonly List<(Rect2,Action)> buttons=[];

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        Reset();
        if(OS.GetCmdlineUserArgs().Contains("--transport")) OpenTransfers();
        string? path=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--opening-check="))?.Split('=',2)[1];
        if(path!=null) { testing=true;Callable.From(()=>Verify(path)).CallDeferred(); }
    }
    void Reset()
    {
        mixed=new("Mixed",closed:true);
        fine=new("Fine",closed:true);
        tick=0;clock=0;playing=false;
        foreach(var o in new[]{mixed,fine})
        {
            o.Prepare(1,true);
            o.Heat.Field.RegisterSource(1,Opening.Heater,3000);
        }
        QueueRedraw();
    }
    void Step()
    {
        if(tick>=50) { Reset(); return; }
        foreach(var o in new[]{mixed,fine})
        {
            if(tick==5)
            {
                o.Heat.Field.RemoveSource(1);
                o.Edit(false);
                o.Prepare(1);
            }
            if(tick==25) o.Prepare(-1);
            if(tick==45){o.Edit(true);o.Prepare(-1,true);}
            for(int i=0;i<4;i++) o.Advance(.05);
            o.Heat.Field.Publish();
        }
        tick++;
        if(tick==50) playing=false;
        QueueRedraw();
    }
    public override void _Process(double delta)
    {
        if(!playing || testing) return;
        clock+=delta;
        if(clock>=.2){clock-=.2;if(transport) MoveHeat();else Step();}
    }
    public override void _GuiInput(InputEvent ev)
    {
        if(testing || ev is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        foreach(var (rect,action) in buttons)
            if(rect.HasPoint(click.Position)){action();QueueRedraw();return;}
        if(transport) PickConnection(click.Position);
    }
    void Caption(int x,int y,string text,int size=17,Color? color=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),text,HorizontalAlignment.Left,-1,size,color??ink);
    void Command(int x,string text,Action click)
    {
        Rect2 r=new(x,32,109,42);
        buttons.Add((r,click));DrawRect(r,new Color("24425a"));
        Caption(x+12,59,text);
    }
    string Stage=>tick<=5?"01   Heating with door closed":tick<=25?"02   Eastward through the opening":
        tick<=45?"03   Reversed through the opening":"04   Reclosed with forcing off";
    public override void _Draw()
    {
        if(mixed==null) return;
        buttons.Clear();
        DrawRect(new(Vector2.Zero,Size),new Color("091626"));
        if(transport){DrawTransfers();return;}
        Command(788,"Transfers",OpenTransfers);
        Caption(50,36,"SPATIALLAB    /    5B     •     INDEPENDENT AIR AND HEAT",15,mint);
        Caption(50,77,Stage,27);
        Command(910,playing?"Pause":"Play",()=>{if(tick==50) Reset();playing=!playing;});
        Command(1032,"+ 0.2 s",Step);
        Command(1154,"Reset",Reset);
        Command(1276,"Back",()=>{if(Standalone) GetParent().QueueFree();else QueueFree();});
        var a=mixed.Air!;
        var field=mixed.Heat.Field;
        var view=field.Acquire();
        var balance=view.Measure();
        double rate=mixed.Aperture(mixed.Hole);
        Caption(50,123,$"AIR    /    {a.Leaves.Count} volumes     •     {a.Coarse} coarse     •     {a.PatchSolves} local lifts",20);
        Caption(795,123,$"X →      Y = 0.5 m      /      net outward imbalance    ±1e−11 m³/s",16,muted);
        Caption(50,463,$"HEAT    /    {mixed.Heat.Grid.Count} cells     •     1 m throughout",20);
        Caption(798,463,"Fixed temperature scale     20 °C",16,muted);
        for(int i=0;i<200;i++) DrawRect(new(1060+i,449,1,15),HeatColor(20+i/10d));
        Caption(1270,463,"40 °C",16,muted);
        const int left=160,step=35;
        for(int z=0;z<8;z++) for(int x=0;x<32;x++)
        {
            int i=mixed.Heat.Grid.Index(x,4,z);
            int owner=a.Owner[i];
            float d=(float)Math.Min(1,Math.Abs(a.Imbalance[i])/1e-11);
            Color solid=new("778a9e");
            var air=owner<0?solid:new Color("142e44").Lerp(a.Imbalance[i]<0?new("468eff"):new("ff9367"),d);
            Rect2 cell=new(left+step*x,140+step*z,step,step);
            DrawRect(cell,air);
            if(owner>=0)
            {
                if(x==0||a.Owner[i-1]!=owner) DrawLine(cell.Position,cell.Position+Vector2.Down*step,mint);
                if(z==0||a.Owner[i-256]!=owner) DrawLine(cell.Position,cell.Position+Vector2.Right*step,mint);
            }
            cell.Position+=Vector2.Down*340;
            DrawRect(cell,owner<0?solid:HeatColor(field.Celsius(i)));
            DrawRect(cell,new Color("385069"),false,1);
            if(i==mixed.Hole||i==mixed.Probe) DrawRect(cell,mint,false,2);
        }
        Caption(52,274,"−16 m",17,muted);Caption(1300,274,"+16 m",17,muted);
        Caption(50,615,"−X",16,muted);
        Caption(1301,615,"+X",16,muted);
        Caption(50,808,$"{view.SimulationSeconds:F1} s    /    aperture {rate:+0.000;−0.000;0} m³/s",21,mint);
        Caption(517,808,$"Max imbalance    {a.Peak:G4} m³/s",18);
        Caption(982,808,$"Stored    {balance.CurrentJ/1000:F3} kJ",18);
        Caption(50,849,$"Probe    {field.Celsius(mixed.Probe):F4} °C     /     fine reference    {fine.Heat.Field.Celsius(fine.Probe):F4} °C");
        Caption(815,849,$"Source    {balance.InjectedJ:F0} J     /     ledger residual    {balance.ResidualJ:G4} J");
        Caption(50,894,"Teal lines mark air volumes. Blue and orange show signed numerical residuals. Gray cells are insulated solids. The right outlined heat cell is the probe.",16,muted);
    }
    static Color HeatColor(double t)=>new Color("112939").Lerp(new Color("ffa33d"),(float)Math.Clamp((t-20)/12,0,1))
        .Lerp(new Color("fff3c9"),(float)Math.Clamp((t-32)/8,0,1));

    async void Verify(string path)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            string name=rendered?"rendered":"headless";
            var frames=new List<object>();
            foreach(var (target,label) in new[]{(5,"heat"),(16,"open"),(34,"reverse"),(50,"shut")})
            {
                while(tick<target) Step();
                var view=mixed.Heat.Field.Acquire();
                var m=view.Measure();
                var rate=mixed.Aperture(mixed.Hole);
                if(Math.Abs(rate-(tick is 5 or 50?0:tick==16?1:-1))>1e-9 ||
                    m.AbsoluteErrorJ>1e-5 || Math.Abs(m.InjectedJ-3000)>1e-6) throw new ArithmeticException();
                frames.Add(new{label,rate,m,view.Revision,view.SimulationSeconds,mixed.Air!.Peak,
                    volumes=mixed.Air.Leaves.Count,probe=mixed.Heat.Field.Celsius(mixed.Probe),
                    reference=fine.Heat.Field.Celsius(fine.Probe)});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(rendered)
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(path,label+".png"))!=Error.Ok) throw new IOException();
                }
            }
            File.WriteAllText(Path.Combine(path,name+".json"),JsonSerializer.Serialize(frames));
            GD.Print("OPENING PASS "+name);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
    public override void _ExitTree(){if(testing) GD.Print(transport?"TRANSPORT EXIT":"OPENING EXIT");}
}
