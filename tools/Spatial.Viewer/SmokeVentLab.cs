using Godot;
using SpatialLab.Smoke;
using System.Text.Json;
using Stopwatch=System.Diagnostics.Stopwatch;

public partial class SmokeLab
{
    bool workshop,ventPage,clean;
    float exposure=1;
    double reaction;
    int portMask,focus,preset;
    Discharge law=Discharge.Passive;
    Aperture[] ports=[new(0,Surface.Ceiling,-4,-4,8)];
    void VentPage()
    {
        ventPage=!ventPage;
        if(workshop)return;
        workshop=true;
        if(open||lane is 2 or >3||compare){open=compare=false;lane=3;ResetLab();}
        opacity=.14f;ResetCamera();
    }
    void LeaveWorkshop()
    {
        if(!workshop)return;
        ventPage=workshop=false;opacity=.84f;ResetCamera();
        if(layer==7)layer=0;
    }
    bool IsOpen(int i)=>(portMask&(1<<i))!=0;
    Vector4 Marker(int i)
    {
        if(i>=ports.Length)return default;
        var p=ports[i];
        return new(p.U/4f,p.V/4f,p.Size/4f,(p.Face==Surface.Ceiling?1:p.Face==Surface.East?2:3)*(IsOpen(i)?1:-1));
    }
    Outlet SelectedFlow()
    {
        if(v.Ventilation is {} air)foreach(var p in air.Outlets)if(p.Opening.Id==focus)return p;
        return default;
    }
    void Jump(int seconds)
    {
        ResetLab();
        for(int i=0;i<peers.Count;i++)
        {
            int model=compare?(i==2?3:i):lane;
            using var stream=typeof(SmokeLab).Assembly.GetManifestResourceStream($"C{model}-{seconds}.br")!;
            peers[i]=SmokeField.LoadStart(stream);
            peers[i].AuditEnabled=overlays;
        }
        f=peers[compare?lane:0];history.Clear();Refresh();
    }
    void Rebind(int mask)
    {
        var requested=ports.Where(p=>(mask&(1<<p.Id))!=0).ToArray();
        long t=Stopwatch.GetTimestamp();
        for(int i=0;i<peers.Count;i++)
        {
            var model=i!=2?law:law==Discharge.Passive?Discharge.Local:Discharge.Passive;
            peers[i].Bind(mask==0?Discharge.Sealed:model,requested);
            peers[i].ObserveHatch=focus;
        }
        reaction=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        portMask=mask;stage="";Refresh();
    }
    void LayoutPorts(int i)
    {
        preset=i;focus=0;
        ports=i switch
        {
            0=>[new(0,Surface.Ceiling,-4,-4,8)],
            1=>[new(0,Surface.Ceiling,8,-2,4)],
            2 or 3=>[new(0,Surface.East,i==2?27:2,-2,4)],
            4=>[new(0,Surface.Ceiling,-10,-2,4),new(1,Surface.Ceiling,6,-2,4)],
            _=>[new(0,Surface.East,27,-2,4),new(1,Surface.East,2,-2,4)]
        };
        Rebind((1<<ports.Length)-1);
    }
    void MovePort(int u,int z,int size)
    {
        int min=ports[focus].Face==Surface.Ceiling?-16:0;
        var p=ports[focus] with{U=Math.Clamp(u,min,min+32-size),V=Math.Clamp(z,-16,16-size),Size=size};
        if(ports.Any(b=>b.Id!=focus&&p.U<b.U+b.Size&&b.U<p.U+size&&p.V<b.V+b.Size&&b.V<p.V+size))
        {stage="Overlapping apertures • edit rejected";return;}
        ports[focus]=p;Rebind(portMask);
    }
    void CleanView(bool value)
    {
        clean=value;layer=0;
        cloud.Position=value?new(255,0):square.Position;
        cloud.Size=value?new(930,930):square.Size;QueueRedraw();
    }
    public override void _Input(InputEvent ev)
    {
        if(clean&&ev is InputEventKey {Keycode:Key.Escape,Pressed:true})
        {CleanView(false);GetViewport().SetInputAsHandled();}
    }
    void VentControls()
    {
        LabelAt(32,103,"WORKSHOP   /   reset on change",14,sub);
        foreach(int i in new[]{0,1,3})
            ButtonAt(32+(i==3?2:i)*87,118,80,$"C{i}",()=>SelectLane(i),lane==i);
        ButtonAt(32,156,254,compare?"Exit sync   •   reset":"Sync C0 / C1 / C3 + alt   •   reset",()=>{
            compare=!compare;ResetLab();layer=compare?6:0;},compare);
        LabelAt(32,215,"JUMP   /   sealed start",14,sub);
        ButtonAt(32,229,124,"128 s",()=>Jump(128));ButtonAt(162,229,124,"1,024 s",()=>Jump(1024));
        ButtonAt(32,283,124,"V1   Passive",()=>{law=Discharge.Passive;Rebind(portMask);},law==Discharge.Passive);
        ButtonAt(162,283,124,"V2   Local",()=>{law=Discharge.Local;Rebind(portMask);},law==Discharge.Local);
        LabelAt(32,347,"OPEN PRESET",14,sub);
        string[] names=["Roof","Offset","High wall","Low wall","Twin roof","High + low"];
        for(int i=0;i<6;i++)
        {
            int k=i;ButtonAt(32+i%2*130,360+i/2*38,124,names[i],()=>LayoutPorts(k),preset==i&&portMask!=0);
        }
        ButtonAt(32,474,254,"Seal all",()=>Rebind(0),portMask==0);
        var p=ports[focus];
        ButtonAt(32,526,124,$"Edit   {focus+1} / {ports.Length}   ›",()=>{
            focus=(focus+1)%ports.Length;
            foreach(var o in peers)o.ObserveHatch=focus;
        });
        ButtonAt(162,526,124,IsOpen(focus)?"Open":"Closed",()=>Rebind(portMask^(1<<focus)),IsOpen(focus));
        Adjust(564,$"Edge   {p.Size/4d:g} m",d=>{
            int size=Math.Clamp(d>0?p.Size*2:p.Size/2,1,8),shift=p.Size/2-size/2;
            MovePort(p.U+shift,p.V+shift,size);});
        Adjust(602,$"{(p.Face==Surface.Ceiling?"X":"Y")} start   {p.U/4d:g} m",d=>MovePort(p.U+d,p.V,p.Size));
        Adjust(640,$"Z start   {p.V/4d:g} m",d=>MovePort(p.U,p.V+d,p.Size));
        ButtonAt(32,686,254,"Stop all sources",()=>{foreach(var id in sources.Keys.ToArray()){selected=id;RemoveSelected();}});
        Adjust(735,$"Opacity    {opacity:F2}",d=>opacity=Math.Clamp(opacity+.02f*d,.02f,2));
        Adjust(773,$"Exposure   {exposure:F1}",d=>exposure=Math.Clamp(exposure+.1f*d,.2f,2));
        ButtonAt(32,815,254,"Clean view    /    Esc to return",()=>CleanView(true));
        LabelAt(32,881,"Use Sources for placement & decay",14,sub);
    }
    void SupplyDiagram()
    {
        var p=ports[focus];var flow=f.Supply;
        int z=p.V+p.Size/2;
        LabelAt(345,161,$"RAW   /   Z = {(z+.5)/4:g} m",16,sub);
        const int x0=344,y0=190,s=13;
        for(int y=0;y<48;y++)for(int x=0;x<32;x++)
        {
            var a=new Site(x-16,y,z);
            double c=y>=32?v.Ventilation?.Concentration(a)??0:v.Read(a,out var cell)==Coverage.Air?cell.Concentration:0;
            DrawRect(new(x0+x*s,y0+(47-y)*s,s,s),ScaleColor(c));
        }
        DrawLine(new(x0,y0+16*s),new(x0+32*s,y0+16*s),sub,2);
        foreach(var b in ports)if(z>=b.V&&z<b.V+b.Size)
        {
            Vector2 start=b.Face==Surface.Ceiling?new(x0+(16+b.U)*s,y0+16*s):new(x0+32*s,y0+(48-b.U)*s);
            DrawLine(start,start+(b.Face==Surface.Ceiling?Vector2.Right:Vector2.Up)*b.Size*s,IsOpen(b.Id)?mint:amber,5);
        }
        LabelAt(787,161,$"OUTLET   {focus+1}     /     U/s",16,mint);
        LabelAt(788,201,$"Net crossing    {SelectedFlow().Rate:G5}",17);
        if(p.Face!=Surface.Ceiling){LabelAt(788,249,"Wall → clean reservoir",17,amber);return;}
        LabelAt(788,247,"Roof plan   /   top 25 cm",15,sub);
        foreach(var c in v.Cells)if(c.P.Y+c.Height==32)
            DrawRect(new(790+8*(c.P.X+16),268+8*(c.P.Z+16),8*c.H,8*c.H),ScaleColor(c.Concentration));
        Vector2 center=new(790+8*(p.U+16)+4*p.Size,268+8*(p.V+16)+4*p.Size);
        DrawRect(new(center-Vector2.One*(4*p.Size),Vector2.One*(8*p.Size)),IsOpen(focus)?mint:amber,false,2);
        void Arrow(Vector2 pos,Vector2 dir,double q,double max,float len)
        {
            if(Math.Abs(q)<1e-10)return;
            dir*=Math.Sign(q);
            var a=pos-dir*(float)(len*Math.Abs(q/max)/2);var b=2*pos-a;
            Color col=q>0?mint:amber;
            DrawLine(a,b,panel,6);
            foreach(int sign in new[]{-1,1})DrawLine(b,b-dir*7+dir.Orthogonal()*sign*4,panel,6);
            DrawLine(a,b,col,3);
            foreach(int sign in new[]{-1,1})DrawLine(b,b-dir*7+dir.Orthogonal()*sign*4,col,2);
        }
        double[] side=[flow.West,flow.East,flow.North,flow.South];
        Vector2[] dirs=[Vector2.Right,Vector2.Left,Vector2.Down,Vector2.Up];
        for(int i=0;i<4;i++)
        {
            float d=Math.Min(38,(dirs[i].X!=0?128+(center.X-918)*dirs[i].X:128+(center.Y-396)*dirs[i].Y)-4*p.Size);
            if(d>8)Arrow(center-dirs[i]*(4*p.Size+d/2),dirs[i],side[i],side.Max(Math.Abs),d);
        }
        float cx=x0+(p.U+16)*s+p.Size*s*.5f;
        double outflow=flow.Through-flow.Back,max=Math.Max(Math.Abs(flow.Below),Math.Abs(outflow));
        Arrow(new(cx,344),Vector2.Up,outflow,max,76);
        Arrow(new(cx,460),Vector2.Up,flow.Below,max,76);
        int row=570;
        void Item(string name,double q){LabelAt(790,row,name,16,sub);LabelAt(940,row,$"{q:G5}",16);row+=34;}
        Item("Side net",side.Sum());Item("Below net",flow.Below);Item("Gross in",flow.Incoming);
        Item("Return",flow.Returning);Item("Through",flow.Through);Item("Back",flow.Back);Item("Prior mean c",flow.Mean);
    }
    async void VerifyVent(string path)
    {
        try
        {
            bool render=DisplayServer.GetName()!="headless";
            string tag=render?"rendered":"headless";
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            long start=Stopwatch.GetTimestamp();
            List<object> rows=[],cost=[];
            async System.Threading.Tasks.Task Frame(string name="")
            {
                process.Refresh();
                if(process.PeakWorkingSet64>3900L<<20||GC.GetTotalAllocatedBytes()>250L<<30||
                    Stopwatch.GetElapsedTime(start).TotalMinutes>=29)throw new InvalidOperationException("Lab limit");
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!render)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(name=="")return;
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(path,name+".png"))!=Error.Ok)throw new IOException();
            }
            void Click(float x,float y)
            {
                using var input=new InputEventMouseButton{Position=new(x,y),Pressed=true,ButtonIndex=MouseButton.Left};
                testing=false;_GuiInput(input);testing=true;
            }
            await Frame();await Frame();
            Click(670,35);
            if(!playing)throw new Exception("Play");
            testing=false;for(int i=0;i<10;i++)_Process(.025);testing=true;
            Click(670,35);
            if(playing||Math.Abs(f.Seconds-.25)>1e-7)throw new Exception("Pause");
            Click(50,169);await Frame();
            Click(50,241);Click(50,448);Step();await Frame("paired");
            if(!compare||peers.Any(o=>o.RequestedTiles!=32||o.Seconds<128))throw new Exception("Pair");
            Click(50,540);Click(190,540);Step();
            if(peers.Any(o=>o.RequestedTiles!=16))throw new Exception("Individual");
            Click(215,578);Click(265,620);Click(265,650);Click(50,406);Step();
            if(f.WallExit<=0)throw new Exception("Wall");
            Click(50,169);await Frame();
            Click(50,374);Click(50,490);Click(190,241);await Frame();
            if(portMask!=0||Math.Abs(v.Seconds-1024)>1e-7||Math.Abs(v.RoomQuantity-2048)>1e-6)throw new Exception($"Jump {v.Seconds:R} {v.RoomQuantity:R} {portMask}");
            layer=0;await Frame("sealed");
            foreach(int model in new[]{1,2})
            {
                Jump(1024);layer=0;await Frame();
                Click(model==1?50:185,296);Click(50,374);
                int tick=0;
                foreach(int target in new[]{1,40,120,640,2560,2600,3200,3320,6400})
                {
                    while(tick<target){int n=Math.Min(24,target-tick);Advance(n);tick+=n;}
                    if(Math.Abs(v.Ledger.Residual)>1e-6||target is 2600 or 3200&&f.CurrentRate!=0)
                        throw new InvalidOperationException("Ledger / seal");
                    rows.Add(new{model,tick,v.Seconds,v.RoomQuantity,outside=v.Ventilation?.Inventory,
                        v.Ledger.Escaped,f.CurrentRate,f.Supply,depth,f.Records});
                    string file=$"v{model}-{tick:D4}";
                    layer=0;await Frame(file);
                    layer=7;await Frame(file+"-supply");
                    if(target==640)RemoveSelected();
                    if(target==2560)Rebind(0);
                    if(target==3200)Rebind(1);
                }
            }
            Jump(1024);LayoutPorts(0);Advance(120);CleanView(true);await Frame("clean");CleanView(false);
            foreach(int k in new[]{0,7,2,0})
            {
                layer=k;overlays=cost.Count!=3;f.AuditEnabled=overlays;
                await Frame();
                var draw=new double[16];var elapsed=new double[16];
                for(int i=0;i<16;i++)
                {
                    Step();long a=Stopwatch.GetTimestamp();await Frame();
                    elapsed[i]=Stopwatch.GetElapsedTime(a).TotalMilliseconds;draw[i]=drawMs;
                }
                cost.Add(new{k,overlays,draw,elapsed});
            }
            File.WriteAllText(Path.Combine(path,tag+".json"),JsonSerializer.Serialize(rows));
            File.WriteAllText(Path.Combine(path,tag+"-cost.json"),JsonSerializer.Serialize(new{cost,
                process.PeakWorkingSet64,bytes=GC.GetTotalAllocatedBytes(),elapsed=Stopwatch.GetElapsedTime(start).TotalSeconds}));
            GD.Print("VENT PASS "+tag);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
