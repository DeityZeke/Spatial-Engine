using Godot;
using SpatialLab;
using SpatialLab.Smoke;
using SpatialLab.Draft;
using static SpatialLab.Draft.Atmosphere;
using System.Text.Json;
using Stopwatch=System.Diagnostics.Stopwatch;

public partial class SmokeLab
{
    bool fireMode,emitFire,heatFire,influence,mix,scripted;
    Fire? heater;
    int thermalPitch,heatDisplay;
    double power,smokeRate,heatMs,smokeMs,airMs,capture,oldEast,oldWest;
    int fx,fy,fz;
    string fireCase="",climate="real";
    readonly string[] fireScenes=["Fireplace","Draft first","Inside","Speed sweep","Hot","Cooled","Chimney","Y bands",
        "Extinguish","Shear","Accumulated","Roof"];
    readonly Vector3[] tracers=new Vector3[64];
    DomainPoint FlamePoint=>new((fx+.5)*.25,(fy+.5)*.25,(fz+.5)*.25);
    void FireStart(string name)
    {
        fireMode=draft=workshop=true;
        fireCase=name;scripted=name is "Fireplace" or "Speed sweep" or "Extinguish" or "Chimney";
        scene=name switch{"Chimney"=>"shaft","Y bands"=>"bands","Roof"=>"hatch",_=>"lower"};
        open=scene is "shaft" or "bands";
        layer=focus=heatDisplay=draftTick=fx=fz=0;
        lane=3;provider="W1";law=Discharge.Passive;
        fy=name is "Inside" or "Speed sweep" or "Shear"?5:1;
        climate=name switch{"Hot"=>"hot","Cooled"=>"cold",_=>"real"};
        mix=name=="Shear";influence=true;
        windOn=name!="Fireplace";angle=0;windSpeed=open?1:name=="Shear"?8:name=="Accumulated"?2:4;
        horizontal=draftSources=ventPage=turning=gust=onlyAir=wire3d=placing=adding=false;
        overlays=true;filter=0;slice=16;opacity=name is "Accumulated" or "Roof"?.09f:.87f;
        exposure=1;ResetCamera();if(scene!="hatch")radius=16.5f;
        heatMs=smokeMs=airMs=capture=oldEast=oldWest=0;
        power=40;smokeRate=2;thermalPitch=0;
        if(name is "Accumulated" or "Roof")Jump(1024);else ResetLab();
        if(scene=="shaft")
        {
            var walls=Obstacle("shaft");
            foreach(var owner in peers)owner.Replace(walls);
        }
        ports=scene=="hatch"?[new(0,Surface.Ceiling,-4,-4,8)]:open?[]:Ports("low");
        BindDraft(open||name=="Fireplace"?0:scene=="hatch"?1:3);
        heater=new(thermalPitch,FlamePoint);
        emitFire=name is not ("Fireplace" or "Accumulated" or "Draft first" or "Roof");
        heatFire=emitFire&&climate=="real";
        if(name=="Speed sweep")windSpeed=1;
        for(int i=0;i<tracers.Length;i++)tracers[i]=new((i%16+.5f)*.5f-4,1.125f+i/16*.25f,0);
        SetFire();AirChange();Refresh();
    }
    void SetFire()
    {
        SetEmitter(new(fx,fy,fz,smokeRate,emitFire));
        heater!.Control(FlamePoint,heatFire?1000*power:0);
        ReadHeat();
    }
    void ReadHeat()
    {
        SmokeTemperature air=climate=="real"?heater!.Reading:new Climate(climate);
        foreach(var o in peers)
        {
            o.ObserveTemperature(influence&&!(compare&&o==peers[2])?air:null);
            o.ShearMixing=mix;
        }
    }
    void AirChange()
    {
        long t=Stopwatch.GetTimestamp();AcquireDraft();airMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }
    void BeforeBurn()
    {
        if(!scripted||draftTick%40!=0)return;
        int t=draftTick/40;
        if(fireCase=="Speed sweep"&&t%3==0)
        {
            windSpeed=Math.Min(12,1+t/3*2);AirChange();
        }
        if(fireCase is "Extinguish" or "Chimney"&&t==6){heatFire=emitFire=false;SetFire();}
        if(fireCase!="Fireplace")return;
        switch(t)
        {
            case 1:heatFire=emitFire=true;SetFire();break;
            case 13:windOn=true;windSpeed=2;AirChange();break;
            case 14:BindDraft(1);break;
            case 15:case 26:BindDraft(3);break;
            case 18:windSpeed=8;AirChange();break;
            case 21:heatFire=emitFire=false;SetFire();break;
            case 24:BindDraft(0);break;
            case 28:angle=180;AirChange();break;
        }
    }
    void AfterBurn(long start)
    {
        smokeMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        capture+=Math.Cos(angle*Math.PI/180)<0?f.WestExport-oldWest:f.EastExport-oldEast;
        oldWest=f.WestExport;oldEast=f.EastExport;
        if(draftTick%4==0)
        {
            long a=Stopwatch.GetTimestamp();
            heater!.Advance();heater.Publish();ReadHeat();
            heatMs=Stopwatch.GetElapsedTime(a).TotalMilliseconds;
        }
        if(f.Drift is not {} flow)return;
        for(int i=0;i<tracers.Length;i++)
        {
            var p=tracers[i];
            Site cell=new((int)Math.Floor(p.X*4),(int)Math.Floor(p.Y*4),(int)Math.Floor(p.Z*4));
            float U(int a)=>(float)flow.Normal(cell,a,1,1);
            p+=new Vector3(U(0),U(1),U(2))*.025f;
            if(p.X is < -4 or >=4||p.Y is <0 or >=8||p.Z is < -4 or >=4)
                p=new(p.X<0?3.99f:-3.99f,1.125f+i/16*.25f,0);
            tracers[i]=p;
        }
    }
    void DrawTracers()
    {
        if(scene is "shaft" or "hatch"||!windOn)return;
        foreach(var p in tracers)DrawCircle(new(X+92*(4+p.X),Y+92*(8-p.Y)),3,ink);
    }
    void FireControls()
    {
        LabelAt(32,103,"FIRE    /    restores scene",14,sub);
        for(int i=0;i<fireScenes.Length;i++)
        {
            var name=fireScenes[i];
            ButtonAt(32+130*(i%2),114+i/2*35,124,name,()=>FireStart(name),name==fireCase);
        }
        void Pair(int y,string a,string b,Action first,Action second,bool left=false,bool rightOn=false)
        {
            ButtonAt(32,y,124,a,first,left);ButtonAt(162,y,124,b,second,rightOn);
        }
        Pair(330,emitFire?"Smoke on":"Smoke off",heatFire?"Heat on":"Heat off",
            ()=>{emitFire=!emitFire;SetFire();},()=>{heatFire=!heatFire;SetFire();},emitFire,heatFire);
        Adjust(366,$"Smoke   {smokeRate:g3} U/s",d=>{smokeRate=Math.Clamp(smokeRate+d*.5,.5,20);SetFire();});
        Adjust(402,$"Heat   {power} kW",d=>{power=Math.Clamp(power+d*10,10,200);SetFire();});
        int limit=scene=="shaft"?3:15;
        Adjust(438,$"X   {fx*.25:g3} m",d=>{fx=Math.Clamp(fx+d,-limit,limit);SetFire();});
        Adjust(474,$"Y   {(fy+.5)*.25:g4} m",d=>{fy=Math.Clamp(fy+d,0,31);SetFire();});
        Adjust(510,$"Z   {fz*.25:g3} m",d=>{fz=Math.Clamp(fz+d,-limit,limit);SetFire();});
        Pair(546,windOn?"Wind on":"Wind off","Reverse",()=>{windOn=!windOn;AirChange();},()=>{angle=(angle+180)%360;AirChange();},windOn);
        Adjust(582,$"Wind   {windSpeed:g3} m/s",d=>{windSpeed=Math.Clamp(windSpeed+d*.5,0,16);AirChange();});
        if(WallScene)Pair(618,"Door","Window",()=>BindDraft(portMask^1),()=>BindDraft(portMask^2),IsOpen(0),IsOpen(1));
        else if(scene=="hatch")ButtonAt(32,618,254,"Hatch",()=>BindDraft(portMask^1),IsOpen(0));
        else if(scene!="shaft")Pair(618,"Bands","Constant",()=>{scene="bands";AirChange();},()=>{scene="cross";AirChange();},scene=="bands",scene=="cross");
        else LabelAt(32,641,"Sheltered to 5 m",15,sub);
        Pair(654,influence?"H1   Thermal":"H0   Intrinsic","Shear mix",()=>{influence=!influence;ReadHeat();},()=>{mix=!mix;ReadHeat();},influence,mix);
        Pair(690,"Input   "+climate,heatDisplay==0?"Air °C":heatDisplay==1?"Gradient":"Rise",
            ()=>{climate=climate=="real"?"hot":climate=="hot"?"cold":"real";ReadHeat();layer=4;},
            ()=>{heatDisplay=(heatDisplay+1)%3;layer=4;});
        Pair(726,"Extinguish","Jump +3 s",()=>{emitFire=heatFire=scripted=false;SetFire();},()=>{Pause();Advance(120);});
        Pair(762,compare?"Exit sync":"Sync H0 / H1",scripted?"Script on":"Manual",
            ()=>{compare=!compare;FireStart(fireCase);layer=compare?6:0;},()=>scripted=!scripted,compare,scripted);
        if(WallScene)Pair(798,"W1   Stream","W2   Balance",()=>{provider="W1";AirChange();},()=>{provider="W2";AirChange();},provider=="W1",provider=="W2");
        else Adjust(798,$"Heading   {angle:F0}°",d=>{angle=(angle+360+d*15)%360;AirChange();});
        Adjust(834,$"Opacity   {opacity:F2}",d=>opacity=Math.Clamp(opacity+d*.05f,.01f,2));
        LabelAt(32,890,"Heat tab    /    wheel moves cut",14,sub);
    }
    void FireInfo()
    {
        var p=FlamePoint;
        double c=f.Temperature?.Sample(p.X,p.Y,p.Z)??20;
        v.Read(new(fx,fy+1,fz),out var donor);
        double rise=f.Rise*SmokeField.Influence(c)/(1+donor.Concentration/1.5);
        LabelAt(1105,735,$"Fire   {heater!.Watts/1000:F0} kW    •    {heater.Reading.Count} heat cells",16,amber);
        LabelAt(1105,760,$"Air   {heater.Reading.Sample(p.X,p.Y,p.Z):F1} °C    /    {climate} ×{SmokeField.Influence(c):F2}",15);
        LabelAt(1105,785,$"Rise   {rise:F2}    /    wind X   {f.Drift?.Normal(new(fx,fy,fz),0,1,1)??0:F2} m/s",15);
        LabelAt(1105,810,WallScene&&fireCase!="Accumulated"?$"Captured   {capture/Math.Max(.00001,v.Ledger.Emitted):P2}   •   {capture:G4} U":$"Exported    {v.Ledger.Escaped:G5} U",16,mint);
        LabelAt(1105,835,$"Smoke   {smokeMs:F2}   /   heat   {heatMs:F3} ms",15,sub);
        LabelAt(1105,860,$"Wind bind   {airMs:F3} ms    •    {angle:F0}°",15,sub);
        LabelAt(1105,885,$"Heat ledger   {heater.Reading.Balance.ResidualJ:E2} J",15,sub);
    }
    void HeatSlice()
    {
        var reading=heater!.Reading;
        var input=climate=="real"?(SmokeTemperature)reading:new Climate(climate);
        for(int x=-16;x<16;x++)for(int y=0;y<32;y++)
        {
            double a=(x+.5)*.25,b=(y+.5)*.25,c=(slice-15.5)*.25;
            double T(double dx,double dy)=>input.Sample(Math.Clamp(a+dx,-3.99,3.99),Math.Clamp(b+dy,.01,7.99),c)??20;
            double t=T(0,0);
            var site=new Site(x,y,slice-16);
            if(v.Read(site,out var cell)!=SpatialLab.Smoke.Coverage.Air)continue;
            v.Read(site.Shift(1,1),out var above);
            double value=heatDisplay switch{
                1=>Math.Sqrt(Math.Pow(T(.5,0)-T(-.5,0),2)+Math.Pow(T(0,.5)-T(0,-.5),2))/20,
                2=>f.Rise*(influence?SmokeField.Influence(t):1)/(1+above.Concentration/1.5)/3,
                _=>(t-20)/80};
            var rect=new Rect2(X+(x+16)*S,Y+(31-y)*S,S,S);
            DrawRect(rect,value<0?panel.Lerp(blue,(float)Math.Min(1,-value)):panel.Lerp(amber,(float)Math.Min(1,value)));
            if(cell.Mass>0)DrawCircle(rect.GetCenter(),(float)Math.Clamp(Math.Log(1+cell.Concentration)*3,1,9),mint);
            if(cell.P.X==x&&cell.P.Y==y)
                DrawRect(new(rect.Position.X,rect.End.Y-cell.Height*S,S*cell.H,S*cell.Height),new Color(mint,.23f),false,1);
        }
        if(climate=="real")
        for(int i=0;i<8;i++)for(int j=0;j<8;j++)
        {
            int pitch=reading.Pitch(new(i-3.5,j+.5,(slice-15.5)*.25));
            if(i%pitch==0&&j%pitch==0)DrawRect(new(X+i*92,Y+(8-j-pitch)*92,pitch*92,pitch*92),new Color("ee8abc"),false,2);
        }
    }
    async void VerifyFire(string path)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            string tag=rendered?"rendered":"headless";
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            long start=Stopwatch.GetTimestamp();
            List<object> rows=[],costs=[];
            async System.Threading.Tasks.Task Frame(string file="")
            {
                process.Refresh();
                if(process.PeakWorkingSet64>3900L<<20||GC.GetTotalAllocatedBytes()>250L<<30||
                   Stopwatch.GetElapsedTime(start).TotalMinutes>=29)throw new InvalidOperationException("Lab budget");
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!rendered)return;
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
            FireStart("Draft first");await Frame();await Frame();
            Click(670,35);if(!playing)throw new Exception("play");Click(670,35);Click(785,35);
            if(playing||draftTick!=1||emitFire)throw new Exception("initial");
            Click(50,345);Click(190,345);Click(265,415);Click(260,485);Click(50,630);Click(200,810);Advance(8);
            if(!emitFire||heater!.Watts!=50000||fy!=2||portMask!=2||provider!="W2")throw new Exception("control");
            Click(50,630);Click(50,664);Click(175,664);Click(180,555);Advance(8);
            if(f.Temperature!=null||!f.ShearMixing||angle!=180)throw new Exception("mix");
            Click(50,740);if(f.Sources!=0||heater.Watts!=0)throw new Exception("remove");
            Click(50,774);Advance(40);await Frame("sync");
            if(!compare||peers[2].Temperature!=null||peers[3].Temperature==null)throw new Exception("sync");
            compare=false;
            foreach(string name in fireScenes)
            {
                FireStart(name);
                int[] targets=name switch{
                    "Fireplace"=>[40,240,600,760,880,1040,1280],
                    "Draft first"=>[10,130,490],"Chimney" or "Extinguish"=>[120,240,400],
                    "Speed sweep"=>[120,480,760],"Accumulated" or "Roof"=>[40,480],_=>[40,160]};
                foreach(int goal in targets)
                {
                    if(name=="Draft first"&&draftTick==10){emitFire=true;SetFire();}
                    while(draftTick<goal)
                    {
                        Advance(Math.Min(40,goal-draftTick));
                        if(stage!="")throw new Exception(stage);
                    }
                    var label=name.Replace(' ','-')+"-"+goal.ToString("D4");
                    if(Math.Abs(v.Ledger.Residual)>1e-6||heater.Reading.Balance.AbsoluteErrorJ>1e-4)throw new Exception("ledger");
                    rows.Add(new{label,draftTick,heater.Reading.Balance,v.Ledger,smoke=f.Records,heat=heater.Reading.Count,
                        f.CurrentRate,capture,depth,centroid,portMask,windSpeed,angle,rate,heater.Watts});
                    layer=0;await Frame(label);layer=1;await Frame(label+"-raw");
                    if(name is "Fireplace" or "Y bands" or "Hot" or "Cooled"){layer=4;await Frame(label+"-heat");}
                    if(name is "Draft first" or "Chimney" or "Fireplace" or "Inside"){layer=7;await Frame(label+"-wind");}
                }
            }
            FireStart("Inside");Advance(80);
            foreach(int k in new[]{0,1,4,7})
            {
                layer=k;await Frame();double[] draws=new double[16],wait=new double[16];
                for(int i=0;i<16;i++){Step();long a=Stopwatch.GetTimestamp();await Frame();wait[i]=Stopwatch.GetElapsedTime(a).TotalMilliseconds;draws[i]=drawMs;}
                costs.Add(new{k,draws,wait});
            }
            layer=4;heatDisplay=1;await Frame("gradient");heatDisplay=2;await Frame("rise");
            CleanView(true);await Frame("clean");CleanView(false);
            DraftStart("lower");Step();if(fireMode||f.Temperature!=null)throw new Exception("return");
            File.WriteAllText(Path.Combine(path,tag+".json"),JsonSerializer.Serialize(rows));
            File.WriteAllText(Path.Combine(path,tag+"-cost.json"),JsonSerializer.Serialize(new{costs,
                process.PeakWorkingSet64,bytes=GC.GetTotalAllocatedBytes(),elapsed=Stopwatch.GetElapsedTime(start).TotalSeconds}));
            GD.Print("FIRE PASS "+tag);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
}
