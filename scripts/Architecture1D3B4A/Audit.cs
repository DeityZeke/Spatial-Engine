using Spatial.Next;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Row=Spatial.Next.OccupancyView.Row;
using static Spatial.Next.PointOccupancy;

static partial class Audit
{
    static void Check(bool ok,string what){if(!ok)throw new InvalidDataException(what);}
    static uint Bin(GridPoint p)=>(uint)OccupancyView.Partition(p);
    static Row[]? Leaf(OccupancyView v,int k){
#if SEG
        return v.Rows[k/OccupancyView.Width]?[k%OccupancyView.Width];
#else
        return v.Rows[k];
#endif
    }
    static int Bins(OccupancyView v){
#if SEG
        return v.Rows.Length*v.Rows.Length;
#else
        return v.Rows.Length;
#endif
    }
    static void History(){
        var rng=new Random(19261);
        var keys=Layouts.Make("collision",4096).Concat(Layouts.Make("edges",128)).Select(Layouts.Cell).ToArray();
        // Deliberately independent ownership, no Block or spatial addressing in the oracle.
        foreach(var mode in Enum.GetValues<Travel>()){
            var w=new OccupancyWorld(mode);
            var cells=new Dictionary<GridPoint,PointOccupancy>();
            var old=new Queue<(OccupancyView,Dictionary<GridPoint,PointOccupancy>)>();
            for(int step=0;step<260;step++){
                var before=w.Acquire();
                var next=new Dictionary<GridPoint,PointOccupancy>(cells);
                for(int i=0;i<32;i++){
                    var p=keys[rng.Next(keys.Length)];
                    var state=(PointOccupancy)rng.Next(3);
                    w.Set(p,Occupied);w.Set(p,state);
                    if(state==Empty)next.Remove(p);else next[p]=state;
                }
                int pending=w.Pending;
                try{w.SetCells([new(1,2,3),new(GridPoint.Limit,0,0)],Occupied);throw new Exception("accepted");}
                catch(ArgumentOutOfRangeException){Check(w.Pending==pending,"preflight");}
                if(step%11==0){w.Discard();next=cells;}
                var view=w.Publish();
                bool changed=next.Count!=cells.Count||next.Any(p=>cells.GetValueOrDefault(p.Key)!=p.Value);
                Check(view.Revision==before.Revision+(changed?1:0)&&(view!=before)==changed,"revision");
                cells=next;
                old.Enqueue((view,cells));
                if(old.Count>8)old.Dequeue();
                foreach(var (snapshot,map) in old){
                    foreach(var p in keys)Check(snapshot.GetCell(p)==map.GetValueOrDefault(p),"historical point");
                }
                Check(view.Entries().Count()==cells.Count,"enumerate");
            }
            foreach(var p in keys)w.Set(p,Empty);
            var air=w.Publish();
            Check(!air.Entries().Any()&&air.Measure().DirectoryBytes==air.Rows.Length*IntPtr.Size,"shrink");
        }
        Console.WriteLine("PASS independent mixed dictionary, full shrink, cancelled writes, atomic invalid batch, 8 generations");
    }

    static long Alloc()=>GC.GetAllocatedBytesForCurrentThread();
    static long Now()=>Stopwatch.GetTimestamp();
    static double Ns(long t)=>Stopwatch.GetElapsedTime(t).TotalNanoseconds;
    static long Align(long n)=>(n+7)&~7L;
    static void Shape(){
        foreach(int n in new[]{0,1,256,1769,1770,1771,4096}){
            long start=Alloc();
            var a=new Row[n];
            long used=Alloc()-start;
            Console.WriteLine($"Row length={n} bytes={used} gen={GC.GetGeneration(a)}");
            Check(used==24+48L*n,"layout");
            GC.KeepAlive(a);
        }
        Console.WriteLine($"row={Unsafe.SizeOf<Row>()} block={Unsafe.SizeOf<Block>()} reference={IntPtr.Size}");
    }
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="data")]
    static extern ref Array? Data(ref Block b);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="unknown")]
    static extern ref ulong[]? Gaps(ref Block b);

    // Counts arrays by object identity across retained generations. No dictionary/summary storage here.
    sealed class Ledger
    {
        public readonly HashSet<Array> arrays=new(ReferenceEqualityComparer.Instance);
        public long bytes,refs,rows,payload,gaps,shared;
        bool Add(Array a,long size){
            if(!arrays.Add(a)){shared+=size;return false;}
            bytes+=size;
            return true;
        }
        public void Include(OccupancyView view){
            void Index(Array a){if(Add(a,24+8L*a.Length))refs+=a.Length;}
            Index(view.Rows);
#if SEG
            foreach(var segment in view.Rows)if(segment!=null)Index(segment);
#endif
            for(int i=0;i<Bins(view);i++){
                var page=Leaf(view,i);
                if(page==null)continue;
                if(Add(page,24+48L*page.Length))rows+=page.Length;
                foreach(ref readonly var r in page.AsSpan()){
                    var block=r.Value;
                    if(Data(ref block) is Array data&&Add(data,24+Align(block.Bytes)))payload+=block.Bytes;
                    if(Gaps(ref block) is Array unknown&&Add(unknown,536))gaps+=512;
                }
            }
        }
    }
    static void Main(string[] args){
        if(args.Length==0){Shape();History();return;}
        Directory.CreateDirectory(args[0]);
        Measure(args[0]);
    }
    static partial void Measure(string dest);
}
