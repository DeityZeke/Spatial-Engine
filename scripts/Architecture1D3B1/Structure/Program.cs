using Spatial.Next;
using System.Reflection;
using static Spatial.Next.PointOccupancy;

var dest=args.Single();
Directory.CreateDirectory(dest);
using var layouts=new StreamWriter(Path.Combine(dest,"layouts.csv"));
using var data=new StreamWriter(Path.Combine(dest,"work.csv"));
layouts.WriteLine("name,roots,max,weightedMean,boundaryPct,populations");
data.WriteLine("layout,mode,history,action,roots,dirty,partitions,copied,rescanned,summaryCount,slots,replaced,publishB,directoryB,payloadB,extraHeldDirectoryB,extraHeldSummaryEntries,minY,maxY,proof,zeroBudget");
foreach(var (x,y,z) in new[]{(64,1,64),(64,2,32),(16,16,16),(64,16,64),(256,1,256)})
{
    var box=(from i in Enumerable.Range(0,x) from j in Enumerable.Range(0,y)
             from k in Enumerable.Range(0,z) select new GridPoint(i,j,k)).ToArray();
    Study($"{x}x{y}x{z}",box,new(x/2,y/2,z/2));
    if(y==2){
        Study("negative",box.Select(p=>new GridPoint(p.X-x,p.Y-y,p.Z-z)).ToArray(),new(-x/2,-1,-z/2));
        long t=1L<<40;
        Study("translated",box.Select(p=>new GridPoint(p.X+t,p.Y,p.Z-t)).ToArray(),new(t+x/2,1,-t+z/2));
    }
}
var rng=new Random(5831);
var random=new HashSet<GridPoint>{default};
while(random.Count<4096)random.Add(new(rng.Next(-5000,5001),rng.Next(-500,501),rng.Next(-5000,5001)));
Study("sparse",random.ToArray(),default);
Study("line",Enumerable.Range(0,4096).Select(x=>new GridPoint(x,0,0)).ToArray(),new(2048,0,0));
Study("collision",Enumerable.Range(0,4000000).Select(x=>new GridPoint(x,0,0)).Where(p=>Bucket(p)==0).Take(4096).ToArray(),default);

// Independent port of the signed partition mix, checked against all 256 census bins.
static int Bucket(GridPoint p)
{
    static ulong Rotate(ulong v,int n)=>v<<n|v>>(64-n);
    unchecked{
        ulong h=(ulong)p.X*0x9E3779B185EBCA87UL ^ Rotate((ulong)p.Y*0xC2B2AE3D27D4EB4FUL,21)
            ^ Rotate((ulong)p.Z*0x165667B19E3779F9UL,42);
        h=(h^(h>>33))*0xFF51AFD7ED558CCDUL;
        return (byte)(h^(h>>33));
    }
}
static GridPoint Cell(GridPoint p)=>new(p.X*16,p.Y*16,p.Z*16);
static GridPoint Shift(GridPoint p,int a)=>new(p.X+a,p.Y+a,p.Z+a);
static GridBounds Bounds(IEnumerable<GridPoint> set)
{
    var min=new GridPoint(long.MaxValue,long.MaxValue,long.MaxValue);
    var max=new GridPoint(long.MinValue,long.MinValue,long.MinValue);
    foreach(var p in set){
        min=new(Math.Min(min.X,p.X),Math.Min(min.Y,p.Y),Math.Min(min.Z,p.Z));
        max=new(Math.Max(max.X,p.X),Math.Max(max.Y,p.Y),Math.Max(max.Z,p.Z));
    }
    return new(Cell(min),Cell(Shift(max,1)));
}
// Isolated structural inspection only. Clients never need private metadata.
static object? Field(OccupancyView view,string name)=>typeof(OccupancyView)
    .GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(view);
static void Require(bool test,string id){if(!test)throw new Exception(id);}

void Study(string name,GridPoint[] roots,GridPoint middle)
{
    var bounds=Bounds(roots);
    bool Edge(GridPoint p){
        var a=Cell(p);var b=Shift(a,16);
        return a.X==bounds.Min.X||a.Y==bounds.Min.Y||a.Z==bounds.Min.Z||
               b.X==bounds.Max.X||b.Y==bounds.Max.Y||b.Z==bounds.Max.Z;
    }
    var bins=new int[256];
    foreach(var p in roots)bins[Bucket(p)]++;
    layouts.WriteLine($"{name},{roots.Length},{bins.Max()},{bins.Sum(n=>(long)n*n)/(double)roots.Length:F6},{100d*roots.Count(Edge)/roots.Length:F6},{string.Join(' ',bins)}");
    var outside=Shift(new(bounds.Max.X/16,bounds.Max.Y/16,bounds.Max.Z/16),64);
    var corner=roots.First(p=>p.X*16==bounds.Min.X);
    var batch=roots.Where(p=>p!=middle).Take(8).ToArray();
    foreach(var mode in Enum.GetValues<Travel>())
    foreach(bool hold in new[]{false,true})
    {
        var world=new OccupancyWorld(mode);
        foreach(var key in roots)world.Set(Cell(key),Occupied);
        OccupancyView? initial=world.Publish();
        Require(initial.Measure().Population.SequenceEqual(bins),name);
        if(!hold)initial=null;
        var set=roots.ToHashSet();
        var anchor=Cell(middle);
        var second=anchor with { X=anchor.X+1 };
        bool extra=false;
        void Change(string action,GridPoint[] keys,bool add=false)
        {
            var previous=world.Acquire();
            var before=Bounds(set);
            bool presence=keys.Length>0;
            if(presence){
                foreach(var k in keys){
                    Require(add?set.Add(k):set.Remove(k),action);
                    world.Set(Cell(k),add?Occupied:Empty);
                }
            }else if(action=="cancel"){world.Set(anchor,Empty);world.Discard();}
            else if(action=="same")world.Set(anchor,Occupied);
            else{extra=!extra;world.Set(second,extra?Occupied:Empty);}
            var bytes=GC.GetAllocatedBytesForCurrentThread();
            var view=world.Publish();
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            var w=world.Last;
            bool noop=action is "cancel" or "same";
            Require((view==previous)==noop,action);
            var actual=Bounds(set);
            var census=view.Measure();
            var expectedBins=new int[256];
            var groups=new Dictionary<GridPoint,int>();
            foreach(var p in set){
                expectedBins[Bucket(p)]++;
                if(mode==Travel.Coarse){
                    GridPoint group=new(p.X>>6,p.Y>>6,p.Z>>6);
                    groups[group]=groups.GetValueOrDefault(group)+1;
                }
            }
            var dirty=presence?keys:noop?[]:new[]{middle};
            var parts=dirty.Select(Bucket).Distinct().ToArray();
            Require(census.Population.SequenceEqual(expectedBins)&&w.Partitions==parts.Length&&
                w.Copied==parts.Sum(b=>expectedBins[b])&&w.Roots==dirty.Length,"partition");
            bool Touch(GridPoint k){
                var a=Cell(k);var b=Shift(a,16);
                return a.X==before.Min.X||a.Y==before.Min.Y||a.Z==before.Min.Z||
                    b.X==before.Max.X||b.Y==before.Max.Y||b.Z==before.Max.Z;
            }
            int scan=mode!=Travel.Direct&&!add&&keys.Any(Touch)?set.Count:0;
            Require(w.Rescanned==scan && Equals(Field(view,"Envelope"),mode==Travel.Direct?null:actual),"bounds");
            var summary=(Dictionary<GridPoint,int>?)Field(view,"Summary");
            bool replaced=!ReferenceEquals(summary,Field(previous,"Summary"));
            Require(replaced==(presence&&mode==Travel.Coarse)&&
                (summary?.Count??0)==groups.Count&&groups.All(p=>summary![p.Key]==p.Value),"summary");
            long held=0;int heldGroups=0;
            if(initial!=null&&initial!=view){
                var old=(Array)Field(initial,"Rows")!;
                var now=(Array)Field(view,"Rows")!;
                held=old.Length*IntPtr.Size;
                for(int i=0;i<old.Length;i++)
                    if(!ReferenceEquals(old.GetValue(i),now.GetValue(i))) held+=bins[i]*census.EntryBytes;
                if(Field(initial,"Summary") is Dictionary<GridPoint,int> first&&!ReferenceEquals(first,summary))
                    heldGroups=first.Count;
                Require(initial.GetCell(anchor)==Occupied&&initial.GetCell(second)==Empty&&
                    initial.GetCell(Cell(outside))==Empty&&initial.GetCell(Cell(corner))==Occupied,"held");
            }
            Require(view.GetCell(second)==(extra?Occupied:Empty),"same-root edit");
            foreach(var k in keys.Append(middle)){
                var p=Cell(k);
                Require(view.GetCell(p)==(set.Contains(k)?Occupied:Empty),"point");
                var local=new GridBounds(Shift(p,-16),Shift(p,32));
                var ray=new VoxelRay(new(p.X+.25,p.Y+.5,p.Z+.5),new(1,0,0),.5);
                var proof=view.Cast(local,ray);
                Require(proof.Proof==(set.Contains(k)?RayProof.Hit:RayProof.Miss)&&
                    proof==view.Cast(new(Shift(p,-16777216),Shift(p,16777216)),ray),"extent");
                if(initial!=null)Require(initial.Cast(local,ray).Proof==(k==outside?RayProof.Miss:RayProof.Hit),"old ray");
            }
            var probe=Cell(keys.FirstOrDefault(middle));
            GridBounds box=new(Shift(probe,-16),Shift(probe,32));
            VoxelRay r=new(new(probe.X+.25,probe.Y+.5,probe.Z+.5),new(1,0,0),.5);
            var stop=view.Cast(box,r,budget:0).Stop;
            bool inside=probe.X>=actual.Min.X&&probe.X<actual.Max.X&&probe.Y>=actual.Min.Y&&probe.Y<actual.Max.Y&&probe.Z>=actual.Min.Z&&probe.Z<actual.Max.Z;
            Require(stop==(mode!=Travel.Direct&&!inside?QueryStop.Complete:QueryStop.WorkBudget),"budget");
            data.WriteLine($"{name},{mode},{hold},{action},{set.Count},{w.Roots},{w.Partitions},{w.Copied},{w.Rescanned},{groups.Count},{census.SummarySlots},{replaced},{bytes},{census.DirectoryBytes},{census.Payload},{held},{heldGroups},{actual.Min.Y},{actual.Max.Y},{view.Cast(box,r).Proof},{stop}");
        }
        Change("cancel",[]); Change("same",[]); Change("edit",[]); Change("undo",[]);
        Change("central",[middle]); Change("return",[middle],true);
        Change("edge",[corner]); Change("restore",[corner],true);
        Change("batch",batch); Change("refill",batch,true);
        for(int i=0;i<3;i++){Change("add"+i,[outside],true);Change("last"+i,[outside]);}
    }
    Console.WriteLine("PASS "+name);
}
