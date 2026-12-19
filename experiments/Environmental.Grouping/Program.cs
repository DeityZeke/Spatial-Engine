using System.Globalization;
using static System.Math;
namespace Rooms;

static partial class Lab
{
    static string root="";
    static StreamWriter Csv(string name,string header)
    {
        var w=File.CreateText(Path.Combine(root,name+".csv"));
        w.WriteLine(header);return w;
    }
    static void Assert(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        root=args[0];Directory.CreateDirectory(root);
        using var timer=new Timer(_=>Environment.FailFast("worker limit"),null,300000,Timeout.Infinite);
        switch(args[1])
        {
            case "graph":Graphs();break;
            case "audit":Audit();break;
            case "time":Timings(int.Parse(args[2]));break;
            default:throw new ArgumentException();
        }
    }

    static int[] Oracle(Topology g)
    {
        int[] parent=Enumerable.Range(0,g.Label.Length).ToArray();
        int Find(int i)
        {
            while(parent[i]!=i){parent[i]=parent[parent[i]];i=parent[i];}
            return i;
        }
        for(int k=0;k<g.Links.Length;k++)
        {
            if(!g.Open[k])continue;
            var e=g.Links[k];
            int a=Find(e.A),b=Find(e.B);
            parent[Max(a,b)]=Min(a,b);
        }
        for(int i=0;i<parent.Length;i++)parent[i]=Find(i);
        return parent;
    }
    sealed record StreamCase(string Kind,int N,Link[] Links,int[] Start,int[] Events)
    {
        public Topology Create(bool local)
        {
            var g=new Topology(N,Links,local);
            foreach(int k in Start)g.Open[k]=true;
            Oracle(g).CopyTo(g.Label,0);
            return g;
        }
    }
    static IEnumerable<StreamCase> Streams()
    {
        foreach(int n in new[]{16,256,4096})
        {
            Link[] chain=Scene.Chain(n);
            int[] initial=Enumerable.Range(0,n-1).ToArray();
            var ring=chain.Append(new Link(n-1,0)).ToArray();
            int[] events=Enumerable.Range(0,256).Select(i=>(i/2*73+1)%(n-1)).ToArray();
            yield return new("pairs",n,chain,[],events.Select(x=>x&~1).ToArray());
            yield return new("chain",n,chain,initial,events);
            yield return new("ring",n,ring,[..initial,n-1],events);
            var grid=chain.Concat(Enumerable.Range(0,n-4).Select(i=>new Link(i,i+4))).ToArray();
            var r=new Random(7411);
            yield return new("mesh",n,grid,Enumerable.Range(0,grid.Length).ToArray(),
                Enumerable.Range(0,256).Select(_=>r.Next(grid.Length)).ToArray());
        }
    }
    static void Graphs()
    {
        using var w=Csv("topology","kind,n,local,edits,visits,probes,writes,joins,splits,alternate,backing");
        foreach(var s in Streams())
        foreach(bool local in new[]{false,true})
        {
            var g=s.Create(local);
            foreach(int k in s.Events)
            {
                g.Set(k,!g.Open[k]);
                Assert(Oracle(g).AsSpan().SequenceEqual(g.Label),"partition");
            }
            w.WriteLine($"{s.Kind},{s.N},{local},{s.Events.Length},{g.Visited},{g.Probed},{g.Written},{g.Joins},{g.Splits},{g.Alternate},{g.Backing}");
        }
        // Same physical doors. A conducting wall keeps the thermal relationship.
        var links=Scene.Chain(4);
        Topology heat=new(4,links,true),air=new(4,links,true);
        foreach(int i in new[]{0,1,2})heat.Set(i,true);
        air.Set(0,true);air.Set(1,true);air.Set(1,false);
        Assert(heat.Label.SequenceEqual(new[]{0,0,0,0})&&air.Label.SequenceEqual(new[]{0,0,2,3}),"channel isolation");
    }
}
