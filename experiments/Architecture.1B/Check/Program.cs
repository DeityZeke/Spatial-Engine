using System.Numerics;
using Boundary;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Wind;
using Spatial.Observations;
using N=Spatial.Next;

static void Need(bool ok, string message)
{
    if(!ok) throw new InvalidDataException(message);
}
static void Reject<T>(Action test) where T:Exception
{
    try { test(); } catch(T) { return; }
    throw new InvalidDataException("Expected "+typeof(T).Name);
}
var rng=new Random(17117);
long[] units=[1,3,7,20,1000,1024,2048,4096,256000,1L<<40,long.MaxValue];
long[] edges=[long.MinValue,long.MaxValue,0,-1,1,1L<<51,-(1L<<51),long.MaxValue/256,long.MaxValue/256+1];
long Number(int i) => i%3==0 ? edges[rng.Next(edges.Length)] : i%3==1 ? rng.Next(-50000,50001) : rng.NextInt64(long.MinValue,long.MaxValue);
int exact=0,overflow=0,fraction=0;
for(int i=0;i<20000;i++)
{
    long from=units[rng.Next(units.Length)],to=units[rng.Next(units.Length)],p=Number(i),offset=i%4==0?0:Number(i/4);
    var converter=new Scale(from,to,offset);
    BigInteger num=(BigInteger)p*to+(BigInteger)offset*from;
    BigInteger q=BigInteger.DivRem(num,from,out var r);
    var down=q-(r<0?1:0);
    var up=q+(r>0?1:0);
    var nearest=num-down*from<up*from-num ? down : num-down*from>up*from-num ? up : down.IsEven?down:up;
    foreach(Policy policy in Enum.GetValues<Policy>())
    {
        var want=policy switch { Policy.Down=>down,Policy.Up=>up,Policy.NearestEven=>nearest,_=>q };
        bool fits=want>=long.MinValue && want<=long.MaxValue;
        bool ok=converter.Try(p,policy,out var got);
        Need(ok==(fits&&(policy!=Policy.Exact||r==0)) && (!ok || want==got),"scale "+i);
        if(policy==Policy.Exact)
        {
            if(!fits)overflow++; else if(r!=0)fraction++; else exact++;
        }
    }
    int a=rng.Next(-200,200),b=a+rng.Next(0,21),c=rng.Next(-200,200),d=c+rng.Next(0,21);
    var left=new Interval(a,b);
    Need(left.Overlaps(new(c,d))==Enumerable.Range(a,b-a).Any(x=>x>=c && x<d),"overlap");
    var s=new Scale(2048,1000,-125);
    bool enclosed=s.Region(left,true,out var box);
    Need(enclosed==(a<b) && (!enclosed || (box.Min==Math.Floor(a*1000m/2048)-125 && box.End==Math.Ceiling(b*1000m/2048)-125)),"enclosure");
    Need(s.Region(left,false,out _)==(a<b && a%256==0 && b%256==0),"edge divisibility");
}
Console.WriteLine($"PASS 20000 x 4 policies, exact {exact}, fractional {fraction}, truncated quotient beyond range {overflow}, 20000 intersections and enclosures");
Reject<ArgumentOutOfRangeException>(()=>new Scale(0,1));
Reject<OverflowException>(()=>Ops.Millimetres(long.MinValue));
Reject<OverflowException>(()=>Ops.CheckedEnd(long.MaxValue,1));
Reject<OverflowException>(()=>_ =new Interval(long.MinValue,long.MaxValue).Width);
Need(!default(Scale).Try(1,Policy.Exact,out _) && !new Interval(5,4).Overlaps(new(0,8)),"invalid");
Need(new Scale(2048,1000).Region(new(-256,0),false,out var converted)&&converted==new Interval(-125,0),"exact region");
for(long mm=-10000;mm<=10000;mm+=125)
{
    long v=mm;
    for(int i=0;i<100;i++)v=new Scale(256000,1000).Exact(Ops.Millimetres(v));
    Need(mm==v,"drift");
}
Console.WriteLine("width(m)   ticks per metre     integral edge/centre");
foreach(var (n,d) in new (int,int)[]{(16,1),(8,1),(4,1),(1,1),(1,2),(1,4),(1,8),(1,16),(1,20),(1,32),(1,1000),(1,1024),(1,2048),(1,4096),(1,3)})
{
    var cells=new List<string>();
    foreach(long u in new long[]{1000,1024,2048,256000})
    {
        var scale=new Scale(2*d,u);
        bool edge=scale.Try(2*n,Policy.Exact,out _), centre=scale.Try(n,Policy.Exact,out _);
        Need(edge==(n*u%d==0)&&centre==(n*u%(2*d)==0),"ticks");
        cells.Add($"{u}={edge}/{centre}");
    }
    Console.WriteLine($"{n}/{d} "+string.Join(" ",cells));
}
long pos=0;
for(int i=0;i<100;i++) {new Scale(2000,1000).Try(pos*2+125,Policy.NearestEven,out var step); pos=step;}
Need(pos==6200,"rounded walk");
Console.WriteLine($"100 rounded 62.5 mm advances end at {pos} instead of 6250 mm. Exact roundtrips 161 x 100.");
foreach(int exponent in new[]{0,12,13,14,16,20,32,39,41,42,43,48,51})
{
    double x=Math.ScaleB(1,exponent);
    foreach(int sign in new[]{1,-1})
    {
        double local=1d/2048;
        double value=sign*x;
        double recovered=value+local-value, single=(float)(value+local)-(float)value;
        Need((float)local==local,"local");
        Console.WriteLine($"2^{exponent} sign {sign} 1/2048 m global double error {recovered-local:G6}, single error {single-local:G6}, localized 0");
    }
}

for(int i=0;i<4096+130;i++)
{
    ulong RandomBits() => (ulong)rng.NextInt64() | ((ulong)rng.Next(2)<<63);
    ulong b=i<64?1UL<<i:i<129?0:i==129?ulong.MaxValue:RandomBits();
    ulong g=i is >=64 and <128?1UL<<(i-64):i<130?0:RandomBits()&~b;
    ulong mb=0,mg=0;
    int m=0;
    for(int block=0;block<8;block++)for(int child=0;child<8;child++,m++)
    {
        int coord(int bit)=>2*((block>>bit)&1)+((child>>bit)&1);
        int j=coord(0)+4*coord(1)+16*coord(2);
        mb|=((b>>j)&1)<<m;mg|=((g>>j)&1)<<m;
    }
    var w=Word.Known(b,~g);
    Need(w.Empty==~(b|g)&&w.Morton()==new Word(mb,mg)&&new Word(mb,mg).Linear()==w&&
        Order.Reference(mb)==b&&Order.Lookup(mb)==b&&Order.Lookup(mg)==g,"permutation "+i);
}
Reject<ArgumentException>(()=>new Word(1,1));
Reject<ArgumentException>(()=>Word.Known(1,0));
Need(Word.Known(0,0).Morton().Gaps==ulong.MaxValue,"missing");
foreach(long x in new long[]{-N.GridPoint.Limit,-(1L<<40),-17,-16,-1,0,15,1L<<40,N.GridPoint.Limit-4})
{
    var owner=new N.OccupancyWorld();
    var start=new N.GridPoint(x,-17,15);
    var end=new N.GridPoint(x+3,-14,18);
    owner.Set(start,N.PointOccupancy.Occupied);
    owner.Set(end,N.PointOccupancy.Nonresident);
    var held=owner.Publish();
    owner.Replace(start,4,N.PointOccupancy.Empty);
    var cleared=owner.Publish();
    Need(held.Mask(start)==(1UL,1UL<<63)&&cleared.Mask(start)==default && held!=cleared,"remote mask");
}
Console.WriteLine("PASS 64 + 64 one-hot, 4096 random and empty/full, polarity, invalid pairs, signed Next history and offsets");

// Observations uses whole mm. Exact coverage is a stronger statement than seeing one value.
var opening=new Spatial.Objects.Box(-125,0,0,0,125,125);
var representative=new Point(-62,62,62);
Need(representative.In(opening)&&!new Point(0,0,0).In(opening)&&
    !new Scale(2000,1000).Try(-125,Policy.Exact,out _)&&new Scale(2000,256000).Exact(-125)==-16000,"offset");
var chimney=new Interval(-280,280);
Need(chimney.Width==560 && chimney.Contains(279) && !chimney.Contains(280),"chimney");
Reading<int> Read(int x) => !chimney.Contains(x)?Reading<int>.Absent(Status.Outside):new(x==-63?0:5);
Need(Read(-63).Value==0 && Read(-62).Value==5 && Read(280).Status==Status.Outside,"calm or missing");
Console.WriteLine("PASS 125 mm support, -62.5 mm centre, representative -62 mm misses calm -63 mm, chimney 560 mm");

var slab=new DomainLattice(4,4,0,4);
Need(slab.GetCellSize(0)==new DomainPoint(16,1,16) && slab.GetCellSize(1)==new DomainPoint(8,.5,8),"slab");
var lattice=new DomainLattice(4,4,4,4);
var wind=new WindField(lattice,WindSource.Procedural(new(Vector3.One,new(1,0,1),.05,.01,42)),4);
foreach(long origin in new long[]{0,-16,1L<<32,-(1L<<32)})
{
    DomainPoint p=new(origin+.25,0,0);
    var address=lattice.Resolve(p,4);
    Need(lattice.GetCenter(address)==new DomainPoint(origin+.5,.5,.5)&&
        wind.Evaluate(p,2)==wind.SampleAtCenter(address,2) &&
        lattice.GetFinestBounds(lattice.Resolve(new(Math.BitDecrement((double)origin),0,0),4)).Min.X==origin-1,"wind");
    var root=lattice.Resolve(p,0);
    var data=new Vector3[16];data[1]=Vector3.UnitY;
    var layers=FlowSource.Full(lattice,root,new(0,4,0),data);
    var columns=FlowSource.Full(lattice,root,new(4,0,4),new Vector3[256]);
    Need(layers.Sample(new(origin+.25,1,.125))==Vector3.UnitY && layers.Sample(p)==Vector3.Zero &&
        layers.Sample(new(origin+15,1.99,15))==Vector3.UnitY && columns.Locate(new(origin+15,3,5)).X==15,"axes");
    Reject<ArgumentException>(()=>layers.SampleIndex(columns.Locate(p)));
    // Child [3,4) x [4,8) x [0,8) can be formed by splitting either parent.
    var xParent=new[]{new Interval(2,4),new Interval(4,8),new Interval(0,8)};
    var zParent=new[]{new Interval(3,4),new Interval(4,8),new Interval(0,16)};
    var child=new[]{new Interval(3,4),new Interval(4,8),new Interval(0,8)};
    foreach(var parent in new[]{xParent,zParent})
        Need(parent.Where((v,i)=>v.Min>child[i].Min||v.End<child[i].End).Count()==0 &&
            parent.Aggregate(1L,(v,t)=>v*t.Width)==64,"parent");
}
Console.WriteLine("PASS native Wind and Flow edge, centre, translated slab and column, source-bound index");

// ED.0-like frame. z in this fixture is ASL, independent of Flow Y.
static (int j,int k,double surface,Vector3 wind,double temp,double moisture)? Air(double e,double n,double z)
{
    int i=(int)Math.Floor((e+12000)/750),j=(int)Math.Floor((n+12000)/750),k=(int)Math.Floor(z/300);
    if(i<0||j<0||i>=32||j>=32||k>=6||k<(i==14?3:0))return null;
    return(i+32*j,k,20+i*.01,e>=-1125&&e< -1124?Vector3.Zero:Vector3.UnitX,20-2*k,.01+.001*k);
}
var air=Air(-1124.75,375.1,900+150);
Need(air is {j:526,k:3,wind:{X:0},temp:14} && Air(-1124.75,375,150)==null &&
    Air(-1124,375,1050)!.Value.wind.X==1 && Air(12000,0,0)==null,"atmosphere");
Console.WriteLine($"PASS representative atmosphere at +150 m AGL {air}, ASL rejected");

var old=new Pose(3,1,10,20);
var current=old with {Revision=2,X=11};
Need(old.Map(3,1,1,0)==(10,21)&&current.Map(3,2,1,0)==(11,21),"history");
Reject<ArgumentException>(()=>current.Map(4,2,1,0));
Reject<ArgumentException>(()=>current.Map(3,1,1,0));
Need(Pose.Rotate(1,0)==(0,1) && Pose.Rotate(2-1,3-3)==(0,1),"relative velocity");
for(int i=0;i<10000;i++)
    Need((old with {X=i}).Map(3,1,1,2)==(i-2,21),"movement");
double cos=Math.Cos(Math.PI/4),sin=Math.Sin(Math.PI/4);
double mx=0,my=0;
foreach(int x in new[]{-2,2})foreach(int y in new[]{-1,1})
{
    mx=Math.Max(mx,Math.Abs(cos*x-sin*y));my=Math.Max(my,Math.Abs(sin*x+cos*y));
}
Need(Math.Abs(mx-3/Math.Sqrt(2))<1e-9 && Math.Ceiling(mx)==3 && Math.Ceiling(my)==3,"rotated support");
Console.WriteLine("PASS rotating box half-extents 3/sqrt(2), envelope [-3,3), relative velocity, stale frames, 10000 absolute transforms");
readonly record struct Pose(int Id,int Revision,int X,int Y)
{
    public static (int,int) Rotate(int dx,int dy)=>(-dy,dx);
    public (int,int) Map(int id,int revision,int x,int y)
    {
        if(id!=Id||revision!=Revision)throw new ArgumentException();
        var (dx,dy)=Rotate(x,y);
        return(checked(X+dx),checked(Y+dy));
    }
}
