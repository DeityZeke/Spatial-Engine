using SpatialLab.Smoke;
using static SpatialLab.Draft.Atmosphere;

internal static partial class Program
{
    static object Roles()
    {
        List<object> rows=[];
        var ports=Ports("low");
        var grid=new Grid(ports,true);
        foreach(int lane in new[]{0,3})
        {
            var f=Empty(lane);
            f.Seed(_=>1);f.Rise=f.Spread=0;
            f.Bind(Discharge.Passive,ports);
            foreach(int sign in new[]{1,0,-1})
            {
                var obs=new Lift(f.Support,grid,sign,1);
                f.Acquire(obs);
                var prior=f.Publish();Advance(f,40);
                var v=f.Publish();var c=Expand(v);
                var q=v.Ventilation!.Outlets.ToArray();
                double max=c.Max(a=>Math.Abs(a-1));
                Expect(Math.Abs(q[0].Rate+4*sign)<1e-7&&Math.Abs(q[1].Rate-4*sign)<1e-7&&max<1e-7,"inlet");
                Expect(Math.Abs(prior.RoomQuantity-512)<1e-7,"held");
                rows.Add(new{lane,sign,q,max,v.Ledger});
            }
            var old=f.Drift!;
            f.Replace(Obstacle("barrier"));
            Expect(!f.Acquire(old)&&f.AwaitingDrift,"late wind");
            Advance(f,4);Expand(f.Publish());
            var a=Start(lane);Off(a);a.Bind(Discharge.Passive,ports);
            a.Acquire(new Lift(a.Support,grid,1));
            a.ProbeY=8;Advance(a,480);
            var last=a.Publish();
            var result=Read(last,Expand(last),8);
            rows.Add(new{lane,matched=4,result,last.Ledger,a.UpAtLayer,a.UpAtStream});
            Guard();
        }
        return rows;
    }
}
