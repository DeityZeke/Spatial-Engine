using Tuned;
namespace Baseline;
static partial class Program
{
    static CellAddress At(GridPoint tick,int depth)=>Addressing.Grid.ResolveFinest(tick,depth);
    static void Singles()
    {
        foreach(string m in new[]{"L2","C","One"})
        foreach(string scene in new[]{"sites256","sites4096","sites65536","empty","hole","checker","detail","held8","repeat","multi","cancel"}){
            if(scene=="detail"&&m=="L2")continue;
            var s=scene is "hole" or "checker"?Load(m,Pattern(scene=="hole"?"full":scene)):
                Roots(m,scene.StartsWith("sites")?int.Parse(scene[5..]):scene=="empty"?0:256);
            var ring=new Observation[8];
            bool active=false;
            int head=0;
            GridPoint p=scene=="empty"?default:new(2,0,0);
            var before=s.Read();
            var initial=before.GetCell(p);
            long Change(){
                if(scene=="held8")ring[head++&7]=s.Read();
                active=!active;
                var state=active?(initial==Occupied?Empty:Occupied):initial;
                if(scene=="detail")s.Path!.Replace(At(default,14),active?Empty:Occupied);
                else for(int i=0;i<(scene is "multi" or "repeat" or "cancel"?16:1);i++)
                    s.Set(scene=="multi"?p with {X=p.X+16*i}:p,scene=="cancel"?(i%2==0?Occupied:initial):state);
                return s.Read(true).Revision;
            }
            Change();
            var first=s.Read();
            Change();
            Check(before.GetCell(p)==initial&&s.Read().GetCell(p)==initial,"single restore");
            if(scene=="detail")Check(first.Path!.At(default).Value==Empty,"held fine");
            else Check((first.GetCell(p)==initial)==(scene=="cancel"),"first edit");
            Timed(scene,m,"visible",1,Change,true);
            if(scene is "empty" or "hole"){
                Timed(scene,m,"insert",1,Change,true,()=>{if(active)Change();});
                Timed(scene,m,"restore",1,Change,true,()=>{if(!active)Change();});
            }
        }
        var w=new Writer();
        var old=w.Acquire();
        w.SetOne(default,Occupied);w.SetOne(default,Empty);
        Check(w.Acquire()==old&&w.PublishOne().Revision==1,"cancel");
        w.SetOne(default,Nonresident);
        try{w.SetOne(default,(PointOccupancy)42);throw new Exception();}catch(ArgumentOutOfRangeException){w.Discard();}
        Check(w.PublishOne().Revision==1,"discard");
        w.SetOne(default,Nonresident);w.SetOne(new(16,0,0),Occupied);
        Check(w.PublishOne().GetCell(default)==Nonresident&&old.GetCell(default)==Empty,"fallback coverage");
    }
}
