using Spatial.Next;
using static Spatial.Next.PointOccupancy;
using static Scene;

static class Replay
{
    static void Main(string[] args){
        using var file=new StreamWriter(args[0]);
        file.WriteLine("layout,mode,action,roots,dirty,minY,maxY,rescanned,copied,partitions,coordinates,risk,changed");
        // FIXTURES
        void Study(string name,GridPoint[] roots,GridPoint middle){
            var original=Oracle(roots)!.Value;
            foreach(var mode in Enum.GetValues<Travel>()){
                var keys=roots.ToHashSet();
                var w=new OccupancyWorld(mode);
                w.SetCells(roots.Select(Cell).ToArray(),Occupied);
                var held=w.Publish();
                void Change(string action,GridPoint[] cut,bool add=false){
                    var before=Oracle(keys)!.Value;
                    int risk=0;
                    foreach(var p in cut){
                        if(!add)risk|=Mask(p,before);
                        Require(add?keys.Add(p):keys.Remove(p),"membership");
                        w.Set(Cell(p),add?Occupied:Empty);
                    }
                    var v=w.Publish();
                    var b=Oracle(keys)!.Value;
                    int changed=0;
                    for(int j=0;j<3;j++){
                        if(AxisOf(before.Min,j)!=AxisOf(b.Min,j))changed++;
                        if(AxisOf(before.Max,j)!=AxisOf(b.Max,j))changed++;
                    }
                    Require(v.Envelope==(mode==Travel.Direct?null:b)&&held.Envelope==(mode==Travel.Direct?null:original),"bounds");
                    foreach(var p in cut)Require(held.GetCell(Cell(p))==Occupied&&v.GetCell(Cell(p))==(add?Occupied:Empty),"view");
                    int coordinates=0;
#if TABLE
                    coordinates=w.coordinates;
#endif
                    var last=w.Last;
                    file.WriteLine($"{name},{mode},{action},{keys.Count},{last.Roots},{b.Min.Y},{b.Max.Y},{last.Rescanned},{last.Copied},{last.Partitions},{coordinates},{BitOperations.PopCount((uint)risk)},{changed}");
                }
                var corner=roots.First(k=>k.X*16==original.Min.X);
                var batch=roots.Where(k=>k!=middle).Take(8).ToArray();
                Change("central",[middle]);Change("return",[middle],true);
                Change("edge",[corner]);Change("restore",[corner],true);
                Change("batch",batch);Change("refill",batch,true);
            }
        }
    }
}
