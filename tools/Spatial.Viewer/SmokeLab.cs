using Godot;
using SpatialLab.Smoke;
using System.Text.Json;
using Stopwatch=System.Diagnostics.Stopwatch;

public partial class SmokeLab:Control
{
    readonly Color ink=new("f2f6fb"),sub=new("aec2cf"),mint=new("72e4c8"),amber=new("ffbd72"),
        panel=new("122334"),slate=new("243d50"),line=new("30546a");
    const int X=84,Y=146,S=20;
    readonly Rect2 square=new(X,Y,640,640);
    readonly List<(Rect2 Rect,Action Run)> buttons=[];
    readonly record struct Emitter(int X,int Y,int Z,double Rate,bool On);
    readonly SortedDictionary<int,Emitter> sources=[];
    SmokeMode mode=SmokeMode.Adaptive;
    SmokeField f=null!;
    SmokeView v=null!;
    int selected,next,layer,slice=16,speed=1;
    bool playing,adding,open,testing;
    double simMs,drawMs,depth,clock;
    string stage="";
    readonly int[] counts=new int[4];
    readonly double[] cover=new double[32],profile=new double[32];
    readonly float[] column=new float[1024];
    readonly byte[] pixels=new byte[4096];
    TextureRect cloud=null!;
    ShaderMaterial fog=null!;
    ImageTexture texture=null!;
    Image surface=null!;

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        // Only the display uses noise. Optical depth is a column integral of published mass.
        surface=Image.CreateEmpty(32,32,false,Image.Format.Rf);
        texture=ImageTexture.CreateFromImage(surface);
        fog=new(){Shader=new Shader{Code="""
            shader_type canvas_item;
            uniform float phase;
            float hash(vec2 p) {
                vec3 p3=fract(vec3(p.xyx)*.1031);
                p3+=dot(p3,p3.yzx+33.33);
                return fract((p3.x+p3.y)*p3.z);
            }
            float noise(vec2 p) {
                vec2 i=floor(p),f=fract(p);f=f*f*(3.-2.*f);
                return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),
                    mix(hash(i+vec2(0,1)),hash(i+vec2(1)),f.x),f.y);
            }
            float billow(vec2 p){
                return noise(p)*.5+noise(2.07*p)*.27+noise(4.23*p)*.15+noise(8.5*p)*.08;
            }
            void fragment() {
                vec2 p=UV*9.+vec2(.08,.63)*phase;
                vec2 shift=vec2(billow(p),billow(p+29.))-.5;
                float n=billow(1.65*p+shift*3.);
                vec2 uv=clamp(UV+shift*.075,vec2(.001),vec2(.999));
                float c=texture(TEXTURE,uv).r;
                float a=1.-exp(-c*.84*(.35+n*1.45));
                vec3 tint=mix(vec3(.30,.38,.47),vec3(.90,.94,.96),n+.12*(1.-UV.y));
                COLOR=vec4(tint,a);
            }
            """}};
        cloud=new(){Texture=texture,Material=fog,Position=square.Position,Size=square.Size,
            TextureFilter=TextureFilterEnum.Linear,MouseFilter=MouseFilterEnum.Ignore};
        AddChild(cloud);
        ResetLab();
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--smoke-check="));
        if(arg!=null){testing=true;Callable.From(()=>VerifySmoke(arg.Split('=',2)[1])).CallDeferred();}
    }

    void ResetLab()
    {
        playing=adding=false;clock=simMs=0;next=1;selected=0;
        f=new(mode,open);sources.Clear();
        SetEmitter(new(0,1,0,2,true));
        Refresh();
    }
    void SetEmitter(Emitter e)
    {
        sources[selected]=e;
        for(int i=0;i<4;i++)
        {
            int key=4*selected+i;
            if(e.On) f.Set(key,new(e.X-1+i%2,e.Y,e.Z-1+i/2),e.Rate/4);
            else f.Remove(key);
        }
    }
    void RemoveSelected()
    {
        if(!sources.Remove(selected)) return;
        for(int i=0;i<4;i++) f.Remove(4*selected+i);
        selected=sources.Keys.FirstOrDefault();
    }
    void Tick()
    {
        if(f.Seconds>=89.999){playing=false;return;}
        long t=Stopwatch.GetTimestamp();
        f.Advance(.1);
        simMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        Refresh();
    }
    public override void _Process(double dt)
    {
        if(!playing || testing) return;
        clock+=Math.Min(dt,.1)*speed;
        if(clock>=.1){clock-=.1;Tick();}
    }
    void Refresh()
    {
        v=f.Publish();
        QueueRedraw();
    }
    void Inspect()
    {
        Array.Clear(counts);Array.Clear(column);Array.Clear(cover);Array.Clear(profile);
        foreach(var c in v.Cells)
        {
            counts[c.H==16?0:c.H==4?1:2]++;
            if(c.Active) counts[3]++;
            if(c.Mass==0) continue;
            for(int y=c.P.Y;y<c.P.Y+c.H;y++)
            {
                if(c.Concentration>=.1) cover[y]+=c.H*c.H/1024d;
                profile[y]+=c.Concentration*c.H*c.H/1024;
                for(int x=c.P.X+16;x<c.P.X+16+c.H;x++)
                    column[(31-y)*32+x]+=(float)(c.Concentration*c.H/4);
            }
        }
        depth=.25*cover.Reverse().TakeWhile(k=>k>=.5).Count();
        cloud.Visible=layer==0;
        if(!cloud.Visible) return;
        Buffer.BlockCopy(column,0,pixels,0,pixels.Length);
        surface.SetData(32,32,false,Image.Format.Rf,pixels);
        texture.Update(surface);
        fog.SetShaderParameter("phase",(float)f.Seconds);
    }

    void LabelAt(int x,int y,string s,int size=17,Color? tint=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,tint??ink);
    void ButtonAt(int x,int y,int w,string label,Action click,bool on=false)
    {
        var rect=new Rect2(x,y,w,36);
        buttons.Add((rect,click));
        DrawRect(rect,on?mint:slate);
        DrawString(ThemeDB.FallbackFont,new(x,y+24),label,HorizontalAlignment.Center,w,16,on?new Color("102433"):ink);
    }
    void Adjust(int y,string caption,string value,Action<int> change)
    {
        LabelAt(830,y+24,caption);LabelAt(1095,y+24,value,17,mint);
        ButtonAt(1260,y,56,"−",()=>change(-1));ButtonAt(1326,y,56,"+",()=>change(1));
    }
    public override void _GuiInput(InputEvent ev)
    {
        if(testing || ev is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} m) return;
        foreach(var b in buttons) if(b.Rect.HasPoint(m.Position)){b.Run();QueueRedraw();return;}
        if(!square.HasPoint(m.Position)) return;
        int x=Math.Clamp((int)Math.Round((m.Position.X-X)/S)-16,-15,15);
        int y=31-(int)((m.Position.Y-Y)/S);
        if(adding || sources.Count==0)
        {
            if(sources.Count>=12) return;
            selected=next++;adding=false;
        }
        var e=sources.GetValueOrDefault(selected,new(0,1,0,2,true));
        SetEmitter(e with{X=x,Y=y,Z=Math.Clamp(slice-16,-15,15)});
        QueueRedraw();
    }

    public override void _Draw()
    {
        if(v==null) return;
        long t=Stopwatch.GetTimestamp();
        Inspect();buttons.Clear();
        DrawRect(new(Vector2.Zero,Size),new Color("091622"));
        DrawRect(new(797,102,610,686),panel);
        LabelAt(45,36,"SPATIALLAB     /     SANDBOX.6A      •      INDEPENDENT SMOKE",15,mint);
        LabelAt(44,78,stage.Length>0?stage:open?"Open vertical plume":"Sealed room",31);
        ButtonAt(805,32,110,playing?"Pause":"Play",()=>{playing=!playing;clock=0;},playing);
        ButtonAt(925,32,110,"+ 0.1 s",()=>{playing=false;Tick();});
        ButtonAt(1045,32,110,$"{speed}× speed",()=>speed=speed==8?1:speed*2);
        ButtonAt(1165,32,110,"Reset",ResetLab);
        ButtonAt(1285,32,110,"Back",QueueFree);
        LabelAt(X,122,$"{v.Seconds:F1} s    /    8 m × 8 m     •     "+(layer==0?"Integrated depth":$"Z = {(slice-15.5)/4:F3} m"),17);
        LabelAt(543,122,$"Layer    {depth:F2} m",17,mint);
        DrawRoom();
        string[] modes=["Natural","Raw density","Volumes","Section"];
        string[] lanes=["S0   Fine","S1   Meter","S2   Adaptive","S3   Halo"];
        for(int i=0;i<4;i++)
        {
            int d=i;
            ButtonAt(830+i*140,122,132,modes[i],()=>layer=d,layer==d);
            ButtonAt(830+i*140,171,132,lanes[i],()=>{mode=(SmokeMode)d;ResetLab();},(int)mode==d);
        }
        ButtonAt(830,219,270,open?"Open top":"Sealed room",()=>{open=!open;ResetLab();});
        ButtonAt(1110,219,272,f.Decay==0?"Dissipation off":"Decay   1 / s",()=>f.Decay=f.Decay==0?1:0,f.Decay>0);
        LabelAt(830,295,$"EMITTERS    /    {sources.Count} registered",15,mint);
        if(sources.TryGetValue(selected,out var source))
        {
            LabelAt(1130,295,$"#{selected+1}   ({source.X*.25:F2}, {(source.Y+.5)*.25:F2}, {source.Z*.25:F2}) m",15,sub);
            ButtonAt(970,310,132,"Next",()=>selected=sources.Keys.FirstOrDefault(i=>i>selected,sources.Keys.First()));
            ButtonAt(1110,310,132,source.On?"Turn off":"Activate",()=>SetEmitter(source with{On=!source.On}));
            ButtonAt(1250,310,132,"Remove",RemoveSelected);
            Adjust(362,"Selected emission",$"{source.Rate:F1} U/s",n=>SetEmitter(source with{Rate=Math.Clamp(source.Rate+n*.5,.5,10)}));
        }
        ButtonAt(830,310,132,adding?"Place…":"Add",()=>adding=!adding,adding);
        Adjust(407,"Rise speed",$"{f.Rise:F2} m/s",n=>f.Rise=Math.Clamp(f.Rise+n*.25,0,2.5));
        Adjust(452,"Lateral spread",$"{f.Spread:F2}×",n=>f.Spread=Math.Clamp(f.Spread+n*.25,0,1.5));
        Adjust(497,"Slice and placement Z",$"{(slice-15.5)/4:F3} m",n=>slice=Math.Clamp(slice+n,0,31));
        DrawLine(new(830,558),new(1380,558),line);
        LabelAt(830,592,"MASS BALANCE    /    U",15,mint);
        var l=v.Ledger;
        LabelAt(830,630,$"Stored    {l.Current:G6}",21);
        LabelAt(1110,630,$"Emitted    {l.Emitted:G6}",21);
        LabelAt(830,664,$"Escaped    {l.Escaped:G5}",17,sub);
        LabelAt(1110,664,$"Dissipated    {l.Dissipated:G5}",17,sub);
        LabelAt(830,699,$"Retired    {l.Retired:G4}",17,sub);
        LabelAt(1110,699,$"Residual    {l.Residual:G3}",17,sub);
        LabelAt(830,754,$"Top coverage    {cover[31]:P1}       •       Peak mean    {profile.Max():G4} U/m³",17,mint);
        LabelAt(46,831,$"4 m    {counts[0]}       1 m    {counts[1]}       0.25 m    {counts[2]}       Active    {counts[3]}       Splits    {f.Splits}       Merges    {f.Merges}       Transfers    {f.Transfers:N0}",17);
        LabelAt(46,866,$"Substep    {f.LastStep*1000:F2} ms       •       Advance    {simMs:F2} ms       •       Draw CPU    {drawMs:F2} ms",16,sub);
        LabelAt(46,902,adding?"Click in the field to add an emitter.":"Click to move the selected emitter.  Add places a new source.  Changing model or enclosure restarts the room.",16,sub);
        drawMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }

    void DrawRoom()
    {
        for(int j=0;j<64;j++) DrawRect(new(X,Y+j*10,640,10),new Color("294359").Lerp(new Color("101b2a"),j/64f));
        for(int i=0;i<=8;i++)
        {
            int y=Y+640-i*80;
            DrawLine(new(X,y),new(X+640,y),new Color(line,.6f));
            DrawLine(new(X+i*80,Y),new(X+i*80,Y+640),new Color(line,.35f));
            LabelAt(38,y+6,i+" m",14,sub);
        }
        if(layer!=0)
        {
            foreach(var c in v.Cells)
            {
                if(c.P.Z>slice-16 || c.P.Z+c.H<=slice-16) continue;
                Rect2 rect=new(X+(c.P.X+16)*S,Y+(32-c.P.Y-c.H)*S,S*c.H,S*c.H);
                float strength=(float)Math.Clamp(Math.Log(1+c.Concentration*15)/Math.Log(91),0,1);
                var tint=new Color("0d2136").Lerp(new("4acfc4"),Math.Min(1,strength*2))
                    .Lerp(new("ffcc80"),Math.Max(0,strength*2-1));
                if(layer==2)
                {
                    DrawRect(rect,c.Eligible?amber:c.New?new("bc83f7"):c.Active?new("2f8f8e"):new("1f384e"));
                    DrawRect(rect,new Color("0b1d2c"),false,1);
                }
                else
                {
                    DrawRect(rect,tint);
                    if(layer==1) DrawRect(rect,new Color("0d2136"),false,1);
                }
            }
        }
        for(int j=0;j<32;j++)
        {
            float w=42*(float)Math.Min(1,Math.Log(1+profile[j]*10)/Math.Log(41));
            DrawRect(new(X+650,Y+(31-j)*20,w,17),mint);
        }
        DrawLine(new(X,Y),new(X,Y+640),sub,2);
        DrawLine(new(X+640,Y),new(X+640,Y+640),sub,2);
        DrawLine(new(X,Y+640),new(X+640,Y+640),sub,3);
        if(!open) DrawLine(new(X,Y),new(X+640,Y),ink,4);
        foreach(var (id,e) in sources)
        {
            var p=new Vector2(X+(16+e.X)*20,Y+(31.5f-e.Y)*20);
            DrawCircle(p,6,e.On?amber:sub);
            if(id==selected) DrawCircle(p,11,ink,false,1.8f);
        }
        if(layer==3)
        {
            float yy=Y+80*(float)depth;
            if(depth>0) DrawDashedLine(new(X,yy),new(X+640,yy),ink,2);
            for(int i=1;i<32;i+=4)
            for(int j=1;j<31;j+=4)
            {
                Site p=new(i-16,j,slice-16);
                v.Read(p,out var a);v.Read(p.Shift(1,1),out var b);
                if(a.P==b.P || a.Concentration+b.Concentration<.001) continue;
                double q=f.Rise*a.Concentration/(1+b.Concentration/1.5)+.09*(a.Concentration-b.Concentration)/((a.H+b.H)/8d);
                if(Math.Abs(q)<1e-5) continue;
                var center=new Vector2(X+(i+.5f)*S,Y+(31-j)*S);
                var u=Vector2.Up*Math.Sign(q);
                DrawLine(center-u*6,center+u*6,ink,2);
                DrawLine(center+u*6,center+Vector2.Left*4,ink,2);
                DrawLine(center+u*6,center+Vector2.Right*4,ink,2);
            }
        }
        LabelAt(830,866,layer switch{0=>"Soft opacity from column mass   /   bars show mean c",1=>"Raw c    navy 0  •  teal 0.57  •  amber 6 U/m³",
            2=>"Teal active    •    Violet new    •    Gold merged",_=>"Sampled vertical flux sign   /   dashed layer edge"},16,layer==2?amber:sub);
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
