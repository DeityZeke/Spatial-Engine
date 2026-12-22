using Spatial.Next;
using System.Collections.Immutable;
using System.Diagnostics;
using Row=Spatial.Next.OccupancyView.Row;
using static Spatial.Next.OccupancyView;

// Persistent bitmap radix, using immutable full-key collision pages at the last level.
// Adaptive policy stops early at <=32 entries and collapses at 12 on removal.
sealed record Branch(uint Bits,object[] Slots,int Count)
{
    static uint Flag(uint h,int depth)=>1u<<(int)((h>>(depth*5))&31);
    static int Rank(uint mask,uint flag)=>BitOperations.PopCount(mask&(flag-1));
    public static Row[]? Leaf(object? node,uint h){
        for(int d=0;node is Branch b;d++){
            uint f=Flag(h,d);
            if((b.Bits&f)==0)return null;
            node=b.Slots[Rank(b.Bits,f)];
        }
        return (Row[]?)node;
    }
    static IEnumerable<Row> Walk(object node){
        if(node is Row[] rows){foreach(var row in rows)yield return row;}
        else foreach(var child in ((Branch)node).Slots)foreach(var row in Walk(child))yield return row;
    }
    public static int Size(object? x)=>x is Branch b?b.Count:((Row[]?)x)?.Length??0;
    public static object? Set(object? node,Row row,uint h,int depth,bool adaptive,bool collision){
        if(node is not Branch && (adaptive||depth==7)){
            var page=Map.Edit((Row[]?)node,row);
            if(page==null||page.Length<=32||depth==7)return page;
            object? split=null;
            foreach(var r in page)split=Insert(split as Branch,r,collision?0:Layouts.Mix(r.Key),depth,adaptive,collision);
            return split;
        }
        return Insert(node as Branch,row,h,depth,adaptive,collision);
    }
    static object? Insert(Branch? b,Row row,uint h,int depth,bool adaptive,bool collision){
        uint f=Flag(h,depth), mask=b?.Bits??0;
        int k=Rank(mask,f);
        bool had=(mask&f)!=0;
        object[] a=b?.Slots??[];
        object? old=had?a[k]:null;
        var child=Set(old,row,h,depth+1,adaptive,collision);
        int n=Size(b)+Size(child)-Size(old);
        if(n==0)return null;
        int after=child==null?0:1,before=had?1:0;
        var copy=new object[a.Length+after-before];
        Array.Copy(a,copy,k);
        if(child!=null)copy[k]=child;
        Array.Copy(a,k+before,copy,k+after,a.Length-k-before);
        var next=new Branch(child==null?mask&~f:mask|f,copy,n);
        if(adaptive&&n<=12&&!row.Value.Present)
            return Walk(next).OrderBy(r=>r.Key,Map.Order).ToArray();
        return next;
    }
}

sealed class Map
{
    public static readonly IComparer<GridPoint> Order=Comparer<GridPoint>.Create(Compare);
    readonly string name;
    readonly int width;
    readonly bool forced;
    Row[]?[]? flat;
    Row[]?[]?[]? seg;
    Dictionary<GridPoint,Block>? dict;
    ImmutableSortedDictionary<GridPoint,Block>? ordered;
    object? node;
    uint Hash(GridPoint p)=>forced?0:Layouts.Mix(p);
    public static Row[]? Edit(Row[]? old,Row item){
        old??=[];
        int i=Search(old,item.Key),k=i<0?~i:i;
        var n=old.Length+(item.Value.Present?1:0)-(i<0?0:1);
        if(n==0)return null;
        var a=new Row[n];
        Array.Copy(old,a,k);
        int target=k;
        if(item.Value.Present)a[target++]=item;
        Array.Copy(old,k+(i<0?0:1),a,target,n-target);
        return a;
    }
    public Map(string id,GridPoint[] points,bool collide=false){
        name=id;forced=collide;
        if(id[0] is 'F' or 'S'){
            width=int.Parse(id[1..]);
            if(id[0]=='F')flat=new Row[width][];
            else seg=new Row[width][][];
            foreach(var bin in points.GroupBy(p=>(int)(Hash(p)&(uint)((flat==null?width*width:width)-1)))){
                var page=bin.OrderBy(p=>p,Order).Select(p=>new Row(p,One)).ToArray();
                if(flat!=null)flat[bin.Key]=page;
                else (seg![bin.Key/width]??=new Row[width][])[bin.Key%width]=page;
            }
        }else if(id=="Ordered")ordered=points.ToImmutableSortedDictionary(p=>p,p=>One,Order);
        else if(id=="Mutable"||id=="Published")dict=points.ToDictionary(p=>p,p=>One);
        else foreach(var p in points)node=Branch.Set(node,new(p,One),Hash(p),0,id=="Adaptive",forced);
    }
    public static readonly Block One=new(null,null,1,false),Two=new(null,null,1,false,1);
    public Block Get(GridPoint p){
        if(dict!=null)return dict.GetValueOrDefault(p);
        if(ordered!=null)return ordered.GetValueOrDefault(p);
        uint h=Hash(p);
        Row[]? rows=flat!=null?flat[h&(width-1)]:seg!=null?seg[h/width&(width-1)]?[h&(width-1)]:Branch.Leaf(node,h);
        int i=rows==null?-1:Search(rows,p);
        return i<0?default:rows![i].Value;
    }
    public object? Backing=>(object?)flat??(object?)seg??(object?)dict??(object?)ordered??node;
    public Map Update(GridPoint p,Block block){
        var m=name=="Mutable"?this:(Map)MemberwiseClone();
        if(dict!=null){
            var a=m.dict=name=="Mutable"?dict:new(dict);
            if(block.Present)a[p]=block;else a.Remove(p);
        }else if(ordered!=null)m.ordered=block.Present?ordered.SetItem(p,block):ordered.Remove(p);
        else{
            uint h=Hash(p);
            if(flat!=null){
                int k=(int)(h&(width-1));
                m.flat=(Row[]?[])flat.Clone();m.flat[k]=Edit(flat[k],new(p,block));
            }else if(seg!=null){
                int k=(int)(h/width&(width-1)),i=(int)(h&(width-1));
                m.seg=(Row[]?[]?[])seg.Clone();
                var page=m.seg[k]=seg[k]==null?new Row[width][]:(Row[]?[])seg[k]!.Clone();
                page[i]=Edit(page[i],new(p,block));
            }else m.node=Branch.Set(node,new(p,block),h,0,name=="Adaptive",forced);
        }
        return m;
    }
}

static class Screen
{
    static readonly string[] Names=["F1","F16","F64","F256","F1024","F4096","F16384","S64","S128","S256","Adaptive","Trie","Ordered","Mutable","Published"];
    static void Require(bool valid){if(!valid)throw new InvalidDataException();}
    static void Proof(string name){
        foreach(bool collide in new[]{false,true}){
            var m=new Map(name,[],collide);
            var keys=Layouts.Make("edges",96);
            for(int round=0;round<4;round++){
                foreach(var p in keys)m=m.Update(p,Map.One);
                var held=m;
                foreach(var p in keys.Reverse()){
                    m=m.Update(p,Map.Two);
                    Require(m.Get(p).Single==1);
                    m=m.Update(p,default);
                    Require(!m.Get(p).Present);
                }
                foreach(var p in keys)Require(!m.Get(p).Present&&(name=="Mutable"||held.Get(p).Present&&held.Get(p).Single==0));
                if(name=="Adaptive"||name=="Trie")Require(m.Backing==null);
            }
        }
    }
    static (int count,double ns,double bytes,long sum) Run(Map map,GridPoint[] points,bool write,int ms){
        int n=0;long sum=0;
        long before=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
        do{
            for(int j=0;j<(write?2:256);j++){
                var p=points[(n*7919)&(points.Length-1)];
                if(write)map=map.Update(p,((n/points.Length)&1)==0?Map.Two:Map.One);
                var v=map.Get(p);
                Require(v.Present&&v.Single==(write&&((n/points.Length)&1)==0?1:0));
                sum+=v.Single+1;n++;
            }
        }while(Stopwatch.GetElapsedTime(t).TotalMilliseconds<ms);
        double ns=Stopwatch.GetElapsedTime(t).TotalNanoseconds/n;
        return(n,ns,(GC.GetAllocatedBytesForCurrentThread()-before)/(double)n,sum);
    }
    static void Main(string[] args){
        foreach(var id in Names)Proof(id);
        Console.WriteLine("PASS forced routing collisions, repeated split, merge, retire and held state");
        using var file=new StreamWriter(args[0]);
        file.WriteLine("layout,n,op,pair,round,position,id,count,ns,bytes,sum");
        foreach(var (shape,size) in new[]{("sheet",4096),("sheet",65536),("collision",4096)}){
            var points=Layouts.Make(shape,size);
            var tables=Names.ToDictionary(id=>id,id=>new Map(id,points));
            foreach(var m in tables.Values)foreach(var p in points)Require(m.Get(p).Present);
            foreach(bool write in new[]{false,true}){
                foreach(var m in tables.Values)Run(m,points,write,8);
                foreach(var id in Names.Where(n=>n!="F256")){
                    string[][] order=[["F256",id],[id,"F256"]];
                    for(int round=0;round<2;round++)for(int j=0;j<2;j++){
                        string key=order[round][j];
                        var r=Run(tables[key],points,write,6);
                        file.WriteLine($"{shape},{size},{(write?"edit":"hit")},{id},{round},{j},{key},{r.count},{r.ns},{r.bytes},{r.sum}");
                    }
                }
            }
        }
    }
}
