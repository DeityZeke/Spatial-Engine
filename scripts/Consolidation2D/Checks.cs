using ModuleExample;
namespace Baseline;

static partial class Program
{
    static readonly Aperture[] Port=[new(1,Surface.Ceiling,-14,-14,1)];
    static readonly Aperture[] More=[Port[0],new(2,Surface.Ceiling,8,8,2),new(3,Surface.West,4,-2,4)];
    static SmokeField Loaded(Connectivity mode,bool fine=false)
    {
        using var file=File.OpenRead($"docs/evidence/sandbox.6b/{(fine?"C0":"C3")}-1024.br");
        var f=SmokeField.LoadStart(file);
        if(!fine)f.UseConnectivity(mode);
        return f;
    }
    static void BalanceCheck(Plume f)
    {
        double m=f.Publish().Inventory().Sum(x=>x.Mass);
        Check(Math.Abs(m+f.Displaced+f.Dissipated+f.Discarded-f.Issued)<1e-8,"balance");
    }
    static void Match(Plume a,Plume b)
    {
        var x=a.Publish();var y=b.Publish();
        Check(x.Inventory().SequenceEqual(y.Inventory())&&a.Transfers==b.Transfers&&a.Displaced==b.Displaced&&
            Math.Abs(a.Dissipated-b.Dissipated)<1e-8,"plume");
        BalanceCheck(b);
    }

    static void Same(SmokeField a,SmokeField b)
    {
        var x=a.Publish();var y=b.Publish();
        Check(x.Cells.SequenceEqual(y.Cells)&&x.Ledger==y.Ledger&&a.Supply==b.Supply&&a.Transfers==b.Transfers&&
            Math.Abs(y.Ledger.Residual)<1e-6,"owner");
        if(x.Ventilation is {} v)
        {
            var w=y.Ventilation!;
            Check(v.ExteriorMass.SequenceEqual(w.ExteriorMass)&&v.Outlets.SequenceEqual(w.Outlets)&&
                v.RoofNet==w.RoofNet&&v.WallExit==w.WallExit&&v.OuterExit==w.OuterExit,"vent");
        }
        Check(a.Links==b.Links&&a.InteriorArea==b.InteriorArea&&a.OrderedContacts().SequenceEqual(b.OrderedContacts()),"ordered faces");
    }
    static void Connections()
    {
        var all=Enum.GetValues<Connectivity>().Select(m=>Loaded(m)).ToArray();
        var held=all.Select(x=>x.Publish()).ToArray();
        foreach(var f in all)
        {
            f.ObserveHatch=1;f.AuditEnabled=true;
            f.Bind(Discharge.Passive,Port);
            Log(new{kind="pulse",f.Links,f.StoredContacts,f.Derived,f.LastConstructed,f.EdgeCapacityBytes,f.NeighborSearches});
        }
        Check(all[0].Links==21816&&all[0].OrderedContacts().Distinct().Count()==21816,"original");
        foreach(var f in all.Skip(1))Same(all[0],f);
        for(int i=0;i<84;i++)
        {
            foreach(var f in all)
            {
                if(i is 1 or 5)f.Bind(Discharge.Passive,More);
                if(i is 2 or 6)f.Bind(Discharge.Sealed,[]);
                if(i==9)f.Set(17,new(10,31,10),3);
                if(i==11)f.Remove(17);
                f.Advance(.025);
            }
            if(i<13||i%10==9||i==83)
            {
                foreach(var f in all.Skip(1))Same(all[0],f);
                var v=all[0].Publish().Ventilation!;
                Log(new{kind="supply",i,v.Inventory,v.RoofNet,v.WallExit,all[0].Supply,all[0].Links,all[0].Merges});
                Check(v.Inventory>0,"wet");
            }
        }
        foreach(var v in held)Check(v.Cells.SequenceEqual(held[0].Cells)&&v.Cells.Length==7040,"deep history");
        var rooms=Enum.GetValues<Connectivity>().Select(mode=>
        {
            var room=new Room(true){CarrierEnabled=true};room.Smoke.UseConnectivity(mode);return room;
        }).ToArray();
        foreach(var input in new[]{Input.None,Input.Zero,Input.Observed,Input.Missing,Input.Stale,Input.Prescribed,Input.Observed})
        for(int j=0;j<4;j++)
        {
            foreach(var room in rooms)
            {
                if(j==0)room.Door(!room.DoorOpen);
                room.Tick(input,input);
            }
            foreach(var room in rooms.Skip(1))
            {
                Same(rooms[0].Smoke,room.Smoke);
                Check(room.HeatState==rooms[0].HeatState&&room.WindState==rooms[0].WindState&&
                    room.DuctLeft==rooms[0].DuctLeft&&room.DuctRight==rooms[0].DuctRight,"independent");
            }
        }
        Log(new{kind="integration",rooms[0].Step,rooms[0].Plume.Ledger,rooms[0].DuctNet});
    }

    static void Proof()
    {
        var world=Shells(256);
        for(int x=-17;x<18;x++)world.Set(new(x,x%5,x%9),(N.PointOccupancy)(Math.Abs(x)%3));
        var old=world.Publish();
        foreach(var mode in Enum.GetValues<Acquisition>())
        {
            var r=new MeterReader(old,mode);
            for(int x=-20;x<=20;x++)for(int y=-6;y<=6;y++)for(int z=-10;z<=10;z++)
            {
                var p=new N.GridPoint(x,y,z);
                Check(r.Read(p)==old.GetCell(p),"signed coverage");
            }
            Log(new{kind="signed",mode,r.Calls,r.Lookups,r.Hits});
        }
        world=Shells(256);
        var fields=(from mode in Enum.GetValues<Acquisition>()
                    from op in Enum.GetValues<Execution>()
                    select new Plume(new(4096,4,world.Acquire())){Access=mode,Application=op,
                        Publishing=(Publication)((int)op%3),Decay=.1}).ToArray();
        var history=new List<(Observation View,double? Sample,double Sum)>();
        for(int t=0;t<22;t++)
        {
            if(t is 2 or 6 or 9 or 13 or 15)
            {
                int x=t switch{2=>5,6=>6,9=>5,13=>3999,_=>6};
                world.Set(new(x,0,4),t is 9 or 15?N.PointOccupancy.Empty:N.PointOccupancy.Occupied);
                world.Set(new(7,1,4),t<13?N.PointOccupancy.Nonresident:N.PointOccupancy.Empty);
                var next=world.Publish();
                foreach(var f in fields)f.Replace(next);
            }
            foreach(var f in fields)
            {
                if(t==0)f.Set(1,Origin,2);
                if(t==10)f.Set(1,Origin.Move(2,6),1);
                if(t==17)f.Remove(1);
                f.Step();var v=f.Publish();
                history.Add((v,v.Read(new(29,5,17)),v.Inventory().Sum(m=>m.Mass)));
                Check(ReferenceEquals(v,f.Publish()),"identity");
                Match(fields[0],f);
            }
        }
        foreach(var (v,sample,m) in history)
            Check(v.Read(new(29,5,17))==sample&&v.Inventory().Sum(x=>x.Mass)==m,"history");
        Log(new{kind="history",held=history.Count,fields[0].Transfers,fields[0].Displaced});
        foreach(var f in fields)Log(new{kind="execution",f.Application,f.Access,f.Applied,f.Prepared,f.Lookups,f.WordLoads,f.Reuses});
        Connections();
    }
}
