using SpatialLab.Downstream;

namespace SpatialLab.Scaling;
internal static class WebFixtures
{
    internal static WebCase Make(string name,bool edit=false,int axis=1)
    {
        switch(name)
        {
            case "ordinary": return WebCase.Original(axis,edit);
            case "wall" or "closed" or "offset" or "twin" or "duct" or "sealed":
                bool duct=name is "duct" or "sealed";
                return WebCase.Scene(name,WindScene.Wall(duct?3:5,name is "offset" or "twin"?1:0,
                    axis:axis==1?3:axis,twin:name=="twin",shut:(name is "closed" or "sealed")^edit,length:48),duct);
            case "posts" or "narrow" or "shift" or "channel":
                var s=WindScene.Posts(name=="narrow"?1:2,name=="channel"?12:1,name=="shift"?1:0);
                if(edit)
                {
                    for(int y=0;y<8;y++) for(int x=15;x<17;x++) s.Put(x,y,8,false);
                    s.Publish();
                }
                return WebCase.Scene(name,s);
            case "nested":
                WindScene branch=new(new(0,0,16,16,32));
                branch.Put(1,1,16,true);
                if(edit) branch.Put(9,4,22,true);
                branch.Publish();
                return WebCase.Scene(name,branch);
            case "offsetChecker":
                WindScene check=new(new(-9,-9,18,18,32));
                for(int y=-8;y<8;y++) for(int x=-8;x<8;x++) if(((x+y)&1)==0) check.Put(x,y,8,true);
                check.Publish();
                return WebCase.Scene(name,check,true);
        }
        Case c=name switch
        {
            "sparse"=>Case.Principal[0],"dense"=>Case.Principal[1],
            "checker"=>Case.Check(),"fineChecker"=>Case.Check(64),
            "coarseChecker"=>Case.Check(32) with{Size=4,Name=name},
            "repeat" or "stagger"=>Case.Posts(name) with{Rows=7,Distribution=name},
            "clearing"=>new(name,Length:384,ForestEnd:128,Clearing:128),
            "tall"=>new(name,Height:64,Length:256),
            "lower"=>new(name,Length:256),
            "prefix" or "high" or "crowded"=>new(name,Height:name=="high"?64:32,Length:2048,Spacing:name=="crowded"?2:8),
            _ when name.StartsWith("empty")=>new(name,"empty",8,8,int.Parse(name[5..])),
            _=>throw new ArgumentException(name)
        };
        return WebCase.From(new World(c));
    }
}
