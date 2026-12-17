using Godot;
using SpatialLab;
using ChunkLab;
using System.Text.Json;
using Stopwatch=System.Diagnostics.Stopwatch;

public partial class ChunkInspector : Control
{
    const int Far=8192;
    static readonly GridBounds World=new(new(0,0,0),new(Far+16,16,16));
    static readonly string[] Models=["C0  Plane","C1  Sparse","C2  Polarity","A3  Fixed","A0  Compact","A1  Lean","A2  Uniform","W2  Paged"];
    static readonly string[] Modes=["T0  Direct","T1  Clip","T2  Coarse"];
    static readonly string[] Scenes=["Islands","Cluster","Scatter","Full","Threshold","Unknown","Approach"];
    static readonly DomainLattice Grid=new(4,4,4,4);
    readonly HashSet<GridPoint> filled=[];
    readonly List<(Rect2 rect,Action click)> buttons=[];
    ChunkWriter? custom;
    SandboxChunks? fixedWriter;
    OccupancyWorld? core;
    WsvtWorld? wide;
    ChunkView? now,held;
    SandboxRead current,prior;
    PathTrace trace=new(true);
    BrickRayResult result,old;
    int model=2,mode=2,preset,focus=4096,depth=7,density=64;
    bool overlay=true,showOld;
    double queryUs,editUs;
    int dirty=-1;
    string transition="Seed";
    static VoxelRay Ray=>new(new(.5,7.5,7.5),new(1,0,0),Far+15);
    static readonly Color Bg=new("0a1422"),Panel=new("111f31"),Ink=new("e2eff7"),Sub=new("91a9bd"),
        Rule=new("2b4056"),Aqua=new("4cd8c5"),Gold=new("ffbe65"),Purple=new("bc97ff"),Blue=new("68aff9");

    public override void _Ready()
    {
        Reset();
        var arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--chunk-check="));
        if(arg!=null)CheckReplay(arg.Split('=',2)[1]);
    }
    void Reset()
    {
        filled.Clear();
        focus=preset is 1 or 2 or 3 or 4 ? 0:4096;
        depth=7;
        if(preset!=6)filled.Add(new(0,0,0));
        filled.Add(new(Far+8,7,7));
        if(preset is 1 or 2 or 3 or 4)
        {
            filled.Remove(new(0,0,0));
            int n=preset==3?4096:preset==4?255:density;
            for(int i=0;i<n;i++)
            {
                int k=preset==2?(i*1571+39)&4095:i;
                filled.Add(new(k%16,k/16%16,((k/256)+7)%16));
            }
        }
        Rebind();
    }
    void Set(GridPoint p,PointOccupancy value)
    {
        if(custom!=null)custom.Set(p,value);
        else if(fixedWriter!=null)fixedWriter.Set(p,value);
        else if(value==PointOccupancy.Nonresident)
        {
            if(((p.X|p.Y|p.Z)&3)!=0)return;
            if(wide!=null)wide.StageWord(p,default);
            else core!.StageRegion(Grid.ResolveFinest(p,2),OccupancyAuthority.Unavailable);
        }
        else if(wide!=null)wide.StageCell(p,value==PointOccupancy.Occupied);
        else core!.StageCell(p,value==PointOccupancy.Occupied);
    }
    void Publish()
    {
        held=now;prior=current;
        if(custom!=null)now=custom.Publish();
        else if(fixedWriter!=null)current=new(fixedWriter.Publish(),Grid,World);
        else if(wide!=null)current=new OccupancyView(wide.Publish());
        else current=core!.Publish();
    }
    void Rebind()
    {
        now=held=null;
        current=prior=default;
        custom=model<3?new((EncodingPolicy)model,(Travel)mode):null;
        fixedWriter=model==3?new(true):null;
        wide=model==7?new(Grid,WsvtLayout.Paged):null;
        core=model is >=4 and <=6?new(Grid,model switch{4=>OccupancyProfile.Compact,5=>OccupancyProfile.Lean,_=>OccupancyProfile.Uniform}):null;
        foreach(var p in filled)Set(p,PointOccupancy.Occupied);
        if(preset==5)
            for(int i=0;i<64;i++)Set(new(4096+i%4,4+i/4%4,4+i/16),PointOccupancy.Nonresident);
        Publish();held=now;prior=current;dirty=-1;editUs=0;showOld=false;transition="Seed published";
        Inspect();
    }
    PointOccupancy State(GridPoint p,bool previous=false)=>model<3?(previous?held:now)!.GetCell(p):(previous?prior:current).GetCell(p);
    string TypeOf(ChunkView? snapshot)=>snapshot?.Find(new(focus/16,0,0)).Kind??(model==3?"fixed planes":"native");
    void Edit(int x,int y)
    {
        GridPoint p=new(focus+x,y,depth);
        if(State(p)==PointOccupancy.Nonresident)return;
        bool add=filled.Add(p);
        if(!add)filled.Remove(p);
        long start=Stopwatch.GetTimestamp();
        Set(p,add?PointOccupancy.Occupied:PointOccupancy.Empty);
        Publish();
        editUs=Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        transition=TypeOf(held)+" → "+TypeOf(now);
        dirty=focus;showOld=false;
        Inspect();
    }
    void Inspect()
    {
        trace=new(true);
        long start=Stopwatch.GetTimestamp();
        result=now==null?current.Cast(Ray).Backing:now.Cast(World,Ray);
        queryUs=Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        old=held==null?prior.Cast(Ray).Backing:held.Cast(World,Ray);
        now?.Cast(World,Ray,trace:trace);
        if(fixedWriter!=null)
        {
            var c=new SandboxChunks.Counters();
            SandboxChunks.Cast(current.Chunks!,World,Ray,c);
            trace.Probes=c.Probes;trace.Missing=c.Missing;trace.Fine=c.Fine;
        }
        QueueRedraw();
    }
    public override void _GuiInput(InputEvent e)
    {
        if(e is not InputEventMouseButton {Pressed:true} b)return;
        var p=b.Position;
        if(b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {depth=(depth+(b.ButtonIndex==MouseButton.WheelUp?1:15))%16;QueueRedraw();return;}
        foreach(var button in buttons)if(button.rect.HasPoint(p)){button.click();QueueRedraw();return;}
        if(new Rect2(50,206,448,448).HasPoint(p))Edit((int)((p.X-50)/28),15-(int)((p.Y-206)/28));
        if(new Rect2(50,766,1340,70).HasPoint(p)){
            focus=Math.Clamp((int)((p.X-50)*513/1340),0,512)*16;
            QueueRedraw();
        }
    }
    void TextAt(string s,float x,float y,int size=15,Color? color=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,color??Ink);
    void ButtonAt(float x,float y,float width,string label,Action action,bool active=false)
    {
        Rect2 rect=new(x,y,width,32);
        buttons.Add((rect,action));
        DrawRect(rect,active?Aqua:Rule);
        DrawString(ThemeDB.FallbackFont,new(x,y+22),label,HorizontalAlignment.Center,width,14,active?Bg:Ink);
    }
    static string Hit(BrickRayResult r)=>r.Candidate is {} h?$"x {h.Cell.X:N0}":"none";
    void Cube(float x,float y,Color c)
    {
        Vector2[] face=[new(x-12,y),new(x,y-6),new(x+12,y),new(x,y+6)];
        DrawColoredPolygon(face,c);
        DrawColoredPolygon([new(x-12,y),new(x,y+6),new(x,y+18),new(x-12,y+12)],c.Darkened(.34f));
        DrawColoredPolygon([new(x+12,y),new(x,y+6),new(x,y+18),new(x+12,y+12)],c.Darkened(.16f));
    }
    public override void _Draw()
    {
        buttons.Clear();
        DrawRect(new(0,0,1440,930),Bg);
        TextAt("CHUNK LAB",30,41,24,Aqua);
        TextAt("01C    /    Occupancy & traversal",216,40,18);
        for(int j=0;j<Scenes.Length;j++){int k=j;ButtonAt(547+j*124,15,118,Scenes[j],()=>{preset=k;Reset();},j==preset);}
        for(int j=0;j<Models.Length;j++){int k=j;ButtonAt(30+125*j,72,119,Models[j],()=>{model=k;Rebind();},j==model);}
        if(model<3)for(int j=0;j<3;j++){int k=j;ButtonAt(1040+126*j,72,120,Modes[j],()=>{mode=k;Rebind();},j==mode);}
        else TextAt("Native traversal   /   "+Models[model],1060,94,16,Sub);
        DrawRect(new(28,130,492,574),Panel);
        DrawRect(new(536,130,450,574),Panel);
        DrawRect(new(1002,130,408,574),Panel);
        TextAt($"XY slice    /    Z {depth}",50,176,18);
        ButtonAt(244,153,94,"4³ bricks",()=>overlay=!overlay,overlay);
        ButtonAt(345,153,152,showOld?"Previous view":"Current view",()=>showOld=!showOld,showOld);
        var block=showOld?held:now;
        Color paint=TypeOf(block) switch{"dense"=>Blue,"full" or "holes"=>Gold,_=>Aqua};
        for(int y=0;y<16;y++)for(int x=0;x<16;x++)
        {
            GridPoint p=new(focus+x,y,depth);
            var state=State(p,showOld);
            var rect=new Rect2(50+x*28,206+(15-y)*28,27,27);
            DrawRect(rect,state==PointOccupancy.Occupied?paint:state==PointOccupancy.Nonresident?Purple:Bg);
            if(State(p)!=State(p,true))DrawRect(rect,Gold,false,3);
            if(overlay&&x%4==0&&y%4==3)DrawRect(new(rect.Position,new(112,112)),Rule,false,2);
        }
        if(depth==7)
        {
            DrawLine(new(50,444),new(498,444),new Color(Gold,.45f),2);
            foreach(var p in trace.Cells!)if(p.X>=focus&&p.X<focus+16)DrawCircle(new(64+28*(p.X-focus),444),4,Gold);
        }
        TextAt("Click a cell to toggle   ·   Wheel changes Z   ·   Gold marks edits",50,684,14,Sub);
        TextAt($"Chunk   /   X {focus:N0}–{focus+15:N0}",558,176,18);
        TextAt(TypeOf(block).ToUpperInvariant(),858,176,15,paint);
        for(int y=0;y<16;y++)for(int sum=0;sum<=30;sum++)for(int x=0;x<16;x++)
        {
            int z=sum-x;
            if(z<0||z>15)continue;
            var cell=State(new(focus+x,y,z),showOld);
            if(cell!=PointOccupancy.Empty)Cube(761+(x-z)*12,400+sum*6-y*12,cell==PointOccupancy.Nonresident?Purple:paint);
        }
        if(!Enumerable.Range(0,16).Any(x=>State(new(focus+x,7,depth),showOld)!=PointOccupancy.Empty)&&
            !filled.Any(p=>p.X>=focus&&p.X<focus+16)&&preset!=5)
            TextAt("Empty chunk   ·   Select a site below",614,420,16,Sub);
        ButtonAt(558,618,63,"−",()=>Density(-1));
        ButtonAt(629,618,260,"Scatter / cluster density   "+density,()=>Density(1));
        ButtonAt(897,618,63,"+",()=>Density(1));
        TextAt("Sparse",558,683,14,Aqua);TextAt("Dense",650,683,14,Blue);
        TextAt("Full / holes",744,683,14,Gold);TextAt("Unknown",874,683,14,Purple);

        TextAt("Current publication",1026,176,19);
        int line=0;
        void Row(string label,string value,Color? c=null)
        {
            float y=215+line++*30;
            TextAt(label,1026,y,15,Sub);
            DrawString(ThemeDB.FallbackFont,new(1196,y),value,HorizontalAlignment.Right,190,15,c??Ink);
        }
        var entries=now?.Entries().Select(e=>e.Value).ToArray();
        Row("Revision",(now?.Revision??current.Revision).ToString());
        Row("Resident chunks",entries?.Length.ToString()??(fixedWriter!=null?current.Chunks!.Buckets.Sum(b=>b?.Count??0).ToString():"native"));
        Row("Sparse / dense / full",entries==null?"—":$"{entries.Count(b=>!b.Dense&&b.Count is >0 and <4096)} / {entries.Count(b=>b.Dense)} / {entries.Count(b=>b.Count==4096)}");
        Row("Plane + index data",entries==null?"—":$"{entries.Sum(b=>b.Bytes+b.GapBytes):N0} B");
        Row("Changed / copied",custom==null?"—":$"{custom.Changed} / {custom.Copied}");
        Row("Last edit",transition,Gold);
        Row("Publish with edit",editUs.ToString("N2")+" µs");
        DrawLine(new(1026,414),new(1386,414),Rule);
        line++;
        Row("Result",result.Proof+" · "+result.Stop,result.Proof==RayProof.Hit?Aqua:Gold);
        Row("Candidate",Hit(result));
        Row("Prior candidate",Hit(old));
        Row("Directory visits",model>3?"—":trace.Probes.ToString("N0"));
        Row("Absent / bypassed¹",model>3?"—":$"{trace.Missing} / {trace.Skipped}");
        Row("Summary probes",now==null?"—":trace.Summary.ToString());
        Row("Fine cells",model>3?"—":trace.Fine.ToString());
        Row("Last ray",queryUs.ToString("N2")+" µs");
        DrawRect(new(28,720,1382,190),Panel);
        TextAt("Ray   +X    /    Y 7.5, Z 7.5",50,751,17);
        TextAt("0 m",50,787,13,Sub);TextAt("8,208 m",1326,787,13,Sub);
        TextAt("Select a chunk on the strip",1035,751,14,Sub);
        float X(long x)=>50+1340*x/8208f;
        DrawRect(new(50,798,1340,22),Rule);
        foreach(var k in trace.Bypassed!)DrawRect(new(X(k.X*1024),798,1340*1024/8208f,22),new("234574"));
        foreach(var visit in trace.Visits!)DrawRect(new(X(visit.key.X*16),798,2,22),visit.resident?Aqua:Sub);
        if(now?.Envelope is {} env)DrawLine(new(X(env.Min.X),792),new(X(env.Max.X),792),Aqua,2);
        foreach(var k in filled.Select(p=>p.X>>4).Distinct())DrawRect(new(X(k*16)-2,797,5,24),Aqua);
        if(preset==5)DrawRect(new(X(4096)-3,797,7,24),Purple);
        if(dirty>=0)DrawRect(new(X(dirty)-4,794,9,30),Gold,false,2);
        DrawRect(new(X(focus)-5,790,12,38),Ink,false,2);
        DrawLine(new(50,809),new(X(result.Candidate?.Cell.X??8207),809),Gold,2);
        DrawCircle(new(50,809),5,Gold);
        if(result.Candidate is {} h)DrawCircle(new(X(h.Cell.X),809),7,result.Proof==RayProof.Hit?Aqua:Purple);
        ButtonAt(50,852,110,"Origin",()=>focus=0);
        ButtonAt(168,852,110,"Midpoint",()=>focus=4096);
        ButtonAt(286,852,110,"Far target",()=>focus=Far);
        ButtonAt(404,852,180,"Toggle mid blocker",()=>{focus=4096;depth=7;Edit(8,7);});
        ButtonAt(592,852,90,"Reset",Reset);
        TextAt("¹ Gray visited   ·   Blue bypassed 1,024 m regions   ·   Teal bounds   ·   Gold ray",748,874,15,Sub);
    }
    void Density(int sign)
    {
        density=Math.Clamp(sign>0?density*2:density/2,1,4096);
        if(preset!=1)preset=2;
        Reset();
    }
    async void CheckReplay(string dir)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            var frames=new List<object>();
            async Task Capture(string name)
            {
                frames.Add(new{name,model,mode,focus,transition,trace.Probes,trace.Fine,trace.Skipped,
                    hit=Hit(result),previous=Hit(old),proof=result.Proof.ToString()});
                QueueRedraw();
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(!rendered)return;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(dir,name+".png"))!=Error.Ok)throw new IOException(name);
            }
            for(int j=0;j<Models.Length;j++)
            {
                model=j;
                for(int k=0;k<(j<3?3:1);k++)
                {
                    mode=k;preset=0;Reset();
                    if(result.Candidate?.Cell.X!=Far+8)throw new Exception("islands");
                    Edit(8,7);
                    if(result.Candidate?.Cell.X!=4104||old.Candidate?.Cell.X!=Far+8)throw new Exception("insert");
                    if(j==2||j==4)await Capture($"gap-{j}-{k}");
                    Edit(8,7);
                    if(result.Candidate?.Cell.X!=Far+8||old.Candidate?.Cell.X!=4104)throw new Exception("retire");
                    preset=5;Reset();
                    if(result.Proof!=RayProof.Unresolved||result.Candidate?.Cell.X!=Far+8)throw new Exception("coverage");
                }
            }
            model=2;mode=2;preset=5;Reset();await Capture("unknown");
            preset=4;Reset();Edit(15,15);
            if(TypeOf(now)!="dense")throw new Exception("promote");
            await Capture("promotion");
            Edit(15,15);
            if(TypeOf(now)!="sparse")throw new Exception("demote");
            await Capture("demotion");
            preset=3;Reset();Edit(5,7);await Capture("hole");
            preset=2;density=256;Reset();await Capture("scatter");
            string label=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(dir,label+".json"),JsonSerializer.Serialize(frames));
            GD.Print("CHUNKS PASS "+label);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
