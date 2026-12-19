using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using static System.Math;
namespace Rooms;

enum Family { Ambient, Wind, Feature, Tuned, Knots }
enum Route { Native, Find, Prepared, Map, Dictionary, Centre, Lazy, Pages, Dense, Baked }
enum Pattern { Stationary, Small, Cluster, Sequential, Shuffled, Random, Moving, Boundary, Hotspots }

sealed class Source
{
    public readonly Family Kind;
    public readonly View? State;
    public readonly LocalFlowField? Wind;
    public readonly int Revision;
    public Source(Family kind,View? state=null,LocalFlowField? wind=null,int revision=0)
        =>(Kind,State,Wind,Revision)=(kind,state,wind,revision);

    public static readonly DomainLattice Lattice=new(6,4,4,4);
    public static LocalFlowField Flow(int change=0)
    {
        var root=Lattice.Resolve(new(0,0,0),0);
        var terms=Enumerable.Range(0,16).Select(i=>new Vector3(.01f*i,.003f*i,-.002f*i)).ToArray();
        var b=FlowSource.Factorized(Lattice,root,new(1+change*.125f,0,.2f),x:new(4,terms),y:new(4,terms));
        return new LocalFlowField(new(b,4,6,6),LocalFlowLayout.Compressed).Apply([
            new(Lattice.Resolve(new(.5,.5,.5),4),FlowEditKind.SetDelta,new(0,.25f,.125f)),
            new(Lattice.Resolve(new(3,1,1),5),FlowEditKind.SetAbsolute,Vector3.Zero),
            new(Lattice.Resolve(new(14,14,14),4),FlowEditKind.SetDelta,new(.4f,0,0))]);
    }

    public Reading Read(Vector3 p)=>Kind switch {
        Family.Ambient=>new(default,20,0),
        Family.Wind=>new(Wind!.Sample(new(p.X,p.Y,p.Z)),0,0),
        _=>State!.Read(p)
    };
    public static Trial Advance(Kind kind,int steps)
    {
        var s=new Scene("original");
        var m=new Trial(kind,s);
        for(int i=0;i<steps;i++)m.Advance(s.At(i));
        return m;
    }
    public static Source Publish(Family k,Trial? model,LocalFlowField? flow,int rev=0)
        =>new(k,model==null?null:new View(model,k==Family.Knots),flow,rev);
}

// One independent address per bounded support. Versioned overlap is tested separately.
sealed class Lookup
{
    public static readonly Vector3 Origin=new(-7.8125f,8.3125f,-7.90625f);
    readonly DomainLattice lattice=new(4,7,7,7);
    readonly Dictionary<CellAddress,Source> sites=new();
    CellAddress Address(Vector3 w)=>lattice.Resolve(new(w.X,w.Y,w.Z),4);
    public Lookup(Source s)=>sites[Address(Origin)]=s;
    public Source Find(Vector3 world)
    {
        var s=sites[Address(world)];
        var p=world-Origin;
        Vector3 high=s.Kind==Family.Wind?new(4):new(6,2.5f,2);
        if(!(p.X>=0&&p.Y>=0&&p.Z>=0&&p.X<high.X&&p.Y<high.Y&&p.Z<high.Z))
            throw new ArgumentOutOfRangeException(nameof(world));
        return s;
    }
}

// Scoped to exactly one immutable source and one resolution. No page halos for
// nearest-centre requests. Each page owns its disjoint input samples.
sealed class Tiles
{
    readonly Source owner;
    readonly int scale,nx,ny,nz,edge;
    readonly Dictionary<int,Reading[]>? pages;
    readonly Reading[]? flat;
    public int Built {get;private set;}
    public int PageCount=>pages?.Count??1;
    public long Bytes=>20L*Built;
    public Tiles(Source s,int resolution=4,int width=4,bool dense=false,bool wide=false)
    {
        owner=s; scale=resolution;
        nx=(wide?16:s.Kind==Family.Wind?4:6)*scale;
        ny=wide||s.Kind==Family.Wind?nx:5*scale/2;
        nz=wide||s.Kind==Family.Wind?nx:2*scale;
        edge=width;
        if(dense)flat=Fill(0,0,0,nx,ny,nz);
        else pages=new();
    }
    Reading[] Fill(int x,int y,int z,int dx,int dy,int dz)
    {
        var a=new Reading[dx*dy*dz];
        int i=0;
        for(int k=z;k<z+dz;k++)
        for(int j=y;j<y+dy;j++)
        for(int h=x;h<x+dx;h++)a[i++]=owner.Read(new((h+.5f)/scale,(j+.5f)/scale,(k+.5f)/scale));
        Built+=i;
        return a;
    }
    public Reading Read(Vector3 p)
    {
        int x=(int)(p.X*scale),y=(int)(p.Y*scale),z=(int)(p.Z*scale);
        if(flat!=null)return flat[x+nx*(y+ny*z)];
        int u=x/edge*edge,v=y/edge*edge,w=z/edge*edge;
        int key=u+nx*(v+ny*w),dx=Min(edge,nx-u),dy=Min(edge,ny-v);
        if(!pages!.TryGetValue(key,out var a))pages[key]=a=Fill(u,v,w,dx,dy,Min(edge,nz-w));
        return a[x-u+dx*(y-v+dy*(z-w))];
    }
}

sealed class Reader
{
    readonly Source owner;
    readonly Route route;
    readonly int scale;
    readonly Lookup? lookup;
    readonly Tiles? data;
    readonly View? baked;
    readonly Dictionary<Vector3,Reading>? map;
    readonly (Vector3 key,Reading result,bool valid)[]? slots;
    public long Hits,Misses;
    public long Bytes=>data?.Bytes??baked?.Bytes??(slots!=null?slots.Length*36L:32L*(map?.Count??0));
    public int Built=>data?.Built??baked?.Records??0;
    public int Pages=>data?.PageCount??0;
    public Reader(Source s,Route r,int resolution=4,int edge=4,bool wide=false)
    {
        route=r;scale=resolution;
        if(r is Route.Prepared or Route.Find)
        {
            lookup=new(s);
            if(r==Route.Prepared)s=lookup.Find(Lookup.Origin);
        }
        owner=s;
        if(r==Route.Baked)baked=new View(s.State!,1);
        if(r is Route.Pages or Route.Dense)data=new(s,resolution,edge,r==Route.Dense,wide);
        if(r==Route.Map)slots=new (Vector3,Reading,bool)[256];
        if(r is Route.Lazy or Route.Dictionary)map=new(256);
    }
    public static Vector3 Snap(Vector3 p,int k)=>new(((int)(p.X*k)+.5f)/k,((int)(p.Y*k)+.5f)/k,((int)(p.Z*k)+.5f)/k);
    static int Slot(Vector3 p)
    {
        uint h=unchecked(BitConverter.SingleToUInt32Bits(p.X)*2654435761u+BitConverter.SingleToUInt32Bits(p.Y)*2246822519u+BitConverter.SingleToUInt32Bits(p.Z)*3266489917u);
        return (int)(h>>24);
    }
    public Reading Read(Vector3 world)
    {
        var p=world-Lookup.Origin;
        switch(route)
        {
            case Route.Find:return lookup!.Find(world).Read(p);
            case Route.Baked:return baked!.Read(p);
            case Route.Pages:case Route.Dense:return data!.Read(p);
            case Route.Centre:return owner.Read(Snap(p,scale));
            case Route.Map:
                ref var entry=ref slots![Slot(p)];
                if(entry.valid&&entry.key==p){Hits++;return entry.result;}
                Misses++;entry=(p,owner.Read(p),true);
                return entry.result;
            case Route.Lazy:case Route.Dictionary:
                if(route==Route.Lazy)p=Snap(p,scale);
                if(map!.TryGetValue(p,out var r)){Hits++;return r;}
                if(map.Count>=256)map.Clear();
                Misses++;
                return map[p]=owner.Read(p);
            default:return owner.Read(p);
        }
    }
}

static partial class Bench
{
    static Vector3[] Points(Pattern pattern,int count,bool wind,bool wide=false,int frame=0)
    {
        var a=new Vector3[count];
        var random=new Random(4159+frame);
        var size=wide?new Vector3(16):wind?new Vector3(4):new Vector3(6,2.5f,2);
        Vector3 Next()=>new(random.NextSingle(),random.NextSingle(),random.NextSingle());
        for(int i=0;i<count;i++)
        {
            int j=i%2048;
            Vector3 q=pattern switch {
                Pattern.Stationary=>new(.3f),
                Pattern.Small=>new((i%8+.5f)/8,.25f,.5f),
                Pattern.Cluster=>new Vector3(.07f)+.11f*Next(),
                Pattern.Sequential or Pattern.Shuffled=>new((j%16+.5f)/16,(j/16%16+.5f)/16,(j/256+.5f)/8),
                Pattern.Moving=>new((j*239%2048+.5f)/2048,(j*139%2048+.5f)/2048,(j*29%2048+.5f)/2048),
                Pattern.Boundary=>new(.5f+(i%2==0?-.001f:.001f),.2f+random.NextSingle()*.5f,.4f),
                Pattern.Hotspots=>new Vector3(i%2==0?.04f:.86f)+.06f*Next(),
                _=>Next()
            };
            if(pattern==Pattern.Moving)q.X=(q.X+.007f*frame)%1;
            a[i]=Lookup.Origin+Vector3.Clamp(q*size,new(.0001f),size-new Vector3(.0001f));
        }
        if(pattern==Pattern.Shuffled)random.Shuffle(a);
        return a;
    }
}
