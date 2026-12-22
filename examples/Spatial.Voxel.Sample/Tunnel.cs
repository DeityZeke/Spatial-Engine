using Spatial.Next;
using static Spatial.Next.PointOccupancy;

// An independent sparse map keeps old states by copying. Absence means known air.
public static class Tunnel
{
    public static long Run(long origin, Action<string>? trace = null)
    {
        var world = new OccupancyWorld();
        var map = new Dictionary<GridPoint, PointOccupancy>();
        GridPoint P(int x, int y, int z) => new(origin+x,y,z);
        var bounds = new GridBounds(P(-32,-16,-16), P(32,16,16));
        var ray = new VoxelRay(new(origin-19.5,1.5,.5), new(1,0,0), 40);
        void Put(int x, int y, int z, PointOccupancy state)
        {
            var p = P(x,y,z);
            world.Set(p,state);
            map[p] = state;
        }
        for (int x=-21; x<=21; x++)
        for (int z=-4; z<=4; z++)
        {
            Put(x,-1,z,Occupied);
            if (Math.Abs(z)>2) continue;
            for (int y=0; y<=3; y++)
                if (Math.Abs(z)==2 || y==3 || x==0) Put(x,y,z,Occupied);
        }
        Put(-1,1,1,Nonresident);
        var closed = world.Publish();
        var initial = new Dictionary<GridPoint,PointOccupancy>(map);
        long result = Check(closed, initial, "blocked", RayProof.Hit);
        Put(0,1,0,Empty);
        var open = world.Publish();
        var through = new Dictionary<GridPoint,PointOccupancy>(map);
        result += Check(open, through, "open", RayProof.Miss);
        result += Check(closed, initial, "held", RayProof.Hit);

        world.Replace(P(-2,0,-2),4,Empty);
        world.Discard();
        if (world.Publish()!=open) throw new InvalidDataException("discard");
        GridPoint[] batch = [P(0,1,0),P(-1,0,0),P(1,0,0)];
        world.SetCells(batch,Occupied);
        foreach (var p in batch) map[p]=Occupied;
        var restored = world.Publish();
        result += Check(restored, map, "reclosed", RayProof.Hit);
        return result + Check(open, through, "held-open", RayProof.Miss);

        long Check(OccupancyView view, Dictionary<GridPoint,PointOccupancy> expected, string stage, RayProof proof)
        {
            var hit = view.Cast(bounds,ray);
            var xHit = Enumerable.Range(-20,40).Where(x => expected.GetValueOrDefault(P(x,1,0))==Occupied)
                .Select(x => (GridPoint?)P(x,1,0)).FirstOrDefault();
            if (hit.Proof!=proof || hit.Candidate?.Cell!=xHit) throw new InvalidDataException(stage);
            long sum=0;
            foreach (var p in new[] {P(-16,0,0), P(-17,0,-1), P(-2,0,-1), P(0,0,0)})
            {
                var (bits,gaps)=view.Mask(p);
                for (int i=0; i<64; i++)
                {
                    var cell=new GridPoint(p.X+i%4,p.Y+i/4%4,p.Z+i/16);
                    var state=expected.GetValueOrDefault(cell);
                    if (view.GetCell(cell)!=state || ((bits>>i&1)!=0)!=(state==Occupied) ||
                        ((gaps>>i&1)!=0)!=(state==Nonresident)) throw new InvalidDataException("mask");
                    sum+=i*(int)state;
                }
            }
            if (trace!=null)
            {
                string row=string.Concat(Enumerable.Range(-20,40).Select(x =>
                    view.GetCell(P(x,1,0)) switch { Occupied=>'#', Nonresident=>'?', _=>'.' }));
                trace($"section {origin} {stage} {view.Revision} {hit.Proof} {row} side={view.GetCell(P(-1,1,1))}");
            }
            return sum;
        }
    }
}
