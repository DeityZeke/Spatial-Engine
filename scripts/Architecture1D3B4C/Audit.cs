using Spatial.Next;
using static Scene;
using static Study;
using static Spatial.Next.PointOccupancy;
using static System.Diagnostics.Stopwatch;

static partial class Audit
{
    static readonly long[] time=new long[8],alloc=new long[8];
    static long start,allocated;
    static bool timing;
    static long A()=>GC.GetAllocatedBytesForCurrentThread();
    static void Begin(){
        Array.Clear(time);Array.Clear(alloc);
        timing=true;allocated=A();start=GetTimestamp();
    }
    public static void Mark(int phase){
        if(!timing)return;
        long end=GetTimestamp(),a=A();
        time[phase]+=end-start;alloc[phase]+=a-allocated;
        start=end;allocated=a;
    }
    static void Phases(string dir){
        using var log=new StreamWriter(dir+"/phases.csv");
        log.WriteLine("shape,size,stage,discover,directory,aggregate,countAndDecision,summary,envelopeCleanup,releaseFirst,total,heapB,scratchB,countB,summaryB");
        foreach(string shape in new[]{"packed","shared","isolated","replace","content","neighbors"}){
            var w=World("Coarse");
            var all=Keys(shape,4096).Select(Cell).ToArray();
            w.SetCells(all,Occupied);w.Publish();
            foreach(int size in new[]{1,32,1024}){
                int repeats=size==1?512:64;
                long[] ticks=new long[8],bytes=new long[8];
                for(int j=-32;j<repeats;j++){
                    Begin();
                    for(int i=0;i<size;i++){
                        var p=all[1+i*3];
                        w.Set(p,j%2==0?(shape=="content"?Nonresident:Empty):Occupied);
                        if(shape=="replace")w.Set(p with {X=p.X+16},j%2==0?Occupied:Empty);
                    }
                    Mark(0);w.Publish();
                    var got=w.Acquire().GetCell(all[1]);Mark(7);timing=false;
                    Require((got==Occupied)==(j%2!=0),"phase");
                    if(j>=0)for(int k=0;k<8;k++){ticks[k]+=time[k];bytes[k]+=alloc[k];}
                }
                string row=string.Join(',',ticks.Select(t=>t*1e9/Frequency/repeats));
                log.WriteLine($"{shape},{size},{row},{ticks.Sum()*1e9/Frequency/repeats},{bytes.Sum()/(double)repeats},{bytes[3]/(double)repeats},{bytes[4]/(double)repeats},{bytes[5]/(double)repeats}");
            }
        }
    }
    static void Events(string dir){
        using var log=new StreamWriter(dir+"/events.csv");
        log.WriteLine("shape,step,n,G,K,P,T,D,same,slotsBefore,slotsAfter,stage,publish,visible,bytes,rescan,copied,g0,g1,g2");
        foreach(string name in new[]{"shared","isolated","swap","strip","diagonal","within","pair","sparseMove","growth"}){
            var w=World("Coarse");
            var keys=new HashSet<GridPoint>();
            var counts=new Dictionary<GridPoint,int>();
            void Tick(int j,GridPoint[] gone,GridPoint[] fresh){
                var old=w.Acquire();
                var before=new Dictionary<GridPoint,bool>();
                foreach(var p in gone){
                    Require(keys.Remove(p),"remove");
                    var g=Floor(p,6);
                    before.TryAdd(g,true);
                    if(--counts[g]==0)counts.Remove(g);
                }
                foreach(var p in fresh){
                    Require(keys.Add(p),"add");
                    var g=Floor(p,6);
                    before.TryAdd(g,counts.ContainsKey(g));
                    counts[g]=counts.GetValueOrDefault(g)+1;
                }
                int flips=before.Count(p=>p.Value!=counts.ContainsKey(p.Key));
                int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2),slots=Slots(w);
                long initial=A(),begin=GetTimestamp();
                foreach(var p in gone)w.Set(Cell(p),Empty);
                foreach(var p in fresh)w.Set(Cell(p),Occupied);
                long st=GetTimestamp();w.Publish();long pub=GetTimestamp();
                var v=w.Acquire();
                var got=v.GetCell(Cell(fresh.Length>0?fresh[0]:gone[0]));
                long end=GetTimestamp(),bytes=A()-initial;
                int g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c;
                Require(got==(fresh.Length>0?Occupied:Empty),"tick");
                bool shared=ReferenceEquals(old.Summary,v.Summary);
                if(flips!=0)Require(!shared,"lost transition");
#if PRIVATE
                Require(shared==(flips==0),"unnecessary copy");
#endif
                if(j%64==0||flips>0&&j%17==0)Verify(v,keys.ToDictionary(k=>k,k=>Occupied),w);
                if(j>=0)log.WriteLine($"{name},{j},{keys.Count},{counts.Count},{w.Last.Roots},{gone.Length+fresh.Length},{before.Count},{flips},{shared},{slots},{Slots(w)},{Delta(st,begin)},{Delta(pub,st)},{Delta(end,begin)},{bytes},{w.Last.Rescanned},{w.Last.Copied},{g0},{g1},{g2}");
            }
            if(name is "shared" or "isolated" or "swap"){
                var pts=Keys(name,4096);
                Tick(-1001,[],pts);
                GridPoint p=pts[2000],q=p with {X=p.X+1};
                for(int i=-256;i<4096;i++){
                    var other=name=="swap"?new[]{q}:Array.Empty<GridPoint>();
                    if(i%2==0)Tick(i,[p],other);else Tick(i,other,[p]);
                }
            }else{
                GridPoint[] prev=[];
                int length=name is "strip" or "diagonal"?2048:256;
                for(int i=-1;i<length;i++){
                    int x=i<1024?i-128:1920-i;
                    GridPoint[] current=name switch{
                        "within"=>Rect(24,1,24,Math.Abs(i)%40),
                        "pair"=>[..Rect(16,1,16,x),..Rect(16,1,16,(1L<<38)+(i/32)*1024-x)],
                        "sparseMove"=>Rect(1,1,128,x).Select(k=>new GridPoint(k.X*64,0,k.Z*64)).ToArray(),
                        "growth"=>Rect(1+Math.Min(i+1,255-i),1,4).Select(k=>new GridPoint(k.X*64,0,k.Z)).ToArray(),
                        _=>Rect(32,1,32,x,0,name=="diagonal"?x:0)
                    };
                    var gone=prev.Except(current).ToArray();var add=current.Except(prev).ToArray();
                    if(gone.Length+add.Length>0)Tick(i,gone,add);
                    prev=current;
                }
            }
        }
    }
    static double Delta(long a,long b)=>(a-b)*1e9/Frequency;
    public static void Run(string[] args){
        string dir=args[0],id=args[1];
        if(id!="Policy"){Phases(dir);Events(dir);Lifetime(dir,id);}
        Traversal(dir,id);Frames(dir,id);
        Console.WriteLine($"PASS {id}");
    }
}
