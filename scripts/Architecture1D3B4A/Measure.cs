using Spatial.Next;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static Spatial.Next.PointOccupancy;

static partial class Audit
{
    static (int copied,int fresh,int refs,int created,int shared) Changes(OccupancyView prior,OccupancyView next){
        int copied=0,fresh=0,refs=0,created=0,shared=0;
        if(prior!=next)refs=next.Rows.Length;
#if SEG
        for(int s=0;s<next.Rows.Length;s++){
            if(prior.Rows[s]==next.Rows[s])continue;
            if(prior.Rows[s]!=null)refs+=next.Rows.Length;
            else created+=next.Rows.Length;
        }
#endif
        for(int i=0;i<Bins(next);i++){
            var old=Leaf(prior,i);
            var page=Leaf(next,i);
            if(old==page){shared+=page?.Length??0;continue;}
            if(page==null)continue;
            foreach(var row in page){
                if(prior.Find(row.Key).Same(row.Value))copied++;else fresh++;
            }
        }
        return(copied,fresh,refs,created,shared);
    }
    static GridPoint Shift(GridPoint p)=>p with{X=p.X+1};
    static void ShapeCase(StreamWriter sw,string shape,int size,Travel mode=Travel.Direct){
        var points=Layouts.Make(shape,size);
        var w=new OccupancyWorld(mode);
        long before=Alloc(),start=Now();
        foreach(var k in points)w.Set(Layouts.Cell(k),Occupied);
        var v=w.Publish();
        double build=Ns(start);long buildB=Alloc()-before;
        var bins=new int[Bins(v)];
        foreach(var key in points)bins[Layouts.Mix(key)&(uint)(bins.Length-1)]++;
        var census=v.Measure();
        Check(census.Regions==size&&census.Population.SequenceEqual(bins),"bins");
        double weighted=size==0?0:bins.Sum(x=>(long)x*x)/(double)size;
        long empirical=0;
        foreach(var key in points)empirical+=Leaf(v,(int)Bin(key))!.Length;
        Check(empirical==bins.Sum(x=>(long)x*x),"resident weights");
        int which=shape switch{"line"=>size/2,"sheet" when size==4096=>2080,"sheet" when size==65536=>32896,_=>0};
        var target=size==0?default:points[which];
        var cell=Layouts.Cell(target);
        var graph=new Ledger();graph.Include(v);
        Check(census.DirectoryBytes==graph.rows*48+graph.refs*8,"census");
        foreach(var action in new[]{"change","remove","insert"}){
            if(size==0&&action!="insert")continue;
            var prior=w.Acquire();
            if(action=="change")w.Set(Shift(cell),Occupied);
            else if(action=="remove")w.Replace(cell,16,Empty);
            else w.Set(cell,Occupied);
            before=Alloc();start=Now();
            var next=w.Publish();
            double ns=Ns(start);long bytes=Alloc()-before;
            int bin=(int)Bin(target);
            int expected=(Leaf(prior,bin)?.Length??0)+(action=="remove"?-1:action=="insert"?1:0);
            int actual=Leaf(next,bin)?.Length??0;
            Check(w.Last.Copied==expected&&expected==actual&&w.Last.Roots==1,"independent copied");
            Check(v.GetCell(cell)==(size==0?Empty:Occupied)&&v.GetCell(Shift(cell))==Empty,"held root");
            sw.WriteLine($"{shape},{size},{mode},{action},{bins.Length},{bins.Count(x=>x>0)},{bins.Max()},{weighted},{bin},{actual},{w.Last.Rescanned},{next.Summary?.Capacity??0},{graph.bytes},{graph.arrays.Count},{bytes},{ns},{build},{buildB},{w.Capacity}");
        }
        GC.KeepAlive(v);
    }
    static void Sequence(StreamWriter sw,string shape,int size){
        var points=Layouts.Make(shape,size).Select(Layouts.Cell).ToArray();
        var w=new OccupancyWorld();
        foreach(var p in points)w.Set(p,Occupied);
        var v=w.Publish();
        int seq=0;
        foreach(string action in new[]{"change","remove","restore","mix","retire","rebuild"})
        foreach(int count in action is "retire" or "rebuild"?new[]{size}:new[]{1,2,8,32,256,1024}){
            var old=v;
            int deletes=0,inserts=0;
            var dirty=new HashSet<int>();
            int expected=0;
            for(int i=0;i<count;i++){
                int k=i*7919&(size-1);
                var p=points[k];
                var root=p.Root;
                var prev=old.Find(root);
                int bin=(int)Bin(root);
                if(dirty.Add(bin))expected+=Leaf(old,bin)?.Length??0;
                bool drop=action is "remove" or "retire"||action=="mix"&&i%3==0;
                if(drop){
                    w.Replace(p,16,Empty);
                    if(prev.Present){deletes++;expected--;}
                }else{
                    w.Set(p,Occupied);
                    w.Set(Shift(p),action=="change"||action=="mix"?Occupied:Empty);
                    if(!prev.Present){expected++;inserts++;}
                }
            }
            var a=Alloc();long t=Now();v=w.Publish();double elapsed=Ns(t);long bytes=Alloc()-a;
            var c=Changes(old,v);
            // No-op bins must be removed from the touched-bin prediction.
            foreach(int bin in dirty)if(Leaf(old,bin)==Leaf(v,bin))expected-=Leaf(old,bin)?.Length??0;
            Check(c.copied+c.fresh==w.Last.Copied&&expected==w.Last.Copied&&w.Last.Roots==c.fresh+deletes,"batch counts");
            var ledger=new Ledger();ledger.Include(v);long current=ledger.bytes;
            ledger.Include(old);
            int b=(int)Bin(points[0].Root);
            var histogram=Enumerable.Range(0,Bins(v)).Select(i=>Leaf(v,i)?.Length??0).ToArray();
            var stripe=new int[64];var changed=new int[64];
            for(int i=0;i<histogram.Length;i++){
                int g=i*64/histogram.Length;
                stripe[g]+=histogram[i];
                if(Leaf(old,i)!=Leaf(v,i))changed[g]+=histogram[i]+(histogram[i]==0?1:0);
            }
            sw.WriteLine($"{shape},{size},{seq++},{action},{count},{w.Last.Roots},{inserts},{deletes},{c.copied},{c.fresh},{c.shared},{c.refs},{c.created},{current},{ledger.bytes-current},{ledger.shared},{bytes},{elapsed},{b},{histogram[b]},{histogram.Max()},{string.Join(' ',stripe)},{string.Join(' ',changed)}");
        }
    }
    static void Retention(StreamWriter file,int hold,bool scatter){
        var keys=Layouts.Make("sheet",65536).Select(Layouts.Cell).ToArray();
        var w=new OccupancyWorld();
        foreach(var p in keys)w.Set(p,Occupied);
        w.Publish();
        var views=new Queue<OccupancyView>();
        long capacity=0,peak=0;
        for(int j=0;j<64;j++){
            views.Enqueue(w.Acquire());if(views.Count>hold)views.Dequeue();
            var p=keys[scatter?(j*7919&65535):0];
            w.Set(Shift(p),j%2==0||scatter?Occupied:Empty);
            if(scatter)w.Set(p with {Y=p.Y+1},Nonresident);
            var next=w.Publish();
            capacity+=w.Capacity;
            if(j!=31&&j!=63)continue;
            var ledger=new Ledger();
            ledger.Include(next);
            long current=ledger.bytes;
            foreach(var view in views)ledger.Include(view);
            peak=Math.Max(peak,ledger.bytes);
            file.WriteLine($"{hold},{scatter},{j+1},{current},{ledger.bytes},{ledger.bytes-current},{ledger.shared},{ledger.refs},{ledger.rows},{ledger.payload},{ledger.gaps},{ledger.arrays.Count},{capacity/(j+1)},{peak}");
        }
        views.Clear();
        var released=new Ledger();released.Include(w.Acquire());
        file.WriteLine($"{hold},{scatter},release,{released.bytes},{released.bytes},0,0,{released.refs},{released.rows},{released.payload},{released.gaps},{released.arrays.Count},{w.Capacity},{peak}");
    }

    static void Tails(StreamWriter file,string shape,int size){
        var keys=Layouts.Make(shape,size).Select(Layouts.Cell).ToArray();
        var w=new OccupancyWorld();
        foreach(var key in keys)w.Set(key,Occupied);
        w.Publish();
        var results=new (double stage,double pub,double acquire,double first,double repeat,long bytes,int g0,int g1,int g2,int rows)[4096];
        for(int i=-512;i<results.Length;i++){
            var key=Shift(keys[((i+512)/2*7919)&(size-1)]);
            var value=(i&1)==0?Occupied:Empty;
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            long before=Alloc(),start=Now();
            w.Set(key,value);
            double stage=Ns(start);
            start=Now();w.Publish();double pub=Ns(start);
            start=Now();var v=w.Acquire();double acquire=Ns(start);
            start=Now();var got=v.GetCell(key);double first=Ns(start);
            start=Now();int sum=0;for(int j=0;j<16;j++)sum+=(int)v.GetCell(key);
            double repeat=Ns(start)/16;
            Check(got==value&&sum==16*(int)value,"first read");
            if(i>=0)results[i]=(stage,pub,acquire,first,repeat,Alloc()-before,GC.CollectionCount(0)-a,GC.CollectionCount(1)-b,GC.CollectionCount(2)-c,w.Last.Copied);
        }
        int order=0;
        foreach(var r in results)file.WriteLine($"{shape},{size},{order++},{r.stage},{r.pub},{r.acquire},{r.first},{r.repeat},{r.bytes},{r.g0},{r.g1},{r.g2},{r.rows}");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Reclaim(string dest){
        using var file=new StreamWriter($"{dest}/pressure.csv");
        file.WriteLine("action,heap,capacity,regions,allocated,g0,g1,g2");
        var world=new OccupancyWorld();
        var held=new Queue<OccupancyView>();
        void Capture(string action){
            long heap=GC.GetTotalMemory(true); // distinct lifetime diagnostic only
            file.WriteLine($"{action},{heap},{world.Capacity},{world.Acquire().Measure().Regions},{Alloc()},{GC.CollectionCount(0)},{GC.CollectionCount(1)},{GC.CollectionCount(2)}");
            GC.KeepAlive(held);
        }
        Capture("empty");
        for(int phase=0;phase<2;phase++){
            for(int j=0;j<32;j++){
                for(int i=0;i<2048;i++){
                    var p=new GridPoint((i+j*2048)*16L,0,0);
                    world.Set(p,phase==0?Occupied:Empty);
                }
                held.Enqueue(world.Publish());
            }
            Capture(phase==0?"growth":"shrink");
        }
        held.Clear();
        Capture("released");
        GC.KeepAlive(held);
    }

    static partial void Measure(string dest){
        Reclaim(dest);
        using var shapes=new StreamWriter($"{dest}/shapes.csv");
        shapes.WriteLine("shape,n,mode,action,bins,used,max,weighted,target,rows,rescan,summary,backing,arrays,pubB,pubNs,buildNs,buildB,capacity");
        foreach(int n in new[]{0,1,16,64,256,1024,4096,16384,65536,262144,1048576,2097152}){
            ShapeCase(shapes,"near",n);
            shapes.Flush();
        }
        foreach(string shape in new[]{"sheet","two","cube","line","column","random","islands","clusters","collision","positive","negative","edges","far"})
            ShapeCase(shapes,shape,4096);
        ShapeCase(shapes,"prefix",128);
        foreach(var mode in Enum.GetValues<Travel>()){
            ShapeCase(shapes,"sheet",65536,mode);ShapeCase(shapes,"slab",65536,mode);
        }
        using var seq=new StreamWriter($"{dest}/edits.csv");
        seq.WriteLine("layout,n,step,action,batch,dirty,added,deleted,copied,written,shared,refs,newRefs,current,retained,sharedBytes,bytes,ns,path,leaf,max,population,changes");
        foreach(string shape in new[]{"sheet","collision","clusters"})Sequence(seq,shape,4096);
        using var held=new StreamWriter($"{dest}/held.csv");
        held.WriteLine("hold,scatter,step,current,unique,extra,sharedVisits,refs,rows,payload,gaps,arrays,capacity,sampledPeak");
        foreach(int hold in new[]{0,1,8,32})foreach(bool scatter in new[]{false,true})Retention(held,hold,scatter);
        using var tails=new StreamWriter($"{dest}/tails.csv");
        tails.WriteLine("shape,n,index,stage,publish,acquire,first,repeat,bytes,g0,g1,g2,rows");
        Tails(tails,"sheet",65536);Tails(tails,"collision",4096);
        Console.WriteLine("PASS identity ledgers, histogram, mixed batches, held reads and tail checks");
    }
}
