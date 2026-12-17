using Godot;
using SpatialLab;
using Tuned;
using ChunkLab;
using System.Text.Json;
using static SpatialLab.PointOccupancy;
using Watch=System.Diagnostics.Stopwatch;

public partial class HybridLab:Control
{
    static readonly string[] Scenes=["Singleton","Spread","One brick","One hole","8 m + 4 m","Doorway","Refinement","Intercept","Near miss","Shared index","New region","Bulk / idle"];
    static readonly Color Bg=new("091421"),Card=new("122336"),Ink=new("e6eff7"),Faint=new("8faac4"),
        Teal=new("57e0bd"),Gold=new("ffbe66"),Blue=new("63a7fc"),Line=new("284258"),Violet=new("b697fc");
    readonly List<(Rect2 Box,Action Act)> buttons=[];
    readonly DomainLattice grid=new(4,4,4,4);
    static readonly GridBounds World=new(new(-16,-16,-16),new(32768,32,32));
    readonly List<(View Base,View Local)> history=[];
    Writer parent=null!,local=null!;
    ChunkWriter l2=null!;
    SandboxChunks fixedPlane=null!;
    Pair<Nested> pair=null!;
    OccupancyWorld compact=null!,lean=null!;
    bool fine,coverage,playing,hidden,original,checking;
    int scene=5,frame,depth=4,step,speed=1,words,examined,removed;
    double elapsed,commitUs,queryUs;
    long allocation,budget;
    GridPoint cursor=new(8,4,0);
    View Read=>original?history[frame].Base:history[frame].Local;
    CastResult answer;
    VoxelRay Ray=>new(new(-1,4.125,.125),new(1,0,0),17);

    public override void _Ready(){
        Reset();
        string? arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--hybrid-check="));
        if(arg!=null){checking=true;Replay(arg.Split('=',2)[1]);}
    }
    void Begin(){
        words=examined=removed=0;
    }
    void Write(GridPoint tick,int level,PointOccupancy state){
        depth=level;
        var a=Addressing.Grid.ResolveFinest(tick,level);
        var p=Addressing.Grid.GetFinestBounds(a).Min;
        var cell=new GridPoint(p.X>>10,p.Y>>10,p.Z>>10);
        if(level==4){parent.Set(cell,state);local.SetOne(cell,state);words++;}
        else{
            parent.Replace(a,state);
            var work=local.Direct(a,state);
            words+=work.Words;examined+=work.Examined;removed+=work.Removed;
        }
        if(level>4){fine=true;return;}
        if(state==Nonresident)coverage=true;
        int edge=16>>level;
        for(int z=0;z<edge;z++)for(int y=0;y<edge;y++)for(int x=0;x<edge;x++){
            GridPoint q=new(cell.X+x,cell.Y+y,cell.Z+z);
            l2.Set(q,state);fixedPlane.Set(q,state);pair.Set(q,state);
            if(!coverage){compact.StageCell(q,state==Occupied);lean.StageCell(q,state==Occupied);}
        }
    }
    void Set(int x,int y,int z=0,PointOccupancy s=Occupied)=>Write(new(1024*x,1024*y,1024*z),4,s);
    bool compare;
    int choice=1;
    string[] tags=["Path C","Local C","L2","Sorted L2","Fixed","Compact","Lean"];
    long[] published=new long[7];
    long[] traffic=new long[7];
    T TimePublish<T>(int index,Func<T> operation)
    {
        long b=System.GC.GetAllocatedBytesForCurrentThread(),start=Watch.GetTimestamp();
        var result=operation();
        published[index]=Watch.GetTimestamp()-start;traffic[index]=System.GC.GetAllocatedBytesForCurrentThread()-b;
        return result;
    }
    void CompareOwners(){
        Label("LATEST PUBLICATION     /     SAME EDIT STREAM",747,221,16,Teal);
        Label("Owner",750,264,15,Faint);Label("Layout",906,264,15,Faint);
        Label("Publish µs",1109,264,15,Faint);Label("Alloc B",1237,264,15,Faint);
        string[] layout=["ranked / sorted","ranked / sorted","nested / hash","nested / sorted","planes / hash","compact","lean"];
        for(int i=0;i<7;i++){
            int n=i;
            int y=283+56*i;
            Button(tags[i],746,y,144,()=>{choice=n;if(n<2){original=n==0;Probe();}},choice==i);
            bool valid=i<2||!fine&&(!coverage||i<5);
            Label(layout[i],906,y+23,16,valid?Ink:Faint);
            if(valid){
                Label((published[i]*1e6/Watch.Frequency).ToString("F2"),1112,y+23,16,Gold);
                Label(traffic[i].ToString("N0"),1237,y+23,16,Ink);
            }else Label("Unsupported",1112,y+23,16,Violet);
        }
        var t=l2.Acquire().Find(default);
        var fixedChunk=fixedPlane.Acquire().Find(default);
        string description=choice switch{
            0 or 1=>$"{Read.Describe(default).Form}    /    {Read.Measure().Regions} regions    /    {Read.Measure().DirectoryBytes:N0} B directory",
            2=>$"{t.Kind}    /    {t.Bytes+t.GapBytes} B near payload    /    {l2.Copied} copied entries",
            3=>$"C2    /    {t.Bytes+t.GapBytes} B near payload    /    {pair.Copied} emitted entries",
            4=>$"{(fixedChunk==null?0:fixedChunk.Unknown==null?512:1024)} B near payload    /    {fixedPlane.CopiedEntries} copied entries",
            _=>"Public occupancy observation    /    structural accounting in dashboard"
        };
        Label(tags[choice]+"      "+(choice>1&&(fine||coverage&&choice>=5)?"outside supported subset":description),747,717,15,Teal);
        Label("Checks compare all 4096 ordinary cells of the near root.",747,777,16,Ink);
        Label("Cold build, UI scheduling and GC can dominate single events.",747,809,15,Faint);
        Label("Use the offline dashboard for matched timings and live memory.",747,841,15,Faint);
    }
    void Commit(){
        var v=TimePublish(1,local.PublishLocal);
        commitUs=published[1]*1e6/Watch.Frequency;allocation=traffic[1];
        var control=TimePublish(0,parent.Publish);
        var test=TimePublish(2,l2.Publish);var other=TimePublish(3,pair.Publish);
        var plane=new SandboxRead(TimePublish(4,fixedPlane.Publish),grid,World);
        var c=TimePublish(5,()=>compact.Publish());var l=TimePublish(6,()=>lean.Publish());
        for(int j=0;j<4096;j++){
            var p=new GridPoint(j%16,j/16%16,j/256);
            var tick=new GridPoint(1024*p.X,1024*p.Y,1024*p.Z);
            var s=v.At(tick).Value;
            if(s!=control.At(tick).Value||!fine&&(test.GetCell(p)!=s||other.GetCell(p)!=s||plane.GetCell(p)!=s||
                !coverage&&(c.GetCell(p)!=s||l.GetCell(p)!=s)))throw new InvalidDataException("logical mismatch");
        }
        if(!v.Details(default).SequenceEqual(control.Details(default)))throw new InvalidDataException("detail");
        history.Add((control,v));if(history.Count>9)history.RemoveAt(0);
        frame=history.Count-1;Probe();
    }
    void Probe(){
        long t=Watch.GetTimestamp();
        answer=original?Read.Cast(World,Ray):Read.FineCast(World,Ray);
        queryUs=Watch.GetElapsedTime(t).TotalMicroseconds;
        long low=0,high=65536;
        while(low<high){
            long mid=(high+low)/2;
            var check=original?Read.Cast(World,Ray,budget:mid):Read.FineCast(World,Ray,mid);
            if(check.Stop==QueryStop.WorkBudget)low=mid+1;else high=mid;
        }
        budget=high;
        QueueRedraw();
    }
    void Reset(){
        history.Clear();step=0;elapsed=0;
        fine=coverage=false;cursor=new(8,4,0);
        local=new(mode:Discovery.Coarse);parent=new(mode:Discovery.Coarse);
        l2=new(LocalOrder.Nested);fixedPlane=new(true);pair=new(true);
        compact=new(grid);lean=new(grid,OccupancyProfile.Lean);
        Begin();
        switch(scene){
            case 1:for(int i=0;i<64;i++)Set(i%4*4,i/4%4*4,i/16*4);break;
            case 2:Write(default,2,Occupied);break;
            case 3:Write(default,0,Occupied);Set(8,4,0,Empty);break;
            case 4:Write(default,1,Occupied);Commit();Begin();Write(new(4096,4096,0),2,Empty);break;
            case 5:
                for(int y=0;y<16;y++)for(int x=0;x<16;x++)if(x is 0 or 15 or 8||y is 0 or 15)Set(x,y);
                for(int y=12;y<24;y++)for(int x=32;x<36;x++)Write(new(x*256,y*256,0),6,Empty);
                break;
            case 6:Write(default,6,Occupied);break;
            case 7:case 8:Write(new(8192,scene==7?4096:4352,0),6,Occupied);break;
            case 11:for(int i=0;i<1024;i++)Set(i*16,0);break;
            default:Set(8,4);break;
        }
        Commit();
        if(scene>=9)Next();
    }
    void Next(){
        Begin();step++;
        if(scene==6){
            int n=1<<Math.Min(step,9);
            for(int i=n/2;i<n;i++)Write(new(i%64*256,i/64*256,0),6,Occupied);
            if(step>=9)playing=false;
        }else if(scene==10)Set(16,4,0,step%2==1?Occupied:Empty);
        else if(scene==11&&step>1)playing=false;
        else if(scene==4)Write(new(4096,4096,0),2,step%2==1?Occupied:Empty);
        else if(scene is 7 or 8)Write(new(8192,4096,0),6,step%2==1?Empty:Occupied);
        else Set(9,4,0,step%2==1?Occupied:Empty);
        Commit();
    }
    public override void _Process(double delta){
        if(checking||!playing)return;
        elapsed+=delta*speed;
        if(elapsed>=1){elapsed=0;Next();}
    }
    public override void _GuiInput(InputEvent e){
        if(checking||e is not InputEventMouseButton {Pressed:true} click)return;
        foreach(var button in buttons)if(button.Box.HasPoint(click.Position)){button.Act();QueueRedraw();return;}
        if(!new Rect2(42,170,640,640).HasPoint(click.Position))return;
        int x=(int)((click.Position.X-42)/10),y=63-(int)((click.Position.Y-170)/10);
        cursor=new(x/4,y/4,0);
        if(click.ButtonIndex==MouseButton.Right){Probe();return;}
        Begin();
        Write(new(x*256,y*256,0),click.ShiftPressed?6:4,click.CtrlPressed?Nonresident:click.AltPressed?Empty:Occupied);
        Commit();
    }
    void Label(string value,int x,int y,int size,Color color)=>DrawString(ThemeDB.FallbackFont,new(x,y),value,HorizontalAlignment.Left,-1,size,color);
    void Button(string text,int x,int y,int width,Action act,bool selected=false){
        var box=new Rect2(x,y,width,34);
        buttons.Add((box,act));DrawRect(box,selected?Teal:Line);
        DrawString(ThemeDB.FallbackFont,new(x,y+23),text,HorizontalAlignment.Center,width,14,selected?Bg:Ink);
    }
    public override void _Draw(){
        if(history.Count==0)return;
        buttons.Clear();DrawRect(new(0,0,1440,930),Bg);
        Label("SPATIAL LAB    /    1E",32,43,20,Teal);
        Label(Scenes[scene],278,44,25,Ink);
        Button("Reset",675,16,85,Reset);
        Button(playing?"Pause":"Play",768,16,85,()=>playing=!playing,playing);
        Button("Step",861,16,85,Next);
        Button(speed+"×",954,16,65,()=>speed=speed==8?1:speed*2);
        Button("Earlier",1027,16,90,()=>{frame=Math.Max(0,frame-1);Probe();});
        Button("Latest",1125,16,90,()=>{frame=history.Count-1;Probe();});
        Button(hidden?"Show data":"Hide data",1223,16,175,()=>hidden=!hidden);
        for(int i=0;i<Scenes.Length;i++){int j=i;Button(Scenes[i],30+115*i,74,110,()=>{scene=j;Reset();},i==scene);}
        var v=Read;var info=v.Describe(default);var storage=v.Measure();
        Label("XY     /     Z = 0.125 m           16 m region     ·     0.25 m samples",42,147,16,Faint);
        Label($"rev {v.Revision}   /   {history[^1].Local.Revision}",570,147,16,Gold);
        DrawRect(new(42,170,640,640),Card);
        for(int y=0;y<64;y++)for(int x=0;x<64;x++){
            var a=v.At(new(x*256+128,y*256+128,128));
            var b=new Rect2(42+x*10,800-y*10,10,10);
            if(a.Value!=Empty)DrawRect(b,a.Value==Nonresident?Violet:a.SourceDepth>4?Gold:Blue);
            if(!hidden&&a.SourceDepth>4)DrawRect(b,Gold,false,1);
        }
        if(hidden)return;
        for(int i=0;i<=16;i++){
            var c=i%4==0?Faint:Line;
            DrawLine(new(42+i*40,170),new(42+i*40,810),c);
            DrawLine(new(42,170+i*40),new(682,170+i*40),c);
        }
        DrawRect(new Rect2(42+40*cursor.X,770-40*cursor.Y,40,40),Gold,false,3);
        double end=answer.Candidate?.Interval.Enter??17;
        DrawLine(new(42,645),new((float)(42+40*(end-1)),645),answer.Proof==RayProof.Unresolved?Violet:Teal,4);
        if(answer.Candidate!=null)DrawCircle(new((float)(42+40*(end-1)),645),6,Gold);
        Label("Click to place    ·    Alt clear    ·    Ctrl unknown    ·    Shift fine    ·    Right inspect",42,849,15,Ink);
        Label("Blue   ordinary        Gold   fine / focus        Violet   unknown        Mint   closest ray",42,880,14,Faint);
        DrawRect(new(724,126,674,773),Card);
        Button("C   /   original",746,145,184,()=>{original=true;Probe();},original);
        Button("C   /   local",940,145,184,()=>{original=false;Probe();},!original);
        Button(compare?"Structure":"Compare owners",1140,145,232,()=>compare=!compare,compare);
        if(compare){CompareOwners();return;}
        Label("01    LOGICAL SUPPORT",749,221,15,Teal);
        Label($"{info.Form}    /    {info.BaseCount:N0} base cells    /    {info.Overrides} fine",748,259,23,Ink);
        Label($"Partition 0    ·    {info.Payload} B values    ·    {info.Coverage} B coverage    ·    {info.Overrides*20} B detail",748,290,16,Faint);
        Label($"D{depth}    Probe ({cursor.X}, {cursor.Y}, 0)     {v.At(new(cursor.X*1024+128,cursor.Y*1024+128,128))} ",748,322,16,Ink);
        Label($"Ray     {answer.Proof}    {answer.Stop}     "+(answer.Stop==QueryStop.InspectionDepth?"withdrawn over [0, 16) m":answer.Candidate is {} hit?$"x = {hit.Interval.Enter-1:F3} m":"through region"),748,354,16,Gold);
        Label("02    NESTED BRICKS",749,399,15,Teal);
        Label("DIRECTORY    /    256",1008,399,15,Teal);
        var partitions=v.Partitions();
        for(int i=0;i<256;i++){
            if(i<64){
                var cell=Addressing.Local(i*64);
                var w=v.Inspect(cell).Base;
                bool changed=frame>0&&history[frame-1].Local.Inspect(cell).Base!=w;
                var box=new Rect2(750+23*(i%8),420+23*(i/8),20,20);
                DrawRect(box,w.KnownBits!=ulong.MaxValue?Violet:w.OccupiedBits!=0?Blue:Line);
                if(changed)DrawRect(box,Gold,false,2);
            }
            DrawRect(new(1010+11*(i%16),420+11*(i/16),9,9),partitions[i]==0?Line:i==0?Gold:Teal);
        }
        Label($"Roots   {storage.Regions}",1203,449,15,Ink);
        Label($"Index slots   {storage.IndexSlots}",1203,480,15,Ink);
        Label($"Key + tile   {storage.EntrySize} B",1203,511,15,Ink);
        Label($"Reader*   {storage.DirectoryBytes+storage.ValueBytes+storage.CoverageBytes+storage.FineRecords*20:N0} B",1203,542,15,Ink);
        Label($"Writer slots   {local.Capacity}",1203,573,15,Ink);
        Label($"Gold border    changed      /      rank  {info.Presence:X16}     /     holes  {info.Holes}",749,633,15,Faint);
        var last=local.Last;
        Label("03    MOST RECENT LOCAL PUBLICATION",749,684,15,Teal);
        Label($"Changed roots   {last.Touched}      Entries copied   {last.Copied}      Reindexed   {last.Reindexed}",749,719,16,Ink);
        Label($"Word targets   {words}      Direct fine scan   {examined}      Removed   {removed}",749,749,16,Ink);
        Label($"Publish   {commitUs:F2} µs      Allocated   {allocation:N0} B     Ray   {queryUs:F2} µs   /   {budget} probes",749,779,16,Gold);
        Label(fine?"Fine support    C and local only":coverage?"Unknown    C / local / fixed / L2 / M4":"Verified    Compact / Lean / fixed / L2 / C / local / M4",749,827,16,Ink);
        Label("* Directory + payload. Excludes overhead, history and acceleration.",749,863,14,Faint);
    }
    async void Replay(string folder){
        try{
            bool rendered=DisplayServer.GetName()!="headless";
            var states=new List<object>();
            for(int preset=0;preset<Scenes.Length;preset++){
                scene=preset;
                original=false;Reset();
                if(scene==6)for(int j=0;j<7;j++)Next();
                if(scene==11)Next();
                if(scene is 4 or 9 or 10){
                    frame--;Probe();
                    states.Add(new{scene,frame,Read.Revision,held=Read.Measure(),answer});
                    frame++;Probe();
                }
                compare=scene==2;
                foreach(bool control in new[]{true,false}){
                    original=control;Probe();
                    if(scene is 7 or 8&&answer.Proof!=(original?RayProof.Unresolved:scene==7?RayProof.Hit:RayProof.Miss))throw new Exception("proof");
                    states.Add(new{scene,original,frame,step,Read.Revision,info=Read.Describe(default),size=Read.Measure(),answer,local.Last,words});
                    if(!rendered||control&&scene!=7)continue;
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(folder,$"scene-{scene}-{control}.png"))!=Error.Ok)throw new IOException();
                }
            }
            string mode=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(states));
            GD.Print("HYBRID PASS "+mode);GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
