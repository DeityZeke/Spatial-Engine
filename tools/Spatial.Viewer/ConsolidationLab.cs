using Godot;
using SpatialLab;
using Consolidation;
using System.Text.Json;
using static SpatialLab.PointOccupancy;
using Watch=System.Diagnostics.Stopwatch;

public partial class ConsolidationLab : Control
{
    static readonly string[] Names=["Next","F2","F3","F0"];
    static readonly string[] Labels=["Next","F2","Fixed","Compact"];
    static readonly string[] Scenes=["Sandbox terrain","Sparse sites","Dense hall","Cluster build","Bulk → one edit",
        "Held readers","Streaming","Neutral edits","Thermal mask","Long corridor","Doorway","Large population"];
    static readonly int[] Counts=[16,256,4096,16384,65536];
    static readonly Color Bg=new("091722"),Panel=new("112635"),Line=new("233e4e"),Ink=new("eef7f7"),
        Muted=new("abc5d4"),Sea=new("6ee3c7"),Gold=new("ffc569"),Blue=new("68b1f0");
    readonly List<(Rect2 Box,Action Act)> buttons=[];
    readonly List<Observation[]> history=[];
    readonly long[] ticks=new long[6],bytes=new long[6];
    SandboxDemand demand=new();
    readonly HashSet<int> touched=[];
    int partitions;
    Owner[] owners=[];
    int scene=10,scale,depth=2,selected=0,query,step,rate=1,speed=1,age=1,pattern;
    bool checking,clean,playing;
    double clock;
    GridPoint cursor;
    GridPoint origin=>new(cursor.X&-16,cursor.Y&-16,cursor.Z);
    Observation[] Current=>history[^1];
    Observation[] Before=>history[^(1+Math.Min(age,history.Count-1))];
    public override void _Ready(){
        string? arg=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--next-check="));
        if(arg!=null){checking=true;Replay(arg.Split('=',2)[1]);}else Preset(10);
    }
    void Preset(int i){
        scene=i;
        scale=i switch{1=>2,4=>3,11=>4,_=>0};
        depth=i==5?8:2;
        rate=i==3?4:1;query=i==9?2:0;pattern=0;age=1;
        Reset();
    }
    void Reset(){
        step=0;history.Clear();demand=new();owners=Names.Select(n=>new Owner(n)).ToArray();
        cursor=scene==10?new(-14,2,-1):scene==9?new(4,3,4):new(4,2,4);
        if(scene is 0 or 10){
            var b=new SandboxSize(64,32,64).Bounds;
            for(long z=b.Min.Z;z<b.Max.Z;z++)
            for(long y=b.Min.Y;y<b.Max.Y;y++)
            for(long x=b.Min.X;x<b.Max.X;x++){
                GridPoint p=new(x,y,z);if(SandboxWorld.Seed(p))Set(p,Occupied);
            }
        }
        if(scene==1)for(int i=0;i<16;i++)Set(new(i,(i*7)%16,4),Occupied);
        if(scene==9)Set(new(65536,2,4),Occupied);
        if(scene is 2 or 3 or 8||pattern!=0){
            for(int i=0;i<4096;i++){
                int x=i%16,y=i/16%16,z=i/256;
                if(pattern==1?i%37==0:pattern==2?(x+y+z)%2==0:scene==2?y<13:
                    scene==8?x==5||y==0:y==0||x%5==0&&y<7)Set(new(x,y,z),Occupied);
            }
        }
        for(int i=0;i<Counts[scale];i++)Set(new(16*i,0,0),Occupied);
        Publish();Next();
    }
    void Set(GridPoint p,PointOccupancy state){
        // Compact only restores whole unavailable bricks. Require an explicit clear or fill first.
        if(history.Count!=0&&Current[0].GetCell(p)==Nonresident)return;
        touched.Add(Ordinary.Snapshot.Partition(new(p.X>>4,p.Y>>4,p.Z>>4)));foreach(var w in owners)w.Set(p,state);}
    void Replace(PointOccupancy state){
        var p=Brick;
        owners[0].Native!.Replace(new(p.X,p.Y,p.Z),4,(Spatial.Next.PointOccupancy)state);
        owners[3].Core!.StageRegion(Consolidation.Program.Grid.ResolveFinest(p,2),(OccupancyAuthority)state);
        for(int i=0;i<64;i++){
            var q=new GridPoint(p.X+i%4,p.Y+i/4%4,p.Z+i/16);
            owners[1].Set(q,state);owners[2].Set(q,state);
        }
        touched.Add(Ordinary.Snapshot.Partition(new(p.X>>4,p.Y>>4,p.Z>>4)));
        Publish();
    }
    void Next(){
        step++;
        if(scene==6)cursor=new(16*(Counts[scale]+1),2,4);
        if(scene==10){
            for(int y=1;y<=3;y++)for(int z=-2;z<0;z++)Set(new(-14,y,z),step%2==1?Empty:Occupied);
        }else for(int i=0;i<rate;i++){
            var p=cursor with{X=cursor.X+i};
            var value=Current[0].GetCell(p);
            if(value==Nonresident)continue;
            Set(p,scene==7?value:value==Occupied?Empty:Occupied);
        }
        Publish();
    }
    void Publish(){
        var views=new Observation[owners.Length];
        for(int i=0;i<views.Length;i++){
            long b=System.GC.GetAllocatedBytesForCurrentThread(),t=Watch.GetTimestamp();
            views[i]=owners[i].Read(true);
            ticks[i]=Watch.GetTimestamp()-t;bytes[i]=System.GC.GetAllocatedBytesForCurrentThread()-b;
        }
        partitions=touched.Count;touched.Clear();history.Add(views);Trim();
        demand.Reconcile(SandboxDemand.Around(new(cursor.X,cursor.Y,cursor.Z),Consolidation.Program.Bounds),[SandboxWorld.RegionOf(cursor)]);
        QueueRedraw();
    }
    void Trim(){while(history.Count>depth+1)history.RemoveAt(0);}
    VoxelRay Ray=>query switch{
        2=>new(new(0,2.5,4.5),new(1,0,0),65537),
        1=>new(new(origin.X+.5,origin.Y+.5,cursor.Z+.5),new(1,1,0),16),
        _=>new(new(origin.X,cursor.Y+.5,cursor.Z+.5),new(1,0,0),16)};
    GridPoint Brick=>new(cursor.X&-4,cursor.Y&-4,cursor.Z&-4);
    public override void _Process(double delta){
        if(checking||!playing)return;
        clock+=delta*speed;
        if(clock>=1){clock=0;Next();}
    }
    public override void _GuiInput(InputEvent e){
        if(checking||e is not InputEventMouseButton {Pressed:true} click)return;
        foreach(var b in buttons)if(b.Box.HasPoint(click.Position)){b.Act();QueueRedraw();return;}
        var pointer=clean?(click.Position-new Vector2(122,-100))/1.65f:click.Position;
        var offset=pointer-new Vector2(385,245);
        if(offset.X<0||offset.Y<0||offset.X>=320||offset.Y>=320)return;
        cursor=new(origin.X+(int)offset.X/20,origin.Y+15-(int)offset.Y/20,cursor.Z);
        if(click.ButtonIndex==MouseButton.Left){
            if(Current[0].GetCell(cursor)==Nonresident)return;
            Set(cursor,Current[0].GetCell(cursor)==Occupied?Empty:Occupied);
            Publish();
        }
        QueueRedraw();
    }
    void Label(string value,int x,int y,int size,Color color)=>DrawString(ThemeDB.FallbackFont,new(x,y),value,HorizontalAlignment.Left,-1,size,color);
    void Button(string text,int x,int y,int width,Action act,bool on=false){
        var box=new Rect2(x,y,width,34);
        buttons.Add((box,act));DrawRect(box,on?Sea:Line);
        DrawString(ThemeDB.FallbackFont,new(x,y+23),text,HorizontalAlignment.Center,width,14,on?Bg:Ink);
    }
    void Slice(Observation v,int left){
        for(int i=0;i<256;i++){
            var p=new GridPoint(origin.X+i%16,origin.Y+i/16,cursor.Z);
            var rect=new Rect2(left+20*(i%16),245+20*(15-i/16),19,19);
            var cell=v.GetCell(p);
            DrawRect(rect,cell==Nonresident?new Color("ee699f"):cell==Occupied?Blue:Line);
            if(Before[selected].GetCell(p)!=Current[selected].GetCell(p))DrawRect(rect,Gold,false,2);
            if(cursor==p)DrawRect(rect.Grow(2),Sea,false,2);
        }
    }
    public override void _Draw(){
        if(history.Count==0)return;
        buttons.Clear();DrawRect(new(0,0,1440,930),Bg);
        Label("SPATIAL LAB    /    2A",29,42,19,Sea);
        Label(Scenes[scene],288,44,25,Ink);
        Button("Reset",743,16,86,Reset);
        Button(playing?"Pause":"Play",838,16,86,()=>playing=!playing,playing);
        Button("Step",933,16,86,Next);
        Button(speed+"×",1028,16,70,()=>speed=speed==4?1:speed*2);
        Button(clean?"Diagnostics":"Clean view",1107,16,134,()=>clean=!clean,clean);
        Button($"Step {step}   /   z {cursor.Z}",1250,16,157,()=>cursor=cursor with{Z=(cursor.Z+1)%16});
        if(!clean){
            for(int j=0;j<12;j++){int k=j;Button(Scenes[j],28+230*(j%6),72+j/6*42,220,()=>Preset(k),scene==k);}
            for(int j=0;j<4;j++){int k=j;Button(Labels[k],739+112*k,166,104,()=>selected=k,k==selected);}
        }
        var a=Before[selected];var b=Current[selected];
        if(clean)DrawSetTransform(new(122,-100),0,new(1.65f,1.65f));
        Label($"Held   /   revision {a.Revision}",37,226,19,Muted);
        Label($"Current   /   revision {b.Revision}",385,226,19,Sea);
        Slice(a,37);Slice(b,385);
        if(query!=1){
            var end=b.Cast(Ray).Candidate?.Cell.X??(origin.X+16);
            float y=555-20*((query==2?2:cursor.Y)-origin.Y);
            DrawLine(new(385,y),new(395+20*Math.Clamp(end-origin.X,0,15),y),Gold,1);
        }else{
            long reach=b.Cast(Ray).Candidate?.Cell.X-origin.X??15;
            DrawLine(new(395,555),new(395+20*reach,555-20*reach),Gold,1);
        }
        Label("Blue   solid     Pink   unavailable     Gold   change     Mint   cursor",38,602,17,Ink);
        Label("Left click edits. Right click selects. Clear pink bricks before editing.",38,637,16,Muted);
        if(clean){DrawSetTransform(default);return;}
        DrawRect(new(735,217,672,443),Panel);
        Label("SYNCHRONIZED PUBLICATION",756,246,16,Sea);
        Label("Owner",756,278,15,Muted);Label("Revision",924,278,15,Muted);Label("Staging",1033,278,15,Muted);
        Label("Allocated B",1140,278,15,Muted);Label("Publish µs",1280,278,15,Muted);
        for(int j=0;j<4;j++){
            int y=310+30*j;
            var color=j==selected?Sea:Ink;
            Label(Labels[j],756,y,16,color);Label($"{Current[j].Revision}",924,y,16,color);
            Label(j==3?"—":owners[j].Slots.ToString("N0"),1033,y,16,color);
            Label(bytes[j].ToString("N0"),1140,y,16,color);
            Label((1e6*ticks[j]/Watch.Frequency).ToString("F2"),1280,y,16,color);
        }
        Button("Fill 4³",756,428,124,()=>Replace(Occupied));
        Button("Clear 4³",892,428,124,()=>Replace(Empty));
        Button("Unavailable",1028,428,134,()=>{playing=false;Replace(Nonresident);});
        var next=Current[0].Native!;
        var point=new Spatial.Next.GridPoint(cursor.X,cursor.Y,cursor.Z);
        var localRead=next.Resolve(point);
        Label($"Resolved    {localRead.GetCell(point)}      8³ solid count    {next.Count(new(cursor.X&-8,cursor.Y&-8,cursor.Z&-8)).Count}      Changed partitions    {owners[0].Native!.Last.Partitions}",756,482,16,Sea);
        Label($"Block   ({cursor.X}, {cursor.Y}, {cursor.Z})      Material word   {b.Mask(Brick).bits:X16}",756,511,17,Ink);
        var ray=b.Cast(Ray);
        Label($"Ray   {ray.Proof}   /   {ray.Stop}      First x   {ray.Candidate?.Cell.X.ToString()??"—"}",756,546,17,Ink);
        Label($"Discovery window    {demand.Count:N0} keys    /    {demand.Prepare.Count:N0} requested",756,581,17,Muted);
        Label($"Readers    {history.Count-1} held       Published control    {Labels[selected]}",756,616,17,Muted);
        string[] styles=["Preset","Scattered","Checker"],queries=["Local X","Diagonal","65 km"];
        Button($"Sites   {Counts[scale]:N0}",31,681,218,()=>{scale=(scale+1)%Counts.Length;Reset();});
        Button(styles[pattern],261,681,210,()=>{pattern=(pattern+1)%3;Reset();});
        Button($"Edits   {rate}",483,681,208,()=>rate=rate==4?1:rate*2);
        Button($"Retain   {depth}",703,681,214,()=>{depth=depth==8?0:Math.Max(1,2*depth);Trim();age=1;});
        Button($"Back   {Math.Min(history.Count-1,age)}",929,681,216,()=>age=age>=depth?1:age+1);
        Button("Ray   "+queries[query],1157,681,248,()=>query=(query+1)%3);
        int partition=Ordinary.Snapshot.Partition(new(cursor.X>>4,cursor.Y>>4,cursor.Z>>4));
        for(int j=0;j<2;j++){
            var snap=Current[j].View;
            var info=snap?.Measure();
            int x=32+697*j;
            var p=Before[j];
            var prev=p.Native?.Describe(point)??p.View!.Describe(cursor);
            var local=Current[j].Native?.Describe(point)??snap!.Describe(cursor);
            var copied=owners[j].Native?.Last.Copied??owners[j].Writer!.Last.Copied;
            var metrics=next.Measure();
            var total=info?.Regions??metrics.Regions;
            var bytesTotal=info is {} f?f.DirectoryBytes+f.Payload+f.Coverage:metrics.DirectoryBytes+metrics.Payload+metrics.Coverage;
            Label(Labels[j]+$"    /    {total:N0} roots     {bytesTotal:N0} B*",x,761,17,Sea);
            Label(string.Join("    ",(info?.Forms??metrics.Forms).Select(p=>$"{p.Key}  {p.Value:N0}")),x,793,16,Ink);
            Label($"Local   {prev.Form} {prev.Payload} B   →   {local.Form} {local.Payload} B",x,824,16,Ink);
            Label($"Bucket {partition}    {(info?.Population??metrics.Population)[partition]} entries     Touched partitions {partitions}     Copied {copied}",x,855,16,Ink);
        }
        Label("* Current directory and payload estimate. Excludes headers, staging and history. Interactive timings include host noise.",32,901,15,Muted);
    }
    async void Replay(string folder){
        try{
            bool rendered=DisplayServer.GetName()!="headless";
            var states=new List<object>();
            for(int i=0;i<Scenes.Length;i++){
                Preset(i);
                if(i==8){Replace(Occupied);Replace(Nonresident);}
                if(i==5){for(int j=0;j<8;j++)Next();age=8;}
                if(i==6){Next();Next();}
                foreach(var obs in history){
                    var word=obs[0].Mask(Brick);
                    var hit=obs[0].Cast(Ray);
                    foreach(var v in obs){
                        var result=v.Cast(Ray);
                        if(v.Mask(Brick)!=word||result.Proof!=hit.Proof||result.Candidate?.Cell!=hit.Candidate?.Cell)
                            throw new InvalidDataException("observation "+i);
                    }
                    states.Add(new{i,word.bits,hit.Proof,cell=hit.Candidate?.Cell,word.gaps,candidate=obs[0].Native!.Measure(),rows=obs[1].View!.Measure()});
                }
                if(!rendered)continue;
                await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(folder,$"scene-{i}.png"))!=Error.Ok)throw new IOException();
            }
            string mode=rendered?"rendered":"headless";
            File.WriteAllText(Path.Combine(folder,mode+".json"),JsonSerializer.Serialize(states));
            GD.Print("NEXT PASS "+mode);GetTree().Quit();
        }catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
