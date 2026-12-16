using SpatialLab.Downstream;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

internal static class DirectionalScenes
{
    internal static WebCase Get(string name)
    {
        if(name is "ordinary" or "door" or "partial")
        {
            if(name!="partial") return WebCase.Original(3,name=="door");
            var shop=new WindScene(new(-32,-8,64,32,64){Inlet=-32},1,4);
            for(int z=-32;z<32;z++) for(int x=-32;x<32;x++) for(int y=-8;y<24;y++)
                if(SandboxSeed.Seed(new(x,y,z)) && !(x==-14 && z==-2 && y is >=1 and <=3))
                    shop.World.StageCell(new(x,y,z),true);
            shop.Publish();return WebCase.Scene(name,shop);
        }
        if(name is "posts" or "shift" or "narrow" or "repeat" or "stagger" or "sparse" or "dense")
            return WebFixtures.Make(name);
        if(name=="tall") return WebCase.From(new World(new Case("tall",Height:64)));
        bool duct=name is "duct" or "sealed";
        WindScene scene=new(new(-16,-8,32,16,32){Inlet=-16},1,4);
        for(int z=-16;z<16;z++)
        for(int x=-16;x<16;x++)
        for(int y=-8;y<8;y++)
        {
            int ax=Math.Abs(x),ay=Math.Abs(y),az=Math.Abs(z);
            int radius=Math.Max(ax,ay);
            bool occupied=name switch
            {
                "empty"=>false,
                "block"=>Math.Max(radius,az)<=1,
                "wall" or "closed" or "offset" or "twin" or "duct" or "sealed"=>
                    duct && radius>3 || z==0 && radius<=3 &&
                    (name is "closed" or "sealed" || y!=0 || (name=="twin"?ax!=1:x!=(name=="offset"?1:0))),
                "room" or "windows" or "roof"=>Math.Max(radius,az)==4 &&
                    !(name=="windows" && az==4 && ax<=1 && ay<=1 || name=="roof" && y==4),
                "corner"=>x==0 && z==-1 || x==-1 && z==0,
                "single"=>x==0 && z==-1,
                "crack"=>x+z==-1,
                "open"=>x+z==-1 && x!=0,
                "stairs"=>x+z is -1 or 0,
                "fence"=>x+z==-1 && x%3!=0,
                "channel"=>Math.Abs(x-z)>1,
                "intersect"=>x==0 || z==0,
                _=>throw new ArgumentException(name)
            };
            if(occupied) scene.World.StageCell(new(x,y,z),true);
        }
        scene.Publish();
        return WebCase.Scene(name,scene,duct);
    }
}
