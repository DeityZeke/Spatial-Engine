using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static void LocalReport()
    {
        using var timing=Table("timing","worker,key,warm,drift,wallMs,cpuMs,msPerSimSec,msPerTick,advanceMsPerCall,worstMs,bytesPerReplay,gen0,gen1,gen2,pauseMs,lohMax");
        using var phases=Table("phases","worker,key,constructionInclusiveMs,sourceMs,updateInclusiveMs,publishMs,pointMs,regionMs,predictMs,splitMs,mergeMs,connectMs,mapMs,stabilityMs,conductMs,advectMs,retireNestedMs,packNestedMs,probeNestedMs,orderedSlots,predictions,condensation");
        string[] keys=["1C0","1C2","1L0","1D0","1L1","1L2","1L3"];
        var totals=new List<(string,double[])>();
        var cpu=new List<(string,double[])>();
        for(int i=1;i<=3;i++)
        {
            var file=Load("localTime"+i);
            double unit=1000/V(file,"Frequency");
            Dictionary<string,double> wall=[],processor=[];
            foreach(var warm in All(file,"warm"))
            {
                string key=Str(warm,"lane");
                var w=All(file,"rows").Where(r=>Str(r,"lane")==key).ToArray();
                J Run(J a)=>a.GetProperty("run");
                double Per(J a)=>V(a,"ticks")*unit/V(Run(a),"Trials");
                double drift=w.TakeLast(2).Average(Per)/w.Take(2).Average(Per)-1;
                wall[key]=Median(w.Select(Per));
                processor[key]=Median(w.Select(a=>V(a,"cpuMs")/V(Run(a),"Trials")));
                timing.WriteLine(Line(i,key,Str(warm,"stable"),drift,wall[key],processor[key],wall[key]/24,wall[key]/1440,
                    Median(w.Select(a=>V(Run(a),"Update")*unit/V(Run(a),"Updates"))),w.Max(a=>V(Run(a),"Worst"))*unit,
                    Median(w.Select(a=>V(a,"bytes")/V(Run(a),"Trials"))),w.Sum(a=>V(a,"g0")),w.Sum(a=>V(a,"g1")),w.Sum(a=>V(a,"g2")),
                    w.Sum(a=>V(a,"pauseMs")),w.Max(a=>V(a,"lohAfterLastGC"))));
            }
            totals.Add(("Worker "+i,keys.Select(k=>wall[k]).ToArray()));
            cpu.Add(("Worker "+i,keys.Select(k=>processor[k]).ToArray()));
            foreach(var d in All(file,"diagnostics"))
            {
                var run=d.GetProperty("run");
                var work=d.GetProperty("data").GetProperty("Work");
                phases.WriteLine(Line(i,Str(d,"lane"),V(run,"Construct")*unit,V(run,"Source")*unit,V(run,"Update")*unit,
                    V(run,"Publish")*unit,V(run,"Point")*unit,V(run,"Region")*unit)+","+
                    Line(All(run,"Ticks").Select(x=>(object)(x.GetDouble()*unit)).ToArray())+","+
                    Line(V(work,"RetireTicks")*unit,V(work,"PackTicks")*unit,V(work,"RepairTicks")*unit,
                        V(work,"Global"),V(work,"Prediction"),V(work,"Condensation")));
            }
        }
        string[] lanes=keys.Select(k=>k[1..]).ToArray();
        Plot("replay","Complete original replay","Median wall milliseconds per 24 simulated seconds  /  D0 repeats L0",lanes,totals.ToArray());
        Plot("processor","Complete process CPU","Median CPU milliseconds per replay  /  coarse host timer",lanes,cpu.ToArray());

        using var scale=Table("resident","worker,leaves,location,contacts,removed,added,splitProbes,globalSlots,stability,packed,reverseScans,sortComparisons,splitUs,mergeUs,advanceUs,allocation,live,arcCapacity,predictTwoCalls,mergeTwoCalls");
        using var extent=Table("extent","worker,width,port,location,thermal,air,history,complete,wallMs,prepareMs,buildMs,stepMs,publishMs,sampleMs,checksum");
        using var memory=Table("live","worker,location,thermal,view,initial,constructionAllocation,growthAllocation,arcCapacity,edges,scratch,lists");
        for(int i=1;i<=2;i++)
        {
            var file=Load("localScale"+i);
            double u=1e6/V(file,"Frequency");
            var top=All(file,"topology");
            double Med(J r,string k)=>Median(All(r,k).Select(x=>x.GetDouble()));
            foreach(var r in top)
            {
                var w=r.GetProperty("repair");
                var eligibility=r.GetProperty("eligibility");
                scale.WriteLine(Line(i,V(r,"Count"),V(r,"location"),V(r,"Contacts"),V(r,"removed"),V(r,"added"),
                    V(w,"Probes"),V(w,"Global"),V(w,"Stability"),V(w,"Packed"),V(w,"ReverseScans"),V(w,"SortComparisons"),
                    u*Med(r,"split"),u*Med(r,"merge"),u*Med(r,"advance"),Med(r,"allocated"),V(r,"live"),V(r,"after"),
                    V(eligibility,"Prediction"),V(eligibility,"Condensation")));
            }
            foreach(var r in All(file,"live"))
            {
                var detail=r.GetProperty("detail");
                if(V(r,"width")==8)
                {
                    memory.WriteLine(Line(i,V(r,"location"),V(r,"thermal"),V(r,"history"),V(r,"initial"),V(r,"construction"),
                        V(r,"growth"),V(r,"ArcCapacity"),V(detail,"EdgeBytes"),V(detail,"ScratchBytes"),V(detail,"ListBytes")));
                    continue;
                }
                var samples=All(file,"rows").Where(a=>V(a,"width")==V(r,"width") &&
                    V(a,"location")==V(r,"location") && Str(a,"port")==Str(r,"port")).ToArray();
                double Cost(string k)=>Median(samples.Select(a=>V(a,k)/V(a,"n")))*u/1000;
                extent.WriteLine(Line(i,V(r,"width"),Str(r,"port"),V(r,"location"),V(r,"thermal"),V(r,"upstream"),
                    V(r,"history"),V(r,"complete"),Cost("total"),Cost("prepare"),Cost("build"),Cost("step"),
                    Cost("publish"),Cost("sample"),V(samples[0],"checksum")));
            }
            if(i==1)
            {
                var a=top.Where(r=>V(r,"location")==1).ToArray();
                var labels=a.Select(r=>Str(r,"Count")).ToArray();
                Plot("work","One split at fixed local geometry","Contacts created vs leaf count  /  L1 packs all surviving faces again",labels,
                    ("L1 new",a.Select(r=>V(r,"added")).ToArray()),("L1 packed",a.Select(r=>V(r.GetProperty("repair"),"Packed")).ToArray()));
                Plot("repair","Split latency with increasing residency","Worker 1 medians in microseconds  /  32 isolated cycles per size",labels,
                    Enumerable.Range(0,3).Select(m=>("L"+m,top.Where(r=>V(r,"location")==m).Select(r=>u*Med(r,"split")).ToArray())).ToArray());
            }
        }
        using var accuracy=Table("policy","schedule,mode,arrival,peakK,localK,seamK,boxJ,centroidM,failedSeam,failedEnergy,failedAny,peakLeaves,finalLeaves,merges");
        var policy=Load("localPolicy");
        foreach(var scenario in All(policy,"summaries"))
        {
            int index=0;
            foreach(int m in new[]{-1,-2,0,3})
            {
                var data=All(policy,"rows").Where(a=>V(a,"scenario")==V(scenario,"scenario") && V(a,"m")==m).ToArray();
                int Miss(string k)=>data.Count(a=>!a.GetProperty("pass").GetProperty(k).GetBoolean());
                int missed=data.Count(a=>a.GetProperty("pass").EnumerateObject().Any(p=>!p.Value.GetBoolean()));
                var field=All(scenario,"fields")[index];
                accuracy.WriteLine(Line(V(scenario,"scenario"),m,All(scenario,"arrival")[index],data.Max(a=>V(a,"peakError")),
                    data.Max(a=>V(a,"max")),data.Max(a=>V(a,"seam")),data.Max(a=>V(a,"boxError")),data.Max(a=>V(a,"centroid")),
                    Miss("seam"),Miss("energy"),missed,V(field,"PeakCount"),V(field,"Count"),V(field,"Merges")));
                index++;
            }
        }
        var series=All(policy,"rows").Where(r=>V(r,"scenario")==2 && V(r,"sec")<=24).ToArray();
        Plot("mobile","Four-site heater movement","Authoritative leaf count vs simulated seconds  /  move at 3, 6 and 9 s",Enumerable.Range(1,24).Select(n=>n.ToString()).ToArray(),
            new[]{-2,0,3}.Select(m=>(m==-2?"C2":"L"+m,series.Where(r=>V(r,"m")==m).Select(r=>V(r,"Count")).ToArray())).ToArray());
        using var air=Table("air","worker,location,totalMs,advanceMs,connectMs,mapMs,advectMs,bytes");
        for(int i=1;i<=2;i++)
        {
            var f=Load("localAir"+i);
            double u=1000/V(f,"Frequency");
            for(int m=0;m<3;m++)
            {
                var rows=All(f,"rows").Where(a=>V(a,"location")==m).ToArray();
                double Phase(int p)=>u*Median(rows.Select(r=>All(r.GetProperty("data"),"Ticks")[p].GetDouble()));
                air.WriteLine(Line(i,m,u*Median(rows.Select(a=>V(a,"total"))),u*Median(rows.Select(a=>V(a,"advance"))),
                    Phase(3),Phase(4),Phase(7),Median(rows.Select(a=>V(a,"bytes")))));
            }
        }
    }
}
