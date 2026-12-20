using System.Runtime.CompilerServices;
using System.Text.Json;
using static System.Diagnostics.Stopwatch;

internal static partial class Proof
{
    static object Frame(Box box,Log log,int index)
    {
        var (_,view,masks)=log.History[index];
        return Enumerable.Range(0,box.Size).Select(i=>{
            var mask=masks[i];
            RoomPoint q=box.At(i);
            return new {x=q.X/4,y=q.Y/4,z=q.Z/4,
                bits=mask.Bits.ToString("X16"),gaps=mask.Gaps.ToString("X16"),
                morton=Boundary.Order.Morton(mask.Bits).ToString("X16"),
                temperature=Enumerable.Range(0,64).Select(k=>view.Sample(Ticks(box.Cell(i,k)))).ToArray()};
        }).ToArray();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static History[] Retain(Lane lane,Tape t)
    {
        History[] group=new History[24];
        for(int i=0;i<group.Length;i++)
        {
            group[i]=new(t.Keep);
            Life(lane,t,save:group[i]);
        }
        return group;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static (WeakReference Sentinel,long Delta) Resident(Lane lane,Tape t)
    {
        long before=GC.GetTotalMemory(true);
        var group=Retain(lane,t);
        long after=GC.GetTotalMemory(true);
        var sentinel=new WeakReference(group[0]);
        GC.KeepAlive(group);
        return (sentinel,(after-before)/group.Length);
    }

    static void Diagnostics(string dir)
    {
        using var work=new StreamWriter(Path.Combine(dir,"work.jsonl"));
        var scenes=new Dictionary<string,object>();
        foreach(string name in new[]{"one","few","seam","eight","shop"})
        {
            var t=name=="shop"?Tape.Shop():Tape.Change(name);
            var log=new Log(t.Box);
            Life(Lane.A,t,log);
            var b=t.Box;
            scenes[name]=new {b.X,b.Y,b.Z,before=Frame(b,log,0),after=Frame(b,log,1),advanced=Frame(b,log,2)};
        }
        var hole=new Writer(Lane.E,Box.Small);
        hole.Set(new(2,1,3),2);
        hole.Set(new(2,2,1),1);
        var missing=hole.Publish().Read(default);
        scenes["rejected"]=new {bits=missing.Bits.ToString("X16"),gaps=missing.Gaps.ToString("X16"),
            morton=Boundary.Order.Morton(missing.Bits).ToString("X16")};
        File.WriteAllText(Path.Combine(dir,"scenes.json"),JsonSerializer.Serialize(scenes));

        foreach(string name in new[]{"empty","full","rare","sparse","surface","alternating","random"})
        {
            Box b=name=="random"?Box.Mixed:Box.Medium;
            var input=b.Pattern(name);
            var writer=new Writer(Lane.A,b);
            writer.Apply(input);
            var p=writer.Publish();
            var trace=new RegionReadTrace();
            var stock=Stock.New(b,p);
            for(int i=0;i<b.Size;i++) Gather.Direct(p.Core,b.Cell(i),trace:trace);
            var e=new Writer(Lane.E,b);
            e.Apply(input);
            var view=e.Publish().Next!;
            var c=view.Measure();
            var memory=((TreeSnapshot)p.Core.Backing).Memory;
            work.WriteLine(JsonSerializer.Serialize(new {name,b.Size,occupied=input.Length,stock.Classes,stock.Reads,
                trace.DirectoryProbes,trace.Branches,trace.Terminals,trace.SolidTiles,trace.PageHandoffs,
                memory.NodeBytes,memory.TerminalBytes,c.DirectoryBytes,c.Payload}));
        }

        foreach(int n in new[]{8,64,256,512})
        foreach(string name in n==64?Local:["one"])
        {
            var t=Tape.Change(name,n);
            var w=new Writer(Lane.A,t.Box);
            w.Apply(t.Initial);
            var h=Stock.New(t.Box,w.Publish(),true);
            var effort=h.Work=new();
            var start=h.Count;
            var ticks=h.Ticks.ToArray();
            w.Apply(t.Edits[0]!);
            var replacement=w.Publish();
            long before=GetTimestamp();
            h.Replace(replacement.Core);
            long total=GetTimestamp()-before;
            long[] difference=h.Ticks.Zip(ticks,(x,y)=>x-y).ToArray();
            work.WriteLine(JsonSerializer.Serialize(new {edit=name,n,start,h.Count,effort.Global,effort.Packed,
                effort.Stability,effort.Probes,total,difference,frequency=Frequency}));
        }
        foreach(var lane in All)
        foreach(int keep in new[]{1,8})
        {
            var t=Tape.Shop(keep);
            Life(lane,t);
            var (weak,bytes)=Resident(lane,t);
            GC.Collect();
            Check(!weak.IsAlive);
            work.WriteLine(JsonSerializer.Serialize(new {lane=lane.ToString(),keep,bytes,retired=!weak.IsAlive}));
        }
    }
}
