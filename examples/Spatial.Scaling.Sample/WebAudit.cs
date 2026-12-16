using System.Diagnostics;
using System.Numerics;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;

internal static partial class Program
{
    static void WebAudit()
    {
        List<object> rows=[];
        foreach(var name in new[]{"wall","sealed","ordinary","posts","sparse","dense","empty64"})
        foreach(int d in new[]{16,3})
        {
            var s=WebFixtures.Make(name);
            var b=s.Box;
            var build=s.Solve(d);
            var raw=new WindWeb(build,raw:true);
            var g=new WindWeb(build);
            var cell=s.Geometry.Lattice.PrepareQuantization(s.Geometry.Lattice.MaxDepth);
            long probes=0,passArea=0,continuing=0;
            int detached=0,branchEndpoints=0;
            bool[] attached=new bool[g.Vertices];
            for(int i=0;i<g.Edges;i++)
            {
                var e=g.Edge(i);
                attached[e.A]=attached[e.B]=true;
                if(i>=g.Spans) continue;
                var a=g.Point(e.A);
                var end=g.Point(e.B);
                var q=b.World(new(b.X+a.X+.5f,b.Y+a.Y+.5f,b.Inlet+a.K+.5f));
                var addr=cell.GetCellIndices(new(q.X,q.Y,q.Z));
                Check(addr==b.Cell(b.X+a.X,b.Y+a.Y,a.K),"public signed lattice");
                if(g.Roles[i]==Mark.Pass)
                {
                    passArea+=(long)(end.K-a.K)*a.Side*a.Side;
                    if(end.K-a.K>1) continuing+=(long)(end.K-a.K)*a.Side*a.Side;
                }
                // Touch both sides of every span's six faces near the low corner.
                Vector3 center=new(b.X+a.X+.5f,b.Y+a.Y+.5f,b.Inlet+a.K+.5f);
                for(int dim=0;dim<3;dim++)
                for(int side=0;side<=1;side++)
                {
                    float v=center[dim]-.5f+side*(dim==2?end.K-a.K:a.Side);
                    for(int j=-1;j<=1;j++)
                    {
                        var p=center;
                        p[dim]=j==0?v:j<0?MathF.BitDecrement(v):MathF.BitIncrement(v);
                        p=b.World(p);
                        if(!WebField.Equal(g.Sample(p),build.Dense.Sample(p)) ||
                            !WebField.Equal(raw.Sample(p),build.Dense.Sample(p))) throw new InvalidDataException("span boundary");
                        probes++;
                    }
                }
            }
            foreach(bool a in attached) if(!a) detached++;
            for(int j=0;j<g.Vertices;j++)
                if((g.Flags[j]&((1<<(int)Mark.Split)|(1<<(int)Mark.Merge)))!=0) branchEndpoints++;
            object[] readers=[build.Dense,new BlockField(build),new WindWeb(build,false),g];
            List<object> publishes=[];
            for(int id=0;id<4;id++)
            {
                var reader=readers[id];
                long allocated=GC.GetAllocatedBytesForCurrentThread();
                long t=Stopwatch.GetTimestamp();
                for(int j=0;j<100000;j++)
                {
                    Volatile.Write(ref publishedWeb,reader);
                    if(Volatile.Read(ref publishedWeb)!=reader) throw new InvalidOperationException("handoff");
                }
                double ns=Stopwatch.GetElapsedTime(t).TotalNanoseconds/100000;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-allocated;
                publishes.Add(new{id,ns,bytes});
                publishedWeb=null;
            }
            if(name=="sealed")
            {
                var from=new Vector3(.5f,.5f,7.9f);
                var to=new Vector3(.5f,.5f,8.1f);
                Check(WindTracks.Sweep(build.Dense,from,to)==AirState.Solid && g.Sample(to).State==AirState.Solid,
                    "closed crossing");
            }
            rows.Add(new{name,d,probes,passArea,continuing,detached,branchEndpoints,publishes,
                c0=new{raw.Vertices,raw.Edges,raw.Spans,raw.Topology,raw.Payload,raw.Samples,raw.LookupBytes},
                c1=new{g.Topology,g.Spans,g.LookupBytes,unfoldedBytes=build.Dense.PayloadBytes},
                c2=new{g.Payload,g.Samples,g.ResponseBytes}});
            Console.WriteLine($"PASS {name} {d} {probes} faces + lattice");
        }
        Save("webaudit",rows);
    }
}
