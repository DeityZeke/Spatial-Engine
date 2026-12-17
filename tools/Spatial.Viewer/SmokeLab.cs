using Godot;
using SpatialLab.Smoke;
using System.Text.Json;
using Stopwatch=System.Diagnostics.Stopwatch;

public partial class SmokeLab:Control
{
    readonly Color ink=new("eaf3fb"),sub=new("a0b5c9"),mint=new("5ee2c2"),amber=new("ffbe70"),
        panel=new("112131"),slate=new("20364a"),line=new("30495f"),purple=new("bf9afa"),blue=new("68bafc");
    const int X=324,Y=124,S=23;
    readonly Rect2 square=new(X,Y,S*32,S*32);
    readonly List<(Rect2 Rect,Action Run)> buttons=[];
    readonly record struct Emitter(int X,int Y,int Z,double Rate,bool On);
    readonly SortedDictionary<int,Emitter> sources=[];
    readonly List<SmokeField> peers=[];
    SmokeField f=null!;
    SmokeView v=null!;
    int selected,next,layer,slice=16,lane=1,speed=2,filter;
    bool playing,adding,open,testing,horizontal,compare,overlays=true,wire3d,placing;
    double simMs,drawMs,depth,clock,elapsed,achieved,advanced,peak,centroid,rate;
    long substeps;
    string stage="",inspection="";
    readonly int[] counts=new int[5];
    readonly double[] cover=new double[32],profile=new double[32];
    readonly double[] speeds=[.25,.5,1,2,4,8,16,32];
    readonly string[] lanes=["C0   Fine","C1   S2","C2   Interior","C3   Slabs","S1   Meter","S3   Halo"];
    readonly string[] tabs=["Volume","Raw","Wire","Changes","Section","Work","Compare","Supply"];
    readonly Queue<double[]> history=[];
    readonly float[] density=new float[49152];
    readonly byte[] pixels=new byte[49152*4];
    TextureRect cloud=null!;
    ShaderMaterial fog=null!;
    ImageTexture texture=null!;
    Image surface=null!;
    Vector3 eye,front,right,up;
    float yaw=.39f,elevation=.19f,radius=16.5f,opacity=.84f;
    bool orbit=true,walls=true,roof=true;
    bool flying,rotating;
    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        surface=Image.CreateEmpty(32,1536,false,Image.Format.Rf);
        texture=ImageTexture.CreateFromImage(surface);
        fog=new();
        if(DisplayServer.GetName()!="headless")
            fog.Shader=new Shader{Code=Godot.FileAccess.GetFileAsString("res://SmokeVolume.gdshader")};
        cloud=new(){Texture=texture,Material=fog,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            Position=square.Position,Size=square.Size,TextureFilter=TextureFilterEnum.Linear,
            MouseFilter=MouseFilterEnum.Ignore};
        AddChild(cloud);cloud.Size=square.Size;
        ResetLab();
        if(OS.GetCmdlineUserArgs().Contains("--vents")){lane=3;ResetLab();VentPage();}
        if(OS.GetCmdlineUserArgs().Contains("--fire"))FireStart("Fireplace");
        var fireCheck=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--fire-check="));
        if(fireCheck!=null){testing=true;Callable.From(()=>VerifyFire(fireCheck.Split('=',2)[1])).CallDeferred();return;}
        if(OS.GetCmdlineUserArgs().Contains("--draft"))DraftStart("lower");
        var draftCheck=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--draft-check="));
        if(draftCheck!=null){testing=true;Callable.From(()=>VerifyDraft(draftCheck.Split('=',2)[1])).CallDeferred();return;}
        var check=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--vent-check="));
        if(check!=null){testing=true;Callable.From(()=>VerifyVent(check.Split('=',2)[1])).CallDeferred();return;}
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--smoke-check=")||s.StartsWith("--layers-check="));
        if(arg!=null)
        {
            testing=true;
            if(arg.StartsWith("--layers-check="))Callable.From(()=>VerifyLayers(arg.Split('=',2)[1])).CallDeferred();
            else Callable.From(()=>VerifySmoke(arg.Split('=',2)[1])).CallDeferred();
        }
    }
    SmokeField Create(int key)=>new(key switch{0=>SmokeMode.Fine,4=>SmokeMode.Meter,5=>SmokeMode.Halo,_=>SmokeMode.Adaptive},
        open,policy:key is 2 or 3?(Condensation)(key-1):0){AuditEnabled=overlays};
    void ResetLab()
    {
        portMask=0;reaction=0;
        playing=adding=placing=false;clock=simMs=advanced=elapsed=achieved=0;next=1;selected=0;
        stage=inspection="";history.Clear();peers.Clear();substeps=0;
        if(compare)for(int i=0;i<4;i++)peers.Add(Create(workshop&&i==2?3:i));
        else peers.Add(Create(lane));
        f=peers[compare?lane:0];sources.Clear();
        SetEmitter(new(0,1,0,2,true));Refresh();
    }
    void SetEmitter(Emitter e)
    {
        sources[selected]=e;
        foreach(var owner in peers)
        for(int i=0;i<4;i++)
        {
            int key=4*selected+i;
            if(e.On) owner.Set(key,new(e.X-1+i%2,e.Y,e.Z-1+i/2),e.Rate/4);
            else owner.Remove(key);
        }
        rate=sources.Values.Sum(s=>s.On?s.Rate:0);
    }
    void RemoveSelected()
    {
        if(!sources.Remove(selected))return;
        foreach(var owner in peers)for(int i=0;i<4;i++)owner.Remove(4*selected+i);
        selected=sources.Keys.FirstOrDefault();rate=sources.Values.Sum(s=>s.On?s.Rate:0);
    }
    void SelectLane(int index)
    {
        if(!ventPage&&workshop){LeaveWorkshop();compare=false;}
        lane=index;
        if(compare&&index<4){f=peers[index];history.Clear();inspection="";Refresh();}
        else {compare=false;ResetLab();}
    }
    void Pause(){playing=false;clock=0;achieved=0;}
    void Advance(int ticks)
    {
        long t=Stopwatch.GetTimestamp(),steps=f.Steps;
        int done=0;
        for(;done<ticks;done++)
        {
            if(f.Seconds>=1199.999||peers.Any(o=>o.Splits>99400||o.Evaluations>=11_990_000_000L||o.Steps>=99990))
            {Pause();stage="Safety limit reached • state retained";break;}
            if(fireMode)BeforeBurn();
            if(draft)UpdateDraft();
            long simStart=Stopwatch.GetTimestamp();
            foreach(var o in peers)o.Advance(.025);
            if(fireMode)AfterBurn(simStart);
        }
        substeps=f.Steps-steps;
        simMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        advanced+=done*.025;
        Refresh();
    }
    void Step(){Pause();Advance(1);}
    public override void _Process(double dt)
    {
        if(testing)return;
        if(!orbit&&flying)
        {
            float Axis(Key a,Key b)=>(Input.IsKeyPressed(a)?1:0)-(Input.IsKeyPressed(b)?1:0);
            eye+=(front*Axis(Key.W,Key.S)+right*Axis(Key.D,Key.A)+Vector3.Up*Axis(Key.E,Key.Q))*(float)dt*4;
            QueueRedraw();
        }
        if(!playing)return;
        elapsed+=dt;
        if(elapsed>=.5){achieved=advanced/elapsed;elapsed=advanced=0;}
        clock=Math.Min(.6,clock+Math.Min(.1,dt)*speeds[speed]);
        int ticks=Math.Min(24,(int)(clock/.025));
        if(ticks==0)return;
        clock-=ticks*.025;Advance(ticks);
    }
    void Refresh()
    {
        v=f.Publish();inspection="";
        Array.Clear(counts);Array.Clear(cover);Array.Clear(profile);
        double moment=0;peak=0;
        foreach(var c in v.Cells)
        {
            counts[c.Slab?4:c.H==16?0:c.H==4?1:2]++;
            if(c.Active)counts[3]++;
            if(c.Mass==0)continue;
            peak=Math.Max(peak,c.Concentration);
            moment+=c.Mass*(c.P.Y+c.Height*.5)/4;
            for(int y=c.P.Y;y<c.P.Y+c.Height;y++)
            {
                if(c.Concentration>=.1)cover[y]+=c.H*c.H/1024d;
                profile[y]+=c.Concentration*c.H*c.H/1024;
            }
        }
        centroid=moment/Math.Max(v.RoomQuantity,1e-25);
        depth=.25*cover.Reverse().TakeWhile(k=>k>=.5).Count();
        if(overlays)
        {
            history.Enqueue([f.Records,counts[2],depth,v.Ledger.Current,simMs]);
            if(history.Count>126)history.Dequeue();
        }
        upload=true;QueueRedraw();
    }
    bool upload;
    void Camera()
    {
        right=new(MathF.Cos(yaw),0,-MathF.Sin(yaw));
        front=new(-MathF.Sin(yaw)*MathF.Cos(elevation),-MathF.Sin(elevation),-MathF.Cos(yaw)*MathF.Cos(elevation));
        up=right.Cross(front);
        if(orbit)eye=-radius*front+(workshop&&(!draft||scene=="hatch")?Vector3.Up*2:Vector3.Zero);
    }
    void Volume()
    {
        if(fog.Shader==null)return;
        if(upload)
        {
            Array.Clear(density);
            foreach(var c in v.Cells)
            for(int z=c.P.Z+16;z<c.P.Z+16+c.H;z++)
            for(int y=c.P.Y;y<c.P.Y+c.Height;y++)
                Array.Fill(density,(float)c.Concentration,c.P.X+16+32*y+1536*z,c.H);
            if(v.Ventilation is {} air)
                for(int z=0;z<32;z++)for(int y=0;y<16;y++)for(int x=0;x<32;x++)
                    density[x+32*(32+y)+1536*z]=(float)(64*air.ExteriorMass[y*1024+z*32+x]);
            Buffer.BlockCopy(density,0,pixels,0,pixels.Length);
            surface.SetData(32,1536,false,Image.Format.Rf,pixels);texture.Update(surface);upload=false;
        }
        var e=sources.GetValueOrDefault(selected);
        fog.SetShaderParameter("wall_ports",draft&&WallScene);
        fog.SetShaderParameter("chimney",draft&&scene=="shaft");
        fog.SetShaderParameter("workshop",workshop&&(!draft||scene=="hatch"));
        fog.SetShaderParameter("light_gain",workshop?exposure:1f);
        fog.SetShaderParameter("port_a",Marker(0));fog.SetShaderParameter("port_b",Marker(1));
        fog.SetShaderParameter("eye",eye);fog.SetShaderParameter("forward_dir",front);
        fog.SetShaderParameter("right_dir",right);fog.SetShaderParameter("up_dir",up);
        fog.SetShaderParameter("walls",walls);fog.SetShaderParameter("roof",roof&&!open);
        fog.SetShaderParameter("phase",(float)f.Seconds);fog.SetShaderParameter("extinction",opacity);
        fog.SetShaderParameter("source",new Vector3(e.X/4f,(e.Y+.5f)/4-4,e.Z/4f));
        fog.SetShaderParameter("emitting",e.On);
    }
    void ResetCamera(){orbit=true;radius=workshop?19.5f:16.5f;yaw=.39f;elevation=.19f;}
    void LabelAt(int x,int y,string s,int size=16,Color? tint=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,tint??ink);
    void ButtonAt(int x,int y,int w,string label,Action click,bool on=false)
    {
        var rect=new Rect2(x,y,w,32);
        buttons.Add((rect,click));DrawRect(rect,on?mint:slate);
        DrawString(ThemeDB.FallbackFont,new(x,y+22),label,HorizontalAlignment.Center,w,15,on?panel:ink);
    }
    void Adjust(int y,string caption,Action<int> change)
    {
        LabelAt(36,y+22,caption,15);
        ButtonAt(208,y,36,"−",()=>change(-1));ButtonAt(250,y,36,"+",()=>change(1));
    }
    void Pick(Vector2 point)
    {
        int x=(int)((point.X-X)/S)-16,y=31-(int)((point.Y-Y)/S);
        var p=horizontal?new Site(x,slice,y-16):new Site(x,y,slice-16);
        if(placing)
        {
            if(draft&&scene=="shaft"&&p.Y<20&&(Math.Abs(p.X)>3||Math.Abs(p.Z)>3))
            {stage="Place inside the shaft or above its rim";return;}
            if(adding||sources.Count==0)
            {
                if(sources.Count>=12)return;
                selected=next++;
            }
            var e=sources.GetValueOrDefault(selected,new(0,1,0,2,true));
            SetEmitter(e with{X=Math.Clamp(p.X,-15,15),Y=p.Y,Z=Math.Clamp(p.Z,-15,15)});
            adding=placing=false;
        }
        else if(v.Read(p,out var cell)==Coverage.Air)
            inspection=$"Ticks {cell.P.X}, {cell.P.Y}, {cell.P.Z}    •    {cell.H/4d:g} × {cell.Height/4d:g} × {cell.H/4d:g} m    •    {cell.Mass:g4} U    •    c {cell.Concentration:g4}";
    }
    public override void _GuiInput(InputEvent ev)
    {
        if(testing)return;
        if(ev is InputEventMouseMotion move && rotating)
        {
            yaw-=move.Relative.X*.006f;elevation=Math.Clamp(elevation+move.Relative.Y*.006f,-1.56f,1.56f);QueueRedraw();
        }
        if(ev is not InputEventMouseButton m)return;
        if(m.ButtonIndex==MouseButton.Right)
        {
            flying=rotating=m.Pressed&&square.HasPoint(m.Position);return;
        }
        if(!m.Pressed)return;
        if(m.ButtonIndex==MouseButton.Left)
        {
            foreach(var b in buttons)if(b.Rect.HasPoint(m.Position)){b.Run();QueueRedraw();return;}
            if(square.HasPoint(m.Position)&&layer!=0&&layer is not (6 or 7)&&!(layer==2&&wire3d)){Pick(m.Position);QueueRedraw();}
        }
        if(square.HasPoint(m.Position)&&m.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
        {
            int d=m.ButtonIndex==MouseButton.WheelUp?1:-1;
            if(layer==0||layer==2&&wire3d)
            {if(orbit)radius=Math.Clamp(radius-d*.6f,1,32);else eye+=front*d*.5f;}
            else slice=Math.Clamp(slice+d,0,31);
            QueueRedraw();
        }
    }
    void Controls()
    {
        if(draft)DraftSourcePanel();
        else
        {
        LabelAt(32,103,"FIELD   /   reset on change",14,sub);
        for(int i=0;i<6;i++)
        {
            int k=i;
            ButtonAt(32+130*(i%2),118+38*(i/2),124,lanes[k],()=>SelectLane(k),lane==k);
        }
        ButtonAt(32,234,254,compare?"Exit sync  •  reset":"Sync all four  •  reset",()=>{
            LeaveWorkshop();compare=!compare;lane=Math.Min(lane,3);ResetLab();layer=compare?6:0;},compare);
        ButtonAt(32,272,124,open?"Open top":"Sealed",()=>{if(workshop)compare=false;LeaveWorkshop();open=!open;ResetLab();});
        }
        ButtonAt(162,272,124,f.Decay>0?"Decay  1/s":"Decay off",()=>{
            double d=f.Decay>0?0:1;foreach(var o in peers)o.Decay=d;},f.Decay>0);
        LabelAt(32,339,$"SOURCES   /   {sources.Count}     •     {rate:g4} U/s",14,sub);
        ButtonAt(32,352,80,"Add",()=>{adding=placing=true;layer=4;},adding);
        ButtonAt(118,352,80,"Move",()=>{adding=false;placing=true;layer=4;},placing&&!adding);
        ButtonAt(204,352,82,"Stop all",()=>{foreach(int id in sources.Keys.ToArray()){selected=id;SetEmitter(sources[id] with{On=false});}});
        if(sources.TryGetValue(selected,out var e))
        {
            ButtonAt(32,390,80,$"#{selected+1}   ›",()=>selected=sources.Keys.FirstOrDefault(i=>i>selected,sources.Keys.First()));
            ButtonAt(118,390,80,e.On?"On":"Off",()=>SetEmitter(e with{On=!e.On}),e.On);
            ButtonAt(204,390,82,"Remove",RemoveSelected);
            Adjust(428,$"Flow     {e.Rate:F1} U/s",d=>SetEmitter(e with{Rate=Math.Clamp(e.Rate+d*.5,.5,10)}));
        }
        Adjust(466,$"Rise      {f.Rise:F2} m/s",d=>{foreach(var o in peers)o.Rise=Math.Clamp(o.Rise+d*.25,0,2.5);});
        Adjust(504,$"Spread   {f.Spread:F2} ×",d=>{foreach(var o in peers)o.Spread=Math.Clamp(o.Spread+d*.25,0,1.5);});
        LabelAt(32,571,"INSPECTION",14,sub);
        ButtonAt(32,585,124,horizontal?"Horizontal":"Vertical",()=>{horizontal=!horizontal;layer=4;});
        ButtonAt(162,585,124,filter switch{0=>"All records",1=>"Nonempty",_=>"Active only"},()=>filter=(filter+1)%3);
        Adjust(623,$"{(horizontal?"Y":"Z")} cut    {(slice+(horizontal?.5:-15.5))/4:F3} m",d=>slice=Math.Clamp(slice+d,0,31));
        ButtonAt(32,661,124,orbit?"Orbit":"Fly",()=>orbit=!orbit);
        ButtonAt(162,661,124,"Home view",ResetCamera);
        ButtonAt(32,699,124,"Walls",()=>walls=!walls,walls);
        ButtonAt(162,699,124,"Ceiling",()=>roof=!roof,roof&&!open);
        Adjust(737,$"Opacity   {opacity:F2}",d=>opacity=Math.Clamp(opacity+d*.1f,.04f,2));
        ButtonAt(32,775,124,wire3d?"Wire 3D":"Wire slice",()=>{wire3d=!wire3d;layer=2;});
        ButtonAt(162,775,124,"Diagnostics",()=>{overlays=!overlays;foreach(var o in peers)o.AuditEnabled=overlays;},overlays);
        LabelAt(32,839,"Split   Δc > .06    •    +.004",14,sub);
        LabelAt(32,863,lane switch{2=>"Interior   ≤ 6 and 60% mean",3=>"Planes   ≤ .02 + 8% mean",1=>"Merge   span ≤ .001",_=>"Fixed resolution / halo"},14,mint);
        LabelAt(32,887,"Adaptive dwell   1.5 s",14,sub);
    }
    void Dashboard()
    {
        var b=v.Ledger;
        int y=114;
        void Pair(string label,string val,Color? tint=null)
        {
            LabelAt(1105,y,label,15,sub);LabelAt(1260,y,val,16,tint);y+=26;
        }
        if(workshop)
        {
            Pair("Room / outside U",$"{v.RoomQuantity:G5} / {v.Ventilation?.Inventory??0:G4}",mint);
            Pair("Source / out U/s",$"{rate:G4} / {f.CurrentRate:G5}",amber);
            Pair("Bind ms",$"{reaction:F3}");
        }
        else Pair("Retained U",$"{b.Current:G7}",mint);
        Pair("Emitted U",$"{b.Emitted:G7}");
        Pair("Lost / escaped",$"{b.Dissipated:g4} / {b.Escaped:g4}");
        Pair("Displaced / retired",$"{b.Displaced:g3} / {b.Retired:g3}");
        Pair("Residual U",$"{b.Residual:E2}");
        y+=14;
        Pair("Layer / ceiling",$"{depth:F2} m   {cover[31]:P0}",amber);
        Pair("Mean / peak c",$"{v.RoomQuantity/512:G3} / {peak:G4}");
        Pair("Centroid",$"{centroid:F3} m");
        y+=14;
        Pair("Records",$"{f.Records:N0}",mint);
        Pair("4 m / 1 m",$"{counts[0]} / {counts[1]}");
        Pair("Fine / slabs",$"{counts[2]} / {counts[4]}");
        Pair("Active / idle",$"{counts[3]} / {f.Records-counts[3]}");
        Pair("Splits / merges",$"{f.Splits} / {f.Merges}");
        Pair("Contacts",lane is 0 or 4?"implicit":f.Links.ToString("N0"));
        y+=14;
        Pair("Steps / last ms",$"{substeps} / {f.LastStep*1000:F2}");
        Pair("Advance ms",$"{simMs:F2}"+(compare?"  all":""));
        Pair("Draw CPU ms",$"{drawMs:F2}");
        double fps=Engine.GetFramesPerSecond();
        Pair("Frame ms / FPS",$"{1000/Math.Max(1,fps):F1} / {fps:F0}");
        if(workshop)
        {
            if(fireMode){FireInfo();return;}
            if(draft){DraftInfo();return;}
            LabelAt(1106,767,"SELECTED OUTLET    /    U/s",14,sub);
            var flow=SelectedFlow();
            LabelAt(1106,798,$"Net   {flow.Rate:G5}     •     c   {flow.Mean:G5}",17,mint);
            LabelAt(1106,840,"Mint   open      •      Amber   closed",15);
            LabelAt(1106,875,"Last transport step   /   Esc exits clean",14,sub);
            return;
        }
        y+=17;
        void Plot(int idx,Color color,double max)
        {
            int x=1386-history.Count*2;
            Vector2? last=null;
            foreach(var h in history)
            {
                var pos=new Vector2(x,y+40-(float)(39*h[idx]/max));
                if(last.HasValue)DrawLine(last.Value,pos,color,2,true);
                x+=2;last=pos;
            }
        }
        foreach(var (title,index,tint) in new[]{("Records  /  fine",0,mint),("Depth",2,amber),("Mass",3,blue),("Advance",4,purple)})
        {
            LabelAt(1105,y,title,13,tint);y+=5;
            DrawRect(new(1105,y,282,42),new Color("0b1a28"));
            double max=Math.Max(.001,history.Select(h=>h[index]).DefaultIfEmpty().Max());
            Plot(index,tint,max);if(index==0)Plot(1,amber,max);y+=62;
        }
    }
    Color ScaleColor(double c)
    {
        float t=(float)Math.Clamp(Math.Log(1+15*c)/Math.Log(481),0,1);
        return new Color("0c1b2c").Lerp(new("29beb3"),Math.Min(1,t*2)).Lerp(new("ffbf68"),Math.Max(0,t*2-1));
    }
    Color SizeColor(SmokeCell c)=>c.Slab?purple:c.H==16?blue:c.H==4?amber:mint;
    bool Show(SmokeCell c)=>filter==0||filter==1&&c.Mass>0||filter==2&&c.Active;
    void Slice(SmokeView view,int x0,int y0,int s,int kind)
    {
        foreach(var c in view.Cells)
        {
            int cut=horizontal?c.P.Y:c.P.Z+16;
            if(slice<cut||slice>=cut+(horizontal?c.Height:c.H)||!Show(c))continue;
            int z=horizontal?c.P.Z+16:c.P.Y,h=horizontal?c.H:c.Height;
            var r=new Rect2(x0+s*(c.P.X+16),y0+s*(32-z-h),s*c.H,s*h);
            var tint=ScaleColor(c.Concentration);
            if(kind==2)tint=SizeColor(c);
            if(kind is 3 or 5)
            {
                var work=f.Inspect(c.P);
                tint=kind==3?work.RecentMerge?amber:work.RecentSplit?purple:work.Request?mint:work.Blocked?new("9a5466"):slate:
                    work.RecentMerge?amber:work.Received>1e-6&&Math.Abs(work.Net)<.05*work.Received?purple:
                    Math.Abs(work.Net)>1e-6?mint:c.Concentration>=.1?blue:slate;
                if(lane is 0 or 4)tint=c.Active?mint:slate;
            }
            DrawRect(r,kind==2?panel.Lerp(tint,.16f):tint);
            if(kind is 2 or 3 or 4 or 5)DrawRect(r,kind==2?tint:new Color("13263b"),false,kind==2?1.5f:1);
        }
        if(kind==4&&!horizontal)
        {
            if(depth>0)
            {
                DrawLine(new(X,Y+1),new(X+736,Y+1),amber,2);
                DrawDashedLine(new(X,Y+(float)depth*92),new(X+736,Y+(float)depth*92),ink,2);
            }
            for(int i=0;i<32;i++)DrawRect(new(X+738,Y+S*(31-i),23*(float)(Math.Log(1+profile[i])/Math.Log(33)),S-1),mint);
        }
        if(kind==4)foreach(var (id,e) in sources)
        {
            var pos=new Vector2(x0+(e.X+16)*s,y0+(horizontal?16-e.Z:31.5f-e.Y)*s);
            DrawCircle(pos,5,e.On?amber:sub);
            if(id==selected)DrawCircle(pos,9,ink,false,2);
        }
    }
    void Wire()
    {
        HashSet<(Site,int,int)> seen=[];
        Vector2 Project(Site p)
        {
            var d=new Vector3(p.X,p.Y-16,p.Z)/4-eye;
            float z=d.Dot(front);
            if(z<=.02f)return new(-1,-1);
            return square.GetCenter()+new Vector2(d.Dot(right),-d.Dot(up))*(368/(.455f*z));
        }
        foreach(var c in v.Cells)
        {
            if(!Show(c))continue;
            int H(int axis)=>axis==1?c.Height:c.H;
            for(int k=0;k<3;k++)
            for(int j=0;j<4;j++)
            {
                int a=(k+1)%3,b=(k+2)%3;
                var p=c.P.Shift(a,j%2*H(a)).Shift(b,j/2*H(b));
                if(!seen.Add((p,k,H(k))))continue;
                var u=Project(p);var w=Project(p.Shift(k,H(k)));
                if(square.HasPoint(u)&&square.HasPoint(w))DrawLine(u,w,new Color(SizeColor(c),c.H==1?.2f:.72f),1);
            }
        }
    }
    public override void _Draw()
    {
        if(v==null)return;
        long start=Stopwatch.GetTimestamp();
        buttons.Clear();Camera();cloud.Visible=layer==0;
        DrawRect(new(Vector2.Zero,Size),new Color("081421"));
        if(clean){Volume();return;}
        DrawRect(new(16,75,286,834),panel);DrawRect(new(1088,75,330,834),panel);
        LabelAt(28,43,"SMOKE",22,mint);
        if(fireMode)
        {
            ButtonAt(120,20,100,"6C   Wind",()=>{compare=false;DraftStart("lower");});
            ButtonAt(226,20,76,"Clean",()=>CleanView(true));
        }
        else
        {
        ButtonAt(120,20,100,draft?(draftSources?"Wind":"Sources"):ventPage?"Sources":"Vents",
            ()=>{if(draft)draftSources=!draftSources;else VentPage();},ventPage||draftSources);
        ButtonAt(226,20,76,draft?"6B":"Wind",()=>{if(draft)EndDraft();else DraftStart("lower");},draft);
        ButtonAt(552,20,92,"Fire lab",()=>{compare=false;FireStart("Fireplace");});
        }
        LabelAt(325,41,$"{v.Seconds:F3} s    •    {lanes[lane]}",20);
        ButtonAt(654,20,105,playing?"Pause":"Play",()=>{if(playing)Pause();else {playing=true;elapsed=advanced=0;}},playing);
        ButtonAt(766,20,100,"Step",Step);
        ButtonAt(873,20,42,"−",()=>speed=Math.Max(0,speed-1));
        ButtonAt(921,20,82,$"{speeds[speed]}×",()=>speed=(speed+1)%speeds.Length);
        ButtonAt(1009,20,42,"+",()=>speed=Math.Min(speed+1,speeds.Length-1));
        LabelAt(1068,42,$"{achieved:F2}× live",15,sub);
        ButtonAt(1198,20,98,"Reset",()=>{if(fireMode)FireStart(fireCase);else if(draft)DraftStart(scene);else ResetLab();});ButtonAt(1303,20,98,"Back",QueueFree);
        if(fireMode)FireControls();else if(draft&&!draftSources)DraftControls();else if(ventPage)VentControls();else Controls();if(overlays)Dashboard();
        else LabelAt(1108,120,"Diagnostics off",18,sub);
        for(int i=0;i<tabs.Length;i++){int k=i;ButtonAt(X+92*i,75,89,fireMode&&i==4?"Heat":draft&&i==7?"Wind":tabs[i],()=>{if(k==7&&!workshop)VentPage();layer=k;placing=adding=false;inspection="";},layer==i);}
        DrawRect(square,panel);
        if(layer==0)Volume();
        else if(layer==2&&wire3d)Wire();
        else if(layer==4&&fireMode)HeatSlice();
        else if(layer==7){if(draft){DraftVectors();if(fireMode)DrawTracers();}else SupplyDiagram();}
        else if(layer==1&&draft&&scene=="hatch")SupplyDiagram();
        else if(layer==6)
        {
            if(!compare)ButtonAt(X+188,Y+342,360,"Start synchronized run  •  reset all",()=>{compare=true;if(fireMode){FireStart(fireCase);layer=6;}else if(draft){DraftStart(scene);layer=6;}else {lane=1;ResetLab();}},true);
            else for(int i=0;i<4;i++)
            {
                int x=X+370*(i%2),y=Y+368*(i/2);
                var peer=peers[i];var snap=peer.Publish();
                LabelAt(x+6,y+25,$"{(fireMode&&i==2?"C3   H0":draft&&i==2?"C3   W0":workshop&&i==2?"C3   alt law":lanes[i])}     {peer.Records:N0}    •    {snap.RoomQuantity:G5} U",15,i==lane?mint:ink);
                Slice(snap,x+21,y+40,10,1);
            }
        }
        else Slice(v,X,Y,S,layer);
        LabelAt(X,885,stage!=""?stage:placing?"Click a slice to place the source":inspection!=""?inspection:layer switch{
            0=>"Right drag to look   •   Wheel to zoom   •   Fly with right button + WASD / Q E",
            4 when fireMode=>heatDisplay switch{0=>"Air °C   •   navy 20   /   gold 100+   •   pink heat boundaries, mint smoke",
                1=>"Gradient magnitude   •   horizontal and vertical difference across 1 m   /   gold ≥20 K/m",
                _=>"Rise before airflow   •   navy 0    /    gold 3 m/s    •    fine-site probe"},
            7 when draft=>"Sampled air   •   cyan and gold show opposite directions   •   wheel to move the cut",
            7=>"Signed face rates in U/s   •   Cross-section and top view   •   Arrows scale within each view",
            2=>"Blue 4 m    •    Gold 1 m    •    Mint .25 m    •    Lilac 1 × .25 × 1 m",
            3=>"Lilac split    •    Gold merged    •    Mint demand    •    Rose held fine",
            5=>"Mint net flux    •    Lilac through    •    Blue settled    •    Gold merged    •    Slate quiet",
            _=>"Raw c    /    Navy 0     •     Teal 1.4     •     Amber 32+ U/m³     /     No smoothing"},15,sub);
        LabelAt(X,911,$"≥ 0.10 U/m³     •     50% plane     /     {depth:F2} m layer    /    "+(compare?"Synchronized":"Manual")+"    •    "+(open?"Open top":portMask==0?"Sealed":law.ToString()),15,mint);
        drawMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    async void VerifyLayers(string path)
    {
        try
        {
            bool render=DisplayServer.GetName()!="headless";
            string tag=render?"rendered":"headless";
            bool preview=OS.GetCmdlineUserArgs().Contains("--preview");
            List<object> rows=[],cost=[];
            long start=Stopwatch.GetTimestamp();
            using var process=System.Diagnostics.Process.GetCurrentProcess();
            void Limit()
            {
                process.Refresh();
                if(process.PeakWorkingSet64>3900L<<20||GC.GetTotalAllocatedBytes()>250L<<30||
                    Stopwatch.GetElapsedTime(start).TotalMinutes>=29)throw new InvalidOperationException("Lab limit");
            }
            async System.Threading.Tasks.Task Frame()
            {
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(render)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            }
            async System.Threading.Tasks.Task Capture(string name,int k)
            {
                layer=k;await Frame();
                if(!render)return;
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(path,name+".png"))!=Error.Ok)throw new IOException();
            }
            await Frame();
            void Click(float x,float y)
            {
                using var input=new InputEventMouseButton{Position=new Vector2(x,y),Pressed=true,ButtonIndex=MouseButton.Left};
                testing=false;
                _GuiInput(input);
                testing=true;
            }
            Click(670,35);
            if(!playing)throw new Exception("Play");
            Click(670,35);
            if(playing)throw new Exception("Pause");
            Click(790,35);
            if(playing||f.Seconds!=.025)throw new Exception("Step");
            Click(50,600);
            if(!horizontal||layer!=4)throw new Exception("Cut");
            Click(50,670);
            if(orbit)throw new Exception("Fly");
            Click(190,670);
            if(!orbit)throw new Exception("Orbit");
            compare=true;ResetLab();Step();
            if(playing||peers.Any(o=>o.Seconds!=.025))throw new Exception("Single step");
            adding=placing=true;Pick(new(X+40,Y+580));Step();
            if(peers.Any(o=>o.Sources!=8))throw new Exception("Placement");
            RemoveSelected();SelectLane(3);orbit=false;eye=new(0,0,2);horizontal=true;slice=30;
            for(int i=0;i<480;i++)foreach(var o in peers)o.Advance(.025);
            Refresh();
            await Capture("compare",6);await Capture("ceiling",4);await Capture("inside",0);
            compare=false;ResetCamera();horizontal=false;slice=16;
            foreach(int index in new[]{1,3})
            {
                lane=index;ResetLab();int tick=0;
                int[] times=preview?[0,1,3,18,54]:[0,1,3,18,53,54,415,419,1024,1025,1144,1148,1176];
                foreach(int time in times)
                {

                    while(tick<time*40)
                    {
                        if(tick==1024*40)RemoveSelected();
                        if(tick==1144*40)f.Decay=1;
                        long stepStart=Stopwatch.GetTimestamp();
                        f.Advance(.025);tick++;
                        simMs=Stopwatch.GetElapsedTime(stepStart).TotalMilliseconds;
                        if(tick%400==0)Refresh();
                        if(tick%800==0){Limit();await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);}
                    }
                    substeps=tick==0?0:1;
                    Refresh();
                    if(Math.Abs(v.Ledger.Residual)>1e-6||Math.Abs(v.Ledger.Emitted-2*Math.Min(time,1024))>1e-7)
                        throw new ArithmeticException("continuous source");
                    stage=time switch{1024=>"End of continuous input",1025=>"Source removed   /   dissipation off",
                        1144=>"120 s redistribution   /   no loss",1148=>"Dissipating",1176=>"Final retreat",
                        _=>$"Continuous input    /    {time} s"};
                    rows.Add(new{index,time,depth,v.Ledger,f.Records,f.Splits,f.Merges,profile=profile.ToArray()});
                    string key=$"c{index}-{time:D4}";
                    await Capture(key,0);await Capture(key+"-section",4);
                    if(time is 54 or 1024 or 1144)
                    {
                        await Capture(key+"-wire",2);await Capture(key+"-change",3);
                        await Capture(key+"-work",5);await Capture(key+"-raw",1);
                        if(time==54){wire3d=true;await Capture(key+"-3d",2);wire3d=false;}
                        if(time==1024)
                        {
                            horizontal=true;slice=31;await Capture(key+"-top",4);horizontal=false;slice=16;
                            orbit=false;eye=new(0,0,1);elevation=-1.1f;await Capture(key+"-inside",0);ResetCamera();
                        }
                    }
                }
                if(preview)continue;
                ResetLab();
                for(int i=0;i<128*40;i++)f.Advance(.025);
                selected=next++;SetEmitter(new(10,30,1,5,true));Advance(10);
                stage="128.25 s   /   second source inside accumulated smoke";
                rows.Add(new{index,depth,v.Ledger,f.Records,f.Splits,f.Merges});
                await Capture($"c{index}-pulse",3);await Capture($"c{index}-pulse-section",4);
                foreach(bool visible in new[]{false,true})
                {
                    overlays=f.AuditEnabled=visible;layer=0;
                    await Frame();
                    long t=Stopwatch.GetTimestamp();double draw=0,advance=0;
                    for(int i=0;i<30;i++){Advance(1);await Frame();draw+=drawMs;advance+=simMs;}
                    cost.Add(new{index,visible,draw,advance,elapsed=Stopwatch.GetElapsedTime(t).TotalMilliseconds});
                }
            }
            Limit();
            File.WriteAllText(Path.Combine(path,tag+".json"),JsonSerializer.Serialize(rows));
            File.WriteAllText(Path.Combine(path,tag+"-cost.json"),JsonSerializer.Serialize(new{cost,process.PeakWorkingSet64}));
            GD.Print("LAYERS PASS "+tag);GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    async void VerifySmoke(string path)
    {
        try
        {
            var rendered=DisplayServer.GetName()!="headless";
            var label=rendered?"rendered":"headless";
            string[] names=["Empty room","Initial plume","Ceiling contact","Lateral spread","Upper layer","Descending boundary","Source removed","Dissipation and retreat"];
            int[] times=[0,2,3,8,16,48,50,76];
            List<object> rows=[];
            int tick=0;
            for(int i=0;i<times.Length;i++)
            {
                long t=Stopwatch.GetTimestamp();
                while(tick<40*times[i])
                {
                    if(tick==48*40) RemoveSelected();
                    if(tick==52*40) f.Decay=1;
                    f.Advance(.025);tick++;
                }
                simMs=i==0?0:Stopwatch.GetElapsedTime(t).TotalMilliseconds/(40*(times[i]-times[i-1]));
                stage=$"{i+1:00}    /    {names[i]}";
                Refresh();
                if(Math.Abs(v.Ledger.Residual)>1e-7 || Math.Abs(v.Ledger.Emitted-Math.Min(48,times[i])*2)>1e-8)
                    throw new ArithmeticException();
                rows.Add(new{i,stage,f.Seconds,v.Ledger,f.Records,f.Splits,f.Merges,f.Transfers,
                    roof=v.Quantity(new(-16,28,-16),new(16,32,16))});
                foreach(int k in i==3?new[]{0,1,2,3}:new[]{0,3})
                {
                    layer=k;QueueRedraw();
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(rendered)
                    {
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var image=GetViewport().GetTexture().GetImage();
                        if(image.SavePng(Path.Combine(path,$"stage{i+1}-{k}.png"))!=Error.Ok) throw new IOException();
                    }
                }
            }
            File.WriteAllText(Path.Combine(path,label+".json"),JsonSerializer.Serialize(rows));
            GD.Print("SMOKE PASS "+label);
            GetTree().Quit();
        }
        catch(Exception e){GD.PushError(e.ToString());GetTree().Quit(1);}
    }
    public override void _ExitTree()
    {
        if(testing) GD.Print("SMOKE EXIT");
        surface?.Dispose();
    }
}
