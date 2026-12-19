namespace Rooms;

readonly record struct Link(int A,int B,int Start=2,int Width=4);

// Static list of potential edges. Each channel owns its own enabled bits and labels.
// A component label is the lowest resident id and never substitutes for identity.
sealed class Topology
{
    public readonly int[] Label;
    public readonly bool[] Open;
    public readonly Link[] Links;
    readonly int[][] incident;
    readonly int[] queue,seen;
    readonly bool local;
    int epoch;
    public long Visited,Probed,Written;
    public int Joins,Splits,Alternate;
    public long Backing=>12L*Label.Length+Links.Length*9L; // labels, queue, stamps, edge indices and bits

    public Topology(int n,Link[] links,bool incremental)
    {
        Links=links;local=incremental;
        Label=Enumerable.Range(0,n).ToArray();
        Open=new bool[links.Length];queue=new int[n];seen=new int[n];
        var lists=Enumerable.Range(0,n).Select(_=>new List<int>()).ToArray();
        for(int i=0;i<links.Length;i++)
        {
            var e=links[i];
            if(e.A==e.B)throw new ArgumentException("self connection");
            lists[e.A].Add(i);lists[e.B].Add(i);
        }
        incident=lists.Select(x=>x.ToArray()).ToArray();
    }
    // With a target, stop on the first alternate path. Otherwise collect the
    // whole reachable side and relabel it. A join can restrict visits to one old side.
    bool Visit(int seed,int target=-1,int old=-1,int replacement=-1)
    {
        int tail=1,min=seed;
        queue[0]=seed;seen[seed]=epoch;
        for(int head=0;head<tail;head++)
        {
            int v=queue[head];Visited++;
            foreach(int index in incident[v])
            {
                Probed++;
                if(!Open[index])continue;
                var e=Links[index];
                int u=e.A==v?e.B:e.A;
                if(u==target)return true;
                if(seen[u]==epoch||old>=0&&Label[u]!=old)continue;
                queue[tail++]=u;seen[u]=epoch;
                min=Math.Min(min,u);
            }
        }
        for(int i=0;i<tail;i++)Label[queue[i]]=replacement>=0?replacement:min;
        Written+=tail;
        return false;
    }
    public void Set(int edge,bool open)
    {
        if(Open[edge]==open)return;
        Open[edge]=open;
        var (a,b,_,_)=Links[edge];
        int x=Label[a],y=Label[b];
        if(checked(++epoch)==int.MaxValue){Array.Clear(seen);epoch=1;}
        if(!local)
        {
            for(int i=0;i<Label.Length;i++)if(seen[i]!=epoch)Visit(i);
        }
        else if(open)
        {
            if(x!=y)Visit(Math.Max(x,y),old:Math.Max(x,y),replacement:Math.Min(x,y));
        }
        else if(!Visit(a,b)&&seen[x]==epoch)
        {
            // The first side kept the old minimum. The second needs a new one.
            Visit(b);
        }
        if(open&&x!=y)Joins++;
        if(!open)
        {
            if(Label[a]==Label[b])Alternate++;
            else Splits++;
        }
    }
}

readonly record struct Edit(int Edge,int Width);
sealed record Scene(string Name,int Count,Link[] Links,Edit[][] Changes,Forcing[] Input,Replay? Historical=null)
{
    public int Steps=>Input.Length;
    public static Link[] Chain(int n)=>Enumerable.Range(0,n-1).Select(i=>new Link(i,i+1)).ToArray();
    static Scene Make(string name,int n,Link[] links,int steps,Func<int,int,int> width,Func<int,Forcing> force,Replay? replay=null)
    {
        var edits=new Edit[steps][];
        for(int t=0;t<steps;t++)
        {
            List<Edit> list=[];
            for(int j=0;j<links.Length;j++)
            {
                int w=width(t,j);
                if(w!=(t==0?0:width(t-1,j)))list.Add(new(j,w));
            }
            edits[t]=list.ToArray();
        }
        return new(name,n,links,edits,Enumerable.Range(0,steps).Select(force).ToArray(),replay);
    }
    public static IEnumerable<Scene> All()
    {
        foreach(var r in Replay.All)
            yield return Make(r.Name,r.Count,Chain(r.Count),r.Steps,(t,j)=>r.At(t).Width(j),r.At,r);

        static Forcing Fire(int t)=>new(0,t<90?1200:0,t<40?1:0,t==45?.30:0);
        yield return Make("building",4,Chain(4),240,(t,j)=>j switch
        {
            0 when t>=30=>2,
            1 when t is >=30 and <80 or >=150=>1,
            2 when t>=200=>2,
            _=>0
        },Fire);
        yield return Make("toggle",4,Chain(4),180,(t,j)=>j==1?t/3%3:2,Fire);
        yield return Make("independent",4,Chain(4),240,(t,j)=>j==1?0:2,
            t=>t<30?new(0,300,.2,Source:3):Fire(t));
        Link[] diamond=[new(0,1,1,2),new(0,2,5,2),new(1,3,1,2),new(2,3,5,2)];
        yield return Make("diamond",4,diamond,120,(t,j)=>t<10||j==0&&t is >=40 and <90||
            j==1&&t is >=60 and <80?0:1,Fire);
        yield return Make("narrow16",16,Chain(16),72,(t,j)=>1,Fire);
        yield return Make("wide16",16,Chain(16),72,(t,j)=>2,Fire);
        foreach(int n in new[]{8,32})
            yield return Make($"islands{n}",n,Chain(n),90,(t,j)=>j<7?2:0,Fire);
        yield return Make("wake",32,Chain(32),100,(t,j)=>j==0||j==1&&t>=55?2:0,
            t=>t<80?Fire(t):new(0,600,1,Source:31));
    }
}
