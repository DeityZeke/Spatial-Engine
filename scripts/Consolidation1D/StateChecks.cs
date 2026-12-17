using Micro;
namespace Baseline;
static partial class Program
{
    static void StateChecks()
    {
        const long limit=Addressing.Limit;
        var seen=new HashSet<int>();
        foreach(var c in Cube(default,16)){
            int i=Addressing.Index(c);
            Check(seen.Add(i)&&Addressing.Local(i)==c&&(i&63)==(c.X&3)+4*(c.Y&3)+16*(c.Z&3),"address");
        }
        int groups=0;
        foreach(int n in new[]{1,2,4,8,16})
        foreach(var p in Cube(default,16).Where(p=>((p.X|p.Y|p.Z)&(n-1))==0)){
            groups++;
            var a=Cube(p,n).Select(Addressing.Index).Order().ToArray();
            Check(a.Distinct().Count()==n*n*n&&(n<4||a[^1]-a[0]==a.Length-1),"subdivision");
        }
        foreach(var pack in Enum.GetValues<Packing>()){
            var w=new Writer(pack);
            var before=w.Acquire();
            w.Set(default,Occupied);w.Discard();
            Check(w.Publish()==before,"discard");
            w.Set(default,Occupied);w.Set(default,Empty);
            Check(w.Publish().Revision==1&&w.Acquire().Measure().Regions==0,"cancel");
            foreach(long x in new[]{-limit,limit-1}){
                GridPoint p=new(x,x,x);w.Set(p,Occupied);
                Check(w.Publish().GetCell(p)==Occupied,"signed");
            }
            foreach(long x in new[]{-limit-1,limit}){
                try{w.Set(new(x,0,0),Occupied);throw new InvalidDataException("invalid accepted");}
                catch(ArgumentOutOfRangeException){}
            }
            var order=Cube(new(-16,0,0),16).ToArray();
            new Random(71623).Shuffle(order);
            foreach(int count in Counts.Concat(Counts.Reverse())){
                var old=w.Acquire();
                var previous=order.Select(old.GetCell).ToArray();
                for(int i=0;i<4096;i++)w.Set(order[i],i<count?Occupied:Empty);
                Check(w.Acquire()==old,"unpublished");
                var v=w.Publish();
                for(int i=0;i<4096;i++)Check(old.GetCell(order[i])==previous[i]&&v.GetCell(order[i])==(i<count?Occupied:Empty),"transition");
            }
        }
        Log(new{kind="mapping",groups,cells=seen.Count});
    }
    static IEnumerable<GridPoint> Cube(GridPoint p,int n)
    {
        for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)yield return new(p.X+x,p.Y+y,p.Z+z);
    }
}
