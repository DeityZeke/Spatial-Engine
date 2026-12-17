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

    static void AirStimulus(RoomHeat h,RoomFlow flow,int i)
    {
        if(i==0) h.Heater(1,new(-22,2,2),800);
        if(i==6) h.Heater(1,new(-2,2,2),800);
        if(i==12) h.Remove(1);
        h.Bind(flow,i<8?1:i<16?2:.5);
    }

    static object OffsetGate(int method)
    {
        var a=new ThroughPort(method,uniform:50);
        var b=new ThroughPort(method,uniform:50);
        a.Prepare(1);b.Prepare(1);
        double drift=0,offset=0;
        for(int i=0;i<1200;i++)
        {
            Check(a.Advance(.05,50)==1 && b.Advance(.05,50,-273.15)==1,"uniform step");
            if(i%4!=3) continue;
            for(int j=0;j<a.Fixture.Heat.Grid.Count;j++)
            {
                double u=a.Field.Celsius(j),v=b.Field.Celsius(j);
                drift=Math.Max(drift,Math.Max(Math.Abs(u-50),Math.Abs(v-50)));
                offset=Math.Max(offset,Math.Abs(u-v));
            }
        }
        Check(drift<=1e-6 && offset<=1e-6,"offset invariance");
        return new{method,drift,offset,relative=AuditHeat(a.Fixture.Heat,a.Field.Publish()),
            absolute=AuditHeat(b.Fixture.Heat,b.Field.Publish())};
    }

    static object PulseGate()
    {
        var fine=new Opening("Fine");
        var cases=Enumerable.Range(0,3).Select(d=>new ThroughPort(d)).ToArray();
        foreach(var x in cases) x.Field.RegisterSource(1,Opening.Heater,3000);
        fine.Heat.Field.RegisterSource(1,Opening.Heater,3000);
        double ab=0,refAb=0,near=0,peak=0,centroid=0,regional=0,leg=0,small=0,maximum=0,ledger=0;
        int arrival=0,expected=0;
        var work=new AirWork{Transfer=(f,v,j)=>{if(f.A==fine.Hole && f.Axis==1) ab+=Math.Abs(j);}};
        var control=new AirWork{Transfer=(f,v,j)=>{if(f.A==fine.Hole && f.Axis==1) refAb+=Math.Abs(j);}};
        List<object> rows=[];
        for(int i=0;i<50;i++)
        {
            if(i==5)
            {
                fine.Heat.Field.RemoveSource(1);
                foreach(var o in cases) o.Field.RemoveSource(1);
            }
            if(i is 0 or 20 or 40)
            {
                ab=refAb=0;
                if(i==40) fine.Edit(true);
                fine.Prepare(i<20?1:-1,i==40);
                foreach(var o in cases)
                {
                    if(i==40) o.Fixture.Edit(true);
                    o.Prepare(i<20?1:-1,i==40);
                    CheckDense(cases[0].Air,o.Bound);
                    Check(Math.Abs(o.OpeningRate()-(i==40?0:i==0?1:-1))<=1e-9,"fixed ports");
                }
            }
            for(int j=0;j<4;j++)
            {
                Check(fine.Advance(.05,work:control)==1,"fine CFL");
                foreach(var o in cases) Check(o.Advance(.05,work:o==cases[0]?work:null)==1,"pulse CFL");
            }
            var baseline=cases[0].Field;
            var f=fine.Heat.Field;
            double total=0,other=0,xsum=0,osum=0,down=0,odown=0,high=0,ohigh=0;
            for(int j=0;j<fine.Heat.Grid.Count;j++)
            {
                double a=baseline.Celsius(j),b=f.Celsius(j);
                for(int k=1;k<3;k++) maximum=Math.Max(maximum,Math.Abs(a-cases[k].Field.Celsius(j)));
                if(f.Materials.Occupied[j]) continue;
                var p=fine.Heat.Center(j);
                if(Math.Abs(p.X-.5)<=2 && Math.Abs(p.Y-.5)<=2 && Math.Abs(p.Z-.5)<=2) near=Math.Max(near,Math.Abs(a-b));
                double e=(a-20)*1000,r=(b-20)*1000;
                total+=e;other+=r;xsum+=p.X*e;osum+=p.X*r;
                high=Math.Max(high,a);ohigh=Math.Max(ohigh,b);
                if(p.X>=1){down+=e;odown+=r;}
            }
            foreach(var o in cases)
            {
                var v=o.Field.Publish();
                ledger=Math.Max(ledger,AuditHeat(o.Fixture.Heat,v));
                Check(Math.Abs(v.Measure().InjectedJ-600*Math.Min(5,i+1))<=1e-7 && o.Field.SourceCount==(i<5?1:0),
                    "source lifetime");
            }
            peak=Math.Max(peak,Math.Abs(high-ohigh));
            centroid=Math.Max(centroid,Math.Abs(xsum/total-osum/other));
            void Compare(double a,double b,ref double worst)
            {
                if(b>=100) worst=Math.Max(worst,Math.Abs(a-b)/b);
                else small=Math.Max(small,Math.Abs(a-b));
            }
            Compare(down,odown,ref regional);Compare(ab,refAb,ref leg);
            if(arrival==0 && baseline.Celsius(fine.Probe)>=20.1) arrival=i+1;
            if(expected==0 && f.Celsius(fine.Probe)>=20.1) expected=i+1;
            rows.Add(new{index=i,down,odown,ab,refAb,high,ohigh});
        }
        Check(maximum<=1e-9 && arrival>0 && expected>0 && Math.Abs(expected-arrival)<=1 &&
            near<=1 && peak<=1 && centroid<=.25 && regional<=.1 && leg<=.1 && small<=10,"fine pulse");
        return new{maximum,near,peak,centroid,arrival,expected,regional,leg,small,ledger,rows};
    }

    static HashSet<((RoomPoint,int)?,(RoomPoint,int)?)> Supports(RoomHeat h)
    {
        var v=h.Publish();
        (RoomPoint,int)? Id(int i)=>i<0?null:(v.Cells[i].P,v.Cells[i].H);
        return RatesOf(h).Keys.Select(k=>(Id(k.Item1),Id(k.Item2))).ToHashSet();
    }
    static object AdaptiveGate(PortAir[] air,bool cache=false)
    {
        var readers=air.Select(a=>new PortConsumer(a)).ToArray();
        var flows=readers.Select((c,d)=>c.Room(cache && d==2)).ToArray();
        var heat=air.Select(a=>ChannelHeat(a)).ToArray();
        var samples=air.Select(a=>a.Samples).ToArray();
        var retained=heat.Select(h=>h.Publish()).ToArray();
        var sets=new HashSet<((RoomPoint,int)?,(RoomPoint,int)?)>[3];
        var reuse=new int[3];var mapped=new int[3];
        var sub=new List<double>[] {[],[],[]};
        for(int d=0;d<3;d++)
        {
            int slot=d;
            heat[d].Audit=(_,dt)=>{if(dt<0 && double.IsFinite(dt)) sub[slot].Add(-dt);};
            heat[d].Bind(flows[d],1);
            sets[d]=Supports(heat[d]);
        }
        double maxTemp=0,maxEnergy=0,maxLimit=0,maxDt=0,maxQ=0;
        List<object> rows=[];
        for(int i=0;i<24;i++)
        {
            for(int d=0;d<3;d++)
            {
                var h=heat[d];var b=heat[0];
                long prior=h.Bindings;
                AirStimulus(h,flows[d],i);
                h.Advance(1);VerifyRoom(h);
                if(prior!=h.Bindings)
                {
                    var current=Supports(h);
                    mapped[d]+=current.Count;
                    reuse[d]+=current.Count(sets[d].Contains);sets[d]=current;
                }
                var v=h.Publish();var r=b.Publish();
                Check(h.Count==b.Count && h.Steps==b.Steps && h.Merges==b.Merges && h.SourceSplits==b.SourceSplits &&
                    h.TransferSplits==b.TransferSplits && h.Events.SequenceEqual(b.Events),"topology");
                for(int j=0;j<h.Count;j++)
                {
                    var a=v.Cells[j];var refCell=r.Cells[j];
                    if((a.P,a.H,a.Solid)!=(refCell.P,refCell.H,refCell.Solid)) throw new InvalidOperationException("support");
                    maxTemp=Math.Max(maxTemp,Math.Abs(a.Temperature-refCell.Temperature));
                    maxEnergy=Math.Max(maxEnergy,Math.Abs(a.Energy-refCell.Energy));
                }
                maxLimit=Math.Max(maxLimit,Math.Abs(h.Stable-b.Stable));
                maxQ=Math.Max(maxQ,RateError(h,b));
                maxEnergy=Math.Max(maxEnergy,Math.Max(Math.Abs(h.Boundary-b.Boundary),Math.Abs(h.Input-b.Input)));
                if(i is 0 or 3 or 6 or 8 or 23)
                    rows.Add(new{d,i,h.Count,h.EndpointHits,h.EndpointMisses,h.Remembered,h.Input,h.Boundary,h.Residual,h.Steps,h.Bindings,
                        structure=Demand(h,air[0],readers[d])});
            }
        }
        for(int d=0;d<3;d++)
        {
            maxDt=Math.Max(maxDt,sub[0].Zip(sub[d],(a,b)=>Math.Abs(a-b)).Max());
            Check(air[d].Leaves.Count==536 && air[d].Samples==samples[d] && retained[d].Sample(First)==20,"reuse");
            var uniform=ChannelHeat(air[d],start:27);
            uniform.Bind(flows[d],1);uniform.Refine(new(-22,2,2),4);
            for(int i=0;i<60;i++) uniform.Advance(1);
            VerifyRoom(uniform);
            Check(uniform.Merges>0 && uniform.Publish().Cells.ToArray().All(c=>Math.Abs(c.Temperature-27)<=1e-6),"condensation");
        }
        Check(maxTemp<=1e-9 && maxEnergy<=1e-7 && maxLimit<=1e-11 && maxDt<=1e-11 && maxQ<=1e-11,"adaptive agreement");
        return new{maxTemp,maxEnergy,maxLimit,maxDt,maxQ,reuse,mapped,samples,rows};
    }
    static void TransferAir(string name)
    {
        var pulse=PulseGate();
        var uniform=Enumerable.Range(0,3).Select(OffsetGate).ToArray();
        Save(name,new{pulse,uniform,checks});
        var air=Enumerable.Range(0,3).Select(d=>Channel(32,d)).ToArray();
        var adaptive=AdaptiveGate(air);
        List<object> remaps=[];
        for(int round=-2;round<7;round++)
        for(int k=0;k<3;k++)
        {
            int d=(round+k+3)%3;
            long start=Stamp();
            var h=ChannelHeat(air[d]);
            var reader=new PortConsumer(air[d]);
            var flow=reader.Room();
            h.Bind(flow,1);
            long initial=h.Ticks[(int)RoomHeat.Phase.Map];
            double sum=0;
            for(int i=0;i<24;i++)
            {
                AirStimulus(h,flow,i);
                h.Advance(1);
                var v=h.Publish();sum+=v.Sample(new(6,2,2))+v.Joules(new(4,-16,-16),new(64,16,16));
            }
            long elapsed=Stamp()-start;
            if(round>=0) remaps.Add(new{d,round,elapsed,sum,initial,repeat=h.Ticks[(int)RoomHeat.Phase.Map]-initial,
                h.Ticks,reader.Work});
        }
        TransferBudget();
        Save(name,new{pulse,uniform,adaptive,remaps,checks,Host.PeakWorkingSet64,Stopwatch.Frequency});
        Console.WriteLine($"INTEGRATED PASS {checks}");
    }
}
