using N = Spatial.Next;
namespace Baseline;
static partial class Program
{
    static void Bulk()
    {
        var w = new N.OccupancyWorld();
        N.GridPoint[] sample = [new(-17,1,2),default,new(-1,0,0),default,new(16,0,0)];
        foreach (var state in new[]{N.PointOccupancy.Occupied,N.PointOccupancy.Nonresident,N.PointOccupancy.Empty})
        {
            var prior = w.Acquire();
            var old = prior.GetCell(default);
            w.SetCells(sample,state);
            var view = w.Publish();
            Check(sample.All(p=>view.GetCell(p)==state && prior.GetCell(p)==old),"batch");
            try
            {
                w.SetCells([default,new(N.GridPoint.Limit,0,0)],N.PointOccupancy.Occupied);
                throw new Exception("invalid batch");
            }
            catch(ArgumentOutOfRangeException){}
            w.SetCells([],state);
            Check(w.Pending==0 && w.Publish()==view,"batch validation");
        }
        foreach (bool expanded in new[]{false,true})
        {
            var seed=expanded?SandboxExpanded.Generate(false,4096):SandboxCells(new SandboxSize(64,32,64).Bounds).ToArray();
            var cells=seed.Select(p=>new N.GridPoint(p.X,p.Y,p.Z)).ToArray();
            string scene=expanded?"resident":"ordinary";
            var known=cells.ToHashSet();
            var standalone=new N.OccupancyWorld();
            standalone.SetCells(cells,N.PointOccupancy.Occupied);
            var published=standalone.Publish();
            var independent=new Ordinary.Writer(true);
            foreach(var p in seed)independent.Set(p,Occupied);
            var research=independent.Publish();
            long total=0;
            foreach(var key in cells.Select(p=>new N.GridPoint(p.X&-16,p.Y&-16,p.Z&-16)).Distinct())
            {
                total+=published.Count(key,16).Count;
                for(int i=0;i<64;i++)
                {
                    N.GridPoint q=new(key.X+4*(i%4),key.Y+4*(i/4%4),key.Z+4*(i/16));
                    Check(published.Mask(q)==research.Mask(new(q.X,q.Y,q.Z)),"batch region");
                }
            }
            Check(total==known.Count&&known.All(p=>published.GetCell(p)==N.PointOccupancy.Occupied),"batch total");
            Log(new{kind="bulk",scene,count=cells.Length,total});
            Timed(scene,"F2","load",1,()=>{
                var writer=new Ordinary.Writer(true);
                foreach(var p in seed)writer.Set(p,Occupied);
                return writer.Publish().Revision;
            },true);
            Timed(scene,"Next","load",1,()=>{
                var writer=new N.OccupancyWorld();
                foreach(var p in cells)writer.Set(p,N.PointOccupancy.Occupied);
                return writer.Publish().Revision;
            },true);
            Timed(scene,"Adapter","load",1,()=>{
                var writer=new Owner("Next");
                foreach(var p in seed)writer.Set(p,Occupied);
                return writer.Read(true).Revision;
            },true);
            Timed(scene,"Batch","load",1,()=>{
                var writer=new N.OccupancyWorld();
                writer.SetCells(cells,N.PointOccupancy.Occupied);
                return writer.Publish().Revision;
            },true);
            Timed(scene,"Convert","load",1,()=>{
                var writer=new N.OccupancyWorld();
                var input=Array.ConvertAll(seed,p=>new N.GridPoint(p.X,p.Y,p.Z));
                writer.SetCells(input,N.PointOccupancy.Occupied);
                return writer.Publish().Revision;
            },true);
        }
    }
}
