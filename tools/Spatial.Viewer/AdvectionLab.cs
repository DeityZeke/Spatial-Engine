using Godot;
using SpatialLab;
using SpatialLab.Scaling;
using SpatialLab.Thermal;
using Stopwatch=System.Diagnostics.Stopwatch;
using System.Text.Json;


public partial class AdvectionLab : Control
{
    static readonly string[] Modes=["Workshop","Pulse","Uniform","Wall","Seam"];
    static readonly string[] Models=["T0  Conduction","T1  Prescribed","T2  A1 direct","T3  Corrected"];
    static readonly string[] Layers=["Temperature","Excess","Energy","Wind","Volume","Advection","Conduction","Divergence","Imbalance","Geometry","Tracers"];
    readonly List<(Rect2 rect,Action click)> actions=[];
    readonly List<Vector2> points=[];
    HeatWorkshop? shop,control;
    HeatExperiment e=null!,baseline=null!;
    RefinedThermalField seam=null!;
    int mode,model=2,axis=1,h=1,distance=16,layer,selected;
    int speed=1,inside=30,outside=20;
    bool playing,heater,testing;
    double time,advance,prepare,drift;
    long queries;
    int steps;
    string caption="Workshop   /   west entrance";
    double[] flow=[],advection=[],conduction=[];
    readonly Color ink=new("ecf4ff"),muted=new("a2b7ca"),mint=new("67ead0"),tile=new("20374c"),bg=new("091626");
    static double Ms(long ticks)=>1000d*ticks/Stopwatch.Frequency;
    static bool IsChecking(string argument)=>argument.StartsWith("--advection-check=");
    int WindAxis=>mode==3?3*axis:axis;
    int Side=>e.Grid.Width;
    int Slice=>mode==3?8:10/h;
    const float SizePx=640;
    readonly Vector2 corner=new(382,139);

    public override void _Ready()
    {
        var args=OS.GetCmdlineUserArgs();
        string? dir=args.FirstOrDefault(IsChecking)?.Split('=',2)[1];
        string? run=args.FirstOrDefault(x=>x.StartsWith("--heat-host="))?.Split('=',2)[1];
        if(run!=null)
        {
            try
            {
                if(run=="check")
                {
                    _Draw();
                    GD.Print("HEAT HOST EXIT PASS");
                    GetTree().Quit();
                    return;
                }
                var result=HeatWorkshop.Replay(int.Parse(run[^1..]));
                File.WriteAllText(run+".json",JsonSerializer.Serialize(result,new JsonSerializerOptions{IncludeFields=true}));
                GD.Print("HEAT HOST PASS");
                GetTree().Quit();
            }
            catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
            return;
        }
        if(args.Contains("--room")) { OpenRoom(); return; }
        if(args.Contains("--opening")) { OpenChannel(); return; }
        Reset();
        if(dir!=null){testing=true;Callable.From(()=>Verify(dir)).CallDeferred();}
    }
    void OpenRoom()
    {
        playing=false;
        var child=new HeaterLab{Standalone=e==null};
        AddChild(child);
        child.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    void OpenChannel()
    {
        playing=false;
        var child=new OpeningLab{Standalone=e==null};
        AddChild(child);
        child.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    void Reset()
    {
        time=advance=drift=0;
        steps=0;
        heater=playing=false;
        points.Clear();
        caption=Modes[mode]+"   /   "+Models[model];
        shop=control=null;
        if(mode!=1) h=1;
        if(mode==4)
        {
            seam=new(new(default,2,1,1,4),HeatExperiment.Empty().Geometry,new(1000,0),new(4000,0),
                p=>p.X<4?50:20,[new(5,1,1)]);
            QueueRedraw();
            return;
        }
        if(mode==0)
        {
            shop=new(1,inside,outside);
            control=new(1,inside,outside);
            e=shop.E;baseline=control.E;
        }
        else
        {
            var scene=mode==1?HeatExperiment.Empty():DirectionalScenes.Get("wall");
            double Init(DomainPoint p)=>mode switch{
                1=>20+30*Math.Exp(-((p.X+14)*(p.X+14)+p.Z*p.Z)/32),
                2=>inside,_=>p.Z is >-8 and <-2 && Math.Abs(p.X)<5?50:20};
            if(mode==3) scene=DirectionalScenes.Get("closed");
            e=new(scene,Init,h);
            baseline=new(scene,Init,h);
        }
        selected=mode==0?e.Grid.Locate(HeatWorkshop.Heater):e.Grid.Index(e.Grid.Width/2,Slice,e.Grid.Depth/2);
        Refresh();
    }
    void Refresh()
    {
        if(mode==4){QueueRedraw();return;}
        long start=Stopwatch.GetTimestamp(),old=e.Samples;
        var flux=e.Prepare(model,WindAxis,distance);
        prepare=Ms(Stopwatch.GetTimestamp()-start);
        queries=e.Samples-old;
        e.Field.Publish();baseline.Field.Publish();
        flow=new double[e.Grid.Count*6];
        advection=new double[flow.Length];
        conduction=new double[flow.Length];
        foreach(var f in flux.Active)
        {
            int slot=2*(Math.Abs(f.Axis)-1)+(f.Axis>0?1:0);
            int donor=f.Q>0?f.A:f.B;
            double t=donor<0?Reservoir:e.Field.Celsius(donor);
            double q=f.Q*speed;
            double watts=q*1000*(t-20);
            flow[f.A*6+slot]=q;
            advection[f.A*6+slot]=watts;
            if(f.B<0) continue;
            flow[f.B*6+(slot^1)]=-q;
            advection[f.B*6+(slot^1)]=-watts;
        }
        for(int i=0;i<e.Grid.Count;i++)
        for(int k=0;k<3;k++)
        {
            double g=flux.Map.Faces[3*i+k];
            if(g==0) continue;
            int j=i+(k==0?1:k==1?Side:Side*e.Grid.Height);
            double watts=g*(e.Field.Celsius(i)-e.Field.Celsius(j));
            conduction[i*6+k*2+1]=watts;conduction[j*6+k*2]=-watts;
        }
        if(mode==2)
        {
            var m=e.Field.Acquire().Measure();
            drift=Math.Max(drift,Math.Max(m.MaxCelsius-inside,inside-m.MinCelsius));
        }
        QueueRedraw();
    }
    double Reservoir=>mode==2?inside:mode==1?20:outside;
    void Door(int n){shop!.SetDoor(n);control!.SetDoor(n);Refresh();}
    void Source(bool on)
    {
        if(on&&e.Field.Materials.Occupied[selected]) return;
        foreach(var f in new[]{e.Field,baseline.Field})
            if(!on) f.RemoveSource(1);
            else if(heater) f.MoveSource(1,e.Center(selected));
            else f.RegisterSource(1,e.Center(selected),5000);
        heater=on;
        QueueRedraw();
    }
    void Step()
    {
        if(mode==4)
        {
            seam.SeamStep(axis*Math.Min(speed,5),.1);
            QueueRedraw();
            return;
        }
        long start=Stopwatch.GetTimestamp();
        steps=e.Field.Transport(e.Flux!,speed,.1,Reservoir);
        advance=Ms(Stopwatch.GetTimestamp()-start);
        baseline.Field.Advance(.1);
        long q=queries;double ms=prepare;
        Refresh();
        prepare=ms;queries=q;
        if(layer!=10) return;
        for(int i=0;i<Side;i+=3)
            points.Add(WindAxis==3?new(i+.5f,axis>0?.5f:Side-.5f):new(axis>0?.5f:Side-.5f,i+.5f));
        int sub=Math.Max(1,(int)Math.Ceiling(speed*2d));
        for(int k=points.Count-1;k>=0;k--)
        {
            var p=points[k];
            bool valid=true;
            for(int s=0;s<sub;s++)
            {
                if(p.X<0||p.Y<0||p.X>=Side||p.Y>=Side){valid=false;break;}
                int i=e.Grid.Index((int)p.X,Slice,(int)p.Y);
                if(e.Field.Materials.Occupied[i]){valid=false;break;}
                p+=Velocity(i)*(.1f/(h*sub));
            }
            if(valid) points[k]=p;else points.RemoveAt(k);
        }
        if(points.Count>1024) points.RemoveRange(0,points.Count-1024);
    }
    Vector2 Velocity(int i)
    {
        if(e.Wind!=null)
        {
            var v=e.Wind.Acquire(speed).Sample(HeatExperiment.Point(e.Center(i))).Velocity;
            return new(v.X,v.Z);
        }
        return new((float)(flow[6*i+1]/(h*h)),(float)(flow[6*i+5]/(h*h)));
    }
    public override void _Process(double delta)
    {
        if(!playing||testing) return;
        time+=delta;
        if(time>=.1){time-=.1;Step();}
    }
    public override void _GuiInput(InputEvent ev)
    {
        if(testing || ev is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        foreach(var a in actions) if(a.rect.HasPoint(click.Position)){a.click();QueueRedraw();return;}
        if(mode==4) return;
        var p=(click.Position-corner)*Side/SizePx;
        if(mode!=4 && p.X>=0&&p.Y>=0&&p.X<Side&&p.Y<Side)
        {
            selected=e.Grid.Index((int)p.X,Slice,(int)p.Y);QueueRedraw();
        }
    }
    void LabelAt(float x,float y,string s,int size=16,Color? color=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,color??ink);
    void ButtonAt(int x,int y,int w,string text,Action act,bool active=false)
    {
        var rect=new Rect2(x,y,w,34);
        actions.Add((rect,act));
        DrawRect(rect,active?mint:tile);
        LabelAt(x+9,y+23,text,15,active?bg:ink);
    }
    static Color Thermal(double t)=>new Color("112f49").Lerp(new("ffad43"),(float)Math.Clamp((t-20)/20,0,1))
        .Lerp(new("fff0ba"),(float)Math.Clamp((t-40)/10,0,1));
    static Color Signed(double x)=>new Color("162737").Lerp(x<0?new("58c5ff"):new("ff7549"),(float)Math.Min(1,Math.Abs(x)));
    double Net(double[] a,int i)
    {
        double s=0;
        for(int k=0;k<6;k++) s+=a[i*6+k];
        return s;
    }
    void Map(HeatExperiment state,Vector2 origin,float width,int l)
    {
        float cell=width/Side;
        for(int z=0;z<Side;z++) for(int x=0;x<Side;x++)
        {
            int i=state.Grid.Index(x,Slice,z);
            var p=origin+new Vector2(x,z)*cell;
            double t=state.Field.Celsius(i);
            bool solid=state.Field.Materials.Occupied[i];
            var c=l switch{
                0=>Thermal(t),1=>Signed((t-Reservoir)/15),2=>Signed((t-20)*state.Field.Materials.Capacity[i]/30000),
                3=>Signed(Velocity(i).Length()/10),4=>Signed(flow[6*i+(WindAxis==3?5:1)]/10),
                5=>Signed(Net(advection,i)/5000),6=>Signed(Net(conduction,i)/500),
                7=>Signed(Net(flow,i)/(h*h*h)),8=>Signed(Net(flow,i)),_=>new Color("122d40")};
            if(solid) c=l is 0 or 6 or 2?c.Lerp(new("8190a6"),.68f):new("778899");
            DrawRect(new(p,new Vector2(cell+.1f,cell+.1f)),c);
            if(l==3 && !solid && x%3==1&&z%3==1)
                DrawLine(p+Vector2.One*cell/2,p+Vector2.One*cell/2+Velocity(i).LimitLength(10)*cell*.24f,mint,1.7f);
        }
    }
    public override void _Draw()
    {
        if(e==null) return; // Replay-only hosts quit without constructing a display field.
        actions.Clear();
        DrawRect(new(Vector2.Zero,Size),bg);
        DrawRect(new(0,0,1440,77),new Color("112337"));
        LabelAt(30,31,"SPATIALLAB    /    THERMAL ADVECTION",15,mint);
        LabelAt(30,61,caption,22);
        ButtonAt(755,21,131,"Heater room",OpenRoom);
        ButtonAt(895,21,150,"Independent grids",OpenChannel);
        ButtonAt(1054,21,97,playing?"Pause":"Play",()=>playing=!playing,playing);
        ButtonAt(1158,21,89,"+ 0.1 s",Step);
        ButtonAt(1254,21,82,"Reset",Reset);
        ButtonAt(1343,21,72,"Exit",QueueFree);
        LabelAt(30,112,"FIXTURE",14,muted);
        for(int j=0;j<5;j++)
        {
            int index=j;
            ButtonAt(30+j%3*109,126+j/3*40,103,Modes[j],()=>{mode=index;layer=0;Reset();},j==mode);
        }
        if(mode==4){DrawSeam();return;}
        LabelAt(30,236,"TRANSPORT    /    resets state",14,muted);
        for(int j=0;j<4;j++)
        {
            int index=j;
            ButtonAt(30+j%2*164,250+j/2*40,158,Models[j],()=>{model=index;h=1;Reset();},model==j);
        }
        LabelAt(30,362,"WIND    /    m/s",14,muted);
        int col=0;
        foreach(int rate in new[]{0,1,5,10,20,40})
            ButtonAt(30+col++*55,377,48,rate.ToString(),()=>{speed=rate;Refresh();},rate==speed);
        ButtonAt(30,417,156,axis>0?"Reverse   →":"Reverse   ←",()=>{axis=-axis;Refresh();});
        ButtonAt(194,417,158,"Recovery   E"+distance,()=>{distance=19-distance;Refresh();});
        if(shop!=null)
        {
            for(int j=0;j<3;j++)
            {
                int d=j;
                ButtonAt(30+109*j,470,103,new[]{"Shut","Open","Partial"}[j],()=>Door(d),shop.Door==d);
            }
            ButtonAt(30,512,156,heater?"Move here":"Heat here",()=>Source(true),heater);
            if(heater) ButtonAt(194,512,158,"Remove 5 kW",()=>Source(false));
        }
        if(mode==1&&model<=1) ButtonAt(30,470,320,$"Resolution   {h} m   /   cycle",()=>{h=h==4?1:2*h;Reset();});
        if(mode is 0 or 2)
            ButtonAt(30,556,156,$"Initial   {inside} °C",()=>{inside=inside==50?20:inside+10;Reset();});
        if(mode is 0 or 3)
            ButtonAt(194,556,158,$"Exterior   {outside} °C",()=>{outside=outside==30?0:outside+5;Refresh();});
        LabelAt(30,628,"DISPLAY LAYER",14,muted);
        for(int j=0;j<Layers.Length;j++)
        {
            int index=j;
            ButtonAt(30+j%2*164,642+j/2*40,158,Layers[j],()=>{layer=index;points.Clear();},j==layer);
        }
        var f=e.Field;var v=f.Acquire();var m=v.Measure();
        LabelAt(382,113,$"{Layers[layer]}    /    Y = {e.Center(selected).Y:F1} m     •     {v.SimulationSeconds:F1} s",21);
        LabelAt(829,112,$"{Models[model]}   {axis*speed:+0;-0;0} m/s",16,mint);
        Map(e,corner,SizePx,layer);
        float pixel=SizePx/Side;
        if(layer==10) foreach(var p in points) DrawCircle(corner+p*pixel,2,mint);
        DrawRect(new(corner+new Vector2(selected%Side,selected/(Side*e.Grid.Height))*pixel,
            Vector2.One*pixel),mint,false,2);
        string[] keys=["20 to 50 °C","±15 K from inflow","±30 kJ","0 to 10 m/s","±10 m³/s  +axis",
            "±5 kW outward","±500 W outward","±1 /s","±1 m³/s","air / solid","passive points"];
        for(int j=0;j<180;j++) DrawRect(new(382+j,809,1,12),layer==0?Thermal(20+j/6d):Signed((j-90)/90d));
        LabelAt(580,822,"Fixed    "+keys[layer]+"    •    gray solids",15,muted);
        LabelAt(382,858,"Select a cell to inspect six outward face rates.  X right   /   Z down",16);
        LabelAt(382,888,"T2 can create artificial hot spots. T3 changes the wind and may pause during edits.",14,muted);
        float x0=1054;
        LabelAt(x0,111,"ENERGY LEDGER    /    J above 20 °C",15,mint);
        int y=145;
        void Data(string name,string value)
        {
            LabelAt(x0,y,name,15,muted);
            LabelAt(x0+161,y,value,15);
            y+=24;
        }
        Data("Stored   /   heater",$"{m.CurrentJ:G6}   /   {m.InjectedJ:G5}");
        Data("Material   in / out",$"{m.ImportedJ:G5}   /   {m.ExportedJ:G5}");
        Data("Reservoir   in / out",$"{f.IncomingJ:G5}   /   {f.OutgoingJ:G5}");
        Data("Residual",$"{m.ResidualJ:G5}");
        Data("Min / max   °C",$"{m.MinCelsius:F2}   /   {m.MaxCelsius:F2}");
        Data("Uniform drift",mode==2?$"{drift:G5} K":"—");
        Data("Stable dt / steps",$"{f.Limit(e.Flux!,speed):G4} s   /   {steps}");
        Data("Wind reads / builds",$"{queries}   /   {e.Builds}");
        Data("Prep / step   ms",$"{prepare:F2}   /   {advance:F2}");
        Data("Map / heat rev",$"{v.GeometryRevision}   /   {v.Revision}");
        var pos=e.Center(selected);
        LabelAt(x0,407,$"({pos.X}, {pos.Y}, {pos.Z})    {f.Celsius(selected):F3} °C",18,mint);
        LabelAt(x0,436,"Face       m³/s           Air W             Conduction W",14,muted);
        for(int j=0;j<6;j++)
        {
            int i=selected*6+j;
            int y0=464+j*23;
            LabelAt(x0,y0,new[]{"−X","+X","−Y","+Y","−Z","+Z"}[j],15,mint);
            LabelAt(x0+51,y0,$"{flow[i]:G4}",14);
            LabelAt(x0+143,y0,$"{advection[i]:G4}",14);
            LabelAt(x0+247,y0,$"{conduction[i]:G4}",14);
        }
        LabelAt(x0,634,"SYNCHRONIZED T0    /    °C",15,mint);
        Map(baseline,new(x0,653),232,0);
        LabelAt(1304,680,"Same",15,muted);
        LabelAt(1304,704,"clock",15,muted);
        LabelAt(1304,744,"No flow",15,muted);
    }
    void DrawSeam()
    {
        var v=seam.Publish();
        LabelAt(382,163,"Periodic 3C control    /    16 fine subfaces    /    insulated air",23);
        LabelAt(382,207,$"{v.SimulationSeconds:F1} s     •     {axis*Math.Min(5,speed)} m/s     •     residual {v.Measure().ResidualJ:G4} J",18,mint);
        for(int j=0;j<4;j++) for(int i=0;i<8;i++)
        {
            double t=v.Sample(new(i+.5,1.5,j+.5));
            int x=382+i*116,y=261+j*116;
            DrawRect(new(x,y,116,116),Thermal(t));
            if(i>=4) DrawRect(new(x,y,116,116),tile,false,2);
            if(i>=4||i==0&&j==0)
            {
                DrawRect(new(x+12,y+32,92,38),tile);
                LabelAt(x+21,y+58,$"{t:F2} °C",16);
            }
        }
        DrawLine(new(846,242),new(846,750),mint,3);
        LabelAt(382,792,"One 4 m parent",20);
        LabelAt(866,792,"1 m leaves    /    one slice",20);
        ButtonAt(30,256,160,"Reverse",()=>axis=-axis);
        ButtonAt(30,301,160,"1 m/s",()=>speed=1);
        LabelAt(382,843,"Fixed scale from 20 to 50 °C. Opposite edges wrap. Shared step 0.1 s.",17,muted);
    }

    async void Verify(string directory)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            var frames=new List<object>();
            async Task Shot(string name,string note)
            {
                caption=note;
                var m=mode==4?seam.Publish().Measure():e.Field.Publish().Measure();
                if(!(m.AbsoluteErrorJ<.05)) throw new ArithmeticException();
                frames.Add(new{name,mode,model,axis,speed,layer,m,steps,drift});
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(rendered)
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(directory,name+".png"))!=Error.Ok) throw new IOException();
                }
            }
            void Run(int count){for(int i=0;i<count;i++) Step();}
            mode=2;inside=50;model=3;Reset();Run(10);
            if(drift>1e-6) throw new ArithmeticException();
            await Shot("uniform","01    /    Corrected flow preserves a uniform 50 °C");
            model=2;Reset();Run(10);layer=7;
            if(drift<1e-6) throw new ArithmeticException();
            await Shot("divergence","02    /    Direct A1 compresses and dilutes air near the opening");
            model=1;mode=1;speed=5;layer=0;Reset();Run(26);
            await Shot("parcel","03    /    The pulse moves east while conduction spreads it");
            mode=3;model=3;Reset();Run(16);
            await Shot("wall","04    /    The insulated wall redirects transport around its edges");
            mode=0;inside=40;axis=-1;Reset();Source(true);Run(20);Door(1);Run(24);
            await Shot("escape","05    /    Warm air exits through the west door");
            axis=1;Refresh();Run(16);
            await Shot("reversal","06    /    Wind reversal carries exterior air into the workshop");
            Source(false);double deposited=e.Field.Acquire().InjectedJ;Run(10);
            if(e.Field.Acquire().InjectedJ!=deposited) throw new ArithmeticException();
            await Shot("retained","07    /    Deposited energy remains after heater removal");
            Door(2);Door(0);
            mode=4;speed=1;Reset();Run(18);
            await Shot("seam","08    /    A coarse donor supplies sixteen fine subfaces");
            string label=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(directory,label+".json"),JsonSerializer.Serialize(frames));
            GD.Print("HEAT LAB PASS "+label);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
