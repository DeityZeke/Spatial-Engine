using static SpatialLab.Scaling.HeaterRoom;
using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void RoomFaces()
    {
        RoomPoint end=new(32,16,16);
        var h=new RoomHeat(1,default,end,Empty);
        h.Heater(7,First,64000);h.Advance(.1);h.Remove(7);
        var prior=h.Publish();
        h.Refine(new(16,0,0),4);
        h.Advance(.1);
        var v=h.Publish();
        double lost=6400-v.Joules(default,new(16,16,16));
        double received=v.Joules(new(16,0,0),end);
        Check(Math.Abs(lost-6.4)<1e-9 && Math.Abs(received-lost)<1e-9 &&
            prior.Sample(First)==20.1,"16 seam faces");
        VerifyRoom(h);

        var direct=new RoomHeat(1,default,End,Empty,empty:new(1000,0));
        direct.Refine(First,1);
        // Prepare the hot outgoing subface and a separate cold return route.
        RoomPoint donor=new(15,3,3);
        direct.Refine(donor,1);
        direct.Heater(1,donor,1562.5);
        direct.Advance(.1);
        direct.Remove(1);
        direct.Bind(Circuit(),1);
        direct.Advance(.1);
        double carried=direct.Publish().Joules(new(16,0,0),End);
        Check(Math.Abs(carried-25)<1e-9,"opposite subfaces");
        VerifyRoom(direct);

        // A matched stationary patch isolates the global update count.
        List<object> limits=[];
        foreach(int kind in new[]{0,1,2})
        {
            var field=Create(1);
            if(kind>0) field.Refine(First,kind==1?4:1);
            field.Heater(1,First,800);
            long t=Stamp();
            for(int i=0;i<24;i++) field.Advance(1);
            limits.Add(new{kind,ticks=Stamp()-t,field.Steps,field.Count,field.Stable,field.Contacts,
                visits=field.Steps*field.Contacts});
            VerifyRoom(field);
        }

        var fixture=new RefinementFixture("localized");
        List<object> slab=[];
        foreach(string key in new[]{"fine","coarse","patch"})
        {
            var dense=key=="patch"?null:fixture.Dense(key=="coarse"?4:1);
            var patch=key=="patch"?fixture.Refined(1):null;
            for(int i=0;i<47;i++)
            {
                dense?.Advance(1);patch?.Advance(1);
            }
            var d=dense?.Publish();
            var p=patch?.Publish();
            dense?.Advance(1);patch?.Advance(1);
            var d2=dense?.Publish();
            var p2=patch?.Publish();
            int active=0;
            for(int i=0;i<131072;i++)
            {
                int x=i%64,y=i/64%32,z=i/2048;
                DomainPoint pos=new(x-31.5,y-7.5,z-31.5);
                int pitch=p?.CellMetresAt(pos)??dense!.Grid.CellMetres;
                if(x%pitch!=0 || y%pitch!=0 || z%pitch!=0) continue;
                if((d?.Sample(pos)??p!.Sample(pos))!=(d2?.Sample(pos)??p2!.Sample(pos))) active++;
            }
            slab.Add(new{key,observablyChanged=active});
        }
        RoomBudget();
        Save("roomFaces",new{lost,received,carried,checks,limits,slab,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"ROOM FACES PASS {checks}");
    }
}
