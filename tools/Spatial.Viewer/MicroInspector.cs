using Godot;
using Micro;
using SpatialLab;
using ChunkLab;
using System.Text.Json;
using static SpatialLab.PointOccupancy;

public partial class MicroInspector : Control
{
    static readonly string[] Scenes=["Single","Hole","Branch","Cluster","Scatter","Doorway","Dense","Gaps","Long ray","Fields"];
    static readonly string[] Layers=["Logical","Records","Payload","Inherited","Depth","Changes","Query","Scalar"];
    static readonly Color Bg=new("0c1624"),Panel=new("152538"),Rule=new("31475e"),Ink=new("eef5fa"),
        Dim=new("96b1c8"),Mint=new("54dfc5"),Blue=new("65acfc"),Gold=new("ffc767"),Purple=new("bc8bff");
    readonly List<(Rect2 box,Action action)> buttons=[];
    readonly List<View> history=[];
    readonly List<(Vector3 pos,Vector3 size,Color color)> boxes=[];
    readonly MultiMeshInstance3D display=new();
    readonly Camera3D camera=new(){Near=.05f,Far=500};
    readonly BoxMesh cube=new(){Material=new StandardMaterial3D{VertexColorUseAsAlbedo=true,Roughness=.86f}};
    Writer writer=null!;
    View Now=>history[selected];
    ScalarView field=null!;
    int scene=5,layer,depth=6,selected,axis=2,step,rate=4,created,restored;
    bool playing,door,checking;
    double clock;
    float yaw=.64f,pitch=-.44f,distance=29;
    Vector3 pivot=new(8,7,8);
    GridPoint tick=new(8192,2048,8192);
    GridPoint Cell=>new(tick.X>>10,tick.Y>>10,tick.Z>>10);
    float Edge=>16f/(1<<depth);
    Storage storage;
    RegionInfo info;
    WordInfo word;
    Micro.Trace trace=new();
    CastResult hit;
    int l2Bytes;
    static Vector3 Vec(GridPoint p)=>new(p.X,p.Y,p.Z);
    static GridPoint Tick(Vector3 v)=>new(Math.Clamp((long)(v.X*1024),0,16383),
        Math.Clamp((long)(v.Y*1024),0,16383),Math.Clamp((long)(v.Z*1024),0,16383));
    CellAddress Address=>Addressing.Grid.ResolveFinest(tick,depth);
    public override void _Ready()
    {
        var container=new SubViewportContainer{Position=new(18,126),Size=new(991,654),MouseFilter=MouseFilterEnum.Ignore};
        var world=new SubViewport{Size=new(991,654),OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        AddChild(container);container.AddChild(world);
        world.AddChild(camera);world.AddChild(display);
        world.AddChild(new DirectionalLight3D{RotationDegrees=new(-55,-28,0),LightEnergy=1.2f});
        camera.Environment=new Godot.Environment{BackgroundMode=Godot.Environment.BGMode.Color,BackgroundColor=new("101e30"),
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.58f};
        camera.Fov=48;
        ChangeAxis();Reset();
        string? arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--micro-check="));
        if(arg!=null){checking=true;Replay(arg.Split('=',2)[1]);}
    }
    void ChangeAxis()
    {
        var a=Enumerable.Range(0,64).Select(i=>((axis&4)>0?i%4:0)+((axis&2)>0?i/4%4:0)+((axis&1)>0?i/16:0)).ToArray();
        field=new ScalarWriter(default,4096,a).Acquire();
    }
    void Reset()
    {
        writer=new(mode:Discovery.Coarse);history.Clear();
        playing=false;step=created=restored=0;depth=4;door=false;
        tick=new(8192,8192,8192);layer=0;Home();
        switch(scene){
            case 0:writer.Set(Cell,Occupied);break;
            case 1:writer.FillRegion(default,Occupied);writer.Set(Cell,Empty);layer=2;break;
            case 2:depth=6;writer.Replace(Address,Occupied);layer=4;break;
            case 3:case 4:
                for(int i=0;i<64;i++){
                    int x=i%4,y=i/4%4,z=i/16;
                    writer.Set(scene==3?new(x+8,y+8,z+8):new(4*x,4*y,4*z),Occupied);
                }
                break;
            case 5:
                for(int i=0;i<512;i++){
                    int x=i%8,y=i/8%8,z=i/64;
                    if(y==0||x==0||z==0||z==7)writer.Set(new(x+4,y,z+4),Occupied);
                }
                tick=new(7*1024,1024,11*1024);
                Commit();ToggleDoor();return;
            case 6:case 7:
                for(int i=0;i<4096;i++){
                    var p=Addressing.Local(i);
                    if(scene==6&&(p.X+p.Y+p.Z)%2==0)writer.Set(p,Occupied);
                    if(scene==7&&p.Z==8)writer.Set(p,p.X<8?Nonresident:Occupied);
                }
                break;
            case 8:writer.Set(new(0,1,0),Occupied);writer.Set(new(1048576,0,0),Occupied);layer=6;break;
            case 9:depth=6;writer.Replace(Address,Occupied);layer=7;break;
        }
        Commit();
    }
    void ToggleDoor()
    {
        door=!door;
        for(int y=1;y<=3;y++)for(int x=7;x<=8;x++)writer.Set(new(x,y,11),door?Empty:Occupied);
        if(door)writer.Replace(Addressing.Grid.ResolveFinest(new(7*1024,1024,11*1024),6),Occupied);
        Commit();
    }
    void Commit()
    {
        int n=history.Count==0?0:history[^1].Measure().FineRecords;
        var v=writer.Publish();
        int diff=v.Measure().FineRecords-n;
        created+=Math.Max(diff,0);restored+=Math.Max(-diff,0);
        history.Add(v);if(history.Count>9)history.RemoveAt(0);
        selected=history.Count-1;step=0;Refresh();
    }
    void Edit(PointOccupancy state,bool root=false)
    {
        if(root)writer.FillRegion(default,state);else writer.Replace(Address,state);
        Commit();
    }
    void Home(){pivot=new(8,7,8);distance=29;yaw=.68f;pitch=-.43f;Orbit();}
    void Orbit()
    {
        // Keep the ratio moderate even when focusing on one 1/1024 m edit.
        camera.Near=Math.Min(.05f,distance*.1f);
        camera.Far=Math.Max(.25f,distance*20);
        camera.Rotation=new(pitch,yaw,0);
        camera.Position=pivot+camera.Basis.Z*distance;
    }
    void Refresh()
    {
        var v=Now;
        storage=v.Measure();info=v.Describe(Cell);word=v.Inspect(Cell);
        trace=new();
        int end=scene==8?1048592:16;
        hit=v.Cast(new(default,new(end,16,16)),new(new(0,scene==8?.5:Cell.Y+.5,scene==8?.5:Cell.Z+.5),new(1,0,0),end),trace:trace);
        step=Math.Clamp(step,0,Steps-1);
        var l2=new ChunkWriter(LocalOrder.Nested);
        for(int i=0;i<4096;i++){
            var p=Addressing.Local(i);
            var b=v.Inspect(p).Base;
            ulong bit=1UL<<i;
            if((b.KnownBits&bit)==0)l2.Set(p,Nonresident);
            else if((b.OccupiedBits&bit)!=0)l2.Set(p,Occupied);
        }
        var l=l2.Publish().Find(default);l2Bytes=l.Bytes+l.GapBytes;
        RedrawWorld();
    }
    int Steps=>Math.Max(1,scene==8?(int)trace.Summary:trace.Cells.Count);
    void Box(Vector3 pos,Vector3 size,Color color)=>boxes.Add((pos,size,color));
    void Frame(Vector3 min,float n,Color color,float w)
    {
        for(int i=0;i<4;i++){
            float a=n*(i&1),b=n*(i>>1);
            Box(min+new Vector3(n/2,a,b),new(n,w,w),color);
            Box(min+new Vector3(a,n/2,b),new(w,n,w),color);
            Box(min+new Vector3(a,b,n/2),new(w,w,n),color);
        }
    }
    void RedrawWorld()
    {
        boxes.Clear();
        var v=Now;
        Frame(default,16,Rule,.05f);
        for(int i=0;i<=16;i++){
            Box(new(i,-.05f,8),new(.027f,.02f,16),Rule);
            Box(new(8,-.05f,i),new(16,.02f,.027f),Rule);
        }
        if(layer==1){
            if(info.Form!=Form.Absent)Frame(default,16,Mint,.11f);
            for(int i=0;i<64;i++){
                var p=Addressing.Local(i*64);
                var b=v.Inspect(p);
                if(b.PayloadOffset>=0||b.Base.KnownBits!=ulong.MaxValue)
                    Frame(Vec(p)+Vector3.One*.08f,3.84f,b.Base.KnownBits!=ulong.MaxValue?Purple:Blue,.075f);
            }
        }
        for(int i=0;i<4096;i++){
            var p=Addressing.Local(i);var pos=Vec(p)+Vector3.One*.5f;
            var b=v.Inspect(p).Base;ulong bit=1UL<<i;
            bool gap=(b.KnownBits&bit)==0,solid=(b.OccupiedBits&bit)!=0;
            bool explicitCell=info.Form==Form.Dense||solid!=info.Holes||gap;
            if(layer==7)continue;
            if(layer==1&&!(info.Form==Form.Single&&explicitCell))continue;
            if(layer==2&&!explicitCell)continue;
            if(layer==3&&explicitCell)continue;
            if(layer==5){
                if(selected==0||history[selected-1].Inspect(p).Base==b)continue;
            }else if(layer!=1&&layer!=2&&layer!=3&&!solid&&!gap)continue;
            var color=gap?Purple:layer==5?Gold:solid?Mint:layer==3?Rule:Gold;
            Box(pos,Vector3.One*(layer==3?.17f:layer==4?.34f:.86f),color);
        }
        if(layer==7)for(int i=0;i<64;i++){
            int val=field.Get(i);
            Box(new(i%4*4+2,i/4%4*4+2,i/16*4+2),Vector3.One*2.7f,Blue.Lerp(Gold,val/9f));
        }
        foreach(var d in v.Details(Cell)){
            float size=d.Edge/1024f;
            var pos=new Vector3(d.X,d.Y,d.Z)/1024;
            if(layer!=4||size<=Edge)Box(pos+Vector3.One*size/2,Vector3.One*size*.92f,d.State==Nonresident?Purple:d.State==Occupied?Gold:Blue);
            Frame(pos,size,Gold,size*.04f);
        }
        if(layer==6){
            if(scene==8){
                for(int j=0;j<Steps;j++)Box(new(16f*j/Steps,7,8),new(.013f,j==step?2:j%64==0?1:.38f,.12f),
                    j==step?Gold:j<step?Mint:Rule);
                Frame(new(15,6.5f,7.5f),1,Gold,.09f);
            }else for(int j=0;j<trace.Cells.Count;j++)Box(Vec(trace.Cells[j])+Vector3.One*.5f,
                Vector3.One*(j==step?1.05f:.4f),j==step?Gold:Blue);
        }
        Frame(Vec(Addressing.Grid.GetFinestBounds(Address).Min)/1024,Edge,Gold,Edge*.06f);
        var mesh=new MultiMesh{TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=cube,InstanceCount=boxes.Count};
        for(int i=0;i<boxes.Count;i++){
            var (pos,size,color)=boxes[i];
            mesh.SetInstanceTransform(i,new(Basis.Identity.Scaled(size),pos));
            mesh.SetInstanceColor(i,color);
        }
        display.Multimesh=mesh;
        QueueRedraw();
    }

    void Focus()
    {
        pivot=Vec(Addressing.Grid.GetFinestBounds(Address).Min)/1024+Vector3.One*Edge/2;
        distance=Edge*3.3f;Orbit();
    }
    public override void _Process(double delta)
    {
        if(checking)return;
        float Axis(Key a,Key b)=>(Input.IsKeyPressed(a)?1:0)-(Input.IsKeyPressed(b)?1:0);
        var deltaPos=new Vector3(Axis(Key.D,Key.A),Axis(Key.E,Key.Q),Axis(Key.S,Key.W));
        if(deltaPos!=Vector3.Zero){
            pivot+=camera.Basis*deltaPos*(float)delta*Math.Max(.003f,distance*.48f);Orbit();
        }
        if(!playing)return;
        clock+=delta*rate;
        if(clock>=1){step=(step+(int)clock)%Steps;clock%=1;RedrawWorld();}
    }
    void Pick(Vector2 screen,bool plane)
    {
        var origin=camera.ProjectRayOrigin(screen);
        var ray=camera.ProjectRayNormal(screen);
        float near=float.PositiveInfinity;
        if(!plane)foreach(var (pos,size,_) in boxes){
            if(size[(int)size.MinAxisIndex()]<Math.Min(Edge*.1f,.1f))continue;
            float enter=0,exit=near;
            for(int axis=0;axis<3;axis++){
                float d=ray[axis],x=pos[axis]-origin[axis],half=size[axis]/2;
                if(d==0){if(Math.Abs(x)>half)exit=-1;continue;}
                enter=Math.Max(enter,x/d-half/Math.Abs(d));
                exit=Math.Min(exit,x/d+half/Math.Abs(d));
            }
            if(enter<exit)near=enter;
        }
        if(float.IsInfinity(near)&&Math.Abs(ray.Y)>.0001f)near=(tick.Y/1024f-origin.Y)/ray.Y;
        if(!float.IsFinite(near)||near<0)return;
        tick=Tick(origin+ray*(near+Edge*.001f));
        Refresh();
    }
    public override void _GuiInput(InputEvent e)
    {
        if(checking)return;
        if(e is InputEventMouseMotion m&&(m.ButtonMask&(MouseButtonMask.Right|MouseButtonMask.Middle))!=0){
            var pos=camera.Position;
            yaw-=m.Relative.X*.006f;pitch=Math.Clamp(pitch-m.Relative.Y*.006f,-1.54f,1.54f);
            Orbit();
            if((m.ButtonMask&MouseButtonMask.Right)!=0){pivot+=pos-camera.Position;Orbit();}
            return;
        }
        if(e is not InputEventMouseButton b||!b.Pressed)return;
        foreach(var (rect,action) in buttons)if(rect.HasPoint(b.Position)&&b.ButtonIndex==MouseButton.Left){
            action();QueueRedraw();return;
        }
        if(b.ButtonIndex==MouseButton.Left)Pick(b.Position-new Vector2(18,126),b.ShiftPressed);
        if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown){
            distance=Math.Clamp(distance*(b.ButtonIndex==MouseButton.WheelUp?.8f:1.25f),.001f,300f);Orbit();
        }
    }
    void Text(string s,float x,float y,int size,Color color)=>DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,color);
    void Button(int x,int y,int width,string label,Action action,bool active=false)
    {
        var box=new Rect2(x,y,width,32);
        buttons.Add((box,action));DrawRect(box,active?Mint:Rule);
        DrawString(ThemeDB.FallbackFont,new(x,y+21),label,HorizontalAlignment.Center,width,14,active?Bg:Ink);
    }
    void Nudge(int axis,int sign)
    {
        int delta=(1<<(14-depth))*sign;
        long Move(long n)=>Math.Clamp(n+delta,0,16383);
        tick=axis==0?tick with{X=Move(tick.X)}:axis==1?tick with{Y=Move(tick.Y)}:tick with{Z=Move(tick.Z)};
        Refresh();
    }
    public override void _Draw()
    {
        if(history.Count==0)return;
        buttons.Clear();
        DrawRect(new(0,0,1440,930),Bg);
        Text("MICRO  /  1D",21,39,21,Mint);
        for(int i=0;i<Scenes.Length;i++){
            int j=i;Button(194+123*i,16,118,Scenes[j],()=>{scene=j;Reset();},scene==i);
        }
        for(int i=0;i<Layers.Length;i++){
            int j=i;Button(18+124*i,74,118,Layers[j],()=>{layer=j;RedrawWorld();},layer==i);
        }
        Button(1028,74,96,"Older",()=>{selected=Math.Max(0,selected-1);Refresh();});
        Button(1131,74,179,$"View  {selected+1} / {history.Count}   ·   r{Now.Revision}",()=>{selected=history.Count-1;Refresh();},selected==history.Count-1);
        Button(1317,74,103,"Newer",()=>{selected=Math.Min(history.Count-1,selected+1);Refresh();});
        DrawRect(new(1028,126,392,787),Panel);
        Text("REGION   /   "+info.Form.ToString().ToUpperInvariant(),1046,158,19,Mint);
        int y=191;
        void Line(string name,string value,Color? c=null){
            Text(name,1046,y,14,Dim);
            DrawString(ThemeDB.FallbackFont,new(1193,y),value,HorizontalAlignment.Right,208,14,c??Ink);y+=25;
        }
        var sample=Now.At(tick);
        var desc=Now.Logical(Address);
        int index=Addressing.Index(Cell);
        Line("Position · m",$"{tick.X/1024.0:0.####}, {tick.Y/1024.0:0.####}, {tick.Z/1024.0:0.####}");
        Line("Depth / size",$"{depth}   /   {Edge:0.######} m",Gold);
        Line("Sample / source",$"{sample.Value}   /   d{sample.SourceDepth}");
        Line("Region result",desc.Occupancy.ToString(),Mint);
        Line("Brick / bit / byte",$"{index>>6}   /   {index&63}   /   "+(word.PayloadOffset<0?"inline or absent":word.PayloadOffset.ToString()));
        Line("Base occupied",$"{word.Base.OccupiedBits:X16}");
        Line("Known",$"{word.Base.KnownBits:X16}");
        Line("Exceptions",$"{(info.Holes?"holes":"solid")}   /   {(info.Holes?4096-info.BaseCount:info.BaseCount)}");
        Line("Fine edits / region",info.Overrides.ToString());
        Line("Axes / value",$"{Convert.ToString(axis,2).PadLeft(3,'0')}   /   {field.At(tick)}   /   {field.Bytes} B");
        y+=7;DrawLine(new(1046,y-16),new(1402,y-16),Rule);
        Line("Logical sites / root",$"{1L<<(3*depth):N0}");
        Line("Regions / arrays",$"{storage.Regions}   /   {storage.ArrayPayloads}");
        Line("Value / gaps / fine",$"{storage.ValueBytes} + {storage.CoverageBytes} + {storage.FineRecords*20} B");
        Line("Directory estimate",$"{storage.DirectoryBytes:N0} B   /   {storage.Partitions} parts");
        Line("L2 base · local",$"{l2Bytes} B   /   C {info.Payload+info.Coverage} B");
        Line("Writer / last scratch",$"{writer.Capacity} slots   /   {writer.Last.ScratchBytes} B");
        Line("Old structural sum",$"{history.Take(history.Count-1).Sum(a=>{var t=a.Measure();return t.DirectoryBytes+t.ValueBytes+t.CoverageBytes+t.FineRecords*20;}):N0} B");
        Line("Last change / copy",$"{writer.Last.Touched}   /   {writer.Last.Copied} entries");
        Line("Added / removed",$"{created}   /   {restored} fine");
        Line("Index / skipped",$"{trace.Summary}   /   {trace.Skipped}");
        Line("Probes / cells",$"{trace.Probes}   /   {trace.Fine}");
        Line("Ray proof",hit.Stop==QueryStop.InspectionDepth?"Unresolved · refined":hit.Proof+"   ·   "+hit.Stop,Gold);
        Line("Playback",$"{step+1} / {Steps}   ·   {rate} / s");
        Button(1046,777,77,"Step",()=>{step=(step+1)%Steps;layer=6;RedrawWorld();});
        Button(1130,777,86,playing?"Pause":"Play",()=>{playing=!playing;layer=6;RedrawWorld();},playing);
        Button(1223,777,75,"Speed",()=>rate=rate==256?1:rate*4);
        Button(1305,777,96,"Axis +",()=>{axis=(axis+1)%8;ChangeAxis();layer=7;RedrawWorld();});
        Text("Tracked payloads  ·  structural estimates",1047,841,14,Dim);
        Text("Teal solid    Violet unknown    Gold selection",1047,868,14,Dim);
        Text(selected==history.Count-1?"Editing current view":"Edits always apply to latest",1047,895,14,Gold);
        Button(18,796,96,"Place",()=>Edit(Occupied));Button(120,796,98,"Remove",()=>Edit(Empty));
        Button(224,796,103,"Unknown",()=>Edit(Nonresident));
        Button(333,796,115,"Fill region",()=>Edit(Occupied,true));Button(454,796,109,"Clear root",()=>Edit(Empty,true));
        Button(569,796,111,"Door",ToggleDoor);
        Button(686,796,107,"Finer +",()=>{depth=Math.Min(14,depth+1);RedrawWorld();});
        Button(799,796,106,"Coarser",()=>{depth=Math.Max(0,depth-1);RedrawWorld();});
        Button(911,796,98,"Reset",Reset);
        for(int i=0;i<6;i++){int k=i;Button(18+63*i,839,58,"XYZ"[i/2]+(i%2==0?" −":" +"),()=>Nudge(k/2,k%2==0?-1:1));}
        Button(403,839,97,"Focus",Focus);Button(506,839,100,"Home",Home);
        Text(layer==6&&scene==8?"Compressed distance · 1,024 m per bar":layer==5?"Gold shows changed base bricks":layer==3?"Inherited sites in muted blue":"Selected root  ·  16 m across",624,860,15,Mint);
        Text("Click inspect   /   Shift + click plane   /   Middle orbit   /   Right look   /   Wheel zoom   /   WASD fly   /   Q E down and up",19,899,15,Dim);
    }
    async void Replay(string folder)
    {
        try{
            bool rendered=DisplayServer.GetName()!="headless";
            List<object> frames=[];
            async Task Capture(string name){
                frames.Add(new{name,scene,layer,selected,depth,tick,storage,info,word,hit,trace.Summary,trace.Fine,trace.Skipped,
                    axes=field.Axes,now=Now.At(tick),region=Now.Logical(Address),instances=boxes.Count});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!rendered)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(folder,name+".png"))!=Error.Ok)throw new IOException(name);
            }
            for(scene=0;scene<Scenes.Length;scene++){
                Reset();
                if(scene==3&&info.Form!=Form.Ranked||scene==4&&info.Form!=Form.Cells||scene==6&&info.Form!=Form.Dense)
                    throw new Exception("encoding");
                await Capture("preset-"+scene);
                if(scene==2){
                    depth=14;Edit(Occupied);Edit(Empty);Focus();await Capture("fine-hole");
                    depth=6;Edit(Empty);Home();if(storage.Regions!=0)throw new Exception("restore");
                    await Capture("restored");
                }
                if(scene==5){
                    layer=1;Refresh();await Capture("physical");
                    ToggleDoor();layer=5;Refresh();await Capture("changed");
                    selected--;layer=0;Refresh();await Capture("history");
                }
                if(scene==8){
                    if(hit.Candidate?.Cell.X!=1048576)throw new Exception("far");
                    step=Steps/2;RedrawWorld();await Capture("query");
                }
                if(scene==9)foreach(int mask in new[]{0,5,7}){
                    axis=mask;ChangeAxis();RedrawWorld();await Capture("axes-"+mask);
                }
            }
            string mode=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(frames));
            GD.Print("MICRO PASS "+mode);GetTree().Quit();
        }catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
    }
}
