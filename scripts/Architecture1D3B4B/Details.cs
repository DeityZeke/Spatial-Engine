using Spatial.Next;
using System.Diagnostics;
using System.Text.Json;
using static Spatial.Next.PointOccupancy;
using static Scene;
using static System.Diagnostics.Stopwatch;

static partial class Details
{
    static long A()=>GC.GetAllocatedBytesForCurrentThread();
    static double Ns(long t)=>GetElapsedTime(t).TotalNanoseconds;
    static int Coordinates(OccupancyWorld w){
#if TABLE
        return w.coordinates;
#else
        return 0;
#endif
    }
    static int Capacity(OccupancyWorld w){
#if TABLE
        return w.maps?.Capacity??0;
#else
        return 0;
#endif
    }
    static int Live(OccupancyWorld w){
#if TABLE
        return w.maps?.Unique??0;
#else
        return 0;
#endif
    }
    static long[] ticks=new long[9],bytes=new long[9];
    static long start,allocated;
    static bool capture;
    internal static void Mark(int phase){
        if(!capture)return;
        long t=GetTimestamp(),a=A();
        ticks[phase]+=t-start;bytes[phase]+=a-allocated;
        start=t;allocated=a;
    }
    static void Phases(string dir){
        using var file=new StreamWriter(dir+"/phases.csv");
        file.WriteLine("mode,n,operation,stage,findAndScratch,freeze,equalityViewRecord,expandOrInvalidate,summary,merge,rescan,commitAndAcquire,total,allocated");
        foreach(var mode in new[]{Travel.Direct,Travel.Clip,Travel.Coarse}){
            var w=new OccupancyWorld(mode);
            var p=new GridPoint(512,0,512);
            w.SetCells(Layout("sheet",65536).Select(Cell).ToArray(),Occupied);
            w.Publish();
            for(int i=-128;i<1024;i++){
                Array.Clear(ticks);Array.Clear(bytes);
                capture=true;allocated=A();start=GetTimestamp();
                w.Set(p,(i&1)==0?Empty:Occupied);Mark(0);
                w.Publish();w.Acquire();Mark(8);capture=false;
                if(i>=0)file.WriteLine($"{mode},65536,{i%2},"+string.Join(',',ticks.Select(t=>t*1e9/Frequency))+$",{ticks.Sum()*1e9/Frequency},{bytes.Sum()}");
            }
        }
    }
    static void Tails(string dir){
        using var tail=new StreamWriter(dir+"/tails.csv");
        tail.WriteLine("layout,step,stage,publish,acquire,first,repeat,visible,bytes,rescanned,keys,capacity,g0,g1,g2");
        foreach(string op in new[]{"sheet","tower"}){
            var pts=Layout(op,4096).Select(Cell).ToArray();
            var w=new OccupancyWorld(Travel.Clip);
            w.SetCells(pts,Occupied);w.Publish();
            var p=op=="tower"?pts[^1]:pts[2080];
            for(int i=-256;i<4096;i++){
                var val=(i&1)==0?Empty:Occupied;
                int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
                long initial=A(),t=GetTimestamp();
                w.Set(p,val);long s=GetTimestamp();
                w.Publish();long u=GetTimestamp();
                var v=w.Acquire();long r=GetTimestamp();
                var first=v.GetCell(p);long x=GetTimestamp();
                var repeat=v.GetCell(p);long end=GetTimestamp();
                long alloc=A()-initial;
                int g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c;
                Require(first==val&&repeat==val,"tail");
                if(i>=0)tail.WriteLine($"{op},{i},{Delta(t,s)},{Delta(s,u)},{Delta(u,r)},{Delta(r,x)},{Delta(x,end)},{Delta(t,x)},{alloc},{w.Last.Rescanned},{Coordinates(w)},{Capacity(w)},{g0},{g1},{g2}");
            }
        }
    }
    static double Delta(long a,long b)=>(b-a)*1e9/Frequency;
    static long Enumerate(OccupancyView v,bool direct){
        long sum=0;
        if(!direct){foreach(var r in v.Entries())sum+=r.Key.X;return sum;}
#if SEG
        foreach(var segment in v.Rows)if(segment!=null)
        foreach(var bucket in segment)
#else
        foreach(var bucket in v.Rows)
#endif
        if(bucket!=null)foreach(ref readonly var r in bucket.AsSpan())sum+=r.Key.X;
        return sum;
    }
    static void Scale(string dir,string id){
        using var file=new StreamWriter(dir+"/scale.csv");
        file.WriteLine("n,heapDelta,buildNs,buildAlloc,viewArrays,capacity,unique,iterNs,directNs,pointSweepNs,changed,mergeRows,rescan,coords,publishNs,publishB,retireNs,retireB,idleCapacity,idleHeapDelta,workingSetPeak");
        foreach(int n in new[]{0,1,2,16,64,256,1024,4096,16384,65536,262144,1048576,2097152}){
            if(n>65536&&id is not ("Next" or "Six" or "Index" or "S64Six"))break;
            One(n);
        }
        void One(int n){
            var keys=Layouts.Make("sheet",n).Select(Cell).ToArray();
            long baseHeap=GC.GetTotalMemory(true);
            long a=A(),t=GetTimestamp();
            var w=new OccupancyWorld(Travel.Clip);
            w.SetCells(keys,Occupied);
            var v=w.Publish();
            double build=Ns(t);long alloc=A()-a;
            long delta=GC.GetTotalMemory(true)-baseHeap;
            var ledger=new Ledger();ledger.Include(v);
            long arrays=ledger.bytes;
            int capacity=Capacity(w),unique=Live(w);
            long hash=0;
            int repeats=n>262144?2:8;
            t=GetTimestamp();
            for(int j=0;j<repeats;j++)hash+=Enumerate(v,false);
            double iter=Ns(t)/repeats;
            t=GetTimestamp();
            for(int j=0;j<repeats;j++)hash-=Enumerate(v,true);
            double direct=Ns(t)/repeats;
            Require(hash==0&&ledger.rows==n,"enumeration");
            t=GetTimestamp();
            foreach(var p in keys)hash+=(int)v.GetCell(p);
            double sweep=Ns(t);
            Require(hash==n,"sweep");
            if(n>0)w.Set(keys[n/2],Empty);
            a=A();t=GetTimestamp();w.Publish();
            double publish=Ns(t);long pub=A()-a;
            var last=w.Last;int visited=Coordinates(w);
            a=A();t=GetTimestamp();w.SetCells(keys,Empty);w.Publish();
            double retire=Ns(t);long freed=A()-a;
            Require(w.Acquire().Envelope==null&&Live(w)==0,"retire");
            long idle=GC.GetTotalMemory(true)-baseHeap;
            file.WriteLine($"{n},{delta},{build},{alloc},{arrays},{capacity},{unique},{iter},{direct},{sweep},{last.Roots},{last.Copied},{last.Rescanned},{visited},{publish},{pub},{retire},{freed},{Capacity(w)},{idle},{Process.GetCurrentProcess().PeakWorkingSet64}");
            file.Flush();GC.KeepAlive(w);GC.KeepAlive(keys);
        }
    }
    static void Life(string dir){
        using var file=new StreamWriter(dir+"/life.csv");
        file.WriteLine("history,writerB,viewB,currentArrays,unionArrays,shared,liveDelta,retiredDelta,releasedDelta,capacity,unique,retainedSlots,retiredSlots");
        foreach(int count in new[]{0,1,8,32})One(count);
        void One(int count){
            var keys=Layout("sheet",4096).Select(Cell).ToArray();
            var ring=new OccupancyView[count];
            long h=GC.GetTotalMemory(true);
            long a=A();var w=new OccupancyWorld(Travel.Clip);long writer=A()-a;
            w.SetCells(keys,Occupied);w.Publish();
            int slots=Capacity(w),unique=Live(w);
            for(int j=0;j<160;j++){
                if(count>0)ring[j%count]=w.Acquire();
                w.Set(keys[j],Empty);w.Publish();
            }
            long live=GC.GetTotalMemory(true)-h;
            var l=new Ledger();l.Include(w.Acquire());long current=l.bytes;
            foreach(var v in ring)l.Include(v);
            a=A();var view=new OccupancyView(w.Acquire());long viewB=A()-a-24-w.Acquire().Rows.Length*8;
            GC.KeepAlive(view);
            long union=l.bytes,shared=l.shared;
            l.arrays.Clear();
            w.SetCells(keys.AsSpan(160,keys.Length-161),Empty);w.Publish();
            int retained=Capacity(w);
            w.Set(keys[^1],Empty);w.Publish();
            long retired=GC.GetTotalMemory(true)-h;
            for(int j=0;j<ring.Length;j++)Require(ring[j].Envelope!=null,"held");
            Array.Clear(ring);
            long released=GC.GetTotalMemory(true)-h;
            file.WriteLine($"{count},{writer},{viewB},{current},{union},{shared},{live},{retired},{released},{slots},{unique},{retained},{Capacity(w)}");
            GC.KeepAlive(w);GC.KeepAlive(keys);
        }
    }
    static void Edits(string dir){
        using var file=new StreamWriter(dir+"/edits.csv");
        using var frames=new StreamWriter(dir+"/frames.jsonl");
        file.WriteLine("layout,step,n,roots,transitions,facesAtRisk,facesChanged,unaffectedScan,scanned,coordinates,capacity,partitionsMerged,partitionsScanned,rowsCopied,alloc,visibleNs,supports");
        foreach(string name in new[]{"sheet","two","cube","line","column","thin","vertical","hollow","stack","basement","tower","diagonal","collision","random","clusters","edges","positive","negative","islands","settlements","outlier","swap","opposite","all","motion","remote","continuous","stream","detached","stale"}){
            var w=new OccupancyWorld(Travel.Clip);
            var keys=new HashSet<GridPoint>();
            bool display=name is "sheet" or "two" or "cube" or "tower" or "swap" or "stream" or "detached" or "outlier" or "diagonal" or "stale";
            int step=0;
            void Apply(GridPoint[] drop,GridPoint[] add){
                var before=w.Acquire().Envelope;
                int risk=0;
                foreach(var p in drop){risk|=Mask(p,before);Require(keys.Remove(p),"missing");}
                foreach(var p in add)Require(keys.Add(p),"duplicate");
                long a=A(),t=GetTimestamp();
                foreach(var p in drop)w.Set(Cell(p),Empty);
                foreach(var p in add)w.Set(Cell(p),name!="stale"&&p==default?Nonresident:Occupied);
                var v=w.Publish();var read=w.Acquire();
                double ns=Ns(t);long alloc=A()-a;
                var box=Oracle(keys);
                Require(box==v.Envelope&&v==read,"envelope "+name);
                int changed=0;
                var counts=new int[6];
                foreach(var p in keys){
                    var mask=Mask(p,box);
                    for(int i=0;i<6;i++)counts[i]+=mask>>i&1;
                }
                for(int i=0;i<3;i++){
                    if(before is {} b&&box is {} c){
                        if(AxisOf(b.Min,i)!=AxisOf(c.Min,i))changed++;
                        if(AxisOf(b.Max,i)!=AxisOf(c.Max,i))changed++;
                    }else if(before!=box)changed+=2;
                }
                var last=w.Last;
                int scans=last.Rescanned,coords=Coordinates(w);
                file.WriteLine($"{name},{step},{keys.Count},{last.Roots},{drop.Length+add.Length},{BitOperations.PopCount((uint)risk)},{changed},{Math.Max(0,scans-add.Length)},{scans},{coords},{Capacity(w)},{last.Partitions},{(scans>0?Bins(v):0)},{last.Copied},{alloc},{ns},{string.Join(' ',counts)}");
                if(display)frames.WriteLine(JsonSerializer.Serialize(new{name,step,drop,add,risk,counts,box,scans,coords,alloc,ns}));
                step++;
            }
            if(name=="stale"){Apply([], [new(-4,0,0),default]);Apply([new(-4,0,0)],[]);continue;}
            if(name=="stream"){
                Apply([],Rect(8,1,8));
                foreach(var (d,a) in Work.Motion(8,true,16))Apply(d.Select(k=>k.Root).ToArray(),a.Select(k=>k.Root).ToArray());
                continue;
            }
            if(name=="motion"||name=="continuous"){
                GridPoint[] prev=[];
                for(int i=0;i<129;i++){
                    long x=i<=64?i-32:96-i;
                    long z=i<32?0:x;
                    if(name=="continuous"){x=i-64;z=0;}
                    var next=name=="continuous"?Rect(64,1,64,x):Rect(32,1,32,x,0,z).Concat(Rect(32,1,32,(i/32+1)*100000+x,0,z)).ToArray();
                    Apply(prev.Except(next).ToArray(),next.Except(prev).ToArray());prev=next;
                }
                continue;
            }
            if(name=="remote"){
                Apply([],Rect(64,1,64));
                foreach(long distance in new[]{128L,1L<<20,1L<<38,-(1L<<38)})
                foreach(int n in new[]{1,16,4096}){
                    var remote=Rect(n,1,1,distance,1,0);
                    var center=new GridPoint(32,0,32);
                    Apply([],remote);Apply([center],[]);Apply([],[center]);Apply(remote,[]);
                }
                continue;
            }
            GridPoint[] pts=name switch{
                "sheet" or "opposite" or "all"=>Rect(8,1,8),
                "two"=>Rect(8,2,8),"cube"=>Rect(5,5,5),
                "detached"=>[..Rect(8,1,8),..Rect(3,2,3,16,3,0)],
                "diagonal"=>Layout(name,16),
                "tower" or "swap"=>[..Rect(8,1,8),new(3,9,3)],
                "outlier"=>[..Rect(8,1,8),new(500,20,12)],
                _=>Layout(name,4096)
            };
            Apply([],pts);
            GridPoint[] cut=name switch{
                "detached"=>pts[64..],"settlements"=>pts[4096..],"opposite"=>pts.Where(k=>k.X==0||k.X==7).ToArray(),
                "all"=>pts,"sheet"=>[new(4,0,4)],"cube"=>[new(2,2,2)],
                "tower" or "swap" or "outlier" or "basement" or "diagonal"=>[pts[^1]],_=>[pts[pts.Length/2]]
            };
            GridPoint[] repl=name switch{"swap"=>[new(5,9,2)],"all"=>Rect(8,1,8,-128),_=>[]};
            Apply(cut,repl);Apply(repl,cut.Reverse().ToArray());Apply(pts,[]);
        }
    }
    static void Extent(string dir){
        using var log=new StreamWriter(dir+"/extent.csv");
        log.WriteLine("offset,extent,remote,n,held,capacity,rescanned,coordinates,allocated,visibleNs,rayNs,checksum");
        foreach(long offset in new[]{0L,1L<<42,-(1L<<42)})
        foreach(long extent in new[]{8192L,1L<<48})
        foreach(int population in new[]{0,1,64,4096}){
            var w=new OccupancyWorld(Travel.Clip);
            var local=Rect(64,1,64,offset/16,offset/16,offset/16);
            var remote=Rect(1,1,population,offset/16+(1L<<38),offset/16,offset/16);
            w.SetCells(local.Concat(remote).Select(Cell).ToArray(),Occupied);
            var old=w.Publish();
            var p=Cell(local[2080]);
            var ray=new VoxelRay(new(offset+16.5,offset+.5,offset-4096),new(0,0,1),8192);
            var bounds=new GridBounds(new(offset-extent,offset-extent,offset-extent),new(offset+extent,offset+extent,offset+extent));
            long sum=0;
            for(int j=-16;j<64;j++){
                long a=A(),t=GetTimestamp();
                w.Set(p,j%2==0?Empty:Occupied);
                w.Publish();var view=w.Acquire();
                double ns=Ns(t);long bytes=A()-a;
                t=GetTimestamp();
                for(int k=0;k<64;k++)sum+=(int)view.Cast(bounds,ray).Proof;
                double cost=Ns(t);
                Require(sum==(j+17)*64,"extent");
                if(j>=0)log.WriteLine($"{offset},{extent},{population},{4096+population-1+j%2},{old.Revision},{Capacity(w)},{w.Last.Rescanned},{Coordinates(w)},{bytes},{ns},{cost/64},{sum}");
            }
            Require(old.GetCell(p)==Occupied,"retained");
        }
    }
    static void Lazy(string dir){
        using var log=new StreamWriter(dir+"/lazy.csv");
        log.WriteLine("kind,budget,held,exact,stale,skippedRows");
        foreach(string kind in new[]{"hit","gap","miss"}){
            var w=new OccupancyWorld(Travel.Clip);
            w.Set(new(-64,0,0),Occupied);w.Set(default,kind=="gap"?Nonresident:Occupied);
            w.Set(new(1,0,0),Occupied);
            var held=w.Publish();
            w.Set(new(-64,0,0),Empty);var exact=w.Publish();
            var stale=new OccupancyView(exact){Envelope=held.Envelope};
            GridBounds b=new(new(-80,-16,-16),new(32,16,16));
            VoxelRay ray=new(new(-79.5,kind=="miss"?1.5:.5,.5),new(1,0,0),110);
            for(int budget=0;budget<=24;budget++){
                string Format(OccupancyView v){
                    var r=v.Cast(b,ray,budget:budget);
                    return $"{r.Proof}/{r.Stop}/{r.EarlierGap}/{r.Candidate?.Cell.X}";
                }
                log.WriteLine($"{kind},{budget},{Format(held)},{Format(exact)},{Format(stale)},{w.Last.Rescanned}");
            }
            Require(exact.Cast(b,ray)==stale.Cast(b,ray)&&held.GetCell(new(-64,0,0))==Occupied,"lazy unlimited");
        }
    }
    public static void Run(string[] args){
        string dir=args[0],id=args[1];
        if(id=="Next"){Phases(dir);Lazy(dir);}
        Edits(dir);Extent(dir);Tails(dir);Life(dir);Scale(dir,id);
        Console.WriteLine("PASS "+id);
    }
}
