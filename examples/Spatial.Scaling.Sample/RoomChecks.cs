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

    static readonly long RoomStart=Stopwatch.GetTimestamp();
    static void RoomBudget()
    {
        Host.Refresh();
        if(Stopwatch.GetElapsedTime(RoomStart).TotalMinutes>17 || Host.PeakWorkingSet64>=3L<<30)
            throw new InvalidOperationException("Room worker limit");
    }
    static void VerifyRoom(RoomHeat h)
    {
        Check(Math.Abs(h.Residual)<=h.Tolerance && h.MaxDisturbance<=.01,"ledger or merge");
    }
    static object Detail(RoomHeat h)
    {
        var (retained,active,inactive)=h.Census();
        return new{h.Count,retained,active,inactive,h.PeakCount,h.SourceSplits,h.TransferSplits,h.FixedSplits,
            h.MaterialSplits,h.Merges,h.HeldNested,h.HeldDemand,h.HeldSource,h.HeldMixed,h.HeldYoung,h.HeldSpan,
            h.MaxDisturbance,h.Rebuilds,h.Bindings,h.Classes,h.Reads,h.Contacts,h.Streams,h.Steps,h.LastStep,
            h.Energy,h.Input,h.Boundary,h.Residual,h.Tolerance,h.Roots,h.Branches,h.ScratchBytes,h.EdgeBytes,h.ListBytes};
    }
    static void RoomChecks()
    {
        List<object> rows=[];
        void Record(string label,object data)
        {
            RoomBudget();
            rows.Add(new{label,data});
            Save("roomChecks",new{checks,rows,Host.PeakWorkingSet64});
        }
        void Reject(string label,Action attempt)
        {
            try { attempt(); }
            catch(InvalidOperationException ex) { Check(true,label);Record(label,ex.Message);return; }
            throw new InvalidOperationException(label);
        }

        var s=Create(4,true);
        s.Heater(1,First,0);
        s.Advance(1);
        Check(s.Count==8 && s.Idle==1,"inactive heater");
        var old=s.Publish();
        s.Refine(First,4);
        Check(s.Count==71,"one level");
        s.Refine(First,1);
        Check(s.Count==134 && old.Cells.Length==8,"two levels");
        double patch=s.Stable;
        var meter=new RoomHeat(0,default,End,Empty,4);
        var fine=Create(0);
        Check(meter.Count==512 && fine.Count==32768 && patch==fine.Stable,"uniform and patch limit");
        Record("structure",new{leaves=new[]{8,71,134,meter.Count,fine.Count},patch,coarse=Create(1).Stable,
            metre=meter.Stable,fine=fine.Stable});
        var quiet=new RoomHeat(4,default,End,Empty,start:21);
        quiet.Refine(First,1);
        double before=quiet.Energy;
        quiet.Advance(3);quiet.Advance(1);
        Check(before==512000 && quiet.Energy==before && quiet.Count==8 && quiet.Merges==2 &&
            quiet.TransferSplits==0,"uniform condensation");
        quiet.Heater(2,First,800);quiet.Advance(.1);
        Check(quiet.Count==134 && quiet.Input==80 && quiet.Remove(2),"reactivation");
        var stable=quiet.Publish();
        double peak=stable.Sample(First);
        quiet.Advance(.1);
        Check(stable.Sample(First)==peak && quiet.Input==80 && quiet.TransferSplits>0,"history and removal");
        VerifyRoom(quiet);
        Record("retreat and return",Detail(quiet));

        var circuit=Circuit();
        var a=Create(4);var b=Create(4);var c=Create(4);
        b.Bind(circuit,0);c.Bind(circuit,1);
        for(int i=0;i<120;i++)
        {
            if(i%10==0)
            {
                double w=i%20==0?800:0;
                a.Heater(1,First,w);a.Heater(2,new(12,3,3),w);
                b.Heater(2,new(12,3,3),w);b.Heater(1,First,w);
                c.Heater(1,First,w);c.Heater(2,new(12,3,3),w);
            }
            a.Advance(.1);b.Advance(.1);c.Advance(.1);
            VerifyRoom(a);VerifyRoom(b);VerifyRoom(c);
            Check(a.Count==b.Count && a.TransferSplits==b.TransferSplits,"ordering");
        }
        Check(a.Publish().Cells.SequenceEqual(b.Publish().Cells) && a.Input==9600 &&
            a.Publish().Sample(new(8,3,3))>20 && c.Publish().Sample(First)!=a.Publish().Sample(First),
            "fronts meet and zero flow parity");
        Record("two fronts and toggles",new{still=Detail(a),zero=Detail(b),circuit=Detail(c)});
        var uniform=new RoomHeat(4,default,End,Empty,start:27);
        uniform.Refine(First,1);uniform.Bind(circuit,1);
        for(int i=0;i<60;i++) uniform.Advance(1);
        double drift=uniform.Publish().Cells.ToArray().Max(v=>Math.Abs(v.Temperature-27));
        Check(drift<=1e-6,"balanced circuit");VerifyRoom(uniform);
        Record("uniform",new{drift,detail=Detail(uniform)});

        var geometry=new ThermalGeometry();
        var view=geometry.Acquire();
        var hot=new RoomHeat(4,default,End,view,solid:new(4000,0,22),start:24);
        var pre=hot.Publish();
        var edited=geometry.Apply([new(new(0,0,0),true)]).After;
        hot.Replace(edited);
        Check(hot.Imported==8000 && hot.Exported==4000 && hot.Publish().Sample(First)==22 &&
            pre.Sample(First)==24,"material import export");
        Reject("stale",()=>hot.Bind(new(view,1,circuit.Routes.ToArray()),1));
        Reject("sealed",()=>hot.Bind(new(edited,1,circuit.Routes.ToArray()),1));
        var bad=new OccupancyWorld(new(4,4,4,4));
        bad.StageRegion(bad.Lattice.ResolveFinest(new(0,0,0),bad.Lattice.MaxDepth-2),OccupancyAuthority.Unavailable);
        Reject("unknown",()=>hot.Replace(bad.Publish()));
        hot.Advance(4);VerifyRoom(hot);
        Check(hot.Publish().Sample(First)==22 && hot.Count>=71,"barrier retained");
        Record("replacement",Detail(hot));

        var physical=Create(4,true,ThermalSlab.Atmospheric);
        for(int i=0;i<120;i++)
        {
            if(i==0) physical.Heater(1,First,2);
            if(i==60) physical.Remove(1);
            physical.Advance(10);VerifyRoom(physical);
            if(i is 0 or 59 or 119)
                Record("atmospheric",new{seconds=(i+1)*10,temperature=physical.Publish().Sample(First),detail=Detail(physical)});
        }
        Console.WriteLine($"ROOM CHECKS PASS {checks}");
    }
}
