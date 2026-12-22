using Spatial.Next;
using static Study;
using static Scene;
using static Spatial.Next.PointOccupancy;
using System.Security.Cryptography;

static class Check
{
    static void History(){
        var w=World("Coarse");
        long h=GridPoint.Limit/16;
        GridPoint[] points=[new(-1,0,0),new(-64,0,0),default,new(1,0,0),new(64,0,0),new(256,0,0),
            new(-h,-h,-h),new(h-1,h-1,h-1),new(-65,-1,0),new(63,0,0),new(255,0,0),new(0,-65,64)];
        var held=new Queue<(OccupancyView v,Dictionary<GridPoint,PointOccupancy> keys,RayResult result)>();
        var rng=new Random(8701);
        var keys=new Dictionary<GridPoint,PointOccupancy>();
        var ray=Along(-1024,6500);
        void Set(int i,PointOccupancy state){
            var k=points[i];w.Set(Cell(k),state);
            if(state==Empty)keys.Remove(k);else keys[k]=state;
        }
        void Publish(Dictionary<GridPoint,PointOccupancy> old){
            var previous=w.Acquire();
            bool change=old.Count!=keys.Count||old.Any(p=>keys.GetValueOrDefault(p.Key)!=p.Value);
            var v=w.Publish();
            Require((v!=previous)==change&&v.Revision==previous.Revision+(change?1:0),"revision");
            Verify(v,keys,w);
            var groups=keys.Keys.Select(k=>Floor(k,6)).ToHashSet();
            bool stable=groups.SetEquals(old.Keys.Select(k=>Floor(k,6)));
            if(!stable)Require(!ReferenceEquals(v.Summary,previous.Summary),"stale");
#if PRIVATE
            if(stable)Require(ReferenceEquals(v.Summary,previous.Summary),"sharing");
#endif
            held.Enqueue((v,new(keys),v.Cast(All,ray,budget:24)));
            if(held.Count>32){
                var h=held.Dequeue();Verify(h.v,h.keys);
                Require(h.result==h.v.Cast(All,ray,budget:24),"retained proof");
            }
        }
        void State(int bits){
            var old=new Dictionary<GridPoint,PointOccupancy>(keys);
            for(int j=0;j<6;j++)Set(j,(bits&(1<<j))==0?Empty:j==2?Nonresident:Occupied);
            Publish(old);
        }
        for(int i=0;i<64;i++)for(int j=0;j<64;j++){State(i);State(j);}
        for(int t=0;t<100000;t++){
            var old=new Dictionary<GridPoint,PointOccupancy>(keys);
            if(t%79==0)for(int i=0;i<points.Length;i++)Set(i,Empty);
            else for(int j=rng.Next(1,7);j>0;j--){
                int i=rng.Next(points.Length);
                Set(i,Nonresident);Set(i,(PointOccupancy)rng.Next(3));
            }
            if(t%37==0){w.Discard();keys=new(old);}
            Publish(old);
        }
        foreach(string layout in new[]{"collision","neighbors","packed"}){
            w=World("Coarse");
            var k=Keys(layout,layout=="packed"?262144:4096);
            var expected=k.ToDictionary(p=>p,p=>Occupied);
            w.SetCells(k.Select(Cell).ToArray(),Occupied);
            var full=w.Publish();Verify(full,expected,w);
            w.SetCells(k.Reverse().Select(Cell).ToArray(),Nonresident);var gaps=w.Publish();
            Require(ReferenceEquals(full.Summary,gaps.Summary),"coverage only");
            w.SetCells(k.Select(Cell).ToArray(),Empty);Verify(w.Publish(),new(),w);
            Verify(full,expected);Verify(gaps,k.ToDictionary(p=>p,p=>Nonresident));
            w.SetCells(k.Reverse().Select(Cell).ToArray(),Occupied);Verify(w.Publish(),expected,w);
        }
    }
    static void ParallelReaders(){
        var w=World("Coarse");
        using var barrier=new Barrier(3);
        void Wait()=>Require(barrier.SignalAndWait(TimeSpan.FromSeconds(12)),"reader");
        var readers=Enumerable.Range(0,2).Select(i=>Task.Run(()=>{
            for(int j=0;j<160;j++){
                Wait();var v=w.Acquire();
                var p=new GridPoint(j*4096L,0,0);
                var local=v.Resolve(p);var ray=Along(p.X-16,64);
                var result=v.Cast(All,ray);var old=v.Summary;
                Wait();Wait();
                Require(v.Has(Floor(p.Root,6))&&local.GetCell(p)==(j%2==0?Nonresident:Occupied)&&
                    old==v.Summary&&v.Cast(All,ray)==result&&w.Acquire().Envelope==null,"barrier proof");
                Wait();
            }
        })).ToArray();
        for(int j=0;j<160;j++){
            GridPoint p=new(j*4096L,0,0);
            w.Set(p,j%2==0?Nonresident:Occupied);w.Publish();
            Wait();Wait();w.Set(p,Empty);w.Publish();Wait();Wait();
        }
        Task.WaitAll(readers);
    }
    static void Trace(string variant){
        using var stream=new MemoryStream();
        using var f=new BinaryWriter(stream);
        int n=0;
        foreach(long o in new[]{0L,1L<<42,-(1L<<42)}){
            var w=World(variant);
            w.Set(new(o-4096,0,0),Occupied);w.Set(new(o+4096,0,0),Occupied);
            w.Set(new(o,0,0),Nonresident);w.Set(new(o+1024,0,0),Occupied);
            w.Set(new(o-1024,-1024,-1024),Occupied);
            var held=w.Publish();
            w.Set(new(o,0,0),Empty);w.Set(new(o+1024,0,0),Empty);var now=w.Publish();
            VoxelRay[] rays=[Along(o-4095,9500),Along(o-1024,7200),Along(o-1024,7200,-double.Epsilon),
                Along(Math.BitDecrement((double)o),2300),Along(Math.BitIncrement((double)o),2300),
                new(new(o+4096,.5,.5),new(-1,-0d,0),8500),new(new(o-2048,-2048,-2048),new(1,1,1),6000),
                new(new(o-4096,0,0),new(1,0,0),9000),new(new(o,0,0),new(-1,0,0),9000),
                new(new(o-4096,-1024,0),new(4,1,0),2800)];
            foreach(var v in new[]{held,now})foreach(var r in rays)foreach(var q in Enum.GetValues<RayQuery>())
            foreach(int depth in new[]{0,3,4})for(int j=0;j<=601;j++){
                var h=v.Cast(All,r,q,j==601?long.MaxValue:j,depth);
                f.Write((byte)h.Proof);f.Write((byte)h.Stop);f.Write((byte)h.EarlierGap);f.Write(h.Candidate.HasValue);
                if(h.Candidate is {} c){
                    f.Write(c.Cell.X);f.Write(c.Cell.Y);f.Write(c.Cell.Z);
                    f.Write(c.Interval.Enter);f.Write(c.Interval.Exit);
                }
                n++;
            }
        }
        Console.WriteLine($"GROUP {n} {Convert.ToHexString(SHA256.HashData(stream.ToArray()))}");
    }
#if FAULT
    static void Fault(){
        foreach(int point in new[]{1,2,3,4}){
#if !PRIVATE
            if(point==3)continue;
#endif
            var w=World("Coarse");
            w.Set(default,Occupied);var old=w.Publish();
            w.Set(default,Empty);w.Set(new(4096,0,0),Nonresident);
            w.FaultAt=point;
            try{w.Publish();throw new InvalidDataException("missed fault");}
            catch(Exception e)when(point<3?e is IOException:e is OutOfMemoryException){}
            Require(old==w.Acquire()&&w.Pending==2,"failure");
            Verify(old,new(){[default]=Occupied},w);
            w.FaultAt=0;Verify(w.Publish(),new(){[new(256,0,0)]=Nonresident},w);
        }
#if PRIVATE
        var limit=World("Coarse");limit.Set(default,Occupied);var held=limit.Publish();
        limit.counts![default]=int.MaxValue;limit.Set(new(16,0,0),Occupied);
        try{limit.Publish();throw new InvalidDataException("unchecked");}catch(OverflowException){}
        Verify(held,new(){[default]=Occupied},limit);
        Verify(limit.Publish(),new(){[default]=Occupied,[new(1,0,0)]=Occupied},limit);
#endif
    }
#endif
    static void Main(string[] args){
#if AUDIT
        Audit.Run(args);
#elif FAULT
        Proof.Run(["fault"]);Fault();Console.WriteLine("PASS summary failure retry");
#else
        Proof.Run([]);History();ParallelReaders();Trace("Coarse");
        Console.WriteLine("PASS counts, masks, 4096 transitions, 100000 batches, full group and held readers");
#if POLICY
        Trace("Logical");Geometry.Validate();
#endif
#endif
    }
}
