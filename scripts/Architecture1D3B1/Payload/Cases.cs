public static partial class Work
{
    public static Dictionary<string,Func<long>> Cases()
    {
        var stock=Build(false);
        var jobs=new Dictionary<string,Func<long>>();
        foreach(string name in new[]{"short","empty","boundary","gap","budget"})
            foreach(string lib in new[]{"Core","Next"})
                jobs.Add(lib+"."+name,stock[lib+"."+name]);
        foreach(string name in new[]{"Heat.views","Quarter.64"})jobs.Add(name,stock[name]);
        var world=new N.OccupancyWorld();
        for(int z=-4;z<8;z++)
        for(int y=0;y<8;y++)
        for(int x=-8;x<8;x++)
            if(((x+y+z)&1)==0)world.Set(new(x,y,z),N.PointOccupancy.Occupied);
        var view=world.Publish();
        world.Set(default,N.PointOccupancy.Empty);
        var current=world.Publish();
        var dst=new N.GridPoint[256];
        jobs.Add("point",()=> (long)view.GetCell(new(-1,1,0)));
        jobs.Add("aligned",()=> (long)view.Mask(default).bits);
        jobs.Add("offset",()=> (long)view.Mask(new(-1,0,-1)).bits);
        jobs.Add("classify",()=> (long)view.Classify(default).Occupancy);
        jobs.Add("copy",()=>view.Copy(default,dst).Written+dst[255].Z);
        jobs.Add("held",()=>world.Acquire().Revision+view.Revision+(int)view.GetCell(default));
        if(view.Count(default).Count!=256||current.Count(default).Count!=255)throw new Exception("fixture");
        foreach(int n in new[]{1,256}){
            var writer=new N.OccupancyWorld();
            var cells=Enumerable.Range(0,n).Select(i=>new N.GridPoint(i*16,0,0)).ToArray();
            foreach(var c in cells)writer.Set(c with { Y=1 },N.PointOccupancy.Occupied);
            var old=writer.Publish();
            bool add=false;
            jobs.Add("publish"+n,()=>{
                add=!add;
                writer.SetCells(cells,add?N.PointOccupancy.Occupied:N.PointOccupancy.Empty);
                var next=writer.Publish();
                return writer.Last.Copied+(long)old.GetCell(default)+(long)next.GetCell(default);
            });
        }
        jobs.Add("voxel",()=>Tunnel.Run(0));
        return jobs;
    }
}
