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

    static readonly RoomPoint[][] Destinations=[
        [First],[First,Second],[First,Second,new(19,19,20),new(5,20,19)],[First,Second]];
    static readonly long LocalStart=Stamp();
    static void LocalBudget()
    {
        Host.Refresh();
        if(Stopwatch.GetElapsedTime(LocalStart).TotalMinutes>13 || Host.PeakWorkingSet64>2500L<<20 ||
            GC.GetTotalAllocatedBytes()>128L<<30) throw new InvalidOperationException("Local budget");
    }
    static RoomHeat LocalRoom(int m,int scenario=1,bool trace=false)
    {
        if(m==-2)
        {
            var fixedField=new RoomHeat(2,default,End,Empty,trace:trace);
            foreach(var p in Destinations[scenario]) Halo(fixedField,p);
            return fixedField;
        }
        return Create(m==-1?0:4,trace,locality:Math.Max(m,0));
    }
    static void Stimulus(RoomHeat h,int scenario,int second)
    {
        if(second==12) {h.Remove(1);h.Remove(2);return;}
        if(second==0 && scenario==3) h.Heater(2,Second,800);
        if(second==0 || scenario==1 && second==6 || scenario==2 && second is 3 or 6 or 9)
            h.Heater(1,Destinations[scenario][second/(scenario==2?3:6)],800);
    }
    static RoomHeat[] Trio(Func<int,RoomHeat> build,RoomHeat.Tape tape)
    {
        var fields=Enumerable.Range(0,3).Select(build).ToArray();
        foreach(var h in fields)
        {
            h.Audit=tape.Observe;
            h.Work=new();
        }
        return fields;
    }
    static void Together(RoomHeat[] fields,RoomHeat.Tape tape,double dt)
    {
        foreach(var h in fields)
        {
            try
            {
                tape.Begin(h.Locality==0);h.Advance(dt);tape.End(h);
                VerifyRoom(h);
            }
            catch(Exception e)
            {
                throw new InvalidOperationException($"L{h.Locality} time {h.Seconds:R}, step {h.Steps}",e);
            }
        }
    }
    static void SameView(RoomHeat[] fields)
    {
        var v=fields[0].Publish();
        foreach(var h in fields.Skip(1))
        {
            var w=h.Publish();
            Check(v.Cells.SequenceEqual(w.Cells),"ordered publication");
            foreach(var c in v.Cells)
                if(BitConverter.DoubleToInt64Bits(v.Sample(c.P))!=BitConverter.DoubleToInt64Bits(w.Sample(c.P)))
                    throw new InvalidOperationException("temperature bits");
        }
    }
    static object LocalDetail(RoomHeat h)=>new{h.Locality,h.Work,h.Ticks,h.ArcCapacity,detail=Detail(h)};
    static void LocalExact()
    {
        var archived=All(Load(Path.GetFullPath("docs/evidence/sandbox.5c/roomAccuracy")),"rows").Where(r=>V(r,"m")==4).ToArray();
        List<object> rows=[];
        foreach(bool native in new[]{false,true})
        {
            var tape=new RoomHeat.Tape();
            var fields=Trio(m=>LocalRoom(m,trace:true),tape);
            var old=fields.Select(h=>h.Publish()).ToArray();
            foreach(var h in fields) h.Heater(1,First,0);
            int per=native?1:10;
            for(int i=0;i<(native?24:360)*per;i++)
            {
                if(i%per==0) foreach(var h in fields) Stimulus(h,1,i/per);
                Together(fields,tape,1d/per);
                int sec=(i+1)/per;
                if((i+1)%per!=0 || sec>24 && sec is not (60 or 120 or 240 or 360)) continue;
                LocalBudget();
                SameView(fields);
                var l=fields[0];
                if(!native)
                {
                    var expected=archived.Single(r=>V(r,"sec")==sec);
                    var detail=expected.GetProperty("detail");
                    Check(V(detail,"Count")==l.Count && V(detail,"Energy")==l.Energy &&
                        V(expected,"probe")==l.Publish().Sample(new(6,3,3)) &&
                        V(expected,"a")==l.Publish().Joules(default,new(8,8,8)),"archived replay");
                }
            }
            Check(old.All(v=>v.Cells.Length==8 && v.Sample(First)==20),"immutable baseline");
            rows.Add(new{native,tape.Words,tape.Reconstructions,fields=fields.Select(LocalDetail).ToArray()});
            Save("localExact",new{rows,checks,Host.PeakWorkingSet64});
        }
        Console.WriteLine($"EXACT PASS {checks}");
    }

    static void LocalChurn()
    {
        List<object> rows=[];
        var tape=new RoomHeat.Tape();
        var geometry=new ThermalGeometry();
        var fields=Trio(m=>new RoomHeat(4,new(-16,-16,-16),new(16,16,16),geometry.Acquire(),
            trace:true,locality:m,start:21),tape);
        RoomPoint a=new(-1,0,0),b=new(0,0,0);
        var history=fields.Select(h=>h.Publish()).ToArray();
        for(int cycle=0;cycle<32;cycle++)
        {
            foreach(var h in fields)
            {
                h.Refine(a,1,true);h.Refine(b,1,true);h.Refine(b,1);
                h.VerifyConnections();
                Check(h.Count==260,"adjacent split");
            }
            Together(fields,tape,2.2);
            Together(fields,tape,.2);
            SameView(fields);
            Check(fields.All(h=>h.Count==8),"adjacent retreat");
            rows.Add(new{cycle,capacity=fields.Select(h=>new{h.ArcCapacity,h.EdgeBytes,h.ScratchBytes,h.Merges}).ToArray()});
        }
        foreach(var h in fields) h.Refine(a,1);
        Together(fields,tape,1.95);
        foreach(var h in fields) h.Heater(1,b,800);
        Together(fields,tape,.1);
        Check(fields.All(h=>h.Events.Any(e=>e.Kind=="merge") && h.Events.Any(e=>e.Kind=="source")),"split beside merge");
        for(int i=0;i<80;i++)
        {
            if(i%5==0)
                foreach(var h in fields)
                {
                    h.Heater(1,i%10==0?a:b,800);
                    h.Heater(2,i%10==0?b:a,i%15==0?0:800);
                }
            Together(fields,tape,.1);
        }
        var replacement=geometry.Apply([new(new(0,0,0),true)]).After;
        foreach(var h in fields)
        {
            h.Remove(1);h.Remove(2);h.Replace(replacement);
            h.VerifyConnections();
            try{h.Bind(Circuit(),1);throw new Exception("stale accepted");}
            catch(InvalidOperationException){checks++;}
        }
        var bad=new OccupancyWorld(new(4,4,4,4));
        bad.StageRegion(bad.Lattice.ResolveFinest(default(GridPoint),bad.Lattice.MaxDepth-2),OccupancyAuthority.Unavailable);
        var missing=bad.Publish();
        foreach(var h in fields)
        {
            try{h.Replace(missing);throw new Exception("unknown accepted");}
            catch(InvalidOperationException){checks++;}
        }
        Together(fields,tape,.1);SameView(fields);
        Check(history.All(v=>v.Sample(a)==21 && v.Cells.Length==8),"history");
        var wind=Trio(m=>LocalRoom(m,trace:true),tape);
        var circuit=Circuit();
        foreach(var h in wind){h.Bind(circuit,1);h.Heater(1,First,800);}
        for(int i=0;i<60;i++)
        {
            if(i==20) foreach(var h in wind){h.Remove(1);h.Bind(circuit,2);}
            Together(wind,tape,.1);
        }
        SameView(wind);
        LocalBudget();
        Save("localChurn",new{checks,rows,tape.Words,tape.Reconstructions,fields=fields.Select(LocalDetail),
            wind=wind.Select(LocalDetail),Host.PeakWorkingSet64});
        Console.WriteLine($"CHURN PASS {checks}");
    }
}
