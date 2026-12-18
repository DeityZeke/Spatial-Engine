using N=Spatial.Next;
namespace Baseline;
static partial class Program
{
    static void Rays(){
        foreach(int n in new[]{16,64,256,4096,65536})
        foreach(var shape in n==16?new[]{"gap","approach","oblique","door","dense","unknown"}:new[]{"gap","approach"}){
            var scene=shape+n;
            var ray=new VoxelRay(new(0,.5,.5),shape=="oblique"?new(1,.07,.13):new(1,0,0),n+1);
            var native=ToNext(ray);
            BrickRayResult? gold=null;
            foreach(string m in Orders)
            foreach(var mode in m is "Next" or "F2"?Enum.GetValues<Ordinary.Travel>():[Ordinary.Travel.Direct]){
                var w=new Owner(m,mode);
                if(shape!="approach")w.Set(new(0,2,0),Occupied);
                if(shape=="unknown"){
                    if(m=="F0")w.Set(new(4,0,0),Nonresident);
                    else foreach(var p in Cube(new(4,0,0),4))w.Set(p,Nonresident);
                }
                if(shape=="dense")foreach(var p in Cube(new(4,0,0),8))w.Set(p,Occupied);
                if(shape=="door")for(int i=1;i<8;i++)w.Set(new(8,i,0),Occupied);
                w.Set(shape=="oblique"?new(16,1,2):new(n,0,0),Occupied);
                var v=w.Read(true);
                var actual=v.Cast(ray);gold??=actual;
                Check(actual.Proof==gold.Value.Proof&&actual.Candidate==gold.Value.Candidate&&actual.Stop==gold.Value.Stop,scene+m);
                string label=mode==0?m:m+mode;
                Log(new{kind="ray",scene,label,actual});
                foreach(var query in n==16?new[]{RayQuery.Closest,RayQuery.Any}:[RayQuery.Closest]){
                    if(query==RayQuery.Any&&m=="F3")continue;
                    Timed(scene,label,query.ToString(),1,v.Native!=null?()=>(int)v.Native.Cast(World,native,(N.RayQuery)query).Proof:
                        v.View!=null?()=>(int)v.View.Cast(Bounds,ray,query).Proof:()=>(int)v.Cast(ray,query).Proof,true);
                }
            }
        }
    }

    static void Index(){
        foreach(var m in new[]{"Next","F2"})
        foreach(var mode in Enum.GetValues<Ordinary.Travel>()){
            foreach(var scene in new[]{"neutral","outer","interior"}){
                var w=Roots(m,4096,mode:mode);
                bool add=false;
                GridPoint p=scene switch{"neutral"=>new(1,0,0),"outer"=>new(81920,0,0),_=>new(2048,16,0)};
                long Change(){
                    w.Set(p,(add=!add)?Occupied:Empty);
                    return w.Read(true).Revision;
                }
                Change();Change();
                Log(new{kind="maintenance",m,scene,mode,scanned=w.Native?.Last.Rescanned??w.Writer!.Last.Rescanned,slots=w.Native?.Acquire().Measure().SummarySlots??w.Writer!.Acquire().Measure().SummarySlots});
                Timed(scene,m+mode,"visible",1,Change,true);
            }
        }
    }

    static void Extent(){
        foreach(var mode in Enum.GetValues<N.Travel>()){
            var w=new N.OccupancyWorld(mode);
            w.Set(new(0,1,0),N.PointOccupancy.Occupied);
            w.Set(new(1048576,0,0),N.PointOccupancy.Occupied);
            var v=w.Publish();
            foreach(long n in new[]{2097152,1L<<35}){
                var box=new N.GridBounds(new(-n,-16,-16),new(n,16,16));
                var ray=new N.VoxelRay(new(0,.5,.5),new(1,0,0),1048577);
                Check(v.Cast(box,ray).Candidate?.Cell.X==1048576,"million");
                long start=Now();
                for(int i=0;i<16;i++)sink+=(int)v.Cast(box,ray).Proof;
                Log(new{kind="million",mode,n,ticks=Now()-start,stats=v.Measure()});
            }
        }
        foreach(var depth in new[]{4,6,8,20}){
            int size=1<<depth;
            var lattice=new DomainLattice(depth,depth,depth,depth);
            var u=new OccupancyWorld(lattice,OccupancyProfile.Uniform);
            var key=lattice.ResolveFinest(default,0);
            long start=Now(),b=Bytes();
            u.StageRegion(key,OccupancyAuthority.Occupied);
            var full=u.Publish();
            u.StageCell(default,false);u.StageCell(new(size-1,0,0),false);
            var cut=u.Publish();
            u.StageRegion(key,OccupancyAuthority.Occupied);
            var restored=u.Publish();
            var ticks=Now()-start;var allocation=Bytes()-b;
            Check(full.GetCell(default)==Occupied&&cut.GetCell(default)==Empty&&cut.GetCell(new(size-1,0,0))==Empty&&
                  restored.Classify(key).Occupancy==RegionOccupancy.Full,"uniform");
            // A bounded exterior consumer owns a single known background cube and a difference mask.
            var diff=new N.OccupancyWorld();
            b=Bytes();start=Now();
            diff.Set(default,N.PointOccupancy.Occupied);diff.Set(new(size-1,0,0),N.PointOccupancy.Occupied);
            var exceptions=diff.Publish();
            diff.Set(default,N.PointOccupancy.Empty);diff.Set(new(size-1,0,0),N.PointOccupancy.Empty);
            var cleared=diff.Publish();
            long delta=Bytes()-b,elapsed=Now()-start;
            bool Read(N.GridPoint p,bool basis)=>basis^(exceptions.GetCell(p)==N.PointOccupancy.Occupied);
            Check(!Read(default,true)&&Read(new(size-1,0,0),false)&&Read(new(2,2,2),true)&&cleared.Measure().Regions==0,"background");
            Log(new{kind="uniform",size,ticks,allocation,delta,elapsed,roots=exceptions.Measure().Regions});
            if(depth>8)continue;
            var next=new N.OccupancyWorld();b=Bytes();start=Now();
            for(int z=0;z<size;z+=16)for(int y=0;y<size;y+=16)for(int x=0;x<size;x+=16)
                next.Replace(new(x,y,z),16,N.PointOccupancy.Occupied);
            var packed=next.Publish();
            next.Set(default,N.PointOccupancy.Empty);next.Set(new(size-1,0,0),N.PointOccupancy.Empty);
            var holes=next.Publish();
            next.Set(default,N.PointOccupancy.Occupied);next.Set(new(size-1,0,0),N.PointOccupancy.Occupied);
            var final=next.Publish();
            long traffic=Bytes()-b;
            Check(holes.GetCell(default)==N.PointOccupancy.Empty&&final.GetCell(default)==N.PointOccupancy.Occupied,"ordinary");
            Log(new{kind="tiles",size,ticks=Now()-start,traffic,roots=packed.Measure().Regions,payload=packed.Measure().Payload});
        }
    }
}
