using System.Collections.Immutable;
using System.Diagnostics;
using Spatial.Next;
using static Scene;

// Independent pre-integration maintenance. Immutable ordered maps retain old versions by reference.
sealed class Ordered
{
    public ImmutableSortedDictionary<long,int>[] Roots=Enumerable.Repeat(ImmutableSortedDictionary<long,int>.Empty,3).ToArray();
    public void Apply(GridPoint k,int delta){
        for(int i=0;i<3;i++){
            var m=Roots[i];long x=AxisOf(k,i);
            int n=checked(m.GetValueOrDefault(x)+delta);
            Roots[i]=n==0?m.Remove(x):m.SetItem(x,n);
        }
    }
    public GridBounds? Bounds(){
        if(Roots[0].Count==0)return null;
        long Edge(int i,bool upper){
            var map=Roots[i];
            return upper?map.Reverse().First().Key+1:map.First().Key;
        }
        return new(Cell(new(Edge(0,false),Edge(1,false),Edge(2,false))),Cell(new(Edge(0,true),Edge(1,true),Edge(2,true))));
    }
}
static class Screen
{
    static long Alloc()=>GC.GetAllocatedBytesForCurrentThread();
    static void Main(string[] args){
        using var log=new StreamWriter(args[0]);
        log.WriteLine("layout,n,bins,axisKeys,touch,unique,sixRows,mapKeys,leafRows,localRows,mergeSummaries,hierSummaries,sixB,mapB,orderedB,groupB,orderedUpdateB,orderedNs");
        foreach(string name in new[]{"sheet","two","cube","tower","basement","outlier","line","column","thin","vertical","hollow","stack","diagonal","random","clusters","collision","settlements"}){
            var keys=Layout(name,4096);
            var expected=Oracle(keys);
            var supports=new int[6];int touch=0,unique=0;
            foreach(var k in keys){
                int mask=Mask(k,expected);
                if(mask!=0)touch++;
                for(int i=0;i<6;i++)supports[i]+=(mask>>i)&1;
            }
            foreach(var k in keys)if(Enumerable.Range(0,6).Any(i=>supports[i]==1&&(Mask(k,expected)&1<<i)!=0))unique++;
            if(name is "sheet" or "two" or "cube" or "line" or "vertical" or "column" or "thin"){
                int interior=1;
                for(int i=0;i<3;i++)interior*=Math.Max(0,keys.Select(k=>AxisOf(k,i)).Distinct().Count()-2);
                Require(keys.Length-interior==touch,"face formula");
            }
            var target=name is "tower" or "basement" or "outlier"?keys[^1]:keys[keys.Length/2];
            var remaining=keys.Where(k=>k!=target).ToArray();
            GridBounds? truth=Oracle(remaining);
            var f=new Faces();var maps=new Maps();var ordered=new Ordered();
            long heap=GC.GetTotalMemory(true);
            foreach(var k in keys){f.Add(k);maps.Apply(k,1);}
            long mapHeap=GC.GetTotalMemory(true)-heap;
            foreach(var k in keys)ordered.Apply(k,1);
            long orderedHeap=GC.GetTotalMemory(true)-heap-mapHeap;
            Require(f.Bounds==expected&&ordered.Bounds()==expected,"initial");
            f.Drop(target);maps.Apply(target,-1);
            int full=f.Lost?remaining.Length:0;
            if(f.Lost){var rebuilt=new Faces();foreach(var k in remaining)rebuilt.Add(k);Require(rebuilt.Bounds==truth,"fallback");}
            int visited=maps.Repair(ref f);
            long before=Alloc(),start=Stopwatch.GetTimestamp();
            ordered.Apply(target,-1);
            var bound=ordered.Bounds();
            double elapsed=Stopwatch.GetElapsedTime(start).TotalNanoseconds;
            long bytes=Alloc()-before;
            Require(bound==truth&&f.Bounds==truth,"axis oracle");
            foreach(int bins in new[]{256,64,4096}){
                int Bin(GridPoint k){int h=(int)(Layouts.Mix(k)&4095);return bins==64?h>>6:h&(bins-1);}
                int width=bins==64?8:bins==256?16:64;
                var groups=new Faces[bins];
                foreach(var k in keys)groups[Bin(k)].Add(k);
                int g=Bin(target);
                var local=groups[g];local.Drop(target);
                groups[g]=default;
                foreach(var k in remaining)if(Bin(k)==g)groups[g].Add(k);
                if(!local.Lost)Require(local.Bounds==groups[g].Bounds,"local supports");
                GridBounds? Combine(IEnumerable<GridBounds?> items){
                    var ends=new List<GridPoint>();
                    foreach(var box in items)if(box is GridBounds b){
                        ends.Add(b.Min.Root);
                        ends.Add(new(b.Max.Root.X-1,b.Max.Root.Y-1,b.Max.Root.Z-1));
                    }
                    return Oracle(ends);
                }
                var groupBounds=groups.Select(x=>x.Bounds).ToArray();
                Require(Combine(groupBounds)==truth&&Combine(groupBounds.Chunk(width).Select(c=>Combine(c)))==truth,"groups");
                int size=System.Runtime.CompilerServices.Unsafe.SizeOf<Faces>();
                log.WriteLine($"{name},{keys.Length},{bins},{maps.Unique},{touch},{unique},{full},{visited},{groups[g].Count},{(local.Lost?groups[g].Count:0)},{bins},{width+bins/width},{size},{mapHeap},{orderedHeap},{24+bins*size},{bytes},{elapsed}");
            }
            GC.KeepAlive(maps);GC.KeepAlive(ordered);
        }
        using var life=new StreamWriter(args[1]);
        life.WriteLine("step,n,capacity,axisKeys,orderedEntries,orderedUpdateB,heldB,copyB");
        var state=new Ordered();var table=new Maps();
        var resident=new HashSet<GridPoint>();
        var counts=new Faces();long extra=0;
        for(int j=0;j<4096;j++){
            if(j>=128)Edit(new(j-128,j-128,j-128),-1);
            Edit(new(j,j,j),1);
            var expected=Oracle(resident);
            table.Repair(ref counts);
            Require(counts.Bounds==expected&&state.Bounds()==expected&&table.Unique==3*resident.Count,"motion");
            if(j%256==255){
                long m=GC.GetTotalMemory(true);
                var kept=new Queue<ImmutableSortedDictionary<long,int>[]>();
                var saved=state.Roots.ToArray();
                for(int k=1;k<=32;k++){
                    state.Apply(new(j+k,j+k,j+k),1);
                    kept.Enqueue(state.Roots.ToArray());
                }
                long live=GC.GetTotalMemory(true)-m;
                state.Roots=saved;
                life.WriteLine($"{j},{resident.Count},{table.Capacity},{table.Unique},{state.Roots.Sum(r=>r.Count)},{extra},{live},{32*System.Runtime.CompilerServices.Unsafe.SizeOf<Faces>()}");
                GC.KeepAlive(kept);extra=0;
            }
        }
        void Edit(GridPoint key,int sign){
            if(sign>0){resident.Add(key);counts.Add(key);}else{resident.Remove(key);counts.Drop(key);}
            table.Apply(key,sign);long before=Alloc();state.Apply(key,sign);extra+=Alloc()-before;
        }
        foreach(var k in resident){table.Apply(k,-1);state.Apply(k,-1);}
        table.Trim();Require(table.Unique==0&&state.Bounds()==null,"retire");
        Console.WriteLine("PASS independent oracle, 17 layouts, group, support, sparse and ordered controls, 4096 moving generations");
    }
}
