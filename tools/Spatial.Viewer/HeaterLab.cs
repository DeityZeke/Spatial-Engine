using Godot;
using SpatialLab.Thermal;
using SpatialLab.Scaling;
using static SpatialLab.Scaling.HeaterRoom;
using Stopwatch=System.Diagnostics.Stopwatch;
using System.Text.Json;

public partial class HeaterLab : Control
{
    internal bool Standalone;
    RoomHeat h=null!;
    PortAir? air;
    RoomFlow? flow;
    RoomPoint heater;
    bool on,placed,playing,testing;
    int mode=4,wind,slice,tick,rate=1,power=800;
    int locality;
    bool network;
    readonly HashSet<(RoomPoint P,int H)> considered=[];
    HashSet<RoomHeat.Identity> live=[],retired=[],added=[];
    long maintenance,priorPrediction;
    static readonly string[] LocalNames=["L0   Full","L1   Local","L2   Eligibility","L3   Halo"];
    long splits,merges;
    double clock,cost;
    readonly List<(Rect2,Action)> buttons=[];
    readonly Color ink=new("edf5ff"),mint=new("6aead0"),muted=new("aac1d5"),bg=new("091625"),
        gold=new("ffca68"),pink=new("ff88b5"),blue=new("78baff");
    int West=>wind==2?-24:0;
    int North=>wind==2?-16:0;
    static readonly string[] Strategies=["Fine","Coarse","Fixed halo","Reactive","Predictive"];
    static readonly string[] Winds=["Still","Circuit","5B channel"];

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Stop;
        Reset();
        string? path=OS.GetCmdlineUserArgs().FirstOrDefault(a=>a.StartsWith("--room-check="))?.Split('=',2)[1];
        if(path!=null) { testing=true;Callable.From(()=>Verify(path)).CallDeferred(); }
    }
    void Reset()
    {
        air=wind==2?Channel(32):null;
        flow=air!=null?Adapt(air):wind==1?Circuit():null;
        if(mode!=4) locality=0;
        h=air!=null?ChannelHeat(air,mode,locality:locality):Create(mode,true,locality:locality);
        live=h.Identities().ToHashSet();retired.Clear();added.Clear();considered.Clear();
        maintenance=0;
        h.Work=new();
        h.Bind(flow,1);
        heater=air==null?First:new(-22,2,2);
        slice=heater.Y;placed=true;on=playing=false;
        tick=0;cost=clock=splits=merges=0;
        h.Events.Clear();
        UpdateSource();
    }
    void UpdateSource()
    {
        if(placed) h.Heater(1,heater,on?power:0);
        else h.Remove(1);
        QueueRedraw();
    }
    void Step()
    {
        if(tick>=3600) { playing=false;return; }
        considered.Clear();
        h.Work=new(){Prior=h.Contacts};
        priorPrediction=0;
        h.Audit=network?(field,dt)=>{
            if(dt<=0) return;
            field.InspectPrediction(considered,field.Work!.Prediction-priorPrediction==field.Count);
            priorPrediction=field.Work.Prediction;
        }:null;
        long before=h.Ticks[(int)RoomHeat.Phase.Connect];
        long s=h.SourceSplits+h.TransferSplits,m=h.Merges,t=Stopwatch.GetTimestamp();
        h.Advance(.1);
        cost=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        maintenance=h.Ticks[(int)RoomHeat.Phase.Connect]-before+h.Work.RetireTicks;
        retired.Clear();added.Clear();
        if(h.Work.Packed!=0)
        {
            var next=h.Identities().ToHashSet();
            retired=live.Except(next).ToHashSet();
            added=next.Except(live).ToHashSet();
            live=next;
        }
        splits=h.SourceSplits+h.TransferSplits-s;merges=h.Merges-m;
        tick++;
        QueueRedraw();
    }
    public override void _Process(double delta)
    {
        if(!playing || testing) return;
        clock+=delta*rate;
        for(int i=0;i<8 && clock>=.1;i++) { clock-=.1;Step(); }
    }
    public override void _GuiInput(InputEvent ev)
    {
        if(testing || ev is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left} click) return;
        foreach(var (rect,action) in buttons)
            if(rect.HasPoint(click.Position)){action();QueueRedraw();return;}
        if(!new Rect2(32,172,512,512).HasPoint(click.Position)) return;
        var p=new RoomPoint(West+(int)(click.Position.X-32)/16,slice,North+(int)(click.Position.Y-172)/16);
        foreach(var cell in h.Publish().Cells)
            if(cell.P==p.Block(cell.H) && cell.Solid) return;
        heater=p;placed=true;UpdateSource();
    }
    void Text(int x,int y,string s,int size=16,Color? color=null)=>
        DrawString(ThemeDB.FallbackFont,new(x,y),s,HorizontalAlignment.Left,-1,size,color??ink);
    void Button(int x,int y,int w,string s,Action action,bool selected=false)
    {
        Rect2 r=new(x,y,w,36);
        buttons.Add((r,action));DrawRect(r,selected?mint:new Color("203951"));
        Text(x+11,y+24,s,15,selected?bg:ink);
    }
    Rect2 Tile(int left,RoomPoint p,int size)=>new(left+(p.X-West)*16,172+(p.Z-North)*16,size*16,size*16);
    bool InSlice(RoomPoint p,int size)=>slice>=p.Y && slice<p.Y+size && p.X<West+32 &&
        p.X+size>West && p.Z<North+32 && p.Z+size>North;
    Rect2 Clip(int x,RoomPoint p,int side)=>Tile(x,p,side).Intersection(new(x,172,512,512));
    Color Heat(double t)=>new Color("102a44").Lerp(new Color("008b9a"),(float)Math.Clamp((t-20)*10,0,1))
        .Lerp(new Color("ff8240"),(float)Math.Clamp((t-20.1)/.9,0,1))
        .Lerp(new Color("fff0c5"),(float)Math.Clamp((t-21)/5,0,1));
    void Arrow(Vector2 a,Vector2 b)
    {
        var d=(b-a).Normalized();
        DrawLine(a,b,ink,2);
        DrawLine(b,b-d.Rotated(.55f)*6,ink,2);
        DrawLine(b,b-d.Rotated(-.55f)*6,ink,2);
    }
    void Connections(IEnumerable<RoomHeat.Identity> edges,Color color,float width)
    {
        foreach(var e in edges)
        {
            if(!InSlice(e.P,e.H) || !InSlice(e.Q,e.K)) continue;
            var a=Clip(574,e.P,e.H).GetCenter();
            var b=Clip(574,e.Q,e.K).GetCenter();
            DrawLine(a,b,color,width);
        }
    }
    public override void _Draw()
    {
        if(h==null) return;
        buttons.Clear();
        DrawRect(new(Vector2.Zero,Size),bg);
        Text(32,35,"SPATIALLAB    /    5C-L   •     HEATER ROOM",16,mint);
        Text(32,74,$"{h.Seconds:F1} s     /     {(mode==4?LocalNames[locality]:Strategies[mode])}     /     {Winds[wind]}",26);
        Button(577,28,95,playing?"Pause":"Play",()=>playing=!playing,playing);
        Button(681,28,100,"+ 0.1 s",()=>{playing=false;Step();});
        Button(790,28,101,$"Rate  {rate}×",()=>rate=rate==16?1:rate*2);
        Button(900,28,117,"Reset",Reset);
        Button(1026,28,118,"Lower Y",()=>slice=Math.Max(North,slice-1));
        Button(1153,28,118,"Raise Y",()=>slice=Math.Min(North+31,slice+1));
        Button(1280,28,126,"Back",()=>{if(Standalone) GetParent().QueueFree();else QueueFree();});
        Text(32,116,"TEMPERATURE     /     click to place or move",17);
        Text(32,146,$"XZ slice     Y = {(slice+.5)/4:F3} m     •     X from {West/4} to {West/4+8} m",16,muted);
        Text(574,116,network?"CONTACTS    /    in-plane links":air==null?"ACTIVITY     /     refinement":"AIR     /     independent ownership",17);
        Text(574,146,network?"Gray preserved    •    mint new    •    pink retired":air==null?"Teal cells exchanged heat in the last step":"Teal outlines mark air volumes. Arrows show flow.",16,muted);

        var v=h.Publish();
        var stone=new Color("566272");
        foreach(var c in v.Cells)
        {
            if(!InSlice(c.P,c.H)) continue;
            var r=Clip(32,c.P,c.H);
            DrawRect(r,c.Solid?stone:Heat(c.Temperature));
            DrawRect(r,new Color("35516b"),false,c.H==1?1:2);
            r=Clip(574,c.P,c.H);
            DrawRect(r,c.Solid?stone:c.Active?new Color("166275"):new Color("10283e"));
            if(air==null) DrawRect(r,new Color("3a8190"),false,1);
        }
        if(network)
        {
            Connections(live.Where(e=>!added.Contains(e)),new Color("81a5be"),1);
            Connections(retired,pink,3);
            Connections(added,mint,2);
            foreach(var (p,size) in considered)
                if(InSlice(p,size)) DrawCircle(Clip(574,p,size).GetCenter(),2,gold);
        }
        else if(air!=null)
            foreach(var leaf in air.Leaves)
            {
                var p=At(air.Domain,leaf.Cell);
                if(InSlice(p,leaf.Width*4)) DrawRect(Clip(574,p,leaf.Width*4),mint,false,2);
            }
        if(!network && flow!=null)
        foreach(var r in flow.Routes)
        {
            int size=flow.Pitch;
            if(r.Exterior || Math.Abs(r.Rate)<.001 || !InSlice(r.A,size) || !InSlice(r.B,size)) continue;
            var a=Tile(574,r.A,size).GetCenter();
            var b=Tile(574,r.B,size).GetCenter();
            if(r.Rate<0) (a,b)=(b,a);
            Arrow(a,a.Lerp(b,.78f));
        }
        int panel=network?32:air==null?574:32;
        foreach(var (p,size,kind) in h.Events)
            if(InSlice(p,size)) DrawRect(Clip(panel,p,size).Grow(-2),kind=="merge"?pink:kind=="hold"?blue:mint,false,kind=="hold"?1:3);
        var pending=h.Preview(.1);
        foreach(var (p,size) in pending)
            if(InSlice(p,size)) DrawRect(Clip(panel,p,size).Grow(-4),gold,false,3);
        if(placed && heater.Y==slice)
        {
            var center=Tile(32,heater,1).GetCenter();
            DrawCircle(center,7,on?gold:ink);
            DrawCircle(center,3,bg);
        }
        var (retained,active,_)=h.Census();
        Text(1116,116,"HEAT     /     active vs stored",17,mint);
        for(int i=0;i<3;i++)
        {
            Text(1116,160+34*i,new[]{"4 m","1 m","0.25 m"}[i],17,muted);
            Text(1230,160+34*i,$"{active[i]:N0}  /  {retained[i]:N0}",18);
        }
        Text(1116,274,$"Splits   {splits}      Merges   {merges}");
        Text(1116,303,$"Pending   {pending.Length}      Leaves   {h.Count:N0}");
        Text(1116,346,$"Air unknowns     {air?.Leaves.Count??0}",18,mint);
        Text(1116,376,$"Wind builds     {(air==null?0:1)}");
        Text(1116,422,"ENERGY     /     joules",17,mint);
        Text(1116,457,$"Stored       {h.Energy:N3}");
        Text(1116,488,$"Injected     {h.Input:N3}");
        Text(1116,519,$"Boundary   {h.Boundary:N3}");
        Text(1116,550,$"Residual    {h.Residual:G4}");
        Text(1116,600,$"Last step       {h.LastStep:F4} s",17);
        Text(1116,634,$"Advance         {cost:F3} ms",17);
        Text(1116,676,placed?$"Heater cell    {v.Sample(heater):F4} °C":"Heater removed",17,gold);
        for(int i=0;i<4;i++)
        {
            double t=new[]{20,20.1,21,26}[i];
            DrawRect(new(32+i*126,706,22,16),Heat(t));
            Text(62+i*126,720,$"{t:G4} °C",15);
        }
        Text(574,720,"Pending",16,gold);Text(686,720,"Split",16,mint);Text(775,720,"Held",16,blue);Text(870,720,"Merged",16,pink);
        Text(32,769,"HEATER",15,muted);
        Button(32,784,126,on?"Turn off":"Turn on",()=>{placed=true;on=!on;UpdateSource();},on);
        Button(166,784,122,$"{power} W",()=>{power=power==1600?100:power*2;UpdateSource();});
        Button(296,784,121,"Remove",()=>{placed=on=false;UpdateSource();});
        Text(464,769,"RESTART WITH",15,muted);
        for(int i=2;i<=4;i++)
        {
            int m=i;
            Button(464+(i-2)*130,784,122,Strategies[i],()=>{mode=m;Reset();},mode==i);
        }
        for(int i=0;i<3;i++)
        {
            int w=i;
            Button(914+i*140,784,132,Winds[i],()=>{wind=w;Reset();},wind==i);
        }
        for(int i=0;i<4;i++)
        {
            int k=i;
            Button(32+i*134,841,126,LocalNames[i],()=>{mode=4;locality=k;Reset();},mode==4 && i==locality);
        }
        Button(577,841,163,network?"Show activity":"Show contacts",()=>network=!network,network);
        var work=h.Work!;
        Text(761,863,$"Kept {live.Count-added.Count}    New {added.Count}    Retired {retired.Count}    Built {work.Created}    Repair {maintenance*1000d/Stopwatch.Frequency:F3} ms",15,mint);
        Text(32,908,network?"Gold dots mark prediction checks. Blue boxes at left mark held branches.":"Turn on, then play or step. Click the left slice to move the source.",15,muted);
        Text(761,908,$"Unchanged slots visited {work.Global-work.NewSites}    Prediction {work.Prediction}    Merge checks {work.Condensation}",15,muted);
    }

    async void Verify(string path)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            string name=rendered?"rendered":"headless";
            List<object> frames=[];
            foreach(var (w,m,n,label) in new[]{(0,4,12,"predict"),(0,3,18,"react"),(1,2,30,"loop"),(2,4,40,"channel"),(0,4,13,"links"),(0,4,13,"dirty"),(0,4,21,"halo")})
            {
                locality=label switch{"links"=>1,"dirty"=>2,"halo"=>3,_=>0};
                network=locality!=0;
                wind=w;mode=m;Reset();
                if(w==0 && m==4 && h.Count!=8) throw new ArithmeticException();
                on=true;UpdateSource();
                for(int i=0;i<n;i++)
                {
                    if(i==20) { heater=w==2?new(-2,2,2):Second;UpdateSource(); }
                    if(i==27) { placed=on=false;UpdateSource(); }
                    Step();
                }
                if(Math.Abs(h.Residual)>h.Tolerance || h.Count<=8 || w==2 && air!.Leaves.Count!=536)
                    throw new ArithmeticException();
                frames.Add(new{label,h.Count,h.Energy,h.Input,h.Boundary,h.Residual,h.Steps,
                    h.SourceSplits,h.TransferSplits,h.Merges,unknowns=air?.Leaves.Count??0});
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                if(rendered)
                {
                    await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var image=GetViewport().GetTexture().GetImage();
                    if(image.SavePng(Path.Combine(path,label+".png"))!=Error.Ok) throw new IOException();
                }
            }
            File.WriteAllText(Path.Combine(path,name+".json"),JsonSerializer.Serialize(frames));
            GD.Print("ROOM PASS "+name);
            GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
    public override void _ExitTree(){if(testing) GD.Print("ROOM EXIT");}
}
