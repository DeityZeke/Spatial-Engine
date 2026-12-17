using Godot;
using SpatialLab.Scaling;
using SpatialLab.Thermal;
using System.Diagnostics;
using System.Text.Json;
using static SpatialLab.Scaling.HeaterRoom;

public partial class OpeningLab
{
    bool transport;
    int method,selected;
    Opening door=null!;
    PortConsumer reader=null!;
    RoomHeat heat=null!;
    RoomView view=null!;
    MovementWork work=null!;
    double readyMs,advanceMs;
    readonly record struct Trace(AirFace Face,int Id,int Side,string Kind);
    readonly List<Trace> traces=[];
    readonly record struct Link(RoomPoint A,int Width,RoomPoint B,int Height);
    HashSet<Link> current=[],added=[],retired=[];
    readonly Color amber=new("ffbd70"),sky=new("70b4fa"),rose=new("ff8198");
    const int Left=40,Unit=31,AirY=160,HeatY=520;
    void OpenTransfers()
    {
        transport=true;
        Restart(2);
        var output=OS.GetCmdlineUserArgs().FirstOrDefault(s=>s.StartsWith("--transport-check="));
        if(output!=null){testing=true;Callable.From(()=>VerifyTransfers(output.Split('=',2)[1])).CallDeferred();}
    }
    void Restart(int d)
    {
        method=d;playing=false;tick=0;clock=advanceMs=0;
        current.Clear();traces.Clear();
        door=new("Mixed",closed:true);
        Configure(1,true);
        heat.Heater(1,new(-22,2,2),3000);
        Observe();
    }
    void Configure(int sign,bool stopped)
    {
        long t=Stopwatch.GetTimestamp();
        var e=door.Heat;
        var air=new PortAir(e.Scene,e.Grid,sign,true,stop:stopped,transfer:method);
        reader=new(air);
        if(tick==0) heat=ChannelHeat(air);
        else if(tick!=25) heat.Replace(air.Geometry);
        heat.Bind(reader.Room(),1);
        readyMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    }
    void MoveHeat()
    {
        if(tick==50){Restart(method);return;}
        if(tick==5){door.Edit(false);Configure(1,false);}
        if(tick==15) heat.Heater(1,new(-2,2,2),3000);
        if(tick==25) Configure(-1,false);
        if(tick==30) heat.Remove(1);
        if(tick==45){door.Edit(true);Configure(-1,true);}
        long t=Stopwatch.GetTimestamp();
        heat.Advance(.2);
        advanceMs=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        if(++tick==50) playing=false;
        Observe();
    }
    // Instrument a separate read of the same observation. No visual records enter Map.
    void Observe()
    {
        view=heat.Publish();
        var a=reader.Air;
        var prior=traces.Count>0?traces[selected]:default;
        traces.Clear();work=new();
        a.Supply(i=>heat.PitchAt(At(a.Domain,i))==4,_=>{},work,(f,id,w,k)=>traces.Add(new(f,id,w,k)));
        selected=traces.FindIndex(t=>t.Face.A==prior.Face.A && t.Face.Axis==prior.Face.Axis && OnSlice(t));
        if(selected<0) selected=traces.FindIndex(t=>OnSlice(t) && t.Kind=="subface");
        if(selected<0) selected=Math.Max(0,traces.FindIndex(OnSlice));
        HashSet<Link> next=[];
        foreach(var (from,to,_) in heat.MappedRates())
        {
            var u=from<0?default:view.Cells[from];
            var v=to<0?default:view.Cells[to];
            next.Add(new(u.P,u.H,v.P,v.H));
        }
        if(!current.SetEquals(next))
        {
            added=next.Except(current).ToHashSet();retired=current.Except(next).ToHashSet();current=next;
        }
        QueueRedraw();
    }

    RoomPoint Pos(int i)=>At(reader.Air.Domain,i);
    static Vector2 Pixel(RoomPoint p,int width,int y)=>new(Left+(p.X+64+width*.5f)*Unit/4,y+(p.Z+16+width*.5f)*Unit/4);
    bool OnSlice(Trace t)
    {
        var p=Pos(t.Face.A);
        return p.Y<=0 && p.Y+4*t.Side>0 && t.Face.Axis!=2;
    }
    (Vector2 A,Vector2 B) Segment(Trace t)
    {
        var f=t.Face;
        var shift=f.Axis==3?Vector2.Down:f.Axis==-1?Vector2.Left:Vector2.Right;
        var mid=Pixel(Pos(f.A),4*t.Side,AirY)-shift*((t.Side-1)*.5f*Unit)+shift*(Unit*.5f);
        return (mid-shift*(Unit*.36f*t.Side),mid+shift*(Unit*.36f*t.Side));
    }
    void PickConnection(Vector2 cursor)
    {
        if(!new Rect2(Left,AirY,32*Unit,8*Unit).HasPoint(cursor)) return;
        float best=float.MaxValue;
        for(int i=0;i<traces.Count;i++)
        {
            var t=traces[i];
            if(!OnSlice(t)) continue;
            var (a,b)=Segment(t);
            float score=cursor.DistanceSquaredTo((a+b)*.5f);
            if(score<best){selected=i;best=score;}
        }
        QueueRedraw();
    }
    void Arrow(Vector2 a,Vector2 b,Color color,float thickness)
    {
        if(a==b) return;
        var u=(b-a).Normalized();
        DrawLine(a,b,color,thickness,true);
        DrawLine(b,b-u*5+u.Orthogonal()*3,color,thickness,true);
        DrawLine(b,b-u*5-u.Orthogonal()*3,color,thickness,true);
    }

    void DrawTransfers()
    {
        var air=reader.Air;
        Caption(40,36,"SPATIALLAB    /    5D      •      AIR TO HEAT",15,mint);
        Caption(40,77,Stage,24);
        for(int i=0;i<3;i++)
        {
            int d=i;
            Command(530+i*121,(d==method?"●  ":"    ")+"D"+i,()=>Restart(d));
        }
        Command(900,playing?"Pause":"Play",()=>{if(tick==50) Restart(method);playing=!playing;});
        Command(1021,"+ 0.2 s",MoveHeat);
        Command(1142,"Reset",()=>Restart(method));
        Command(1263,"Back",()=>{transport=false;Reset();});
        Caption(Left,135,$"AIR     /     {air.Leaves.Count} volumes      {air.InteriorLinks+air.Ports} connections      {traces.Count} active faces",19);
        Caption(803,135,"Y = 0.5 m    /    X →",16,muted);
        DrawRect(new(Left,AirY,32*Unit,8*Unit),new Color("758699"));
        foreach(var b in air.Leaves)
        {
            var p=Pos(b.Cell);
            if(p.Y>0 || p.Y+4*b.Width<=0) continue;
            var box=new Rect2(Pixel(p,0,AirY),Vector2.One*(b.Width*Unit));
            DrawRect(box,new Color("102637"));DrawRect(box,new Color("386079"),false);
        }
        for(int i=0;i<traces.Count;i++) if(i!=selected && OnSlice(traces[i])) Stroke(traces[i],false);
        if(traces.Count>0) Stroke(traces[selected],true);
        Caption(Left,443,"Direct 4 m",16,mint);Caption(175,443,"Meter face",16,sky);
        Caption(315,443,"Reconstructed",16,amber);Caption(492,443,"Click an arrow to inspect its support and signed flow.",16,muted);
        Caption(Left,496,$"HEAT     /     {heat.Count} volumes      {current.Count} directed relationships      {heat.Streams} streams",19);
        foreach(var c in view.Cells)
        {
            if(c.P.Y>0 || c.P.Y+c.H<=0) continue;
            var box=new Rect2(Pixel(c.P,0,HeatY),Vector2.One*(Unit*c.H/4));
            DrawRect(box,c.Solid?new("758699"):HeatColor(c.Temperature));
            DrawRect(box,new Color("467589"),false);
        }
        void Wire(Link edge,Color color,float thickness)
        {
            if(edge.Width==0||edge.Height==0||edge.A.Y>0||edge.A.Y+edge.Width<=0||
                edge.B.Y>0||edge.B.Y+edge.Height<=0) return;
            var a=Pixel(edge.A,edge.Width,HeatY);var b=Pixel(edge.B,edge.Height,HeatY);
            var shift=(b-a).Normalized().Orthogonal()*3;
            Arrow(a+shift,b+shift,color,thickness);
        }
        foreach(var l in retired) Wire(l,new Color(rose,.42f),1);
        foreach(var l in current)
        {
            bool both=l.Width!=0 && l.Height!=0 && current.Contains(new(l.B,l.Height,l.A,l.Width));
            Wire(l,both?amber:added.Contains(l)?new Color(mint,.65f):new Color(sky,.4f),both?2:1);
        }
        Caption(Left,805,$"Last change     +{added.Count} activated",16,mint);
        Caption(310,805,$"−{retired.Count} retired",16,rose);
        Caption(515,805,"Opposing pairs",16,amber);
        Caption(720,805,"Gray solids   /   Warm fill = heat",16,muted);
        DrawPanel();
        Caption(Left,865,$"{tick*.2:F1} s      /      Input {heat.Input:F0} J      •      Ledger {heat.Residual:G3} J      •      Air + bind {readyMs:F2} ms      •      Advance {advanceMs:F2} ms",18,mint);
        Caption(Left,902,"Choose D0 expanded, D1 direct with fallback or D2 selective to restart. The heater moves at 3 s and stops at 6 s. Diagnostics are outside benchmark timings.",15,muted);
    }
    void Stroke(Trace t,bool highlight)
    {
        var (a,b)=Segment(t);
        var color=t.Kind switch{"direct"=>mint,"interior" or "subface" or "fallback"=>amber,_=>sky};
        if(highlight) DrawCircle((a+b)*.5f,13,ink,false,2);
        if(t.Face.Q<0) (a,b)=(b,a);
        Arrow(a,b,highlight?ink:color,highlight?3:1);
    }

    void DrawPanel()
    {
        DrawRect(new(1060,158,340,610),new Color("12273c"));
        const int x=1084;
        Caption(x,200,"D"+method+"     /     FLOW INSPECTOR",17,mint);
        if(traces.Count==0) Caption(x,250,"Closed   /   no active transfer");
        else
        {
            var t=traces[selected];
            var f=t.Face;var a=reader.Air;
            string Owner(int i)=>i<0?"port":$"#{a.Owner[i]}";
            var p=Pos(f.A);
            var group=t.Id<0?[t]:traces.Where(v=>v.Id==t.Id).ToArray();
            int recipients=group.Select(v=>v.Face.Q<0?v.Face.A:v.Face.B).Where(i=>i>=0)
                .Select(i=>Pos(i).Block(heat.PitchAt(Pos(i)))).Distinct().Count();
            Caption(x,240,$"{t.Kind.ToUpperInvariant()}    /    {Owner(f.A)} to {Owner(f.B)}",17,amber);
            Caption(x,278,$"A origin    ({p.X/4}, {p.Y/4}, {p.Z/4}) m");
            Caption(x,312,$"Normal    {(f.Axis<0?"−X":f.Axis==1?"+X":"+Z")}       Area    {t.Side*t.Side} m²");
            Caption(x,346,$"Signed    {f.Q:+0.######;−0.######;0} m³/s");
            Caption(x,394,t.Id<0?"Selected meter face":$"Connection #{t.Id}    /    {a.Connections[t.Id].Width*a.Connections[t.Id].Width} m²",16,muted);
            Caption(x,428,$"Rate    {group.Sum(v=>v.Face.Q):G5} m³/s");
            Caption(x,462,$"Fine faces    {group.Count(v=>v.Side==1)}");
            Caption(x,496,$"Thermal recipients    {recipients}");
        }
        Caption(x,557,"CURRENT MAPPING",16,mint);
        Caption(x,596,$"Direct tiles     {work.Direct}");
        Caption(x,631,$"Divided tiles     {work.Divided}");
        Caption(x,666,$"Local bricks     {work.Bricks}");
        Caption(x,701,$"Fallback faces     {work.FallbackFaces}");
        Caption(x,736,$"Air reads     {reader.Air.Samples}");
    }

    async void VerifyTransfers(string path)
    {
        try
        {
            bool rendered=DisplayServer.GetName()!="headless";
            string name=rendered?"rendered":"headless";
            var frames=new List<object>();
            var controls=new Dictionary<int,RoomCell[]>();
            for(int d=0;d<3;d++)
            {
                Restart(d);
                foreach(var (target,label) in new[]{(5,"heat"),(16,"open"),(34,"reverse"),(50,"shut")})
                {
                    while(tick<target) MoveHeat();
                    if(d==0) controls[tick]=view.Cells.ToArray();
                    for(int j=0;j<heat.Count;j++)
                    {
                        var c=controls[tick][j];var b=view.Cells[j];
                        if(c.P!=b.P||c.H!=b.H||Math.Abs(c.Temperature-b.Temperature)>1e-9) throw new ArithmeticException();
                    }
                    if(Math.Abs(heat.Residual)>heat.Tolerance || (traces.Count==0)!=(tick is 5 or 50)) throw new ArithmeticException();
                    frames.Add(new{d,label,heat.Count,heat.Input,heat.Residual,heat.Boundary,heat.Streams,
                        pairs=current.Count,work.Direct,work.Divided,work.Bricks,work.FallbackFaces,work.Emitted});
                    await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    if(rendered && (d==2 || tick==16))
                    {
                        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                        using var image=GetViewport().GetTexture().GetImage();
                        if(image.SavePng(Path.Combine(path,$"D{d}-{label}.png"))!=Error.Ok) throw new IOException();
                    }
                }
            }
            File.WriteAllText(Path.Combine(path,name+".json"),JsonSerializer.Serialize(frames));
            GD.Print("TRANSPORT PASS "+name);GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
