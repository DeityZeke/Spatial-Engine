using SpatialLab.Flow;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal readonly record struct Site(int X,int Y,int K,int Side)
{
    // Local boundary coordinates, 7+7+12+2. Y may reach 64 on the tall profile.
    internal uint Pack()
    {
        if(X is <0 or >64 || Y is <0 or >64 || K is <0 or >2048 || Side is not (1 or 2 or 4 or 8))
            throw new ArgumentOutOfRangeException();
        return checked((uint)(X|(Y<<7)|(K<<14)|(BitOperations.Log2((uint)Side)<<26)));
    }
    internal static Site Unpack(uint p)=>new((int)(p&127),(int)(p>>7&127),(int)(p>>14&4095),1<<(int)(p>>26&3));
}

internal readonly record struct Link(int A,int B);
internal readonly record struct ShortLink(ushort A,ushort B);
internal readonly record struct Stretch(int I,int K,int End,int Side,Mark Role);
internal sealed class WebProfile
{
    public long Fold,Index,Encode,Lookup,Responses;
    public int RawSpans,Positions,Branching,MaxDegree,Branches;
    public int[] Lengths=[];
}

// Span edges own coverage. The remaining edges describe contributions or partition
// changes, never additional copies of the covered samples.
internal sealed class WindWeb : WebField
{
    private readonly Site[] sites=[];
    private readonly uint[] packed=[];
    private readonly Link[] edges=[];
    private readonly ShortLink[] shorts=[];
    internal readonly Mark[] Roles=[];
    internal readonly ushort[] Flags=[];
    internal readonly double[] Transfers=[];
    private readonly AirSample[] values=[];
    private readonly int[] starts=[],directory=[],refs=[];
    internal int Vertices=>Flags.Length;
    internal int Edges=>Roles.Length;
    internal int Spans=>starts.Length;
    internal int Samples=>values.Length;
    internal int TransferStart=>Edges-Transfers.Length;
    internal Site Point(int id)=>packed.Length==0?sites[id]:Site.Unpack(packed[id]);
    internal Link Edge(int id)=>shorts.Length==0?edges[id]:new(shorts[id].A,shorts[id].B);
    internal long VertexBytes=>16L*sites.Length+4L*packed.Length;
    internal long EdgeBytes=>8L*edges.Length+4L*shorts.Length;
    internal long MetaBytes=>2L*Vertices+Edges;
    internal long Topology=>VertexBytes+EdgeBytes+MetaBytes;
    internal long LookupBytes=>4L*(directory.Length+refs.Length);
    internal long ResponseBytes=>4L*Spans+16L*Samples;
    internal override long Payload=>Topology+LookupBytes+ResponseBytes+8L*Transfers.Length;

    internal WindWeb(WebBuild source,bool compact=true,bool raw=false,WebProfile? profile=null):base(source.Scene)
    {
        if(!source.Dense.Resolved) return;
        var b=Box;
        var log=source.Log??throw new ArgumentException("Capture required");
        if(checked(log.Total*448+source.Data.LongLength*64)>(1536L<<20)) throw new Limit("construction estimate");
        if(source.Probe.Stream) throw new ArgumentException("Ring has no retained field");
        long begin=Stopwatch.GetTimestamp();
        long Clock()=>profile==null?0:Stopwatch.GetTimestamp();
        void Guard()
        {
            if(Stopwatch.GetElapsedTime(begin).TotalSeconds>60) throw new Limit("construction time");
        }
        long t=Clock();
        var spans=Fold(log,b,raw,profile);
        Guard();
        if(profile!=null){ profile.Fold=Clock()-t;t=Clock(); }
        Dictionary<Site,int> ids=[];
        List<ushort> flags=[];
        List<Link> links=[];
        List<Mark> roles=[];
        List<double> transfers=[];
        int Id(Site s,Mark role)
        {
            if(!ids.TryGetValue(s,out int id))
            {
                if(ids.Count>=2_000_000) throw new Limit("vertex budget");
                id=ids.Count;
                ids.Add(s,id);
                flags.Add(0);
            }
            flags[id]|=checked((ushort)(1<<(int)role));
            return id;
        }
        void Add(Site a,Site z,Mark role)
        {
            if(links.Count>=3_000_000) throw new Limit("edge budget");
            links.Add(new(Id(a,role),Id(z,role)));
            roles.Add(role);
        }
        Site AtLane(int i,int k,int side=1)=>new(i%b.Width,i/b.Width,k,side);
        foreach(var s in spans) Add(AtLane(s.I,s.K,s.Side),AtLane(s.I,s.End,s.Side),s.Role);
        foreach(var e in log.Records)
        {
            if(e.Role is Mark.Split or Mark.Merge)
            {
                int a=e.Side/2;
                Site parent=AtLane(e.I,e.K,e.Side);
                for(int j=0;j<4;j++)
                {
                    Site child=AtLane(e.I+(j&1)*a+(j>>1)*a*b.Width,e.K,a);
                    if(e.Role==Mark.Split) Add(parent,child,e.Role); else Add(child,parent,e.Role);
                }
            }
            if(e.Role is Mark.Cue or Mark.Restore or Mark.Inlet or Mark.Outlet)
                Id(AtLane(e.I,e.K,e.Side),e.Role);
        }
        foreach(var e in log.Records)
            if(e.Role is Mark.Exchange or Mark.Send)
            {
                Add(AtLane(e.I,e.K),AtLane(e.Other,e.K),e.Role);
                transfers.Add(e.After);
            }
        Guard();
        if(profile!=null){ profile.Index=Clock()-t;t=Clock(); }
        Flags=flags.ToArray(); Roles=roles.ToArray(); Transfers=transfers.ToArray();
        if(compact)
        {
            packed=new uint[ids.Count];
            foreach(var (p,id) in ids) packed[id]=p.Pack();
        }
        else
        {
            sites=new Site[ids.Count];
            foreach(var (p,id) in ids) sites[id]=p;
        }
        if(compact && Vertices<=65536)
        {
            shorts=new ShortLink[links.Count];
            for(int i=0;i<links.Count;i++) shorts[i]=new(checked((ushort)links[i].A),checked((ushort)links[i].B));
        }
        else edges=links.ToArray();
        if(profile!=null){ profile.Encode=Clock()-t;t=Clock(); }
        starts=new int[spans.Count];
        List<AirSample> payload=[];
        // Uniform spans need one record. A cue can change a single subcell
        // inside an otherwise coarse passage, so compare every bit first.
        for(int j=0;j<spans.Count;j++)
        {
            var s=spans[j];
            var first=source.Data[s.K*b.Area+s.I];
            bool same=true;
            for(int k=s.K;k<s.End && same;k++) for(int y=0;y<s.Side;y++) for(int x=0;x<s.Side;x++)
                if(!Equal(source.Data[k*b.Area+s.I+y*b.Width+x],first)){same=false;break;}
            starts[j]=same?payload.Count:~payload.Count;
            if(same) payload.Add(first);
            else for(int k=s.K;k<s.End;k++) for(int y=0;y<s.Side;y++)
                payload.AddRange(source.Data.AsSpan(k*b.Area+s.I+y*b.Width,s.Side));
        }
        values=payload.ToArray();
        if(profile!=null){profile.Responses=Clock()-t;t=Clock();}
        // A prefix range per transverse address. Sorted by start plane from
        // the captured stream. Parent records never enter this directory.
        directory=new int[b.Area+1];
        foreach(var s in spans)
            for(int y=0;y<s.Side;y++) for(int x=0;x<s.Side;x++)
                checked { directory[1+s.I+y*b.Width+x]++; }
        for(int j=1;j<directory.Length;j++) directory[j]=checked(directory[j]+directory[j-1]);
        refs=new int[directory[^1]];
        var pos=(int[])directory.Clone();
        for(int j=0;j<spans.Count;j++)
        {
            var s=spans[j];
            for(int y=0;y<s.Side;y++) for(int x=0;x<s.Side;x++)
                refs[pos[s.I+y*b.Width+x]++]=j;
        }
        if(Payload>256L<<20) throw new Limit("retained graph");
        Guard();
        if(profile!=null)
        {
            profile.Lookup=Clock()-t;
            profile.Positions=ids.Keys.Select(p=>p with{Side=1}).Distinct().Count();
            profile.Lengths=new int[b.Length+1];
            foreach(var s in spans) profile.Lengths[s.End-s.K]++;
            int[] degree=new int[Vertices];
            foreach(var link in links) degree[link.A]++;
            profile.MaxDegree=degree.Max();
            foreach(int d in degree) if(d>1){ profile.Branches++;profile.Branching+=d; }
        }
    }

    private static List<Stretch> Fold(WindCapture log,WindBox b,bool raw,WebProfile? profile)
    {
        var spans=new List<Stretch>();
        var last=new int[b.Area*4];
        Array.Fill(last,-1);
        int Key(int i,int side)=>BitOperations.Log2((uint)side)*b.Area+i;
        // A split followed by a merge at one boundary still interrupts
        // ownership. Never join through such an event.
        foreach(var e in log.Records)
        {
            if(e.Role is Mark.Split or Mark.Merge)
            {
                last[Key(e.I,e.Side)]=-1;
                int a=e.Side/2;
                for(int j=0;j<4;j++) last[Key(e.I+(j&1)*a+(j>>1)*a*b.Width,a)]=-1;
                continue;
            }
            if(e.Role>Mark.Stop) continue;
            if(profile!=null) checked { profile.RawSpans++; }
            int site=Key(e.I,e.Side), prior=last[site];
            if(!raw && prior>=0 && (e.Role is Mark.Pass or Mark.Solid) &&
               spans[prior].Role==e.Role && spans[prior].End==e.K)
            {
                spans[prior]=spans[prior] with{End=e.K+1};
                continue;
            }
            last[site]=spans.Count;
            spans.Add(new(e.I,e.K,e.K+1,e.Side,e.Role));
        }
        return spans;
    }

    internal int Find(int x,int y,int k)
    {
        int lane=y*Box.Width+x;
        int lo=directory[lane],hi=directory[lane+1];
        while(lo+1<hi)
        {
            int mid=(lo+hi)>>1;
            if(Point(Edge(refs[mid]).A).K<=k) lo=mid;
            else hi=mid;
        }
        return refs[lo];
    }
    internal bool Contains(int id,int x,int y,int k)
    {
        if(id<0 || id>=Spans) return false;
        var link=Edge(id);
        var a=Point(link.A);
        return x>=a.X && x<a.X+a.Side && y>=a.Y && y<a.Y+a.Side && k>=a.K && k<Point(link.B).K;
    }
    internal AirSample Direct(int id,int x,int y,int k)
    {
        if(!Contains(id,x,y,k)) throw new ArgumentException("Invalid local handle");
        return Value(id,x,y,k);
    }
    private AirSample Value(int id,int x,int y,int k)
    {
        int index=starts[id];
        if(index>=0) return values[index];
        var a=Point(Edge(id).A);
        return values[~index+((k-a.K)*a.Side+y-a.Y)*a.Side+x-a.X];
    }
    internal AirSample Coherent(Vector3 p,ref int id)
    {
        if(Spans==0 || !Locate(p,out int x,out int y,out int k)) return default;
        if(!Contains(id,x,y,k)) id=Find(x,y,k);
        return Value(id,x,y,k);
    }
    internal override AirSample At(int x,int y,int k)=>Spans==0?default:Value(Find(x,y,k),x,y,k);
}
