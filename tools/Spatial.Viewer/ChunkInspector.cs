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
    double queryUs,editUs,publishUs;
    bool memory,playing;
    int order=3,sx=3,sy=3,edge=8,speed=64;
    double cursor;
    static readonly string[] LayoutNames=["L0   Linear","L0M   Metadata","L1   Octants","L2   Nested","L3   Morton"];
    ChunkView? comparisonSource;
    int comparisonFocus=-1;
    readonly ChunkView[] peers=new ChunkView[5];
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
        custom=model==2?new((LocalOrder)(memory?order:0),(Travel)mode):model<2?new((EncodingPolicy)model,(Travel)mode):null;
        fixedWriter=model==3?new(true):null;
        wide=model==7?new(Grid,WsvtLayout.Paged):null;
        core=model is >=4 and <=6?new(Grid,model switch{4=>OccupancyProfile.Compact,5=>OccupancyProfile.Lean,_=>OccupancyProfile.Uniform}):null;
        foreach(var p in filled)Set(p,PointOccupancy.Occupied);
        if(preset==5)
            for(int i=0;i<64;i++)Set(new(4096+i%4,4+i/4%4,4+i/16),PointOccupancy.Nonresident);
        Publish();held=now;prior=current;dirty=-1;editUs=publishUs=0;showOld=false;transition="Seed published";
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
        long stage=Stopwatch.GetTimestamp();
        Publish();
        publishUs=Stopwatch.GetElapsedTime(stage).TotalMicroseconds;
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
        if(memory)
        {
            if(new Rect2(46,189,448,448).HasPoint(p))
            {
                sx=(int)((p.X-46)/28);sy=15-(int)((p.Y-189)/28);
                if(b.ButtonIndex==MouseButton.Right)Edit(sx,sy);
                cursor=Address.Encode((LocalOrder)order,new(sx,sy,depth));
            }
            if(new Rect2(539,189,448,448).HasPoint(p))
            {
                int x=(int)p.X-539,y=(int)p.Y-189;
                SelectIndex(64*(x/56+8*(y/56))+Math.Min(7,x%56/6)+8*Math.Min(7,y%56/6));
            }
            QueueRedraw();return;
        }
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
        ButtonAt(204,15,145,"Traversal",()=>{memory=false;playing=false;Rebind();},!memory);
        ButtonAt(357,15,174,"Memory inspector",()=>{memory=true;model=2;Rebind();},memory);
        for(int j=0;j<Scenes.Length;j++){int k=j;ButtonAt(547+j*124,15,118,Scenes[j],()=>{preset=k;Reset();},j==preset);}
        if(memory){DrawMemory();return;}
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

    public override void _Process(double delta)
    {
        if(!memory||!playing)return;
        cursor=(cursor+speed*delta)%4096;
        MoveIndex((int)cursor);
        QueueRedraw();
    }
    void MoveIndex(int i)
    {
        var p=Address.Decode((LocalOrder)order,i);
        sx=(int)p.X;sy=(int)p.Y;depth=(int)p.Z;
    }
    void SelectIndex(int i)
    {
        playing=false;cursor=(i+4096)%4096;MoveIndex((int)cursor);
    }
    GridPoint Region=>new(focus+sx/edge*edge,sy/edge*edge,depth/edge*edge);
    int Index=>Address.Encode((LocalOrder)order,new(sx,sy,depth));

    // Build diagnostic peers only on a new view or a new selected chunk.
    void CompareViews()
    {
        var source=(showOld?held:now)!;
        if(source==comparisonSource&&comparisonFocus==focus)return;
        for(int i=0;i<5;i++)
        {
            if(i==order){peers[i]=source;continue;}
            var w=new ChunkWriter((LocalOrder)i);
            for(int j=0;j<4096;j++)
            {
                GridPoint p=new(focus+j%16,j/16%16,j/256);
                var state=source.GetCell(p);
                if(state!=PointOccupancy.Empty)w.Set(p,state);
            }
            peers[i]=w.Publish();
        }
        comparisonSource=source;comparisonFocus=focus;
    }
    void ValidatePeers()
    {
        CompareViews();
        foreach(var v in peers)
        {
            if(v.Classify(Region,edge)!=now!.Classify(Region,edge))throw new Exception("Layout classification");
            for(int i=0;i<4096;i++)
            {
                GridPoint p=new(focus+i%16,i/16%16,i/256);
                if(v.GetCell(p)!=State(p))throw new Exception("Layout support");
            }
        }
    }
    object MemoryFrame(string name)
    {
        var work=new QueryWork();
        var cls=peers[order].Inspect(Region,edge,true,work);
        var b=peers[order].Find(ChunkView.Key(Region));
        return new{name,order,focus,sx,sy,depth,index=Index,cls.Occupancy,cls.Stop,work.Words,work.Rows,work.Touched,
            work.Coverage,work.Searches,work.Indices,kind=b.Kind,b.Count,word=b.Word(Index>>6),known=~b.GapWord(Index>>6)};
    }
    void DrawMemory()
    {
        CompareViews();
        for(int j=0;j<5;j++){
            int k=j;
            ButtonAt(28+146*j,71,139,LayoutNames[j],()=>{order=k;Rebind();cursor=Index;},order==j);
        }
        ButtonAt(776,71,116,"4³ region",()=>edge=4,edge==4);
        ButtonAt(900,71,116,"8³ region",()=>edge=8,edge==8);
        ButtonAt(1024,71,116,"16³ region",()=>edge=16,edge==16);
        ButtonAt(1152,71,124,"Previous",()=>showOld=true,showOld);
        ButtonAt(1284,71,124,"Current",()=>showOld=false,!showOld);
        DrawRect(new(28,124,484,553),Panel);
        DrawRect(new(521,124,484,553),Panel);
        DrawRect(new(1014,124,394,553),Panel);
        var v=peers[order];
        var b=v.Find(ChunkView.Key(Region));
        var work=new QueryWork();
        var result=v.Inspect(Region,edge,true,work);
        long start=Stopwatch.GetTimestamp();
        var timed=v.Classify(Region,edge);
        double time=Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        if(timed!=result)throw new Exception("Trace disagrees");
        TextAt($"Logical XY    /    Z {depth}    /    chunk {focus/16}",46,163,18);
        TextAt("Physical words    /    00 – 63",539,163,18);
        TextAt(b.Kind.ToUpperInvariant(),859,162,14,Aqua);
        int id=Index,selected=id>>6;
        ulong regionWords=0;
        for(int z=0;z<edge;z++)for(int y=0;y<edge;y++)for(int x=0;x<edge;x++)
            regionWords|=1UL<<(Address.Encode((LocalOrder)order,new(Region.X+x,Region.Y+y,Region.Z+z))>>6);
        for(int y=0;y<16;y++)for(int x=0;x<16;x++)
        {
            var p=new GridPoint(focus+x,y,depth);
            var state=v.GetCell(p);
            var rect=new Rect2(46+x*28,189+(15-y)*28,27,27);
            DrawRect(rect,state==PointOccupancy.Occupied?Aqua:state==PointOccupancy.Nonresident?Purple:Bg);
            if(x%4==0&&y%4==3)DrawRect(new(rect.Position,new(112,112)),Sub,false,1);
            if(x%8==0&&y%8==7)DrawRect(new(rect.Position,new(224,224)),Blue,false,2);
            if(x==sx&&y==sy)DrawRect(rect,Ink,false,4);
        }
        DrawRect(new(46+sx/edge*edge*28,189+(16-(sy/edge+1)*edge)*28,28*edge,28*edge),Gold,false,3);
        for(int w=0;w<64;w++)
        {
            int x=539+w%8*56,y=189+w/8*56;
            ulong bits=b.Word(w),gaps=b.GapWord(w);
            for(int j=0;j<64;j++)
            {
                ulong mask=1UL<<j;
                DrawRect(new(x+j%8*6,y+j/8*6,5,5),(gaps&mask)!=0?Purple:(bits&mask)!=0?Aqua:Rule);
            }
            if((regionWords&(1UL<<w))!=0)DrawRect(new(x-2,y-2,52,52),Blue,false,1);
            if((work.Touched&(1UL<<w))!=0)DrawRect(new(x-2,y-2,52,52),Gold,false,2);
            if(w==selected)
            {
                DrawRect(new(x-4,y-4,56,56),Ink,false,2);
                DrawRect(new(x+id%8*6,y+(id%64)/8*6,6,6),Ink);
            }
        }
        TextAt("Click to inspect   ·   Right click to edit   ·   Wheel for Z",46,658,14,Sub);
        TextAt("Blue footprint    ·    Gold read    ·    White selection",539,658,14,Sub);
        TextAt("Address & query",1034,161,19);
        int line=0;
        void Field(string label,string value,Color? color=null)
        {
            int y=198+line++*28;
            TextAt(label,1034,y,14,Sub);
            DrawString(ThemeDB.FallbackFont,new(1153,y),value,HorizontalAlignment.Right,234,15,color??Ink);
        }
        Field("Local XYZ",$"{sx}, {sy}, {depth}");
        Field("Index",$"{id}   /   word {selected}   /   bit {id&63}",Aqua);
        Field("XYZ / Morton",$"{Block.Index(new(sx,sy,depth))}   /   {Address.Lookup(new(sx,sy,depth))}");
        Field("Occupied word",$"{b.Word(selected):X16}");
        Field("Known word",$"{~b.GapWord(selected):X16}");
        Field("Payload",$"{b.Bytes+b.GapBytes} B    /    {b.Count} occupied");
        Field("Result",result.Occupancy.ToString(),Gold);
        Field("Words / rows",$"{work.Words} / {work.Rows}");
        Field("Coverage reads",work.Coverage.ToString());
        Field("Search / index",$"{work.Searches} / {work.Indices}");
        Field("Classification",$"{time:N2} µs");
        Field("Edit incl. publish",$"{editUs:N2} µs");
        Field("Publish",$"{publishUs:N2} µs");
        Field("Record",b.Kind);
        var list=b.List;
        string indices=list.Length>0?string.Join(", ",list[..Math.Min(5,list.Length)].ToArray())+(list.Length>5?" …":""):
            b.Exceptions==1?b.Single.ToString():"—";
        TextAt("Exception indices",1034,598,14,Sub);
        TextAt(indices,1034,621,14,Aqua);
        TextAt(b.Dense?"Stored words":"Virtual expansion for inspection",1034,654,14,Sub);

        DrawRect(new(28,691,1380,218),Panel);
        TextAt("Same region across layouts",48,727,18);
        TextAt("Word reads  /  Rows  /  Searches  /  Index probes",315,726,14,Sub);
        for(int i=0;i<5;i++){
            var peer=peers[i];
            var t=new QueryWork();
            var cls=peer.Inspect(Region,edge,true,t);
            int y=760+i*30;
            TextAt(LayoutNames[i],48,y,15,i==order?Aqua:Ink);
            TextAt(cls.Occupancy.ToString(),204,y,15,Sub);
            TextAt($"{t.Words}   /   {t.Rows}   /   {t.Searches}   /   {t.Indices}",340,y,15);
            DrawRect(new(556,y-12,186,10),Rule);
            DrawRect(new(556,y-12,186*Math.Min(1,(t.Words+t.Rows+t.Searches)/64f),10),i==order?Aqua:Blue);
        }
        TextAt("Physical order playback",810,727,18);
        ButtonAt(810,748,84,"−1",()=>SelectIndex(Index-1));
        ButtonAt(902,748,102,playing?"Pause":"Play",()=>{cursor=Index;playing=!playing;},playing);
        ButtonAt(1012,748,84,"+1",()=>SelectIndex(Index+1));
        ButtonAt(1104,748,158,$"{speed} cells / s",()=>speed=speed==1024?4:speed*4);
        ButtonAt(810,797,122,"Origin",()=>focus=0);
        ButtonAt(940,797,122,"Midpoint",()=>focus=4096);
        ButtonAt(1070,797,122,"Far target",()=>focus=Far);
        ButtonAt(1200,797,154,"Edit selected",()=>Edit(sx,sy));
        TextAt("Teal occupied   ·   Violet unknown   ·   Bars show reads + rows + searches",810,871,14,Sub);
    }
    async void CheckReplay(string dir)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            var frames=new List<object>();
            async Task Capture(string name)
            {
                if(memory)frames.Add(MemoryFrame(name));
                else frames.Add(new{name,model,mode,focus,transition,trace.Probes,trace.Fine,trace.Skipped,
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
            if(OS.GetCmdlineUserArgs().Contains("--layout-inspection"))
            {
                memory=true;model=2;preset=2;density=512;
                foreach(int layout in new[]{0,1,2,3,4})
                {
                    order=layout;Reset();SelectIndex(Address.Encode((LocalOrder)layout,new(3,3,7)));
                    ValidatePeers();
                    await Capture("layout-"+layout);
                }
                order=3;preset=5;Reset();ValidatePeers();await Capture("coverage");
                preset=2;density=64;Reset();ValidatePeers();await Capture("exceptions");
            }
            string label=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(dir,label+".json"),JsonSerializer.Serialize(frames));
            GD.Print("CHUNKS PASS "+label);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
