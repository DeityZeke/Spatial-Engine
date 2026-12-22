using Spatial.Next;
using System.Runtime.CompilerServices;

static class Space
{
    public static GridPoint Group(GridPoint p,int shift=6)=>new(p.X>>shift,p.Y>>shift,p.Z>>shift);
    public static GridPoint Parent(GridPoint g)=>Group(g,2);
    public static ulong Bit(GridPoint g)=>1UL<<(int)((g.X&3)+4*(g.Y&3)+16*(g.Z&3));
    public static int Bin(GridPoint p)=>(int)(Layouts.Mix(p)&2047);
    public static int Compare(GridPoint a,GridPoint b)=>a.X!=b.X?a.X.CompareTo(b.X):a.Y!=b.Y?a.Y.CompareTo(b.Y):a.Z.CompareTo(b.Z);
}

interface ICell<T> where T:struct,ICell<T>
{
    GridPoint Key {get;}
    ulong Value {get;}
    static abstract T Make(GridPoint k,ulong v);
}
readonly record struct KeyOnly(GridPoint Key):ICell<KeyOnly>{
    public ulong Value=>1;
    public static KeyOnly Make(GridPoint k,ulong v)=>new(k);
}
readonly record struct Item(GridPoint Key,ulong Value):ICell<Item>{
    public static Item Make(GridPoint k,ulong v)=>new(k,v);
}

// Only the writer constructs pages. Sorted leaves compare the complete signed triple.
sealed class Pages<T> where T:struct,ICell<T>
{
    internal readonly T[]?[]?[] Top;
    public int Capacity {get;}
    Pages(T[]?[]?[] top,int n){Top=top;Capacity=n;}
    public ulong Find(GridPoint key){
        int b=Space.Bin(key);
        var rows=Top[b>>5]?[b&31];
        if(rows==null)return 0;
        int lo=0,hi=rows.Length-1;
        while(lo<=hi){
            int m=(lo+hi)>>1;
            int c=Space.Compare(rows[m].Key,key);
            if(c==0)return rows[m].Value;
            if(c<0)lo=m+1;else hi=m-1;
        }
        return 0;
    }
    public bool ContainsKey(GridPoint key)=>Find(key)!=0;
    public IEnumerable<Item> All(){
        foreach(var page in Top)if(page!=null)foreach(var rows in page)if(rows!=null)
            foreach(var r in rows)yield return new(r.Key,r.Value);
    }
    public void Account(Dictionary<object,long> objects){
        objects.TryAdd(this,32);
        objects.TryAdd(Top,24+8*Top.Length);
        foreach(var page in Top)if(page!=null){
            objects.TryAdd(page,24+8*page.Length);
            foreach(var rows in page)if(rows!=null)objects.TryAdd(rows,24L+Unsafe.SizeOf<T>()*rows.Length);
        }
    }
    public static Pages<T>? Apply(Pages<T>? previous,Span<Item> edits){
        if(edits.IsEmpty)return previous;
        if(edits.Length>1)edits.Sort(static(a,b)=>{
            int diff=Space.Bin(a.Key)-Space.Bin(b.Key);
            return diff==0?Space.Compare(a.Key,b.Key):diff;
        });
        int n=previous?.Capacity??0;
        var top=previous==null?new T[64][][]:(T[]?[]?[])previous.Top.Clone();
        int last=-1;
        for(int start=0;start<edits.Length;){
            int b=Space.Bin(edits[start].Key),part=b>>5,slot=b&31;
            if(part!=last){
                last=part;
                top[part]=top[part] is {} page?(T[]?[])page.Clone():new T[32][];
            }
            var block=top[part]!;
            var old=block[slot]??[];
            int end=start,len=old.Length;
            while(end<edits.Length&&Space.Bin(edits[end].Key)==b){
                var e=edits[end++];
                len+=(e.Value!=0?1:0)-((previous?.Find(e.Key)??0)!=0?1:0);
            }
            n=checked(n+len-old.Length);
            var fresh=len>0?new T[len]:Array.Empty<T>();
            int i=0,k=0;
            for(int j=start;j<end;j++){
                var e=edits[j];
                while(i<old.Length&&Space.Compare(old[i].Key,e.Key)<0)fresh[k++]=old[i++];
                if(i<old.Length&&old[i].Key==e.Key)i++;
                if(e.Value!=0)fresh[k++]=T.Make(e.Key,e.Value);
            }
            old.AsSpan(i).CopyTo(fresh.AsSpan(k));
            block[slot]=len>0?fresh:null;
            if(len==0&&(end==edits.Length||Space.Bin(edits[end].Key)>>5!=part)&&Array.TrueForAll(block,r=>r==null))top[part]=null;
            start=end;
        }
        return n==0?null:new(top,n);
    }
}

static class Presence
{
    // Each final group flip occurs once. Combine the independent flips before replacing a parent.
    public static Pages<Item>? Toggle(Pages<Item>? old,Span<Item> flips){
        if(flips.Length==1){
            var g=flips[0].Key;var p=Space.Parent(g);
            flips[0]=new(p,(old?.Find(p)??0)^Space.Bit(g));
        }else if(flips.Length>1){
            var bits=new Dictionary<GridPoint,ulong>();
            foreach(var f in flips){
                var p=Space.Parent(f.Key);
                bits[p]=bits.GetValueOrDefault(p)|Space.Bit(f.Key);
            }
            int n=0;
            foreach(var (k,m) in bits)flips[n++]=new(k,(old?.Find(k)??0)^m);
            flips=flips[..n];
        }
        return Pages<Item>.Apply(old,flips);
    }
}
