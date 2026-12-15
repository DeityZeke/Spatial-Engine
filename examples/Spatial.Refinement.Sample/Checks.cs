using System.Text.Json;
using SpatialLab;
using SpatialLab.Refinement;

internal static partial class Program
{
    static string output="";
    static int checks;
    static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
    static void Save(string key,object value)=>File.WriteAllText(Path.Combine(output,key+".json"),JsonSerializer.Serialize(value,Json));
    static void Check(bool value,string message)
    {
        checks++;
        if(!value) throw new InvalidOperationException(message);
    }

    static string Verify(Traversal run,Counts c,Scenario s,int f,bool exhausted=false)
    {
        long total=0,blocked=0,unknown=0;
        int n=s.Space.N;
        var leaves=run.Records.ToArray().Where(t=>t.State!=Outcome.Branch).OrderBy(t=>t.U)
            .ThenBy(t=>t.V).ThenBy(t=>t.Side).ToArray();
        Check(leaves.Length==c.Leaves && c.Leaves==c.Incoming+(f*f-1)*(c.Splits-c.Merges),"ledger");
        Check(c.Generated==c.Incoming+f*f*c.Splits && c.Queries==c.Visits,"generation");
        int[]? seen=n<=256?new int[n*n]:null;
        var ordered=s.Shapes.OrderBy(x=>x.K).ToArray();
        for(int i=0;i<leaves.Length;i++)
        {
            var t=leaves[i];
            Check(t.U>=0 && t.V>=0 && t.U+t.Side<=n && t.V+t.Side<=n && t.U%t.Side==0 && t.V%t.Side==0,"bounds");
            Check(t.Closed==(t.State!=Outcome.Open),"retired");
            total+=t.Area;
            if(t.State==Outcome.Blocked) blocked+=t.Area;
            if(t.State==Outcome.Unknown) unknown+=t.Area;
            if(exhausted){Check(t.State==Outcome.Unknown,"budget"); continue;}
            if(seen!=null)
            {
                for(int y=t.V;y<t.V+t.Side;y++) for(int x=t.U;x<t.U+t.Side;x++)
                {
                    Check(++seen[y*n+x]==1,"duplicate");
                    Outcome expected=Outcome.Open;
                    foreach(var a in ordered)
                        if(x>=a.U && x<a.U+a.Side && y>=a.V && y<a.V+a.Side)
                        { expected=a.Missing?Outcome.Unknown:Outcome.Blocked; break; }
                    Check(expected==t.State,"first intersection");
                }
            }
            else
            {
                for(int j=0;j<i;j++)
                {
                    var b=leaves[j];
                    Check(t.U>=b.U+b.Side || b.V>=t.V+t.Side || t.V>=b.V+b.Side,"deep overlap");
                }
                bool hit=ordered.Any(a=>t.U<=a.U && a.U<t.U+t.Side && t.V<=a.V && a.V<t.V+t.Side);
                Check(hit?t.State==Outcome.Blocked && t.Side==1:t.State==Outcome.Open,"deep point");
            }
        }
        Check(total==s.Space.Area && blocked==c.Blocked && unknown==c.Unknown && c.Open==total-blocked-unknown,"area");
        return string.Join('|',leaves.Select(t=>$"{t.U}/{t.V}/{t.Side}/{t.State}"));
    }

    static void Audit(List<Step> trace,Counts c,int f)
    {
        Dictionary<int,(int X,int Y,int Side)> owners=new(){{0,(0,0,trace[0].Side)}};
        long active=1,terminal=0;
        foreach(var e in trace)
        {
            if(e.Kind=="split")
            {
                Check(owners.Remove(e.Id,out var p) && p==(e.U,e.V,e.Side),"parent");
                int side=p.Side/f;
                for(int i=0;i<f*f;i++) owners.Add(e.FirstChild+i,(p.X+i%f*side,p.Y+i/f*side,side));
                Check((long)side*side*e.Children==e.Area,"child area");
                active+=f*f-1;
            }
            if(e.Kind=="merge")
            {
                for(int i=0;i<f*f;i++) Check(owners.Remove(e.FirstChild+i),"remove child");
                owners.Add(e.Id,(e.U,e.V,e.Side));
                active-=f*f-1;
            }
            if(e.Kind is "block" or "unknown"){Check(owners.ContainsKey(e.Id),"terminal owner"); active--;terminal++;}
            if(e.Kind=="restore"){active++;terminal--;}
            Check(owners.Count==active+terminal && active==e.Active && terminal==e.Terminal,"step ledger");
        }
        Check(active==c.Active && owners.Count==c.Leaves,"trace end");
    }

    static readonly List<object> results=[];
    static Counts Test(string key,Scenario s,int f,bool budget=false,int expected=-1)
    {
        var view=s.World.Acquire();
        var frame=s.Space;
        long end=(long)frame.Blocks*frame.N;
        var inlet=frame.Cell(0,0,0);
        var last=frame.Cell(frame.N-1,frame.N-1,end-1);
        bool alongX=Math.Abs(frame.Axis)==1;
        long direction=Math.Sign(frame.Axis);
        Check((alongX?inlet.X:inlet.Z)==(direction>0?-frame.N:frame.N-1)
            && (alongX?last.X:last.Z)+(direction>0?1:0)==frame.Exit
            && frame.Exit==direction*(end-frame.N) && last.Y-inlet.Y==frame.N-1
            && (alongX?last.Z-inlet.Z:last.X-inlet.X)==frame.N-1,"signed faces");
        var run=new Traversal();
        List<Step>? events=f>1?[]:null;
        Counts c=run.Run(view,s.Space,f,events,proofBudget:budget?0:int.MaxValue);
        string hash=Verify(run,c,s,f,budget);
        if(events!=null)
        {
            Audit(events,c,f);
            foreach(int order in new[]{1,2})
            {
                var other=run.Run(view,s.Space,f,null,order,budget?0:int.MaxValue);
                Check(hash==Verify(run,other,s,f,budget) && other.Queries==c.Queries,"ordering "+key);
            }
            Check(events[^1].K==end,"corridor end");
            if(key.StartsWith("empty-"))
                Check(events.Where(e=>e.Kind=="pass").Select(e=>e.K).SequenceEqual(
                    Enumerable.Range(0,frame.Blocks).Select(i=>(long)i*frame.N)),"empty proof spans");
            if(key.StartsWith("terminal-hidden"))
                Check(events.Count(e=>e.U==1 && e.V==1 && e.Side==1)==1,"no repeated blocked cell");
            Save(key+"-"+f,events);
        }
        if(expected>=0) Check(c.Splits==expected,"analytical splits "+key);
        results.Add(new{key,f,s.Space.Bits,s.Space.N,s.Space.Axis,s.Space.Blocks,s.Space.Exit,
            entry=s.Space.Cell(0,0,0),finest=16d/s.Space.N,uniform=s.Space.Area,expected,capacity=run.CapacityBytes,c});
        return c;
    }

    static void VerifyReversal()
    {
        var s=new Scenario(14);
        int n=s.Space.N;
        Box[] edits=[new(n/3,n/3,n),new(n-1,1,n+2),new(n/3+8,n/3,n+17)];
        var run=new Traversal();
        var history=new List<object>();
        foreach(int f in new[]{2,4})
        {
            List<Step> trace=[];
            for(int cycle=0;cycle<32;cycle++)
            {
                var empty=s.World.Acquire();
                var stack=new Stack<string>();
                foreach(var shape in edits)
                {
                    stack.Push(Verify(run,run.Run(s.World.Acquire(),s.Space,f),s,f));
                    s.Edit(shape);
                    s.World.Publish();
                }
                var held=s.World.Acquire();
                var full=run.Run(held,s.Space,f);
                Verify(run,full,s,f);
                Check(full.Blocked==3,"three edits");
                foreach(var a in edits.Reverse())
                {
                    s.Edit(a,false);
                    var now=s.World.Publish();
                    var fresh=run.Run(now,s.Space,f);
                    Check(stack.Pop()==Verify(run,fresh,s,f),"reverse topology");
                    history.Add(new{cycle,f,now.Revision,fresh});
                }
                Check(run.Run(empty,s.Space,f).Active==1,"held empty");
                trace.Clear();
                Check(run.Run(held,s.Space,f,trace).Blocked==3,"held occupied");
                var collapsed=run.CollapseClear(s.World.Acquire());
                Verify(run,collapsed,s,f);
                Audit(trace,collapsed,f);
                Check(collapsed.Merges==full.Splits && run.Records.Length==1 && collapsed.Open==s.Space.Area,"collapse");
            }
            Save("merge-"+f,trace);
        }
        Save("reversal",history);
    }

    static void Main(string[] args)
    {
        output=Directory.CreateDirectory(args[0]).FullName;
        if(args.Length>1)
        {
            if(args[1]=="diagnose") Diagnose();
            else Bench(int.Parse(args[1]));
            return;
        }
        foreach(int b in new[]{1,4,16,64,256}) foreach(int a in new[]{1,-1,3,-3}) foreach(int f in new[]{2,4})
        {
            var result=Test($"empty-{b}-{a}",Scenario.Make("empty",4,b,a),f,expected:0);
            Check(result.Queries==b && result.Skipped==16*b && result.Active==1,"empty");
        }
        foreach(int d in new[]{1,2,3,4,5,6,7,8,10,12})
        {
            var s=Scenario.Make("single",d*2);
            foreach(int f in new[]{2,4})
            {
                int r=f==2?d*2:d;
                var c=Test("single-"+d,s,f,expected:r);
                Check(c.Peak==1+r*(f*f-1) && c.Active==c.Peak-1 && c.Blocked==1,"single branch");
            }
            if(d<=3) Test("single-"+d,s,1);
        }
        foreach(var key in new[]{"second","staged","cluster","scatter","siblings","broad"})
        {
            var s=Scenario.Make(key,key=="second"?8:6);
            foreach(int f in new[]{2,4})
            {
                int splits=key switch{"second"=>5,"staged"=>6,"cluster" or "scatter"=>9,"siblings"=>33,_=>1};
                Test(key,s,f,expected:f==4?splits:-1);
            }
            if(s.Space.N<=64) Test(key,s,1);
        }
        foreach(var key in new[]{"empty","child","single","partial","hidden","behind","wall","hole","unknown"})
            foreach(int a in new[]{1,-1,3,-3})
            {
                var s=Scenario.Make(key,4,key=="behind"?3:2,a);
                foreach(int f in new[]{1,2,4})
                {
                    var c=Test($"terminal-{key}-{a}",s,f);
                    if(key=="behind" && f!=1) Check(c.Visits==2,"hidden root");
                }
            }
        foreach(int f in new[]{2,4}) Test("exhausted",Scenario.Make("single",4),f,true);
        var sparse=Scenario.Make("single",24);
        bool refused=false;
        try { new Traversal(16).Run(sparse.World.Acquire(),sparse.Space,4); }
        catch(InvalidOperationException e) when(e.Message=="Footprint budget") {refused=true;}
        Check(refused,"bounded capacity");
        refused=false;
        try { new Traversal().Run(sparse.World.Acquire(),sparse.Space,1); }
        catch(ArgumentOutOfRangeException) {refused=true;}
        Check(refused,"reject deep uniform allocation");
        Repeated();
        VerifyReversal();
        Directions();
        Save("cases",results);
        Console.WriteLine($"PASS structural {checks} assertions, {results.Count} traversals");
    }
}
