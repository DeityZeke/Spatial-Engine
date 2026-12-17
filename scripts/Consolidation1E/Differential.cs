using Tuned;
namespace Baseline;
static partial class Program
{
    static void Differential()
    {
        foreach(var p in Enum.GetValues<Packing>())foreach(var mode in Enum.GetValues<Discovery>())Properties(p,mode);
        // Every offset about signed faces, edges and corners. Mix dense, uniform, hole and unknown support.
        foreach(int seam in new[]{-16,0,16}){
            var owner=new Writer();
            var map=new Dictionary<GridPoint,PointOccupancy>();
            foreach(var p in Cube(new(seam-8,seam-8,seam-8),16)){
                var state=p.X>=seam?(p.Z>=seam?Occupied:Empty):p.Y>=seam?
                    ((p.X+p.Z)%3==0?Nonresident:Occupied):((p.X+p.Y+p.Z)%2==0?Occupied:Empty);
                owner.Set(p,state);map[p]=state;
            }
            var view=owner.Publish();
            foreach(var p in Cube(new(seam-4,seam-4,seam-4),8)){
                var b=view.Mask(p);int j=0;
                foreach(var q in Cube(p,4)){
                    Check(((b.OccupiedBits>>j)&1)==(map[q]==Occupied?1UL:0)&&
                        ((b.KnownBits>>j)&1)==(map[q]==Nonresident?0UL:1),"seam coverage");j++;
                }
            }
        }
        Log(new{kind="properties",modes=6,transitions=11,rays=1584,seamMasks=1536});
    }
    static void Properties(Packing order,Discovery travel)
    {
        var rng=new Random(71623);
        var w=new Writer(order,travel);
        var truth=new Dictionary<GridPoint,PointOccupancy>();
        GridPoint origin=new(-16,0,0);
        var cells=Cube(origin,16).ToArray();
        var dst=new GridPoint[4096];
        GridPoint RandomPoint()=>new(rng.Next(-19,3),rng.Next(-3,18),rng.Next(-3,18));
        foreach(int n in new[]{1,64,255,256,3841,4095,4096,4094,2048,254,0})
        {
            var old=w.Acquire();
            var past=new Dictionary<GridPoint,PointOccupancy>(truth);
            PointOccupancy At(GridPoint p)=>truth.GetValueOrDefault(p,Empty);
            void Set(GridPoint p,PointOccupancy v){w.SetOne(p,v);truth[p]=v;}
            rng.Shuffle(cells);
            for(int i=0;i<4096;i++)Set(cells[i],i<n?Occupied:Empty);
            for(int i=0;i<48;i++)Set(RandomPoint(),(PointOccupancy)rng.Next(3));
            if(n is 4095 or 1 or 4096)for(int i=0;i<4096;i++)Set(cells[i],i<n?Occupied:Empty);
            Check(old==w.Acquire(),"invisible");
            var v=w.PublishLocal();
            foreach(var p in truth.Keys)
                Check(old.GetCell(p)==past.GetValueOrDefault(p,Empty)&&v.GetCell(p)==At(p),"version");
            foreach(int size in new[]{1,2,4,8,16})
            foreach(var p in cells.Where(p=>((p.X|p.Y|p.Z)&(size-1))==0))
            {
                var all=Cube(p,size).ToArray();
                var list=all.Where(q=>At(q)==Occupied).ToArray();
                bool gap=all.Any(q=>At(q)==Nonresident);
                RegionOccupancy cls=gap?RegionOccupancy.Unresolved:list.Length==0?RegionOccupancy.Empty:
                    list.Length==all.Length?RegionOccupancy.Full:RegionOccupancy.Mixed;
                RegionResult expected=new(cls,gap?QueryStop.Nonresident:QueryStop.Complete);
                Check(v.Classify(p,size)==expected,"class "+order);
                Check(v.Presence(p,size)==(list.Length>0?Occupied:gap?Nonresident:Empty),"presence");
                var count=v.Count(p,size);
                Check(count.Count==list.Length&&count.Gap==gap,"count");
                foreach(int cap in new[]{0,7,4096})
                {
                    var result=v.Copy(p,dst.AsSpan(0,cap),size);
                    int reached=cap>=list.Length?all.Length:(Array.IndexOf(all,list[cap])/size+1)*size;
                    Check(result.Stop==(cap<list.Length?OccupancyRegionStop.OutputCapacity:OccupancyRegionStop.Complete)&&
                        dst.AsSpan(0,result.Written).SequenceEqual(list.Take(cap).ToArray())&&
                        result.SawUnavailable==all.Take(reached).Any(q=>At(q)==Nonresident),"ordered copy");
                }
            }
            foreach(var p in Enumerable.Range(0,120).Select(_=>RandomPoint()).Concat(cells.Where(p=>((p.X|p.Y|p.Z)&3)==0)))
            {
                ulong bits=0,gaps=0;int j=0;
                foreach(var q in Cube(p,4)){
                    if(At(q)==Occupied)bits|=1UL<<j;
                    if(At(q)==Nonresident)gaps|=1UL<<j;
                    j++;
                }
                Check(v.Mask(p)==new Brick(bits,~gaps),"mask "+order);
            }
            for(int j=0;j<24;j++)
            {
                var ray=new VoxelRay(new(-17,rng.Next(16),rng.Next(16)),new(1,rng.NextDouble()-.5,rng.NextDouble()-.5),48);
                var expected=Oracle(truth,ray);
                Match(Observation.Adapt(v.Cast(Bounds,ray)),expected,"random");
                Match(Observation.Adapt(old.Cast(Bounds,ray)),Oracle(past,ray),"retained");
                Check(v.Cast(Bounds,ray,RayQuery.Any).Proof==(expected.Candidate.HasValue?RayProof.Hit:expected.Proof),"any");
                var stop=v.Cast(Bounds,ray,budget:0);
                Check(stop.Stop==QueryStop.WorkBudget || expected.Proof==RayProof.Miss,"limit");
            }
        }
    }

}
