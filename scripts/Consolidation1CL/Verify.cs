using ChunkLab;
namespace Baseline;
static partial class Program
{
    static IEnumerable<GridPoint> Cube(GridPoint p,int edge)
    {
        for(int z=0;z<edge;z++)
        for(int y=0;y<edge;y++)
        for(int x=0;x<edge;x++)yield return new(p.X+x,p.Y+y,p.Z+z);
    }
    static void Verify()
    {
        foreach(var order in Enum.GetValues<LocalOrder>())
        {
            const long limit=DomainLattice.MaxFinestCoordinateExclusive;
            var indices=new HashSet<int>();
            foreach(var p in Cube(default,16))
            {
                int i=Address.Encode(order,p);
                Check(i>=0&&i<4096&&indices.Add(i)&&Address.Decode(order,i)==p,"mapping");
                if(order==LocalOrder.Morton)Check(i==Address.Lookup(p),"table");
                foreach(long offset in new[]{-limit,-16L,0L,16L,limit-16})
                {
                    var q=new GridPoint(offset+p.X,offset+p.Y,offset+p.Z);
                    Check(Address.Encode(order,q)==i&&ChunkView.Key(q)==new GridPoint(offset/16,offset/16,offset/16),"signed");
                }
            }
            int groups=0;
            foreach(int size in new[]{1,2,4,8,16})
            foreach(var p in Cube(default,16).Where(p=>((p.X|p.Y|p.Z)&(size-1))==0))
            {
                groups++;
                var encoded=Cube(p,size).Select(q=>Address.Encode(order,q)).Order().ToArray();
                if(size==16 || order==LocalOrder.Morton || order==LocalOrder.Nested&&size>=4 || order==LocalOrder.Octants&&size>=8)
                    Check(encoded.SequenceEqual(Enumerable.Range(encoded[0],size*size*size))&&encoded[0]%(size*size*size)==0,"interval");
                if(order==LocalOrder.Nested&&size==4)
                    foreach(var q in Cube(p,4))Check((Address.Encode(order,q)&63)==q.X-p.X+4*(q.Y-p.Y)+16*(q.Z-p.Z),"XYZ");
            }
            var extreme=new ChunkWriter(order);
            foreach(long x in new[]{-limit,limit-1})
            {
                var p=new GridPoint(x,x,x);
                extreme.Set(p,Occupied);Check(extreme.Publish().GetCell(p)==Occupied,"extreme");
            }
            foreach(long x in new[]{-limit-1,limit})
            {
                try{extreme.Set(new(x,0,0),Occupied);throw new InvalidDataException("invalid accepted");}
                catch(ArgumentOutOfRangeException){}
            }
            foreach(var travel in Enum.GetValues<Travel>())Properties(order,travel);
            Log(new{kind="mapping",name=order.ToString(),groups,coordinates=indices.Count});
        }
    }
    static void Properties(LocalOrder order,Travel travel)
    {
        var rng=new Random(71623);
        var w=new ChunkWriter(order,travel);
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
            void Set(GridPoint p,PointOccupancy v){w.Set(p,v);truth[p]=v;}
            rng.Shuffle(cells);
            for(int i=0;i<4096;i++)Set(cells[i],i<n?Occupied:Empty);
            for(int i=0;i<48;i++)Set(RandomPoint(),(PointOccupancy)rng.Next(3));
            if(n is 4095 or 1 or 4096)for(int i=0;i<4096;i++)Set(cells[i],i<n?Occupied:Empty);
            Check(old==w.Acquire(),"invisible");
            var v=w.Publish();
            foreach(var p in truth.Keys)
                Check(old.GetCell(p)==past.GetValueOrDefault(p,Empty)&&v.GetCell(p)==At(p),"version");
            foreach(int size in new[]{4,8,16})
            foreach(var p in cells.Where(p=>((p.X|p.Y|p.Z)&(size-1))==0))
            {
                var all=Cube(p,size).ToArray();
                var list=all.Where(q=>At(q)==Occupied).ToArray();
                bool gap=all.Any(q=>At(q)==Nonresident);
                RegionOccupancy cls=gap?RegionOccupancy.Unresolved:list.Length==0?RegionOccupancy.Empty:
                    list.Length==all.Length?RegionOccupancy.Full:RegionOccupancy.Mixed;
                RegionResult expected=new(cls,gap?QueryStop.Nonresident:QueryStop.Complete);
                Check(v.Classify(p,size)==expected&&v.Inspect(p,size,false)==expected,"class "+order);
                var count=Count(new(default,v),p,size);
                Check(count.n==list.Length&&count.gap==gap,"count");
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
                Check(v.Mask(p)==(bits,gaps),"mask "+order);
            }
            for(int j=0;j<24;j++)
            {
                var ray=new VoxelRay(new(-17,rng.Next(16),rng.Next(16)),new(1,rng.NextDouble()-.5,rng.NextDouble()-.5),48);
                var expected=Oracle(truth,ray);
                Match(v.Cast(Bounds,ray),expected,"random");
                Match(old.Cast(Bounds,ray),Oracle(past,ray),"retained");
                Check(v.Cast(Bounds,ray,RayQuery.Any).Proof==(expected.Candidate.HasValue?RayProof.Hit:expected.Proof),"any");
                var stop=v.Cast(Bounds,ray,budget:0);
                Check(stop.Stop==QueryStop.WorkBudget || expected.Proof==RayProof.Miss,"limit");
            }
        }
    }

    static (int n,bool gap) Count(Observation v,GridPoint p,int size)
    {
        int n=0;bool gap=false;
        for(int z=0;z<size;z+=4)for(int y=0;y<size;y+=4)for(int x=0;x<size;x+=4)
        {
            var a=v.Chunks!.Mask(new(p.X+x,p.Y+y,p.Z+z));
            n+=BitOperations.PopCount(a.bits);
            gap|=a.gaps!=0;
        }
        return(n,gap);
    }
}
