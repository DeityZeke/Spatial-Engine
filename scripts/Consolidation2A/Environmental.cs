namespace Baseline;
static partial class Program
{
    static void EnvironmentReads()
    {
        // SmokeField.Replace's solid acquisition and WindShelter's upstream evidence, in metre cells.
        var seed=SandboxCells(new SandboxSize(64,32,64).Bounds).ToHashSet();
        for(int i=0;i<8;i++)seed.Add(new(0,i,0));
        var probes=Enumerable.Range(0,64).Select(i=>new VoxelRay(new(3.5,i%8+.5,i/8-3.5),new(-1,0,0),8)).ToArray();
        BrickRayResult[]? gold=null;
        foreach(var m in Orders){
            var owner=new Owner(m);
            foreach(var p in seed)owner.Set(p,Occupied);
            var v=owner.Read(true);
            HashSet<GridPoint> Smoke(bool resolved){
                HashSet<GridPoint> next=[];
                Spatial.Next.OccupancyView.Local region=default;
                for(int x=-4;x<4;x++)for(int y=0;y<8;y++)for(int z=-4;z<4;z++){
                    GridPoint p=new(x,y,z);
                    PointOccupancy s;
                    if(resolved){
                        Spatial.Next.GridPoint q=new(x,y,z);
                        if(!region.Contains(q))region=v.Native!.Resolve(q);
                        s=(PointOccupancy)region.GetCell(q);
                    }else s=v.GetCell(p);
                    if(s==Nonresident)throw new InvalidOperationException("Unresolved occupancy");
                    if(s==Occupied)next.Add(p);
                }
                return next;
            }
            long Wind(){
                long hits=0;
                foreach(var ray in probes){
                    var r=v.Cast(ray);
                    if(r.Proof==RayProof.Unresolved)throw new InvalidOperationException();
                    if(r.Candidate is {} h)hits+=1+h.Cell.X;
                }
                return hits;
            }
            var rays=probes.Select(p=>v.Cast(p)).ToArray();gold??=rays;
            Check(rays.SequenceEqual(gold),"upstream "+m);
            var map=Smoke(false);
            Check(map.SetEquals(Cube(new(-4,0,-4),8).Where(seed.Contains)),"solids");
            Log(new{kind="geometry",m,solids=map.Count,hits=rays.Count(r=>r.Proof==RayProof.Hit)});
            Timed("room",m,"smoke512",1,()=>Smoke(false).Count,true);
            Timed("room",m,"shelter64",1,Wind,true);
            if(m=="Next"){
                Check(Smoke(true).SetEquals(map),"smoke handle");
                Timed("room","Resolved","smoke512",1,()=>Smoke(true).Count,true);
            }
        }
    }
}
