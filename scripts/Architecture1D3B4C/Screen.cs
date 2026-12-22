using Spatial.Next;
using static Scene;

static class Screen
{
    static long A()=>GC.GetAllocatedBytesForCurrentThread();
    static void Main(string[] args){
        using var file=new StreamWriter(args[0]);
        file.WriteLine("shape,G,parents,dictSlots,dictAlloc,setAlloc,sortedAlloc,countLive,keyLive,maskLive,dictCopy,netSwap,setCopy,sortedCopy,countNew,keyNew,maskNew");
        foreach(int n in new[]{1,16,256,4096,65536})foreach(string shape in new[]{"dense","isolated","collision"}){
            if(shape=="collision"&&n>4096)continue;
            int side=(int)Math.Ceiling(Math.Cbrt(n));
            long x=0;
            GridPoint Make(int i){
                if(shape=="collision"){
                    GridPoint g;
                    do{g=new(x++,0,0);}while(Space.Bin(g)!=0);
                    return g;
                }
                return shape=="dense"?new(i%side,i/side%side,i/side/side):new(i*4L,-i*4L,i*8L);
            }
            var keys=Enumerable.Range(0,n).Select(Make).ToArray();
            var changes=keys.Select(g=>new Item(g,1)).ToArray();
            long a=A();
            var dict=new Dictionary<GridPoint,int>(n);
            foreach(var g in keys)dict[g]=1;
            long dictB=A()-a;a=A();
            var set=new HashSet<GridPoint>(keys);long setB=A()-a;a=A();
            var sorted=keys.ToArray();Array.Sort(sorted,Space.Compare);
            long sortedB=A()-a;
            var count=Pages<Item>.Apply(null,changes)!;
            var page=Pages<KeyOnly>.Apply(null,changes)!;
            var mask=Presence.Toggle(null,changes)!;
            long Bytes<T>(Pages<T> v) where T:struct,ICell<T>{
                var objects=new Dictionary<object,long>();v.Account(objects);return objects.Values.Sum();
            }
            var target=keys[n/2];
            a=A();var copy=new Dictionary<GridPoint,int>(dict);copy.Remove(target);
            long dc=A()-a;a=A();
            // Optimized dictionary control delays cloning until the first nonzero count delta.
            var net=Net(dict,target,-1,1);
            long swap=A()-a;a=A();
            var clone=new HashSet<GridPoint>(set);clone.Remove(target);long sc=A()-a;a=A();
            int index=Array.BinarySearch(sorted,target,Comparer<GridPoint>.Create(Space.Compare));
            var next=new GridPoint[n-1];
            sorted.AsSpan(0,index).CopyTo(next);sorted.AsSpan(index+1).CopyTo(next.AsSpan(index));
            long flat=A()-a;a=A();
            var cc=Pages<Item>.Apply(count,[new(target,0)]);long cb=A()-a;a=A();
            var pp=Pages<KeyOnly>.Apply(page,[new(target,0)]);long pb=A()-a;a=A();
            var mm=Presence.Toggle(mask,[new(target,0)]);long mb=A()-a;
            Require(dict==net&&next.SequenceEqual(copy.Keys.Order(Comparer<GridPoint>.Create(Space.Compare)))&&clone.SetEquals(copy.Keys),"flat");
            foreach(var k in keys){
                bool live=k!=target;
                Require(count.Find(k)==1&&page.ContainsKey(k)&&(mask.Find(Space.Parent(k))&Space.Bit(k))!=0,"held");
                Require(((cc?.Find(k)??0)==1)==live&&(pp?.ContainsKey(k)??false)==live&&
                    (((mm?.Find(Space.Parent(k))??0)&Space.Bit(k))!=0)==live,"removal");
            }
            Require(Net(dict,target,-1,0).Count==n-1,"net");
            file.WriteLine($"{shape},{n},{mask.Capacity},{dict.Capacity},{dictB},{setB},{sortedB},{Bytes(count)},{Bytes(page)},{Bytes(mask)},{dc},{swap},{sc},{flat},{cb},{pb},{mb}");
        }
    }
    static Dictionary<GridPoint,int> Net(Dictionary<GridPoint,int> old,GridPoint k,int first,int second){
        int delta=first+second;
        if(delta==0)return old;
        var next=new Dictionary<GridPoint,int>(old);
        int n=checked(old.GetValueOrDefault(k)+delta);
        if(n==0)next.Remove(k);else next[k]=n;
        return next;
    }
}
