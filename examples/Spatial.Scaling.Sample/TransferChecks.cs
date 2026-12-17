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

    static readonly long TransferStart=Stamp();
    static void TransferBudget()
    {
        Host.Refresh();
        if(Stopwatch.GetElapsedTime(TransferStart).TotalMinutes>=17 || Host.PeakWorkingSet64>2500L<<20 ||
            GC.GetTotalAllocatedBytes()>128L<<30) throw new InvalidOperationException("5D guard");
    }
    static object Producer(PortAir a)=>new{volumes=a.Leaves.Count,connections=a.InteriorLinks+a.Ports,
        a.InteriorLinks,a.Ports,a.Coarse,a.Method,a.Samples,a.Classes,a.Reads,a.WindQueries,a.WindWrites,
        a.Solve,a.Peak,a.PortIn,a.PortOut,a.MovementBytes,a.WindTicks,a.ProjectionTicks,a.PartitionTicks,a.BoundaryTicks,
        a.LiftTicks,a.PatchSolves,a.Temporary,wind=a.Wind.Payload,owners=a.Owner.Length,imbalance=a.Imbalance.Length,
        expanded=a.Rates.Count,capacity=a.Rates.Capacity};

    static Dictionary<(int,int),double> RatesOf(RoomHeat h)
    {
        Dictionary<(int,int),double> rates=[];
        foreach(var (from,to,q) in h.MappedRates()) rates[(from,to)]=rates.GetValueOrDefault((from,to))+q;
        return rates;
    }
    static double RateError(RoomHeat a,RoomHeat b)
    {
        var x=RatesOf(a);var y=RatesOf(b);
        Check(x.Count==y.Count && x.Keys.All(y.ContainsKey),"directed endpoints");
        return x.Select(p=>Math.Abs(p.Value-y[p.Key])).DefaultIfEmpty().Max();
    }
    static object Demand(RoomHeat h,PortAir reference,PortConsumer consumer)
    {
        var pairs=RatesOf(h);
        var residual=new double[h.Count];
        foreach(var ((a,b),q) in pairs)
        {
            if(a>=0) residual[a]+=q;
            if(b>=0) residual[b]-=q;
        }
        double peak=residual.Max(v=>Math.Abs(v));
        Check(peak<=1e-9,"independent local balance");
        int opposed=pairs.Keys.Count(k=>k.Item1<k.Item2 && k.Item1>=0 && pairs.ContainsKey((k.Item2,k.Item1)));
        var grid=reference.Domain;
        int internalFaces=0,possible=0;
        foreach(var f in reference.Rates)
        {
            var a=At(grid,f.A);
            var b=f.B<0?default:At(grid,f.B);
            if(f.B>=0 && a.Block(h.PitchAt(a))==b.Block(h.PitchAt(b))) internalFaces++;
        }
        for(int i=0;i<grid.Count;i++)
        {
            if(reference.Owner[i]<0) continue;
            if(i%grid.Width==0) possible++;
            if(i%grid.Width==grid.Width-1 || reference.Owner[i+1]>=0) possible++;
            if(i/grid.Width%grid.Height<grid.Height-1 && reference.Owner[i+grid.Width]>=0) possible++;
            int j=i+grid.Width*grid.Height;
            if(j<grid.Count && reference.Owner[j]>=0) possible++;
        }
        return new{thermal=h.Count,possible,expanded=reference.Rates.Count,internalFaces,relationships=pairs.Count,
            combinable=reference.Rates.Count-internalFaces-pairs.Count,opposed,h.Streams,peak,
            producer=Producer(consumer.Air),work=System.Text.Json.JsonSerializer.SerializeToElement(consumer.Work,Json)};
    }

    static void CheckDense(PortAir reference,AirFlux candidate)
    {
        Check(candidate.Used==reference.Rates.Count,"active dense count");
        var net=new double[reference.Domain.Count];
        for(int i=0;i<candidate.Used;i++)
        {
            var f=candidate.Active[i];var r=reference.Rates[i];
            if(f.A!=r.A || f.B!=r.B || f.Axis!=r.Axis ||
               BitConverter.DoubleToInt64Bits(f.Q)!=BitConverter.DoubleToInt64Bits(r.Q))
                throw new InvalidOperationException($"Face {i} {f} expected {r}");
            net[f.A]+=f.Q;
            if(f.B>=0) net[f.B]-=f.Q;
        }
        Check(net.All(x=>Math.Abs(x)<=1e-9),"dense balance");
    }

    static void TransferChecks()
    {
        List<object> rows=[];
        void Record(string test,object data)
        {
            TransferBudget();
            rows.Add(new{test,data});
            Save("transferChecks",new{rows,checks,Host.PeakWorkingSet64,Stopwatch.Frequency});
        }
        void Reject(string label,Action test)
        {
            try{test();}catch(InvalidOperationException ex){Record(label,ex.Message);checks++;return;}
            throw new InvalidOperationException("accepted "+label);
        }
        var world=new WindScene(new(-4,0,4,4,8,1){Inlet=0},1,4);
        world.Publish();
        var scene=WebCase.Scene("pair",world,true);
        var grid=new ThermalGrid(default,8,4,4);
        RoomPoint east=new(16,0,0),end=new(32,16,16);
        RoomHeat Heat(int mode=1,double uniform=20)=>new(mode,default,end,scene.Geometry,4,
            empty:new(1000,0),start:uniform){Reservoir=uniform};
        foreach(var (label,coarse,split,circuit) in new[]{
            ("aligned",true,false,0),("refined",true,true,0),("fineAir",false,false,0),
            ("counterflow",false,false,1),("mirrored",false,false,-1)})
        {
            PortAir? original=null;
            RoomHeat? baseline=null;
            for(int d=0;d<3;d++)
            {
                var air=new PortAir(scene,grid,1,coarse,stop:circuit!=0,transfer:d,circuit:circuit);
                original??=air;
                Check(air.Leaves.Count==(coarse?2:128),"partition");
                var read=new PortConsumer(air);
                var h=Heat();
                h.Heater(1,default,1920000);h.Advance(1);h.Remove(1);
                if(split) h.Refine(east,4);
                h.Bind(read.Room(),1);
                baseline??=h;
                double diff=RateError(baseline,h);
                Check(diff<=1e-11,"rate grouping");
                h.Advance(.5);VerifyRoom(h);
                var view=h.Publish();
                double carried=view.Joules(east,end);
                Check(Math.Abs(carried-15000)<=1e-7,"signed energy");
                if(split)
                {
                    Check(Math.Abs(view.Sample(east)-20.9375)<1e-9 && view.Sample(new(20,0,0))==20,"localized deposit");
                    h.Advance(.5);VerifyRoom(h);
                    Check(h.Publish().Sample(new(20,0,0))>20 && view.Sample(new(20,0,0))==20,"internal motion");
                }
                if(d==2) Check(read.Work.Bricks==(split?1:0),"selective brick");
                Record(label,new{d,carried,diff,h.Stable,data=Demand(h,original,read)});
            }
        }
        for(int d=0;d<3;d++)
        {
            var air=new PortAir(scene,grid,1,true,transfer:d);
            var read=new PortConsumer(air);
            var h=Heat(4,27);
            h.Bind(read.Room(),1);
            h.Refine(east,4);h.Advance(3);
            Check(h.Count==2 && h.Merges==1 && h.Streams==(d==0?48:3),"return to coarse");
            VerifyRoom(h);
            Record("retreat",new{d,h.Count,h.Merges,h.Streams,read.Work});
            Reject("submeter",()=>new RoomHeat(4,default,end,scene.Geometry).Bind(read.Room(),1));
            var o=new ThroughPort(d);
            o.Prepare(1);
            var refAir=new PortAir(o.Fixture.Heat.Scene,o.Fixture.Heat.Grid,1,true);
            CheckDense(refAir,o.Bound);
            Check(Math.Abs(o.OpeningRate()-1)<1e-9,"aperture");
            var prior=o.Field.Acquire();
            var measure=prior.Measure();
            var old=o.Bound;
            o.Fixture.Edit(true);
            Reject("stale",()=>o.Field.Transport(old,1,.1,20));
            Reject("sealed forcing",()=>o.Prepare(1));
            o.Prepare(1,true);
            Check(o.Bound.Used==0 && o.Air.Solve.Components==2 && prior.Measure()==measure,"sealed");
            var closed=new Opening("Mixed",closed:true);
            o.Advance(.5);closed.Heat.Field.Advance(.5);
            for(int j=0;j<closed.Heat.Grid.Count;j++)
                if(o.Field.Celsius(j)!=closed.Heat.Field.Celsius(j)) throw new InvalidOperationException("still parity");
            var bad=o.Fixture.World;
            bad.World.StageRegion(bad.World.Lattice.ResolveFinest(default(GridPoint),bad.World.Lattice.MaxDepth-2),
                OccupancyAuthority.Unavailable);
            bad.Publish();
            Reject("coverage",()=>_ = new PortAir(WebCase.Scene("missing",bad,true),o.Fixture.Heat.Grid,1,true,transfer:d));
            Record("barrier",new{d,open=refAir.Rates.Count,closed=o.Bound.Used,components=o.Air.Solve.Components});
        }
        Console.WriteLine($"TRANSFER PASS {checks}");
    }
}
