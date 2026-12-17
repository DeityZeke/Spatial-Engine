using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static readonly Stopwatch PortClock=Stopwatch.StartNew();
    static long portSteps;
    static void PortBudget(long steps)
    {
        portSteps+=steps;
        Host.Refresh();
        if(portSteps>200000 || PortClock.Elapsed.TotalMinutes>=15 || Host.WorkingSet64>3L<<30 ||
            new DirectoryInfo(output).GetFiles("port*.json").Sum(f=>f.Length)>256L<<20)
            throw new InvalidOperationException("5B budget");
    }
    static object PortMetrics(PortAir a)=>new{
        a.Axis,a.Solve,a.Peak,a.MaxRate,a.TileError,a.PortIn,a.PortOut,a.Classes,a.Reads,a.Samples,
        a.WindQueries,a.WindClasses,a.WindReads,a.WindWrites,a.Temporary,windPayload=a.Wind.Payload,
        a.Coarse,a.Mixed,a.Variation,leaves=a.Leaves.Count,a.InteriorLinks,a.Ports,
        fineSites=a.Domain.Count,activeFaces=a.Rates.Count,a.PatchSolves,localCells=64*a.PatchSolves,a.PatchIterations,
        a.WindTicks,a.PartitionTicks,a.BoundaryTicks,a.ProjectionTicks,a.LiftTicks};
    static void PortChecks()
    {
        List<object> rows=[];
        void Record(string label,object data)
        {
            rows.Add(new{label,data});
            Save("portChecks",new{checks,rows,Stopwatch.Frequency});
        }
        void Reject(string label,Action action)
        {
            try{action();}
            catch(InvalidOperationException ex){checks++;Record(label,ex.Message);return;}
            throw new InvalidOperationException("Expected rejection "+label);
        }
        var still=new Opening("T0");
        var other=new Opening("T1");
        still.Prepare(1);other.Prepare(1);
        still.Heat.Field.Advance(2);
        other.Advance(2,0);
        for(int i=0;i<still.Heat.Grid.Count;i++)
            Check(still.Heat.Field.Celsius(i)==other.Heat.Field.Celsius(i),"zero conduction");
        Record("calm",still.Heat.Field.Publish().Measure());
        var line=new Opening("T1",pure:true);
        line.Prepare(1);
        line.Advance(.5);
        Check(line.Heat.Field.Celsius(line.Hole)==35 && line.Heat.Field.Celsius(line.Hole-1)==35,"T1");
        line.Prepare(-1);line.Advance(.5);
        Check(line.Heat.Field.Celsius(line.Hole)==27.5,"reverse");
        Record("T1",line.Heat.Field.Publish().Measure());

        var g=still.Heat.Grid;
        var geometry=still.World.Geometry;
        var coarse=new ThermalGrid(g.Origin,g.Width/4,2,2,4);
        DomainPoint heater=new(-4.5,.5,.5),receive=new(-3.5,.5,.5);
        int left=g.Locate(heater);
        foreach(int sign in new[]{1,-1})
        {
            // A closed rectangle crosses the same two parents twice with opposite donors.
            AirFace[] loop=[new(left,left+1,1,sign),new(left+1,left+1+g.Width,2,sign),
                new(left+g.Width,left+1+g.Width,1,-sign),new(left,left+g.Width,2,-sign)];
            var patch=new RefinedThermalField(coarse,geometry,new(1000,0),new(4000,0),p=>p.X<-4?50:20);
            patch.SetRefined(heater,true);
            var m=patch.PatchTransfer(g,geometry,loop,receive,.5);
            var result=patch.Publish();
            Check(m.ToReceiver==15000 && result.Sample(receive)==20+15000d/64000 &&
                result.Measure().ResidualJ==0 && m.Transfers==3,"opposing donors");
            Record("opposing"+sign,new{m.Limit,m.ToReceiver,m.Transfers,temperature=result.Sample(receive)});
        }
        foreach(string name in new[]{"Fine","Mixed"})
        {
            var o=new Opening(name,pure:true);
            o.Prepare(1);
            var a=o.Air!;
            Record(name,PortMetrics(a));
            Check(Math.Abs(o.Aperture(o.Hole)-1)<1e-9,"port");
            var unique=new HashSet<(int,int,int)>();
            foreach(var f in a.Rates) Check(unique.Add((f.A,f.B,f.Axis)),"duplicate face");
            var room=new PortAir(o.Heat.Scene,g,1,name=="Mixed",sealedEnds:true);
            double net=room.Rates.Where(f=>f.A==o.Hole&&f.Axis==1).Sum(f=>f.Q);
            Check(Math.Abs(net)<=1e-9,"one opening");
            Record("one opening "+name,new{net,air=PortMetrics(room)});
            var shut=new Opening(name,closed:true);
            Reject("sealed "+name,()=>shut.Prepare(1));
            shut.Prepare(1,true);
            Check(shut.Air!.Solve.Components==2&&shut.Flux.Active.Length==0,"two components");
            Reject("iteration "+name,()=>_ = new PortAir(o.Heat.Scene,g,1,name=="Mixed",cap:0));
            var bad=new Opening(name);
            bad.World.World.StageRegion(bad.World.World.Lattice.ResolveFinest(new(0,0,0),bad.World.World.Lattice.MaxDepth-2),OccupancyAuthority.Unavailable);
            bad.World.Publish();
            var missing=WebCase.Scene("unknown",bad.World,true);
            Reject("wind coverage "+name,()=>_ = new PortAir(missing,g,1,name=="Mixed"));
            Reject("heat coverage "+name,()=>bad.Heat.Edit(missing));

            if(name=="Mixed")
            {
                // The original fixed probe had no positive transfer. Keep x=-4,
                // choose the strongest incoming face before any thermal injection.
                var incoming=a.Rates.Where(f=>f.Axis==1 && f.B>=0 && f.Q>0 &&
                    o.Heat.Center(f.A).X==-4.5).OrderByDescending(f=>f.Q).ThenBy(f=>f.A).First();
                left=incoming.A;
                heater=o.Heat.Center(left);
                receive=o.Heat.Center(incoming.B);
                var patch=new RefinedThermalField(coarse,o.World.Geometry,new(1000,0),new(4000,0));
                var mapping=patch.LastWork;
                var flux=o.Flux;
                var initial=patch.LeafCount;
                patch.SetRefined(heater,true);
                patch.RegisterSource(1,heater,30000);
                patch.Advance(1);
                patch.RemoveSource(1);
                var before=patch.Publish();
                var pre=patch.PatchTransfer(g,o.World.Geometry,a.Rates,receive,0);
                patch.SetRefined(receive,true);
                var work=patch.LastWork;
                var post=patch.PatchTransfer(g,o.World.Geometry,a.Rates,receive,0);
                var split=patch.Publish();
                double dt=Math.Min(.05,Math.Min(post.Limit,o.Heat.Field.Limit(flux,1)));
                var step=patch.PatchTransfer(g,o.World.Geometry,a.Rates,receive,dt);
                var after=patch.Publish();
                double expected=Math.Max(0,o.Aperture(left))*30000*dt;
                var fine=new HeatExperiment(o.Heat.Scene,p=>p==heater?50:20);
                fine.Field.Transport(a.Bind(fine),1,dt,20);
                double measured=1000*(fine.Field.Celsius(left+1)-20);
                Record("look ahead",new{heater,receive,incoming.Q,initial,before=before.LeafCount,split=split.LeafCount,patch.Splits,patch.Merges,
                    patch.SplitResidualJ,pre=pre.Limit,post=post.Limit,dt,expected,measured,step.ToReceiver,step.Transfers,
                    energy=after.Measure(),a.Samples,o.Builds,unknowns=a.Leaves.Count,mapping,work});
                Check(expected>0 && Math.Abs(measured-step.ToReceiver)<=1e-7 && Math.Abs(expected-measured)<=1e-7 &&
                    before.Sample(heater)==50 && before.Sample(receive)==20 && before.CellMetresAt(receive)==4 &&
                    split.CellMetresAt(receive)==1 && after.Measure().AbsoluteErrorJ<=1e-7 && patch.SplitResidualJ==0 &&
                    o.Builds==1 && o.Air==a,"pre-transfer detail");
            }
            o.Advance(.2,.25);o.Prepare(1);o.Advance(.2,1);
            Check(o.Builds==1&&o.Air==a,"reuse");
            var v=o.Heat.Field.Publish();
            var m=v.Measure();
            var old=o.Flux;
            var geo=o.World.Geometry;
            var sample=a.Wind.Acquire(1).Sample(new(.5f,.5f,.5f));
            o.Edit(false,true);
            Reject("stale "+name,()=>o.Heat.Field.Transport(old,1,.1,20));
            Reject("rebind "+name,()=>a.Bind(o.Heat));
            o.Prepare(1);
            var b=o.Air!;
            var prior=a.Rates.ToDictionary(f=>(f.A,f.B,f.Axis),f=>f.Q);
            var next=b.Rates.ToDictionary(f=>(f.A,f.B,f.Axis),f=>f.Q);
            var changed=prior.Keys.Union(next.Keys).Where(k=>Math.Abs(prior.GetValueOrDefault(k)-next.GetValueOrDefault(k))>1e-9).ToArray();
            Check(v.Measure()==m && geo.GetCell(new(-12,-3,-3))==PointOccupancy.Empty &&
                a.Wind.Acquire(1).Sample(new(.5f,.5f,.5f))==sample && o.Builds==2,"history");
            Record("distant "+name,new{o.EditTicks,o.MapTicks,o.ReadyTicks,changed=changed.Length,
                farthestX=changed.Max(k=>o.Heat.Center(k.A).X),air=PortMetrics(b)});
            PortBudget(20);
        }
        Console.WriteLine($"5B controls {checks}");
    }
}
