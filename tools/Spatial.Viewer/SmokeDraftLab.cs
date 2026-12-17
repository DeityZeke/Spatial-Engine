using Godot;
using SpatialLab.Smoke;
using static SpatialLab.Draft.Atmosphere;
using Cache=SpatialLab.Scaling.DirectionCache;
using Stopwatch=System.Diagnostics.Stopwatch;
using System.Text.Json;

public partial class SmokeLab
{
    string scene="lower",provider="W1";
    bool draft,draftSources,windOn=true,turning,gust,onlyAir;
    double angle,windSpeed=2,actualSpeed;
    int draftTick;
    Grid? grid;
    Cache? weather;
    SpatialLab.Scaling.WebCase? shell;
    string? gridKey;
    double gridAngle;
    readonly string[] presets=["still","cross","bands","smooth","shear","shaft","sealed","lower","reverse","high","near","arch","hatch"];
    readonly string[] titles=["Still","Crosswind","Y bands","Smooth","Shear","Chimney","Sealed","Low draft","Reversal","Direct","Near layer","Arch","Roof"];
    bool WallScene=>!open&&scene!="hatch";
    bool CanGrid=>WallScene&&scene is not ("near" or "arch");
    void EndDraft()
    {
        draft=draftSources=compare=open=false;grid=null;weather=null;shell=null;
        lane=3;ports=[new(0,Surface.Ceiling,-4,-4,8)];focus=preset=0;
        LeaveWorkshop();ResetLab();VentPage();layer=0;
    }
    void DraftStart(string name,int jump=1024)
    {
        fireMode=false;heater=null;draft=workshop=true;ventPage=draftSources=turning=gust=false;
        scene=name;draftTick=focus=0;angle=0;
        open=name is "still" or "cross" or "bands" or "smooth" or "shear" or "shaft";
        windOn=name!="still";windSpeed=open?1:2;
        law=Discharge.Passive;provider="W1";
        lane=3;horizontal=false;slice=16;layer=0;
        opacity=open?.87f:.09f;exposure=1;ResetCamera();
        if(name!="hatch")radius=16.5f;
        if(open)
        {
            ResetLab();ports=[];
            if(name=="shaft")
            {
                var geo=Obstacle("shaft");
                foreach(var o in peers)o.Replace(geo);
            }
        }
        else
        {
            Jump(jump);
            if(WallScene)RemoveSelected();
            ports=WallScene?Ports(name=="lower"?"low":name):[new(0,Surface.Ceiling,-4,-4,8)];
        }
        BindDraft(open||name=="sealed"?0:name=="hatch"?1:3);
    }
    void BindDraft(int mask)
    {
        long begin=Stopwatch.GetTimestamp();
        grid=null;gridKey=null;weather=null;shell=null;
        portMask=mask;
        if(!open)
        {
            var active=ports.Where(a=>IsOpen(a.Id)).ToArray();
            foreach(var o in peers)
            {
                o.Bind(mask==0?Discharge.Sealed:Discharge.Passive,active);
                o.ObserveHatch=scene=="hatch"?0:null;
            }
        }
        AcquireDraft();reaction=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        Refresh();
    }
    void AcquireDraft()
    {
        double level=windOn?windSpeed:0;
        actualSpeed=level*(gust?.65+.35*Math.Cos(draftTick*Math.PI/80):1);
        if(CanGrid&&provider!="W1"&&windOn)
        {
            var active=ports.Where(a=>IsOpen(a.Id)).ToArray();
            if(provider=="W2")
            {
                if(gridKey!=provider)grid=new Grid(active,true);
            }
            else if(gridKey!=provider||gridAngle!=angle)
            {
                weather??=new Cache();shell??=Shell(active);
                grid=new Grid(active,false,weather.Bind(shell,16,provider=="D4"?4:2,angle,1,false));
            }
            gridKey=provider;gridAngle=angle;
        }
        foreach(var o in peers)
        {
            if(!windOn||!fireMode&&compare&&ReferenceEquals(peers[2],o)){o.Acquire(null,false);continue;}
            if(CanGrid&&provider!="W1")
                o.Acquire(new Lift(o.Support,grid!,actualSpeed*(provider=="W2"?Math.Cos(angle*Math.PI/180):1)));
            else
            {
                string kind=scene switch{"hatch"=>"roof","shaft"=>"bands","high" or "near" or "arch" or "bands" or "smooth" or "shear"=>scene,
                    _=>WallScene?"low":"constant"};
                o.Acquire(new Local(o.Support,kind,actualSpeed,angle,portMask,shelter:scene=="shaft"?20:0));
            }
        }
    }
    void UpdateDraft()
    {
        if(scene=="reverse"&&draftTick==480){angle=(angle+180)%360;AcquireDraft();}
        if(draftTick%4==0&&(turning||gust))
        {
            if(turning)angle=(angle+3)%360;
            AcquireDraft();
        }
        draftTick++;
    }
    void DraftSourcePanel()
    {
        LabelAt(32,112,"SOURCE & CAMERA",16,mint);
        LabelAt(32,151,"Use Section to add or move.",15,sub);
        LabelAt(32,180,"Switch to Wind to edit airflow.",15,sub);
        LabelAt(32,210,"Presets restore the full scene.",15,sub);
        ButtonAt(32,272,124,"Clean",()=>CleanView(true));
    }
    void DraftControls()
    {
        LabelAt(32,103,"PRESET   /   restores scene",14,sub);
        for(int i=0;i<presets.Length;i++)
        {
            int k=i;
            ButtonAt(32+130*(k%2),116+k/2*36,124,titles[k],()=>DraftStart(presets[k]),scene==presets[k]);
        }
        ButtonAt(162,332,124,"Clean   /   Esc",()=>CleanView(true));
        ButtonAt(32,378,124,windOn?"Wind on":"W0   Off",()=>{windOn=!windOn;AcquireDraft();},windOn);
        ButtonAt(162,378,124,"Reverse",()=>{angle=(angle+180)%360;AcquireDraft();});
        Adjust(415,$"Base   {windSpeed:g3} m/s",d=>{windSpeed=Math.Clamp(windSpeed+.25*d,0,8);AcquireDraft();});
        Adjust(451,$"Heading   {angle:F0}°",d=>{angle=(angle+360+15*d)%360;AcquireDraft();});
        ButtonAt(32,487,124,"Rotate",()=>turning=!turning,turning);
        ButtonAt(162,487,124,"Gust",()=>{gust=!gust;AcquireDraft();},gust);
        if(CanGrid)
        {
            string[] models=["W1","W2","D2","D4"];
            for(int i=0;i<4;i++)
            {
                string model=models[i];
                ButtonAt(32+i*65,529,58,model,()=>{provider=model;AcquireDraft();},model==provider);
            }
        }
        else LabelAt(32,551,"W1   /   prescribed",15,mint);
        if(WallScene)
        {
            ButtonAt(32,566,124,"West",()=>BindDraft(portMask^1),IsOpen(0));
            ButtonAt(162,566,124,"East",()=>BindDraft(portMask^2),IsOpen(1));
        }
        else if(scene=="hatch")ButtonAt(32,566,254,"Hatch",()=>BindDraft(portMask^1),IsOpen(0));
        if(!open)
        {
            ButtonAt(32,604,124,"Jump 128",()=>DraftStart(scene,128));
            ButtonAt(162,604,124,"Jump 1024",()=>DraftStart(scene));
        }
        if(scene=="hatch")LabelAt(32,670,"Upper air   /   X projection",15,sub);
        else
        {
        ButtonAt(32,650,124,"Air only",()=>{onlyAir=!onlyAir;layer=7;},onlyAir);
        ButtonAt(162,650,124,horizontal?"Plan":"Section",()=>{horizontal=!horizontal;layer=7;});
        }
        ButtonAt(32,690,254,compare?"Exit sync  •  reset":"Sync + W0   •   reset",()=>{
            compare=!compare;DraftStart(scene);layer=compare?6:0;},compare);
        Adjust(734,$"Opacity   {opacity:F2}",d=>opacity=Math.Clamp(opacity+.02f*d,.01f,2));
        Adjust(772,$"Exposure   {exposure:F1}",d=>exposure=Math.Clamp(exposure+.1f*d,.2f,2));
        ButtonAt(32,815,254,"Sources & camera",()=>draftSources=true);
        LabelAt(32,880,WallScene?"+X = east    /    180° = west":"Y bands use a speed multiplier",14,sub);
    }
    void DraftInfo()
    {
        LabelAt(1106,747,$"{(windOn?provider:"W0")}    /    {actualSpeed:F2}    •    {angle:F0}°",17,mint);
        LabelAt(1106,776,$"Face samples   {f.Samples:N0} total",15,sub);
        if(WallScene)
        {
            double west=0,east=0;
            if(v.Ventilation is {} air)foreach(var a in air.Outlets)
                if(a.Opening.Id==0)west=a.Rate;else east=a.Rate;
            LabelAt(1106,804,$"West   {west:g4}    East   {east:g4} U/s",15,amber);
            LabelAt(1106,835,provider switch{"W2"=>"Balanced    •    X component","W1"=>"Prescribed    •    X component",_=>"Raw wind   /   divergence risk"},15,sub);
            LabelAt(1106,871,scene=="reverse"?"Auto reversal at +12 s":"Use Wind tab to inspect flow",15,sub);
        }
        else
        {
            LabelAt(1106,808,$"Preset    /    {scene}",16,amber);
            LabelAt(1106,840,"Air vectors at 0.5 m spacing",15,sub);
            LabelAt(1106,873,"Wind tab    /    Esc exits clean",15,sub);
        }
    }
    void DraftVectors()
    {
        if(scene=="hatch")
        {
            SupplyDiagram();
            if(f.Drift is {} air)
                for(int j=0;j<4;j++)for(int i=0;i<8;i++)
                {
                    Site p=new(i*4-16,32+4*j,0);
                    Vector2 dir=new((float)air.Normal(p,0,1,1),0);
                    if(dir.Length()<.01f)continue;
                    Vector2 at=new(370+i*52,370-j*52),s=dir.Normalized();
                    DrawLine(at-s*16,at+s*16,panel,5);
                    DrawLine(at-s*16,at+s*16,mint,2);
                    DrawLine(at+s*16,at+s*10+Vector2.Up*4,mint,2);
                    DrawLine(at+s*16,at+s*10+Vector2.Down*4,mint,2);
                }
            return;
        }
        if(!onlyAir)Slice(v,X,Y,S,1);
        else foreach(var cell in v.Cells)
        {
            int cut=horizontal?cell.P.Y:cell.P.Z+16;
            if(slice<cut||slice>=cut+(horizontal?cell.Height:cell.H))continue;
            int h=horizontal?cell.H:cell.Height;
            DrawRect(new(X+(cell.P.X+16)*S,Y+(32-(horizontal?cell.P.Z+16:cell.P.Y)-h)*S,cell.H*S,h*S),slate);
        }
        if(f.Drift is {} flow)
        for(int i=1;i<32;i+=2)for(int j=1;j<32;j+=2)
        {
            Site p=horizontal?new(i-16,slice,j-16):new(i-16,j,slice-16);
            if(v.Read(p,out _)!=Coverage.Air)continue;
            Vector2 vel=new((float)flow.Normal(p,0,1,1),-(float)flow.Normal(p,horizontal?2:1,1,1));
            float length=vel.Length();
            if(length<.002f)
            {
                double normal=flow.Normal(p,horizontal?1:2,1,1);
                if(Math.Abs(normal)>.002)DrawCircle(new(X+i*S,Y+(32-j)*S),4,normal>0?mint:amber);
                continue;
            }
            Vector2 dir=vel/length,mid=new(X+i*S,Y+(32-j)*S);
            Vector2 b=mid+dir*(float)(18*length/(.6+length)),a=2*mid-b;
            foreach(float weight in new[]{5f,2.5f})
            {
                Color c=weight==5?panel:vel.X>=0?mint:amber;
                DrawLine(a,b,c,weight);
                DrawLine(b,b-dir*6+dir.Orthogonal()*4,c,weight);
                DrawLine(b,b-dir*6-dir.Orthogonal()*4,c,weight);
            }
        }
        if(WallScene&&!horizontal)foreach(var p in ports)
        {
            int x=p.Id==0?X:X+736;
            DrawLine(new(x,Y+(32-p.U)*S),new(x,Y+(32-p.U-p.Size)*S),IsOpen(p.Id)?mint:amber,6);
        }
    }
    async void VerifyDraft(string path)
    {
        try
        {
            bool render=DisplayServer.GetName()!="headless";
            string tag=render?"rendered":"headless";
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            long start=Stopwatch.GetTimestamp();
            List<object> rows=[],costs=[];
            async System.Threading.Tasks.Task Frame(string file="")
            {
                process.Refresh();
                if(process.PeakWorkingSet64>3900L<<20||GC.GetTotalAllocatedBytes()>250L<<30||
                    Stopwatch.GetElapsedTime(start).TotalMinutes>=29)throw new InvalidOperationException("Lab limit");
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!render)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                if(file=="")return;
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(path,file+".png"))!=Error.Ok)throw new IOException();
            }
            void Click(float x,float y)
            {
                using var input=new InputEventMouseButton{Position=new(x,y),Pressed=true,ButtonIndex=MouseButton.Left};
                testing=false;_GuiInput(input);testing=true;
            }
            await Frame();await Frame();
            Click(670,35);
            if(!playing)throw new Exception("Play");
            testing=false;for(int i=0;i<8;i++)_Process(.025);testing=true;Click(670,35);
            if(playing||draftTick!=8)throw new Exception("Clock");
            Click(785,35);if(draftTick!=9)throw new Exception("Step");
            Click(50,390);if(f.Drift!=null)throw new Exception("W0");
            Click(50,390);Click(190,390);
            if(angle!=180)throw new Exception("Turn");
            Click(50,578);Step();
            if(portMask!=2)throw new Exception("Door");
            Click(50,578);Click(110,538);Step();
            if(provider!="W2")throw new Exception("W2");
            Click(175,538);Step();Click(245,538);Step();
            if(provider!="D4")throw new Exception("D4");
            Click(50,615);await Frame();
            if(Math.Abs(f.Seconds-128)>1e-6)throw new Exception("Jump");
            Click(50,496);Click(180,496);Advance(8);
            if(angle==0||!gust)throw new Exception("Gust");
            Click(50,701);await Frame();Advance(40);await Frame("compare");
            if(!compare||peers[2].Drift!=null||peers[3].Drift==null)throw new Exception("Match");
            compare=false;
            foreach(var name in new[]{"still","cross","bands","smooth","shear","shaft","sealed","lower","reverse","high","near","arch","hatch"})
            {
                DraftStart(name);
                int[] targets=name=="reverse"?[480,481,560]:name=="shaft"?[80,160,300]:
                    name is "high" or "lower" or "arch" or "near"?[40,480]:
                    name=="sealed"?[1]:[40,120];
                foreach(int ticks in targets)
                {
                    while(draftTick<ticks)
                    {
                        Advance(Math.Min(ticks-draftTick,24));
                        if(stage!="")throw new Exception(stage);
                    }
                    if(Math.Abs(v.Ledger.Residual)>1e-6)throw new Exception("Ledger");
                    var label=$"{name}-{ticks:D3}";
                    rows.Add(new{label,scene,draftTick,angle,f.Seconds,f.Records,v.Ledger,f.CurrentRate});
                    layer=0;await Frame(label);
                    layer=1;await Frame(label+"-raw");
                    layer=7;await Frame(label+"-air");
                    if(name=="shaft"&&ticks==80)RemoveSelected();
                }
            }
            DraftStart("high");Advance(80);
            foreach(int k in new[]{0,1,7})
            {
                layer=k;await Frame();
                var draws=new double[16];var elapsed=new double[16];
                for(int i=0;i<16;i++)
                {
                    Step();long a=Stopwatch.GetTimestamp();await Frame();
                    elapsed[i]=Stopwatch.GetElapsedTime(a).TotalMilliseconds;draws[i]=drawMs;
                }
                costs.Add(new{k,draws,elapsed});
            }
            onlyAir=true;await Frame("air");CleanView(true);await Frame("clean");CleanView(false);
            EndDraft();Step();if(draft||!ventPage)throw new Exception("6B");
            File.WriteAllText(Path.Combine(path,tag+".json"),JsonSerializer.Serialize(rows));
            File.WriteAllText(Path.Combine(path,tag+"-cost.json"),JsonSerializer.Serialize(new{costs,
                process.PeakWorkingSet64,bytes=GC.GetTotalAllocatedBytes(),elapsed=Stopwatch.GetElapsedTime(start).TotalSeconds}));
            GD.Print("DRAFT PASS "+tag);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
