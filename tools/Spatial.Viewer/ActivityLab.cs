using Godot;
using Spatial.Activity;
using SpatialLab.Smoke;
using System.Text.Json;
using N=Spatial.Next;
using Watch=System.Diagnostics.Stopwatch;

public partial class ActivityLab:Control
{
    static readonly string[] Names=["Empty domain","Corner source","Free plume","Ceiling spread","Deep layer · 1024 s",
        "Dry hatch","Wet closure","Remove & reopen","Moving source","Twin plumes","Neighbor rooms","Large world",
        "Crosswind","Layer collapse","Directional shelter"];
    static readonly string[] Modes=["Volume","Lattice","Storage","Inherited air","Inactive","Active","Receiving","Face donors",
        "Condensed","Retired","Activated","Exterior","Publication","Geometry","Acquisition","Repeated reads","Cached support",
        "Contact storage","Reconstruction","Changed","Dissipating","Stable","Native layers","View changes","Below 1e−6","Endpoints"];
    static readonly Color Ink=new("091522"),White=new("f1f5ff"),Muted=new("a0b7cc"),Mint=new("62ebcb"),Gold=new("ffc475");
    readonly TextureRect[] screens=new TextureRect[2];
    readonly ImageTexture[] textures=new ImageTexture[2];
    readonly ShaderMaterial[] shaders=new ShaderMaterial[2];
    readonly Image atlas=Image.CreateEmpty(40,2080,false,Image.Format.Rgbaf);
    readonly Plume[] models=new Plume[2];
    readonly Observation?[] held=new Observation?[2];
    readonly long[] elapsed=new long[2],published=new long[2],allocated=new long[2];
    readonly int[] extents=[16,64,256,1024,4096,65536];
    int extent=2,scale=4,index=2,mode,focus,step,heldAt,speed=1;
    bool checking,playing,roof,window,wind,heat,one,two,history,cut,cull;
    double lag,rate,decay;
    Vector3 eye;
    float yaw,pitch;
    Vector3 source,other;
    long geometry;
    Shelter? shelter;
    N.OccupancyView geo=null!;
    public override void _Ready()
    {
        for(int i=0;i<2;i++)
        {
            textures[i]=ImageTexture.CreateFromImage(atlas);
            shaders[i]=new(){Shader=GD.Load<Shader>("res://Activity.gdshader")};
            screens[i]=new(){Texture=textures[i],Material=shaders[i],ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                Position=new(24+531*i,146),Size=new(519,605),TextureFilter=TextureFilterEnum.Linear,
                MouseFilter=MouseFilterEnum.Ignore};
            AddChild(screens[i]);
        }
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--activity-check="));
        consolidation=OS.GetCmdlineUserArgs().Any(x=>x.StartsWith("--consolidation"));
        if(consolidation)arg=OS.GetCmdlineUserArgs().FirstOrDefault(x=>x.StartsWith("--consolidation-check="));
        checking=arg!=null;
        if(checking)Replay(arg!.Split('=',2)[1]);
        else Reset(2);
    }
    void Camera(){eye=new(10.7f,8.5f,16.2f);yaw=.47f;pitch=-.29f;}
    bool Room=>index is 3 or 4 or 5 or 6 or 7 or 10 or 13;
    Cell At(Vector3 p)=>new((int)(p.X*scale),(int)(p.Y*scale),(int)(p.Z*scale));
    void Rebuild()
    {
        long t=Watch.GetTimestamp();
        var w=new N.OccupancyWorld();
        if(consolidation)Neighbors(w);
        if(Room)
        for(int n=0;n<(index==10?Math.Min(8,extents[extent]/10):1);n++)
        for(int x=0;x<10;x++)
        for(int z=0;z<10;z++)
        for(int y=0;y<=8;y++)
        {
            bool solid=y==8?!(roof&&x is 4 or 5&&z is 4 or 5):
                z is 0 or 9||x is 0 or 9&&!(window&&z is 4 or 5&&y is 4 or 5);
            if(solid)w.Set(new(x+10*n,y,z),N.PointOccupancy.Occupied);
        }
        if(index==14)for(int z=1;z<10;z++)if(z is not(4 or 5))w.Set(new(4,0,z),N.PointOccupancy.Occupied);
        geo=w.Publish();shelter=index==14?new(geo,true):null;
        foreach(var f in models)
        {
            f.Remove(1);f.Remove(2);f.Replace(geo);
        }
        geometry=Watch.GetTimestamp()-t;
        if(consolidation)PrepareContacts();
    }
    void Reset(int scene,bool defaults=true)
    {
        index=(scene+15)%15;
        if(defaults){scale=4;extent=index==11?4:2;}
        Camera();mode=index==14?13:index==13?8:0;
        if(consolidation)
        {
            if(defaults){extent=4;extra=index==10?256:0;}
            mode=index switch{1=>15,5=>18,10=>16,13=>22,14=>13,_=>0};
        }
        rate=2;decay=index==7?4:.04;step=0;lag=0;
        history=cut=false;cull=index==7;
        playing=!checking;wind=index==12;heat=false;
        roof=index is 5 or 6 or 7;window=false;
        one=index is not(0 or 4 or 5 or 13 or 14);
        two=index==9;
        source=index switch {1=>new(1.4f,.4f,1.4f),3 or 6 or 7=>new(5,7.55f,5),9=>new(4,.5f,5),_=>new(5,.5f,5)};
        if(consolidation&&index==10){heat=wind=window=true;}
        if(consolidation&&index==13)decay=.5;
        other=new(6,.5f,5);
        for(int i=0;i<2;i++)
        {
            bool candidate=consolidation&&i==1;
            models[i]=new(new(extents[extent],scale),adaptive:consolidation?index==13:i==1)
            {
                Diagnostics=new(),NativeLayers=candidate,Transport=!consolidation||index!=13,
                Access=candidate?(Acquisition)policy:Acquisition.Point,
                Application=candidate?Execution.Mask:Execution.Full,
                Publishing=candidate?Publication.Pages:Publication.Copy
            };
            prior[i]=shown[i]=null;pubBytes[i]=0;
            held[i]=null;elapsed[i]=published[i]=allocated[i]=0;
        }
        Rebuild();
        if(index==4)
        {
            using var stream=typeof(ActivityLab).Assembly.GetManifestResourceStream("C0-1024.br")!;
            var loaded=SmokeField.LoadStart(stream).Publish();
            var sums=new Dictionary<Cell,double>();
            foreach(var c in loaded.Cells)
            {
                var p=At(new(5+c.P.X*.25f,c.P.Y*.25f,5+c.P.Z*.25f));
                sums[p]=sums.GetValueOrDefault(p)+c.Mass;
            }
            foreach(var f in models)foreach(var (p,m) in sums)if(m>0)f.Seed(p,m);
        }
        if(index==13)foreach(var f in models)
        {
            for(int x=scale;x<9*scale;x++)
            for(int z=scale;z<9*scale;z++)f.Seed(new(x,8*scale-1,z),1d/(scale*scale*scale));
            f.Step();
        }
        if(consolidation)
        {
            shownAt=0;
            for(int i=0;i<2;i++)shown[i]=models[i].Publish();
        }
        Refresh();
    }
    Influence? Flow(Cell p)=>new(wind?.75:0,0,heat?1.95:1.5);
    void Tick()
    {
        if(models[0].Active>100000&&!cull){playing=false;return;}
        step++;
        if(index==8)source.X=5+3*Mathf.Sin(step*.054f);
        if(index is 6 or 7&&step==18){roof=false;one=false;Rebuild();}
        if(index==7&&step==106){roof=one=true;Rebuild();}
        for(int i=0;i<2;i++)
        {
            var f=models[i];long a=GC.GetAllocatedBytesForCurrentThread(),t=Watch.GetTimestamp();
            f.Decay=decay;f.Provider=wind||heat?Flow:null;
            if(one)f.Set(1,At(source),rate);else f.Remove(1);
            if(two)f.Set(2,At(other),rate);else f.Remove(2);
            f.Step();
            if(cull)f.Cull(.000001);
            elapsed[i]=Watch.GetTimestamp()-t;t=Watch.GetTimestamp();
            if(!consolidation)f.Publish();
            else if(step%stride==0)
            {
                long a0=GC.GetAllocatedBytesForCurrentThread();
                prior[i]=shown[i];shown[i]=f.Publish();shownAt=step;
                pubBytes[i]=GC.GetAllocatedBytesForCurrentThread()-a0;
            }
            published[i]=Watch.GetTimestamp()-t;allocated[i]=GC.GetAllocatedBytesForCurrentThread()-a;
        }
        if(models[0].Active>100000&&!cull)playing=false;
    }
    void Capture()
    {
        for(int i=0;i<2;i++)held[i]=models[i].Publish();
        heldAt=step;
    }
    Observation View(int i)=>history?held[i]!:consolidation?shown[i]!:models[i].Publish();
    void Refresh()
    {
        for(int i=0;i<2;i++)
        {
            var v=View(i);var f=models[i];var trace=f.Diagnostics!;
            atlas.Fill(new Color(0,0,0,0));
            void Mark(Cell p,Color c,int length=1)
            {
                int r=4/scale;
                for(int z=p.Z*r;z<(p.Z+length)*r&&z<40;z++)
                {
                    if(p.X*r>=40||p.Y*r>=52)continue;
                    atlas.FillRect(new(p.X*r,p.Y*r+z*52,Math.Min(length*r,40-p.X*r),Math.Min(length*r,52-p.Y*r)),c);
                }
            }
            if(mode is 0 or 1 or 3 or 13)
            for(int z=0;z<10;z++)for(int x=0;x<10;x++)for(int y=0;y<13;y++)
            {
                var p=new Cell(x*scale,y*scale,z*scale);
                bool solid=v.Region.State(p)==N.PointOccupancy.Occupied;
                if(mode==0&&solid)Mark(p,new(0,1,0,1),scale);
                if(mode==1||mode==3)Mark(p,new(.23f,.63f,.83f,.1f),scale);
                if(mode==13&&solid)Mark(p,new(.44f,.79f,.99f,.47f),scale);
                if(index==14&&mode==13&&y==0&&!solid)
                {
                    bool stop=i==0?Shelter.Ray(geo,x,z):shelter!.Blocked(x,z);
                    Mark(p,stop?new(1,.39f,.21f,.9f):new(.14f,1,.67f,.7f),scale);
                }
            }
            if(mode is 2 or 3 or 8 or 12)
                foreach(var (p,n) in v.Layout())
                    Mark(p,n<64?new(.84f,.4f,1,.81f):mode==8?new(.2f,.4f,.6f,.06f):
                        mode==12?new(.35f,.64f,1,.36f):new(.18f,.89f,.78f,.42f),4);
            if(mode is 0 or 4 or 5 or 11)
                foreach(var (p,m) in v.Inventory())
                {
                    if(mode==11&&p.Y<8*scale||mode==4&&!history)continue;
                    Mark(p,mode==0?new((float)Math.Log(1+8*m*scale*scale*scale),0,0,1):
                        mode==4?new(.49f,.55f,.68f,.38f):new(.18f,1,.69f,.72f));
                }
            if(!history)
            {
                if(mode==6)foreach(var p in trace.Arrivals)Mark(p,new(.99f,.74f,.26f,.8f));
                if(mode==7)foreach(var face in trace.Faces)Mark(face.From,new(.34f,.73f,1,.6f));
                if(mode==9)foreach(var p in trace.Removed)Mark(p,new(1,.31f,.22f,.75f),4);
                if(mode==10)foreach(var p in trace.New)Mark(p,new(.99f,.74f,.26f,.8f),4);
            }
            if(consolidation)Overlay(i,v,Mark);
            textures[i].Update(atlas);
        }
        Project();QueueRedraw();
    }
    Basis Frame=>Basis.FromEuler(new(pitch,yaw,0));
    void Project()
    {
        foreach(var s in shaders)
        {
            s.SetShaderParameter("eye",eye);s.SetShaderParameter("front",-Frame.Z);
            s.SetShaderParameter("right_dir",Frame.X);s.SetShaderParameter("up_dir",Frame.Y);
            s.SetShaderParameter("aspect",519f/605);s.SetShaderParameter("cut",cut?5.25f:10f);
            s.SetShaderParameter("clean",mode==0);s.SetShaderParameter("pitch",mode is 2 or 8?4f/scale:1f/scale);
            s.SetShaderParameter("emitter",one&&!history?source:Vector3.One*-10);
            s.SetShaderParameter("second",two&&!history?other:Vector3.One*-10);
        }
    }
    public override void _Process(double delta)
    {
        if(checking)return;
        int Axis(Key a,Key b)=>(Input.IsKeyPressed(a)?1:0)-(Input.IsKeyPressed(b)?1:0);
        eye+=Frame*new Vector3(Axis(Key.D,Key.A),Axis(Key.E,Key.Q),Axis(Key.S,Key.W))*(float)delta*5;
        Project();
        if(!playing)return;
        lag+=delta*speed;
        if(lag<Plume.Dt)return;
        for(int i=0;i<speed&&lag>=Plume.Dt;i++){Tick();lag-=Plume.Dt;}
        lag=Math.Min(.1,lag);Refresh();
    }
    public override void _Input(InputEvent ev)
    {
        if(checking)return;
        if(ev is InputEventMouseMotion motion&&(motion.ButtonMask&MouseButtonMask.Right)!=0)
        {yaw-=motion.Relative.X*.005f;pitch=Math.Clamp(pitch-motion.Relative.Y*.005f,-1.55f,1.55f);}
        if(index!=14&&ev is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click)
        {
            foreach(var r in screens)
            {
                if(!r.GetRect().HasPoint(click.Position))continue;
                var uv=(click.Position-r.Position)/r.Size;
                var ray=Frame*new Vector3((2*uv.X-1)*.51f*519/605,(1-2*uv.Y)*.51f,-1);
                if(ray.Y>=-.001f)continue;
                var p=eye+ray*((.35f-eye.Y)/ray.Y);
                if(p.X<1||p.X>=9||p.Z<1||p.Z>=9)continue;
                if(click.ShiftPressed){two=true;other=p;}else{one=true;source=p;}
            }
        }
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            switch(k.Keycode)
            {
                case Key.F2:consolidation=!consolidation;Reset(index);break;
                case Key.P when consolidation:stride=stride==1?4:1;break;
                case Key.N when consolidation:extra=extra switch{0=>1,1=>16,16=>256,_=>0};Rebuild();break;
                case Key.V when consolidation:policy=(policy+1)%4;Reset(index,false);break;
                case Key.Bracketleft:Reset(index-1);break;
                case Key.Bracketright:Reset(index+1);break;
                case Key.R:Reset(index,false);break;
                case Key.C:Camera();break;
                case Key.Space:playing=!playing;break;
                case Key.Period:playing=false;Tick();break;
                case Key.F:speed=speed==4?1:2*speed;break;
                case Key.Tab:focus=1-focus;break;
                case Key.M:int length=consolidation?Modes.Length:14;mode=(mode+(k.ShiftPressed?length-1:1))%length;break;
                case Key.X:cut=!cut;break;
                case Key.B:Capture();history=false;break;
                case Key.H:if(held[0]==null)Capture();history=!history;break;
                case Key.O:roof=!roof;Rebuild();break;
                case Key.I:window=!window;Rebuild();break;
                case Key.G:wind=!wind;break;
                case Key.T:heat=!heat;break;
                case Key.L:cull=!cull;break;
                case Key.Key1:if(index!=14)one=!one;break;
                case Key.Key2:if(index!=14)two=!two;break;
                case Key.Minus:rate=Math.Max(.5,rate-.5);break;
                case Key.Equal:rate=Math.Min(8,rate+.5);break;
                case Key.K:decay=Math.Max(0,decay-.25);break;
                case Key.J:decay=Math.Min(4,decay+.25);break;
                case Key.U:extent=(extent+1)%extents.Length;Reset(index,false);break;
                case Key.Y:scale=scale==1?4:scale/2;Reset(index,false);break;
            }
        }
        if(ev is not InputEventMouseMotion)Refresh();
    }

    public override void _Draw()
    {
        void Txt(int x,int y,string msg,Color c,int size=15)=>DrawString(ThemeDB.FallbackFont,new(x,y),msg,HorizontalAlignment.Left,-1,size,c);
        DrawRect(new(0,0,1440,930),Ink);
        Txt(24,35,consolidation?$"SPATIAL LAB     /     2D      +      CONSOLIDATION     /     {extents[extent]} m":"SPATIAL LAB     /     2C      +      ENVIRONMENTAL ACTIVITY",Mint,14);
        Txt(24,83,mode is 17 or 18?"Quarter-meter hatch":$"{index+1:00}   {Names[index]}",White,32);
        Txt(600,79,$"{Modes[mode]}    /    {(history?"HELD":playing?"LIVE":"PAUSED")}    {(history?heldAt:step)*.025:0.000} s    ×{speed}",Gold,19);
        for(int i=0;i<2;i++)
        {
            int x=24+531*i;
            var obs=View(i);
            DrawRect(new(x,109,519,37),i==focus?new("20565b"):new Color("152c41"));
            Txt(x+12,134,consolidation&&mode is 17 or 18?(i==0?"C3   /   Full":mode==17?"C3   /   Hybrid":"C3   /   Patch"):consolidation&&index!=14?(i==0?"Point   /   Full":"Selective   /   "+policies[policy]):index==14?(i==0?"W0   /   Direct ray":"W2   /   Directional segments"):i==0?"S3   /   Sparse blocks":"S4   /   Virtual layers",White,17);
            if(mode is not (17 or 18))Txt(x+320,134,$"{obs.Blocks:N0} blocks   {obs.Values:N0} values",Mint,13);
        }
        DrawRect(new(1086,24,330,727),new Color("112639"));
        var f=models[focus];var v=View(focus);
        int y=57;
        void Row(string key,string val){Txt(1102,y,key,Muted,14);Txt(1250,y,val,White,14);y+=26;}
        if(consolidation)
        {
            Txt(1102,y,focus==0?"CONTROL   /   WORK":"CANDIDATE   /   WORK",Mint,17);y+=32;
            WorkRows(Row);
        }
        else
        {
        Txt(1102,y,"LIVE METRICS    /    S"+(3+focus),Mint,17);y+=36;
        Row("Extent",extents[extent]+" m cube");
        Row("Cell · block",$"{1d/scale} · {4d/scale} m");
        Row("Potential",$"{f.Domain.Potential:N0}");
        Row("Inherited slots",$"{f.Domain.Potential-f.Slots:N0}");
        Row("Active · empty",$"{f.Active:N0} · {f.Slots-f.Active:N0}");
        Row("Inventory",$"{f.Issued-f.Dissipated-f.Displaced-f.Discarded:0.000000}");
        Row("Rate · decay",$"{rate:0.0} · {decay:0.00} /s");
        Row("Cross-block",$"{f.Crossings:N0}");
        Row("Array bytes",$"{f.Payload:N0}");
        Row("Allocated / step",$"{allocated[focus]:N0}");
        Row("View · held B",$"{8*f.Publish().Values:N0} · {8*(held[focus]?.Values??0):N0}");
        Row("Age",history?$"{.025*(step-heldAt):0.000} s":"0 s");
        Row("Starts · stops",$"{f.Starts} · {f.Stops}");
        Row("Expand · collapse",$"{f.Refinements} · {f.Collapses}");
        Row("Neighbor checks",$"{f.Inspections:N0}");
        Row("Wind · heat *",$"{(wind?f.Samples:0)} · {(heat?f.Samples:0)}");
        string Ms(long n)=>(n*1000d/Watch.Frequency).ToString("0.000")+" ms";
        Row("Step elapsed",Ms(elapsed[focus]));
        Row("Publish",Ms(published[focus]));
        Row("Geometry",Ms(geometry));
        Row("Hatch · windows",Room?$"{(roof?"open":"shut")} · {(window?"open":"shut")}":"outdoors");
        Row("Discarded",$"{f.Discarded:G4}");
        Row("Cutoff",cull?"ON   < 1e-6":"off");
        Txt(1102,705,"* Shared prescribed samples",Muted,13);
        }
        Txt(1102,729,"Local crop   10 × 13 × 10 m",Mint,14);
        Txt(24,787,"[  ]   Scenario       M   Mode       Tab   Inspect S3 / S4       X   Section       B   Bookmark       H   History       U   World       Y   Resolution       R   Reset",White);
        Txt(24,820,"Space   Play / pause       .   Step       F   Speed       Right drag   Look       WASD + QE   Fly       C   Home       Click / Shift click   Move sources       1 / 2   Toggle",Muted);
        Txt(24,853,"− / =   Emission       J / K   Decay + / −       L   Approximate cutoff       O   Hatch       I   Windows       G   Wind       T   Heat",Muted);
        Txt(24,896,consolidation?(mode is 17 or 18?"C3 probe   /   O   Pulse hatch     Blue   stored     Violet   derived     Gold   rebuilt owners     Tab   inspect candidate":
            "N   Shells     V   Lookup     P   Publish 1 / 4     F2   Lab     Gold   change or hot     Mint   cached or shared     Violet   native     Blue   direct"):models[0].Active>100000&&!cull?"100k preview guard reached. Reset, or enable L for charged approximate retirement.":history?"Held inventory and geometry   /   Live counters at right. Event overlays apply only to current state.":
            mode==4?"No inactive wet blocks. Bookmark and inspect history to see frozen inventory.":index==14?"Green   prevailing      Orange   sheltered      Blue   solid":
            "Gold   source or arrival       Mint   active       Violet   condensed       Coral   retired       Blue   geometry or donor",Gold);
    }

    async void Replay(string folder)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            var rows=new List<object>();
            for(int i=0;i<15;i++)
            {
                Reset(i);
                int ticks=i switch{0 or 4 or 13 or 14=>0,7=>109,6=>25,2 or 9 or 12=>40,_=>12};
                Capture();
                for(int j=0;j<ticks;j++)Tick();
                if(consolidation)
                {
                    if(!contacts[0].OrderedContacts().SequenceEqual(contacts[2].OrderedContacts()))throw new InvalidDataException("faces");
                    if(i==13){Tick();ticks++;}
                }
                var a=View(0).Inventory().ToArray();
                if(!a.SequenceEqual(View(1).Inventory()))throw new InvalidDataException("Paired replay "+i);
                rows.Add(new{i,ticks,active=a.Length,sum=a.Sum(x=>x.Mass),moment=a.Sum(x=>x.Mass*(x.P.X+37*x.P.Y+1373*x.P.Z)),
                    values=View(1).Values,models[1].Stops,models[1].Discarded});
                if(i==1)mode=2;
                if(i==6)mode=11;
                if(consolidation)
                {
                    focus=1;
                    mode=i switch{1=>15,4=>17,5=>18,9=>19,10=>16,13=>22,_=>mode};
                }
                Refresh();
                if(!rendered||(consolidation?i is not(1 or 4 or 5 or 9 or 10 or 13):i is not(1 or 4 or 6 or 9 or 13 or 14)))continue;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(folder,$"scene-{i}.png"))!=Error.Ok)throw new IOException();
            }
            string name=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,name+".json"),JsonSerializer.Serialize(rows));
            GD.Print("ACTIVITY PASS "+name);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
