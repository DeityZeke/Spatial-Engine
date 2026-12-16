using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;
using SpatialLab.Refinement;

internal static partial class Program
{
    static void WebChecks(bool stream)
    {
        List<object> rows=[];
        string[] names=stream?["prefix","high","crowded"]:
            ["ordinary","wall","closed","offset","twin","duct","sealed","nested","posts","narrow","shift","channel",
             "repeat","stagger","checker","fineChecker","offsetChecker","coarseChecker","sparse","dense","lower","tall","clearing",
             "empty16","empty64","empty256","empty1024","empty2048","empty4096"];
        foreach(string name in names)
        foreach(int axis in name=="ordinary"?new[]{1,-1,3,-3}:new[]{1})
        foreach(int d in new[]{16,3})
        {
            try
            {
                var s=WebFixtures.Make(name,axis:axis);
                var b=s.Box;
                var plain=new Meter();
                var a=s.Solve(d,false,stream);
                var solve=plain.Stop();
                var m=new Meter();
                var c=s.Solve(d,true,stream);
                var capture=m.Stop();
                var log=c.Log!;
                var w=c.Work;
                Exact(a.Work,w);
                Check(a.Probe.Hash==c.Probe.Hash && c.Data.AsSpan().SequenceEqual(a.Data),"capture");
                long N(Mark mark)=>log.Counts[(int)mark];
                Check(N(Mark.Split)==w.Splits && N(Mark.Merge)==w.Merges && N(Mark.Send)==w.Sends &&
                    N(Mark.Exchange)==w.Exchanges && N(Mark.Restore)==w.Recovery && N(Mark.Cue)==w.Adjusted,"events");
                var structure=new{log.Total,log.Counts,initial=N(Mark.Inlet),terminal=N(Mark.Outlet),
                    w.Visits,w.PeakBeams,w.Splits,w.Merges,w.Writes,w.Queries,w.Sends,w.Exchanges,w.Recovery,w.Adjusted,
                    w.Supplied,w.Damped,w.Inaccessible,w.Capacity,w.Outlet,w.ScratchBytes,hash=c.Probe.Hash.ToString("X16")};
                if(stream)
                {
                    rows.Add(new{name,d,b,structure,solve,capture});
                    Console.WriteLine($"STREAM {name} {d} {log.Total}");
                    continue;
                }
                var oracle=a.Dense;
                if(b.Height<=32 && b.Length<=64)
                {
                    oracle=new DownstreamWind().Bind(s.Geometry,s.Flow,b,s.Options(d),out var auth);
                    Exact(auth!,w);
                }
                m=new();
                var field=new BlockField(c);
                var blocks=m.Stop();
                m=new();
                var full=new WindWeb(c,false);
                var s2=m.Stop();
                WebProfile p=new();
                m=new();
                var g=new WindWeb(c,profile:p);
                var s3=m.Stop();
                Check(g.Edges==full.Edges && g.Vertices==full.Vertices,"compact size");
                long area=0;
                var occupied=new bool[c.Data.Length];
                int arrivals=0;
                int[] sources=new int[g.Vertices];
                for(int j=0;j<g.Vertices;j++)
                    Check(full.Point(j)==g.Point(j) && g.Flags[j]==full.Flags[j],"packed coordinate");
                for(int j=0;j<g.Edges;j++)
                {
                    var e=g.Edge(j);
                    Check(e==full.Edge(j) && e.A<g.Vertices && e.B<g.Vertices && e.A!=e.B && g.Roles[j]==full.Roles[j],"incidence");
                    if(j>=g.TransferStart)
                    {
                        Check(full.Transfers[j-g.TransferStart]==g.Transfers[j-g.TransferStart],"weight");
                        if(++sources[e.B]==2) arrivals++;
                    }
                    if(j>=g.Spans) continue;
                    var start=g.Point(e.A);
                    var stop=g.Point(e.B);
                    Check(start.K<stop.K && stop==start with{K=stop.K},"span");
                    for(int k=start.K;k<stop.K;k++) for(int y=start.Y;y<start.Y+start.Side;y++) for(int x=start.X;x<start.X+start.Side;x++)
                    {
                        int index=k*b.Area+y*b.Width+x;
                        if(occupied[index] || g.Find(x,y,k)!=j) throw new InvalidDataException("overlap or index");
                        occupied[index]=true;
                        var position=b.World(new(b.X+x+.5f,b.Y+y+.5f,b.Inlet+k+.5f));
                        var expected=oracle.Sample(position);
                        if(!WebField.Equal(expected,c.Data[index]) || !WebField.Equal(expected,g.Direct(j,x,y,k)) ||
                            !WebField.Equal(expected,full.Sample(position)) || !WebField.Equal(expected,field.Sample(position)))
                            throw new InvalidDataException("center "+position);
                        area++;
                    }
                }
                Check(area==c.Data.Length,"partition");
                if(name.StartsWith("empty")) Check(g.Spans==1 && g.Samples==1,"empty condensation");
                int handle=-1;
                var rng=new Random(1729);
                void Probe(Vector3 point)
                {
                    var expected=oracle.Sample(point);
                    var smooth=WindTracks.Smooth(oracle,point,expected.Velocity,out bool fallback);
                    Check(WebField.Equal(expected,g.Coherent(point,ref handle)),"coherent");
                    foreach(WebField candidate in new WebField[]{g,full,field})
                    {
                        var raw=candidate.Sample(point);
                        var v=candidate.Smooth(point,raw.Velocity,out bool blocked);
                        Check(WebField.Equal(raw,expected) && blocked==fallback &&
                            WebField.Equal(new(v,raw.State),new(smooth,expected.State)),"interpolation "+point);
                    }
                }
                for(int i=0;i<512;i++) Probe(b.World(new(b.X+b.Width*rng.NextSingle(),b.Y+b.Height*rng.NextSingle(),b.Inlet+b.Length*rng.NextSingle())));
                for(int dim=0;dim<3;dim++)
                {
                    int low=dim==0?b.X:dim==1?b.Y:b.Inlet;
                    int length=dim==0?b.Width:dim==1?b.Height:b.Length;
                    for(int j=low;j<=low+length;j++)
                    {
                        Vector3 pos=new(b.X+.5f,b.Y+.5f,b.Inlet+.5f);
                        foreach(float value in new[]{MathF.BitDecrement(j),(float)j,MathF.BitIncrement(j)})
                        { pos[dim]=value; Probe(b.World(pos)); }
                    }
                }
                if(name=="ordinary" && axis==1 || name=="wall")
                {
                    var raw=new WindWeb(c,raw:true);
                    var again=new WindWeb(c);
                    Check(raw.Spans==p.RawSpans && again.Edges==g.Edges,"raw or repeat");
                    for(int i=0;i<c.Data.Length;i++)
                        Check(WebField.Equal(raw.At(i%b.Width,i/b.Width%b.Height,i/b.Area),c.Data[i]),"raw response");
                    for(int j=0;j<g.Edges;j++) Check(g.Edge(j)==again.Edge(j) && g.Roles[j]==again.Roles[j],"stable indexing");
                }
                int solids=a.Data.Count(q=>q.State==AirState.Solid);
                var lengths=p.Lengths.SelectMany((n,i)=>Enumerable.Repeat((double)i,n)).ToArray();
                rows.Add(new{name,d,b,structure,solve,capture,blocks,s2,s3,solids,arrivals,p,
                    eventCapacity=log.Records.Capacity,rawBytes=log.Records.Capacity*(long)System.Runtime.CompilerServices.Unsafe.SizeOf<WindMark>(),dense=a.Dense.PayloadBytes,simple=field.Payload,field.Mixed,field.Blocks,
                    full=full.Payload,fullTopology=full.Topology,g.Payload,g.Vertices,g.Edges,g.Spans,g.Samples,g.VertexBytes,g.EdgeBytes,
                    g.MetaBytes,g.Topology,g.LookupBytes,g.ResponseBytes,weights=g.Transfers.Length*8L,
                    average=lengths.Average(),median=Median(lengths),maximum=lengths.Max()});
                Console.WriteLine($"PASS {name} {b.Axis} E{d} V={g.Vertices} E={g.Edges} bytes={g.Payload}");
            }
            catch(Exception ex) when(ex is Limit || ex is InvalidOperationException { Message:"Event cap" })
            { Console.WriteLine($"STOP {name} {d} {ex.Message}");rows.Add(new{name,d,stop=ex.Message});}
        }
        if(!stream)
        {
            var s=WindScene.Wall(length:48);
            var old=WebCase.Scene("door",s).Solve(16);
            var held=new WindWeb(old);
            var q=new Vector3(.5f,.5f,8.5f);
            s.Toggle();
            var next=WebCase.Scene("door",s).Solve(16);
            Check(new WindWeb(next).Sample(q).State==AirState.Solid && held.Sample(q).State>AirState.Solid,"history");
            s.World.StageRegion(s.World.Lattice.ResolveFinest(new(0,0,4),4),OccupancyAuthority.Unavailable);
            s.Publish();
            var gone=WebCase.Scene("unknown",s).Solve(16);
            Check(!gone.Dense.Resolved && new WindWeb(gone).Sample(q).State==AirState.Unresolved &&
                new BlockField(gone).Sample(q).State==AirState.Unresolved,"unknown");
            StructuralGraph();
        }
        Save(stream?"webstream":"webcheck",rows);
        Console.WriteLine($"PASS {checks} assertions");
    }

    static void StructuralGraph()
    {
        List<object> rows=[];
        foreach(int factor in new[]{2,4})
        foreach(string kind in new[]{"empty","single","staged","unknown"})
        {
            var scene=Scenario.Make(kind);
            var run=new Traversal();
            List<Step> events=[];
            var c=run.Run(scene.World.Acquire(),scene.Space,factor,events);
            Check(c.Open+c.Blocked+c.Unknown==scene.Space.Area && c.Generated==1+c.Splits*factor*factor,"structural");
            // One edge per owner from its birth to split, block or outlet.
            // Child starts have their own footprint identity, plus a parent incidence.
            var spans=run.Records.ToArray();
            var birth=new long[spans.Length];
            var end=Enumerable.Repeat(2L*scene.Space.N,spans.Length).ToArray();
            List<Link> edges=[];
            foreach(var e in events)
            {
                if(e.Kind is "split" or "block" or "unknown") end[e.Id]=e.K;
                if(e.Kind=="split") for(int i=0;i<e.Children;i++)
                {
                    birth[e.FirstChild+i]=e.K;
                    edges.Add(new(e.Id*2+1,(e.FirstChild+i)*2));
                }
            }
            for(int i=0;i<spans.Length;i++)
            {
                Check(end[i]>=birth[i],"structural interval");
                edges.Add(new(i*2,i*2+1));
            }
            foreach(var shape in scene.Shapes.ToArray()) scene.Edit(shape,false);
            var after=run.CollapseClear(scene.World.Publish());
            Check(after.Active==1 && after.Merges==c.Splits,"collapse");
            rows.Add(new{kind,factor,c,after,birth,end,spans,edges,vertices=spans.Length*2,afterVertices=2,afterEdges=1});
        }
        Save("nested",rows);
    }
}
