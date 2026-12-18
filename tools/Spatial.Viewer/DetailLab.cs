using Godot;
using Detail;
using SpatialLab;
using static Detail.Space;
using static SpatialLab.PointOccupancy;
using System.Text.Json;
using V=Godot.Vector3;
using P=SpatialLab.GridPoint;
using K=Godot.Key;
using Field=Detail.View;

public partial class DetailLab:Node3D
{
    static readonly string[] Titles=["Ordinary terrain","One millimetre","Isolated exceptions","Quarter cells",
        "Wall aperture","Thin tunnel","Horizontal slab","Vertical column","Checkerboard","Nested authority",
        "Build and collapse","Sparse crossing"];
    readonly Camera3D eye=new(){Current=true,Near=.02f,Far=200};
    readonly ImmediateMesh mesh=new();
    readonly Label info=new(){Position=new(28,106)};
    readonly Label title=new(){Position=new(28,24)};
    readonly Label guide=new(){Position=new(28,800)};
    readonly CanvasLayer hud=new();
    readonly BaseMaterial3D faces=new StandardMaterial3D{VertexColorUseAsAlbedo=true,CullMode=BaseMaterial3D.CullModeEnum.Disabled};
    readonly BaseMaterial3D lines=new StandardMaterial3D{VertexColorUseAsAlbedo=true,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,NoDepthTest=true};
    readonly List<(V pos,float size,Color ink)> boxes=[],wires=[];
    static readonly Color Aqua=new("49e3cb"),Stone=new("6085ad"),Gold=new("ffb146"),Pink=new("e279ae"),Lilac=new("af91ff");
    readonly List<Field> frames=[];
    readonly List<Visit> trace=[];
    readonly List<(P tick,int depth,PointOccupancy? value)> actions=[];
    Writer writer=null!;
    Field Read=>frames[^(age+1)];
    Policy model=Policy.Adaptive;
    P cursor;
    int scene,age,edit=6,inspect=6,step,phase;
    bool replay,run,physical=true,logical=true,clean,fire;
    double elapsed;
    VoxelRay ray;
    Hit answer;
    Work cost=new();
    static readonly GridBounds Bounds=new(new(-32,-32,-32),new(65552,32,32));
    static V Vec(P p)=>new(p.X/1024f,p.Y/1024f,p.Z/1024f);
    public override void _Ready(){
        AddChild(new WorldEnvironment{Environment=new Godot.Environment{
            BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("091725"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.58f}});
        AddChild(new DirectionalLight3D{RotationDegrees=new(-60,-28,0),LightEnergy=1.25f});
        AddChild(new MeshInstance3D{Mesh=mesh});AddChild(eye);AddChild(hud);
        foreach(var label in new[]{title,info,guide}){
            hud.AddChild(label);
            label.AddThemeFontSizeOverride("font_size",label==title?23:16);
            label.AddThemeColorOverride("font_color",label==title?Aqua:new Color("eaf4fc"));
            label.AddThemeConstantOverride("outline_size",5);label.AddThemeColorOverride("font_outline_color",new("091725"));
        }
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--detail-check="));
        if(arg==null)Preset(4);else{replay=true;Replay(arg.Split('=',2)[1]);}
    }
    void Apply(P p,int d,PointOccupancy? value){
        if(value.HasValue)writer.Replace(p,d,value.Value);
        else writer.Restore(p,d);
        actions.Add((p,d,value));
    }
    void Preset(int id){
        scene=id;age=step=phase=0;run=false;fire=false;edit=6;inspect=6;
        writer=new(model);actions.Clear();frames.Clear();
        cursor=default;
        for(int z=-1;z<=1;z++)for(int x=-2;x<3;x++)Apply(new(1024*x,-1024,1024*z),4,Occupied);
        ray=new(new(-2,.125,.125),new(1,0,0),6);
        if(id==0)for(int j=0;j<3;j++)Apply(new(0,0,(j-1)*1024),4,Occupied);
        if(id==1){
            edit=inspect=14;cursor=new(512,512,512);Apply(cursor,14,Occupied);
            ray=new(new(-2,.5004,.5004),new(1,0,0),6);
        }
        if(id==2)for(int j=0;j<4;j++)Apply(new(j*256,j*128,j*128),7+j,j==1?Nonresident:Occupied);
        if(id is 4 or 5 or 11){
            int d=id==5?8:6;inspect=edit=d;
            for(int y=0;y<2;y++)for(int z=-1;z<=1;z++)Apply(new(0,y*1024,z*1024),4,Occupied);
            for(int x=0;x<1024;x+=Edge(d))Apply(new(x,0,0),d,Empty);
            ray=new(new(id==11?-16:-2,.025,.025),new(1,0,0),id==11?65552:6);
            if(id==11)Apply(new(65520*1024,0,0),4,Occupied);
        }
        if(id is 3 or 6 or 7 or 8){
            for(int i=0;i<64;i++){
                int x=i%4,y=i/4%4,z=i/16;
                if(id switch{3=>y<3&&(x==z||x==0),6=>y==1,7=>x==1&&z==1,_=>(x+y+z)%2==0})
                    Apply(new(x*256,y*256,z*256),6,Occupied);
            }
        }
        if(id==9){
            Apply(default,4,Occupied);Apply(default,5,Empty);Apply(default,6,Occupied);Apply(new(0,0,256),7,Nonresident);
            inspect=7;
        }
        if(id==10)for(int i=0;i<4;i++){Apply(new(i*256,0,0),6,Occupied);phase++;}
        // Keep the projection well-conditioned. Long range belongs to the query.
        eye.Near=id==1?.0002f:.02f;eye.Far=id==1?1:200;
        if(id==1){eye.Position=new(.502f,.502f,.503f);eye.LookAt(new(.5f,.5005f,.5005f));}
        else{eye.Position=new(-3.4f,2.35f,3.65f);eye.LookAt(new(.25f,.45f,.2f));}
        Publish();
    }
    void Publish(){
        frames.Add(writer.Publish());if(frames.Count>9)frames.RemoveAt(0);
        age=0;Probe();
    }
    void Probe(){
        trace.Clear();cost=new();
        answer=Read.Cast(Bounds,ray,counters:cost,trace:trace,budget:131072);
        step=trace.Count;
        DrawScene();
    }
    void Build(){
        int j=phase%128;
        int i=j<64?j:127-j;
        cursor=new(i%4*256,i/4%4*256,i/16*256);
        Apply(cursor,6,j<64?Occupied:Empty);phase++;Publish();
    }
    void ChangeModel(){
        model=(Policy)(((int)model+1)%6);
        var saved=actions.ToArray();actions.Clear();writer=new(model);frames.Clear();
        foreach(var a in saved)Apply(a.tick,a.depth,a.value);
        Publish();
    }
    void Volume(P p,int d){
        var v=Read.Measure(p,d);
        if(v.Kind==RegionOccupancy.Empty)return;
        if(d<inspect&&v.Unknown!=v.Total&&(v.Kind is RegionOccupancy.Mixed or RegionOccupancy.Unresolved)){
            int h=Edge(d+1);
            for(int i=0;i<8;i++)Volume(Space.Add(p,(i&1)*h,(i>>1&1)*h,(i>>2)*h),d+1);
            return;
        }
        var color=age>0?Lilac:v.Unknown>0?Pink:v.Kind==RegionOccupancy.Mixed?Gold:d>4?Aqua:Stone;
        boxes.Add((Vec(p),Edge(d)/1024f,color));
    }
    static V Corner(int i)=>new(i&1,i>>1&1,i>>2);
    void Segment(V a,V b,Color color){
        mesh.SurfaceSetColor(color);mesh.SurfaceAddVertex(a);mesh.SurfaceAddVertex(b);
    }
    void DrawScene(){
        mesh.ClearSurfaces();boxes.Clear();wires.Clear();
        for(int x=-2;x<=2;x++)for(int y=-1;y<=2;y++)for(int z=-1;z<=1;z++)
            Volume(new(x*1024,y*1024,z*1024),4);
        var entries=Read.Entries().ToArray();
        if(physical)foreach(var e in Read.Physical())wires.Add((Vec(e.Tick),Edge(e.Depth)/1024f,e.Page?Gold:Colors.Coral));
        if(logical){
            int n=Edge(inspect);
            var p=Align(cursor,inspect-1);
            for(int i=0;i<8;i++)wires.Add((Vec(p)+Corner(i)*(n/1024f),n/1024f,new("7c9ab4")));
        }
        wires.Add((Vec(Align(cursor,edit)),Edge(edit)/1024f,Colors.White));
        if(boxes.Count>0){
            mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles,faces);
            foreach(var (p,width,ink) in boxes){
                mesh.SurfaceSetColor(ink);
                int side=0;
                foreach(int j in new[]{0,1,3,0,3,2,4,6,7,4,7,5,0,4,5,0,5,1,2,3,7,2,7,6,0,2,6,0,6,4,1,5,7,1,7,3}){
                    mesh.SurfaceSetNormal((side++/6) switch{0=>V.Forward,1=>V.Back,2=>V.Down,3=>V.Up,4=>V.Left,_=>V.Right});
                    mesh.SurfaceAddVertex(p+Corner(j)*width);
                }
            }
            mesh.SurfaceEnd();
        }
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines,lines);
        if(!clean)foreach(var (p,width,ink) in wires)
            for(int j=0;j<8;j++)for(int k=1;k<=4;k*=2)if((j&k)==0)
                Segment(p+Corner(j)*width,p+Corner(j+k)*width,ink);
        V Point(double t)=>new((float)(ray.Origin.X+ray.Direction.X*t),(float)(ray.Origin.Y+ray.Direction.Y*t),(float)(ray.Origin.Z+ray.Direction.Z*t));
        if(clean&&step==0)Segment(default,default,Gold);
        for(int j=0;j<step;j++){
            var r=trace[j];Segment(Point(r.Span.Enter),Point(r.Span.Exit),j==step-1?Colors.White:r.Depth>4?Pink:Gold);
        }
        mesh.SurfaceEnd();
        var stats=Read.Stats();
        var s=Read.Measure(Align(cursor,edit),edit);
        int scope=Math.Max(4,edit-2);
        int slots=1<<(3*(edit-scope));
        int inherited=slots-entries.Count(e=>e.Depth==edit&&Align(cursor,scope)==Align(e.Tick,scope));
        var prev=step>0?trace[step-1]:default;
        title.Text=$"SPATIAL LAB     /     1G       ·       {scene+1:00}    {Titles[scene]}\n{model}     /     {(age==0?"Current":"Held")}   r{Read.Revision}";
        info.Text=$"Inspect   d{inspect}      Edit   d{edit}   {Edge(edit)/1024.0:0.######} m\n"+
            $"Selection   {s.Kind}     Base   {Read.Base.GetCell(Cell(cursor))}\n"+
            $"Roots   {Read.Base.Measure().Regions}     Refined metres   {stats.Cells}\n"+
            $"Overrides   {stats.Records}     Pages   {stats.Pages}     Lists   {stats.Lists}\n"+
            $"Virtual levels   {entries.Select(e=>e.Depth-5).DefaultIfEmpty(0).Max()}     Payload   {stats.Payload} B\n"+
            $"Inherited slots at d{edit}   {(edit==4?"base":inherited+"/"+slots)}\n"+
            $"Explicit solid   {entries.Count(e=>e.Value==Occupied)}     Gaps   {entries.Count(e=>e.Value==Nonresident)}\n"+
            $"Promote   {writer.Last.Promotion}     Demote   {writer.Last.Demotion}     Fold   {writer.Last.Fold}\n\n"+
            $"RAY     {answer.Proof}   /   {answer.Stop}\n"+
            $"Step   {step} / {trace.Count}    d{prev.Depth}    {prev.Value}\n"+
            $"Lookups   {cost.Lookups}     Groups   {cost.Groups}     Words   {cost.Words}\n"+
            $"Refine   {cost.Refine}     Resume   {cost.Resume}     Fine   {cost.Fine}\n\n"+
            "Blue   ordinary     Mint   fine\nPink   unavailable     Violet   history\nGold   pages     Coral   records     White   cursor";
        guide.Text="← →   Scenes       WASD / QE   Fly       RMB   Look       Shift   Fast       Tab   Storage       H   History       C   Clean\n"+
            "LMB   Aim       1 / 2 / 3 / 4   Solid / empty / unavailable / inherit       5 / 6   Fill / clear parent       [ ]   Edit depth       − +   Inspect\n"+
            "G   Lattice       P   Physical       B   Build step       Space   Build loop       F   Fire       N   Ray step       R   Replay ray       Home   Reset";
        hud.Visible=!clean;
    }
    public override void _Process(double delta){
        if(replay)return;
        int Axis(K positive,K negative)=>(Input.IsKeyPressed(positive)?1:0)-(Input.IsKeyPressed(negative)?1:0);
        V move=new(Axis(K.D,K.A),Axis(K.E,K.Q),Axis(K.S,K.W));
        eye.Position+=eye.Basis*move*(float)delta*(Input.IsKeyPressed(K.Shift)?20:scene==1?.003f:2);
        if(!(fire||run))return;
        elapsed+=delta;if(elapsed<.13)return;elapsed=0;
        if(run)Build();
        else{
            if(step<trace.Count){
                step++;
                while(step<trace.Count&&trace[step-1].Depth==0&&trace[step].Depth==0)step++;
            }else fire=false;
            DrawScene();
        }
    }
    public override void _UnhandledInput(InputEvent e){
        if(replay)return;
        if(e is InputEventMouseMotion mm&&Input.IsMouseButtonPressed(MouseButton.Right)){
            eye.RotateY(-mm.Relative.X*.004f);eye.RotateObjectLocal(V.Right,-mm.Relative.Y*.004f);
        }
        if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} mouse){
            var q=eye.ProjectRayNormal(mouse.Position);var pos=eye.Position;
            var r=Read.Cast(Bounds,new(new(pos.X,pos.Y,pos.Z),new(q.X,q.Y,q.Z),200));
            V p=pos+q*(r.Candidate==null?3:(float)(r.Span.Enter+.00001));
            cursor=new((long)Math.Floor(p.X*1024),(long)Math.Floor(p.Y*1024),(long)Math.Floor(p.Z*1024));
            DrawScene();
        }
        if(e is not InputEventKey {Pressed:true,Echo:false} key)return;
        switch(key.Keycode){
            case K.Right:Preset((scene+1)%12);return;
            case K.Left:Preset((scene+11)%12);return;
            case K.Home:Preset(scene);return;
            case K.Tab:ChangeModel();return;
            case K.H:age=(age+1)%frames.Count;Probe();return;
            case K.G:logical=!logical;break;
            case K.P:physical=!physical;break;
            case K.C:clean=!clean;break;
            case K.B:Build();return;
            case K.Space:run=!run;fire=false;break;
            case K.Bracketleft:edit=Math.Max(4,edit-1);break;
            case K.Bracketright:edit=Math.Min(14,edit+1);break;
            case K.Minus:inspect=Math.Max(4,inspect-1);break;
            case K.Equal:inspect=Math.Min(14,inspect+1);break;
            case K.Key1:case K.Key2:case K.Key3:case K.Key4:case K.Key5:case K.Key6:
                if(age!=0||edit==4&&key.Keycode==K.Key4)return;
                int d=key.Keycode is K.Key5 or K.Key6?4:edit;
                Apply(Align(cursor,d),d,key.Keycode switch{K.Key1 or K.Key5=>Occupied,K.Key3=>Nonresident,K.Key4=>null,_=>Empty});
                Publish();return;
            case K.F:
                var origin=eye.Position;var dir=-eye.Basis.Z;
                ray=new(new(origin.X,origin.Y,origin.Z),new(dir.X,dir.Y,dir.Z),65536);Probe();return;
            case K.N:step=(step+1)%(trace.Count+1);break;
            case K.R:run=false;fire=true;step=0;break;
            default:return;
        }
        DrawScene();
    }
    async void Replay(string folder){
        try{
            bool rendered=DisplayServer.GetName()!="headless";
            var states=new List<object>();
            for(int i=0;i<12;i++){
                Preset(i);
                void Save()=>states.Add(new{scene,model,age,stats=Read.Stats(),answer,cost,step,ordinary=Read.Base.Measure().Regions});
                Save();
                if(i==10){
                    Build();Save();
                    if(Read.Stats().Pages!=1)throw new InvalidDataException("promotion");
                    age=1;Probe();Save();age=0;Probe();
                }
                if(i==11&&cost.Resume==0)throw new InvalidDataException("no resume");
                if(!rendered)continue;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(folder,$"scene-{i}.png"))!=Error.Ok)throw new IOException();
            }
            string mode=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(states,new JsonSerializerOptions{IncludeFields=true}));
            GD.Print("DETAIL PASS "+mode);GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
