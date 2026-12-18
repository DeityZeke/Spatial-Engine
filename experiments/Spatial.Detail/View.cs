namespace Detail;
public readonly record struct Mask(ulong Solid,ulong Gap,ulong Mixed);
public readonly record struct Census(int Roots,int Cells,int Records,int Pages,long Payload,int Lists);
public sealed partial class View
{
    internal readonly ImmutableDictionary<GridPoint,Root>? Detail;
    public Ordinary.Snapshot Base {get;}
    public long Revision {get;}
    public bool Refined=>Detail!=null;
    internal View(Ordinary.Snapshot basis,ImmutableDictionary<GridPoint,Root>? roots,long revision){
        Base=basis;Detail=roots;Revision=revision;
    }
    internal Root? Find(GridPoint cell)=>Detail?.GetValueOrDefault(Shift(cell,4));
    public PointOccupancy Point(GridPoint p,Work? w=null){
        var c=Cell(p);
        var b=Base.GetCell(c);
        if(w!=null)w.Lookups++;
        if(Find(c) is not {} root)return b;
        if(root.Flat!=null){
            int best=4;var result=b;
            foreach(var f in root.Flat){
                if(w!=null)w.Records++;
                if(f.Depth<=best)continue;
                int mask=-Edge(f.Depth)&16383;
                if((p.X&mask)==f.X&&(p.Y&mask)==f.Y&&(p.Z&mask)==f.Z){best=f.Depth;result=f.Value;}
            }
            return result;
        }
        var g=root.Find(Id(c),b,w);
        return g==null?b:g.Resolve(Key(p,g.Max),b,w);
    }
    public readonly struct Local
    {
        readonly GridPoint cell;
        readonly PointOccupancy basis;
        readonly Group? group;
        internal Local(View v,GridPoint c){
            cell=c;basis=v.Base.GetCell(c);group=v.Find(c)?.Find(Id(c),basis);
        }
        public PointOccupancy Read(GridPoint p){
            if(Cell(p)!=cell)throw new ArgumentOutOfRangeException(nameof(p));
            return group==null?basis:group.Resolve(Key(p,group.Max),basis);
        }
    }
    public Local Resolve(GridPoint tick)=>new(this,Cell(tick));
    public Volume Measure(GridPoint p,int d,Work? w=null){
        if(Align(p,d)!=p)throw new ArgumentException("Unaligned");
        var c=Cell(p);
        var r=Find(c);
        if(w!=null)w.Lookups++;
        if(d>=4){
            var b=Base.GetCell(c);
            var g=r?.Find(Id(c),b,w);
            return g==null?Volume.Of(b,1L<<(3*(14-d))):g.Measure(Key(p,d),b,w);
        }
        int n=16>>d;
        Volume result=default;
        if(n==2){
            for(int i=0;i<8;i++)result+=Measure(Scale(Add(c,i&1,i>>1&1,i>>2),10),4,w);
            return result;
        }
        var count=Base.Count(c,n);
        long gaps=0;
        if(count.Gap)for(int z=0;z<n;z+=4)for(int y=0;y<n;y+=4)for(int x=0;x<n;x+=4)
            gaps+=BitOperations.PopCount(Base.Mask(Add(c,x,y,z)).gaps);
        result=new((long)count.Count<<30,gaps<<30,(long)n*n*n<<30);
        if(r==null)return result;
        if(d==0){if(w!=null)w.Summaries++;return result+r.Delta;}
        for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            var q=Add(c,x,y,z);
            if(r.Find(Id(q),Base.GetCell(q),w) is {} g)result+=g.Delta;
        }
        return result;
    }
    public Mask ReadMask(GridPoint p,int d){
        int e=Edge(d);
        if(Align(p,d)!=p)throw new ArgumentException("Unaligned");
        if(d==4&&Detail==null){var a=Base.Mask(Cell(p));return new(a.bits,a.gaps,0);}
        if(d==6&&Align(p,4)==p){
            var c=Cell(p);var b=Base.GetCell(c);
            var g=Find(c)?.Find(Id(c),b);
            if(g is {Max:6,Data:Page[] pages}&&pages.Length==1&&pages[0].Prefix==1){
                var word=pages[0];ulong other=~word.Present;
                return new(word.Solid|(b==Occupied?other:0),word.Gap|(b==Nonresident?other:0),0);
            }
        }
        ulong solid=0,gaps=0,mixed=0;
        for(int i=0;i<64;i++){
            var v=Measure(Add(p,e*(i&3),e*(i>>2&3),e*(i>>4)),d);
            if(v.Any)solid|=1UL<<i;
            if(v.Unknown!=0)gaps|=1UL<<i;
            if(v.Solid!=v.Total&&v.Unknown!=v.Total&&v.Solid+v.Unknown>0)mixed|=1UL<<i;
        }
        return new(solid,gaps,mixed);
    }
    public int Ordered(GridPoint p,Span<GridPoint> output){
        var c=Cell(p);
        if(Align(p,1)!=p)throw new ArgumentException("Aligned 8 m cube");
        if(Find(c)==null)return Base.Copy(c,output).Written;
        int n=0;
        for(int i=0;i<512&&n<output.Length;i++){
            var q=Add(c,i&7,i>>3&7,i>>6);
            if(Measure(Scale(q,10),4).Any)output[n++]=q;
        }
        return n;
    }
    public IEnumerable<Entry> Entries(){
        if(Detail==null)yield break;
        foreach(var (root,r) in Detail){
            if(r.Flat!=null){
                var p=Scale(root,14);
                foreach(var f in r.Flat)yield return new(Add(p,f.X,f.Y,f.Z),f.Depth,f.Value);
            }else foreach(var (id,g) in r.Groups)
                foreach(var (k,v) in g.All())yield return new(At(Origin(root,id),k),Depth(k),v);
        }
    }
    public Census Stats(){
        int cells=0,records=0,pages=0,lists=0;long bytes=0;
        if(Detail!=null)foreach(var r in Detail.Values){
            if(r.Flat!=null){records+=r.Flat.Length;bytes+=20L*r.Flat.Length;cells+=r.Flat.Select(f=>f.Index).Distinct().Count();}
            foreach(var g in r.Groups.Values){
                cells++;records+=g.Count;bytes+=g.Payload;
                if(g.Data is ulong[])lists++;else pages+=((Array)g.Data).Length;
            }
        }
        return new(Detail?.Count??0,cells,records,pages,bytes,lists);
    }
}
