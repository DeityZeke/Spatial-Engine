using SpatialLab.Thermal;
namespace Baseline;
static partial class Program
{
    static void Thermal()
    {
        RoomPoint max=new(32,32,32), heater=new(5,5,5);
        var source=new GridPoint(1,1,1);
        const double dt=.125;
        RoomCell[]? gold=null;
        double exported=0,imported=0,input=0;
        foreach(string m in new[]{"F0","F1","F2","Dense","F3","C"})
        foreach(bool direct in new[]{false,true}){
            if(m=="F0"&&direct)continue;
            string model=m+(direct?"Word":"");
            var s=new Owner(m);
            s.Set(new(7,7,7),Occupied);
            var a=s.Read(true).Heat(direct);
            s.Set(source,Occupied);
            var b=s.Read(true).Heat(direct);
            s.Set(default,Nonresident);
            var gap=s.Read(true).Heat(direct);
            TestHeat Start(){
                var heat=new TestHeat(4,default,max,a,finest:4,start:23);
                heat.Heater(1,heater,80);heat.Advance(dt);
                return heat;
            }
            TestHeat Replay(){
                var heat=Start();
                heat.Replace(b);heat.Advance(dt);
                heat.Remove(1);heat.Replace(a);heat.Advance(dt);
                return heat;
            }
            long Acquire(){
                long result=0;
                foreach(var q in Cube(default,2)){
                    GridPoint p=new(q.X*4,q.Y*4,q.Z*4);
                    if(direct){result+=(long)b.Mask(p).bits;continue;}
                    var cls=b.Classify(Grid.ResolveFinest(p,2));
                    if(cls.Stop!=QueryStop.Complete)throw new InvalidOperationException();
                    result+=cls.Occupancy==RegionOccupancy.Mixed?(long)PointMask(b,p).bits:(int)cls.Occupancy;
                }
                return result;
            }
            var actual=Replay();
            if(m=="F0"){
                var original=new RoomHeat(4,default,max,a.Existing.Core,finest:4,start:23);
                original.Heater(1,heater,80);original.Advance(dt);original.Replace(b.Existing.Core);original.Advance(dt);
                original.Remove(1);original.Replace(a.Existing.Core);original.Advance(dt);
                gold=original.Publish().Cells.ToArray();
                exported=original.Exported;imported=original.Imported;input=original.Input;
            }
            var warm=Start();
            warm.Replace(b);
            Check(warm.Publish().Cells.ToArray().Any(c=>c.Solid&&c.P==new RoomPoint(4,4,4)),"solid assignment");
            var before=warm.Publish().Cells.ToArray();
            try{warm.Replace(gap);throw new Exception("gap accepted");}
            catch(InvalidOperationException e)when(e.Message=="Unknown block"){}
            Check(warm.Publish().Cells.SequenceEqual(before)&&actual.Publish().Cells.SequenceEqual(gold)&&
                Math.Abs(actual.Residual)<=actual.Tolerance&&actual.Exported==exported&&exported>0&&
                actual.Imported==imported&&actual.Input==input,"heat reconciliation "+m);
            Log(new{kind="thermal",model,actual.Energy,actual.Imported,actual.Exported,actual.Input,actual.Residual,actual.Tolerance,
                actual.Reads,actual.Classes,actual.Count});
            Timed("room",model,"acquisition",1,Acquire,true);
            Timed("room",model,"initialHeat",1,()=>new TestHeat(4,default,max,a,finest:4,start:23).Count,true);
            TestHeat target=null!;
            Timed("room",model,"reconcile",1,()=>{target.Replace(b);return target.Count;},true,()=>target=Start());
            Timed("room",model,"advance",1,()=>{target.Advance(dt);return target.Steps;},true,()=>{target=Start();target.Replace(b);});
            Timed("room",model,"heatReplay",1,()=>Replay().Count,true);
        }
    }
}
