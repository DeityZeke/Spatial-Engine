using Spatial.Next;
using static Scene;
using static Spatial.Next.PointOccupancy;
using System.Reflection;
using System.Security.Cryptography;

static class Proof
{
    static void Verify(OccupancyWorld w,Dictionary<GridPoint,PointOccupancy> cells){
        var v=w.Acquire();
        var keys=cells.Keys;
        var b=Oracle(keys);
        Require(v.Envelope==(v.Mode==Travel.Direct?null:b),"bounds");
        Require(v.Entries().Count()==cells.Count,"membership");
        foreach(var (k,c) in cells)Require(v.GetCell(Cell(k))==c,"cell");
#if SIX || TABLE
        var s=w.support;
        if(v.Mode==Travel.Direct){Require(s.Count==0,"direct");return;}
        Require(s.Count==cells.Count&&s.Bounds==b&&!s.Lost,"writer");
        Span<int> counts=stackalloc int[6];
        foreach(var k in keys){
            int mask=Mask(k,b);
            for(int i=0;i<6;i++)counts[i]+=(mask>>i)&1;
        }
        Require(counts.SequenceEqual([s.X.Low,s.X.High,s.Y.Low,s.Y.High,s.Z.Low,s.Z.High]),"support");
#if TABLE
        if(cells.Count==0)Require(w.maps==null,"release");
        else for(int i=0;i<3;i++){
            var index=i==0?w.maps!.X:i==1?w.maps!.Y:w.maps!.Z;
            int sum=0;
            foreach(var (x,n) in index){
                Require(n>0&&keys.Count(k=>AxisOf(k,i)==x)==n,"map");
                sum+=n;
            }
            Require(sum==keys.Count,"all");
        }
#endif
#endif
    }
    static void Exercise(Travel mode,int steps){
        var w=new OccupancyWorld(mode);
        long h=GridPoint.Limit/16;
        GridPoint[] pts=[new(-1,0,1),default,new(0,1,0),new(0,-1,0),new(1,0,0),new(-1,0,0),
            new(-h,-h,-h),new(h-1,h-1,h-1),new(1L<<38,2,3),new(-(1L<<38),2,3),..Rect(2,1,3,2,0,0)];
        var m=new Dictionary<GridPoint,PointOccupancy>();
        void Put(int i,PointOccupancy value){
            var p=pts[i];
            w.Set(Cell(p),value);
            if(value==Empty)m.Remove(p);else m[p]=value;
        }
        void State(int mask){
            for(int i=0;i<6;i++)Put(i,(mask&1<<i)!=0?Occupied:Empty);
            w.Publish();Verify(w,m);
        }
        for(int a=0;a<64;a++)for(int b=0;b<64;b++){State(a);State(b);}
        var rng=new Random(13451);
        var held=new Queue<(OccupancyView view,GridBounds? box,int i,PointOccupancy state)>();
        for(int t=0;t<steps;t++){
            var old=w.Acquire();
            var prior=new Dictionary<GridPoint,PointOccupancy>(m);
            if(t%113==0)for(int i=0;i<pts.Length;i++)Put(i,Empty);
            else for(int j=rng.Next(1,9);j>0;j--){
                int i=rng.Next(pts.Length);
                var orig=m.GetValueOrDefault(pts[i]);
                Put(i,Occupied);Put(i,rng.Next(4)==0?orig:(PointOccupancy)rng.Next(3));
            }
            var v=w.Publish();
            bool change=prior.Count!=m.Count||prior.Any(p=>m.GetValueOrDefault(p.Key)!=p.Value);
            Require((v!=old)==change&&v.Revision==old.Revision+(change?1:0),"identity");
            Verify(w,m);
            int ix=t%pts.Length;
            held.Enqueue((v,v.Envelope,ix,m.GetValueOrDefault(pts[ix])));
            if(held.Count>32){
                var e=held.Dequeue();
                Require(e.view.Envelope==e.box&&e.view.GetCell(Cell(pts[e.i]))==e.state,"held");
            }
        }
    }
    static void Reject<T>(Action f) where T:Exception{
        try{f();}catch(T){return;}
        throw new InvalidDataException(typeof(T).Name);
    }
    static void Failures(){
        var w=new OccupancyWorld(Travel.Coarse);
        w.Set(default,Occupied);var v=w.Publish();
        w.Set(default,Empty);w.Set(new(16,0,0),Nonresident);
        void Unchanged(){
            Require(w.Pending==2&&v==w.Acquire(),"retry");
            Verify(w,new(){[default]=Occupied});
        }
        Reject<ArgumentOutOfRangeException>(()=>w.SetCells([new(64,0,0),new(GridPoint.Limit,1,1)],Occupied));
        Unchanged();
        var revision=typeof(OccupancyView).GetField("<Revision>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance)!;
        revision.SetValue(v,long.MaxValue);
        Reject<OverflowException>(()=>w.Publish());
        Unchanged();revision.SetValue(v,1L);
        var f=new Faces{Count=int.MaxValue};
        Reject<OverflowException>(()=>f.Add(default));
        var a=new Axis{Low=int.MaxValue};
        Reject<OverflowException>(()=>a.Add(0,false));
        var m=new Maps();m.X[0]=int.MaxValue;
        Reject<OverflowException>(()=>m.Apply(default,1));
#if FAULT
        for(int i=1;i<=2;i++){
            w.FaultAt=i;
            Reject<IOException>(()=>w.Publish());Unchanged();
        }
        w.FaultAt=0;
#endif
        w.Publish();Verify(w,new(){[new(1,0,0)]=Nonresident});
    }
    static void Concurrent(){
        var w=new OccupancyWorld(Travel.Clip);
        GridBounds box=new(new(-128,-16,-16),new(128,16,16));
        VoxelRay ray=new(new(-127,.5,.5),new(1,0,0),255);
        using var sync=new Barrier(3);
        void Meet()=>Require(sync.SignalAndWait(TimeSpan.FromSeconds(10)),"barrier");
        var tasks=Enumerable.Range(0,2).Select(id=>Task.Run(()=>{
            for(int i=0;i<256;i++){
                Meet();
                var v=w.Acquire();var p=new GridPoint(-64,0,0);
                var local=v.Resolve(p);var e=v.Envelope;var c=v.GetCell(p);
                var hit=v.Cast(box,ray,budget:24);
                Meet();Meet();
                Require(v.Envelope==e&&local.GetCell(p)==c&&v.GetCell(p)==c&&v.Cast(box,ray,budget:24)==hit,"held proof");
                Meet();
            }
        })).ToArray();
        for(int i=0;i<256;i++){
            w.Set(default,Occupied);w.Set(new(-64,0,0),i%2==0?Nonresident:Occupied);w.Publish();
            Meet();Meet();
            w.Set(default,Empty);w.Set(new(-64,0,0),Empty);w.Publish();
            w.Set(new(64,0,0),Occupied);w.Publish();w.Set(new(64,0,0),Empty);
            Meet();Meet();
        }
        Task.WaitAll(tasks);
    }
    static void Rays(Travel mode){
        using var data=new MemoryStream();
        using var dest=new BinaryWriter(data);
        int n=0;
        foreach(long x in new[]{0L,1L<<42,-(1L<<42),GridPoint.Limit-128,-GridPoint.Limit+128}){
            var w=new OccupancyWorld(mode);
            GridBounds box=new(new(x-128,-128,-128),new(x+128,128,128));
            VoxelRay[] rays=[
                new(new(x-80,.5,.5),new(1,0,0),200),new(new(x+80,0,0),new(-1,-0.0,0),200),
                new(new(x-64,-64,-64),new(1,1,1),160),new(new(x-64,0,-64),new(1,0,1),160),
                new(new(x,-double.Epsilon,0),new(1,0,0),64),new(new(x,0,0),new(-1,0,0),32),
                new(new(x-32,7,0),new(1,0,0),128),new(new(x-80,0,0),new(1,0,0),80),
                new(new(Math.BitDecrement((double)x),.5,.5),new(1,0,0),128),
                new(new(Math.BitIncrement((double)x),.5,.5),new(1,0,0),128),
                new(new(x-65,.5,.5),new(-1,0,0),48),new(new(x-48,.5,.5),new(1,0,0),112),
                new(new(x,16,0),new(0,-1,0),128),new(new(x-80,16,0),new(1,0,0),200)];
            foreach(var (dx,state) in new[]{(0,Occupied),(-64,Occupied),(-32,Nonresident),(-64,Empty),(-32,Empty),(0,Empty)}){
                w.Set(new(x+dx,0,0),state);
                var v=w.Publish();
                foreach(var r in rays)foreach(var kind in Enum.GetValues<RayQuery>())foreach(int depth in new[]{0,3,4})
                for(int j=0;j<=81;j++){
                    var h=v.Cast(box,r,kind,j==81?long.MaxValue:j,depth);
                    dest.Write((byte)h.Proof);dest.Write((byte)h.Stop);dest.Write((byte)h.EarlierGap);
                    dest.Write(h.Candidate.HasValue);
                    if(h.Candidate is {} c){
                        dest.Write(c.Cell.X);dest.Write(c.Cell.Y);dest.Write(c.Cell.Z);
                        dest.Write(c.Interval.Enter);dest.Write(c.Interval.Exit);
                    }
                    n++;
                }
            }
        }
        Console.WriteLine($"TRACE {mode} {n} {Convert.ToHexString(SHA256.HashData(data.ToArray()))}");
    }
    static void Stale(){
        var w=new OccupancyWorld(Travel.Clip);
        w.Set(new(-64,0,0),Occupied);w.Set(default,Occupied);var old=w.Publish();
        w.Set(new(-64,0,0),Empty);var v=w.Publish();
        var stale=new OccupancyView(v){Envelope=old.Envelope};
        GridBounds b=new(new(-80,-16,-16),new(32,16,16));
        VoxelRay r=new(new(-79.5,.5,.5),new(1,0,0),110);
        Require(v.Cast(b,r,budget:2).Proof==RayProof.Hit&&stale.Cast(b,r,budget:2).Stop==QueryStop.WorkBudget
            &&v.Cast(b,r)==stale.Cast(b,r)&&stale.Cast(b,r,budget:6)==v.Cast(b,r),"budget witness");
        Console.WriteLine("STALE exact Hit@2 stale WorkBudget@2 Hit@6");
    }
    static void Main(string[] args){
#if DETAIL
        Details.Run(args);
#else
        Failures();
        if(args.Length!=0){Console.WriteLine("PASS fault retry");return;}
        Original.Run([]);Original.Run(["concurrent"]);
        Concurrent();Stale();
        foreach(var mode in Enum.GetValues<Travel>()){
            Exercise(mode,mode==Travel.Clip?100000:1000);
            Rays(mode);
        }
        Console.WriteLine("PASS 4096 directed transitions per mode, 100000 Clip batches, failures and held readers");
#endif
    }
}
