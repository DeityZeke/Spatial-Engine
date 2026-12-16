using System.Globalization;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    private record Measurement(string Name,int D,int Round,string Id,double Prep,double Full,double Cpu,
        double Sample,double Publish,double Bytes,double Pause,double[] Gc,double P50,double P95,double P99,
        double Max,double PeakObserved,double Loh,double Drift,bool Warm,int Count,double Checksum);

    static IEnumerable<Measurement> WindowsData(int round)
    {
        foreach(var r in All(Load("bench"+round),"rows"))
        {
            string id=Str(r,"layout");
            int d=id.EndsWith('3')?3:16;
            var windows=All(r,"windows");
            var ready=All(r,"latency").Select(x=>x.GetDouble()).ToArray();
            double M(string key)=>Median(windows.Select(w=>V(w,key)));
            yield return new(Str(r,"Name"),d,round,id.TrimEnd('1','6','3'),M("Prepare"),M("Full"),M("Cpu"),
                M("Sample"),M("Publish"),M("Bytes"),windows.Sum(x=>V(x,"Pause")),
                [..Enumerable.Range(0,3).Select(i=>windows.Sum(x=>V(x,"G"+i)))],
                Median(ready),Pct(ready,.95),Pct(ready,.99),ready.Max(),windows.Max(x=>V(x,"Live")),
                windows.Max(x=>V(x,"Loh")),V(r,"drift"),r.GetProperty("stable").GetBoolean(),ready.Length,M("Value"));
        }
        var session=Load("original"+round);
        double ms=1000/V(session,"Frequency");
        foreach(var row in All(session,"rows").Where(r=>r.TryGetProperty("label",out _)))
        {
            string id=Str(row,"label");
            int d=id.EndsWith('3')?3:16;
            var trials=All(row,"trials");
            double M(string key)=>Median(trials.Select(t=>V(t,key)));
            var ready=trials.SelectMany(t=>All(t,"Available")).Select(x=>x.GetDouble()*ms).ToArray();
            var means=trials.Select(t=>V(t,"Prep")*ms/61).ToArray();
            Check(ready.Length==366 && trials.All(t=>V(t,"Checksum")==M("Checksum")),"replay");
            yield return new("ordinary",d,round,id.TrimEnd('1','6','3'),Median(means),M("Total")*ms,M("Cpu100ns")/1e4,
                M("Sample")*ms,M("Handoff")*ms/61,M("Alloc"),trials.Sum(t=>V(t,"Pause100ns"))/1e4,
                [..Enumerable.Range(0,3).Select(i=>trials.Sum(t=>All(t,"GCCounts")[i].GetDouble()))],
                Median(ready),Pct(ready,.95),Pct(ready,.99),ready.Max(),V(row,"live"),trials.Max(t=>V(t,"LOH")),
                Median(means.Skip(3))/Median(means.Take(3))-1,true,ready.Length,M("Checksum"));
        }
    }

    static void WindowsReport()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var data=Enumerable.Range(1,3).SelectMany(WindowsData).ToArray();
        Check(data.Length==162,"complete workers");
        using var times=Table("timing","fixture,d,round,id,prepMs,fullMs,cpuMs,sampleMs,handoffMs,bytes,pauseMs,g0,g1,g2,p50Ready,p95Ready,p99Ready,maxReady,managedSample,lohSample,drift,warm,count,savingMs,savingPct,stable");
        using var summary=Table("summary","fixture,d,id,prepMs,refMs,savedMs,pct,minPct,maxPct,noisePct,gatePct,status,fullMs,p50Ready,at1Hz,at2Hz,at5Hz,at10Hz,at20Hz");
        foreach(var group in data.GroupBy(x=>(x.Name,x.D)))
        {
            var set=group.ToDictionary(x=>(x.Id,x.Round));
            double Ref(int i)=>Math.Min(set[("FXA",i)].Prep,set[("repeat",i)].Prep);
            double noise=Enumerable.Range(1,3).Max(i=>Math.Max(set[("FXA",i)].Prep,set[("repeat",i)].Prep)/Ref(i)-1);
            double gate=Math.Max(.1,2*noise);
            foreach(var entries in group.GroupBy(x=>x.Id).OrderBy(g=>g.Key))
            {
                var id=entries.Key;
                bool uniform=id.StartsWith("U");
                double Baseline(int i)=>uniform?set[("U",i)].Prep:Ref(i);
                double Save(Measurement x)=>1-x.Prep/Baseline(x.Round);
                bool Reliable(Measurement x)=>x.Warm && Math.Abs(x.Drift)<=.10;
                bool Stable(Measurement x)=>Reliable(x) && (uniform?Reliable(set[("U",x.Round)]):
                    Reliable(set[("FXA",x.Round)]) && Reliable(set[("repeat",x.Round)]));
                foreach(var x in entries)
                {
                    Check(x.Name=="ordinary"?x.Checksum==set[("FXA",x.Round)].Checksum:
                        Math.Abs(x.Checksum-set[("FXA",x.Round)].Checksum)<1e-7,"same consumer");
                    times.WriteLine(Line(x.Name,x.D,x.Round,id,x.Prep,x.Full,x.Cpu,x.Sample,x.Publish,x.Bytes,x.Pause,
                        x.Gc[0],x.Gc[1],x.Gc[2],x.P50,x.P95,x.P99,x.Max,x.PeakObserved,x.Loh,x.Drift,x.Warm,x.Count,
                        Baseline(x.Round)-x.Prep,100*Save(x),Stable(x)));
                }
                double prep=Median(entries.Select(x=>x.Prep)),old=Median(entries.Select(x=>Baseline(x.Round)));
                string status=id is "FXA" or "repeat" or "U"?"control":!entries.All(Stable)?"inconclusive":
                    entries.Min(Save)>=gate?"clears":entries.Min(Save)<=-gate?"loss":"below";
                summary.WriteLine(Line(group.Key.Name,group.Key.D,id,prep,old,old-prep,100*(1-prep/old),
                    100*entries.Min(Save),100*entries.Max(Save),100*noise,100*gate,status,
                    Median(entries.Select(x=>x.Full)),Median(entries.Select(x=>x.P50)),prep,2*prep,5*prep,10*prep,20*prep));
            }
        }
        foreach(var c in PrincipalF)
        {
            string[] labels=["FXA","repeat","R","E","W","C","U","UC"];
            Plot(c.Name,c.Name+"   /   preparation in ms","Three worker medians. See timing.csv for drift and summary.csv for decisions.",labels,
                new[]{16,3}.Select(d=>("Recovery "+d+" m",labels.Select(l=>Median(data.Where(x=>
                    x.Name==c.Name && x.D==d && x.Id==l).Select(x=>x.Prep))).ToArray())).ToArray());
        }
        Plot("ordinary","Ordinary replay   /   build availability in ms","Median across 366 builds per entry per host. Excludes unchanged acquisitions.",
            ["Host 1","Host 2","Host 3"],(from d in new[]{16,3} from id in new[]{"FXA","C"}
                select (id+d,data.Where(x=>x.Name=="ordinary" && x.D==d && x.Id==id).Select(x=>x.P50).ToArray())).ToArray());
        WindowsProfiles();
        Console.WriteLine($"PASS {data.Length} timed entries");
    }

    static void WindowsProfiles()
    {
        using var work=Table("work","fixture,id,lanes,liveAtOpen,liveAfter,windowVisits,windowSkipRows,windowSkipLanes,restoreVisits,restoreSkipRows,restoreSkipLanes,eligible,exposed,positiveExposed,adjusted,starts,extended,expired,cut,expiryChanges,finalSteps,resetOnly,maskStores,cleared,copied,fullRestore,fullWindow,outputs,geometry,visits,splits,merges");
        using var phases=Table("phases","fixture,id,plainMs,plainCpu,allocated,scratch,retained,diagMs,observer,init,geometry,window,maskW,exchange,clear,copy,discover,pairs,restore,maskR,split,merge,routing,access,cue,continueWrite");
        using var churn=Table("churn","fixture,id,visits,continues,continuedCells,outputCells,splits,merges,lag1,lag2,lag3to8,lag9plus,unmatched,immediatePct,knownAtK1,knownAtK2,repeatedImmediate,visitsPerChange");
        var matrix=Load("matrix2").EnumerateArray().Concat(Load("long2").EnumerateArray()).ToArray();
        foreach(var row in matrix)
        {
            var name=Str(row,"Name");
            var id=Str(row,"Label");
            var w=row.GetProperty("w");
            var z=row.GetProperty("z");
            double A(string k)=>V(w,k);
            double Z(string k)=>V(z,k);
            double cells=A("Writes"),restore=V(row,"visits"),windows=Z("WindowVisits");
            work.WriteLine(Line(name,id,cells,Z("Active"),A("liveSum"),windows,Z("WindowSkipRows"),cells-windows,
                restore,Z("RestoreSkipRows"),A("MixingPlanes")*V(row,"H")*V(row,"W")-restore,Z("Eligible"),Z("Exposed"),
                Z("PositiveExposed"),A("Recovery"),A("Starts"),A("Resets"),A("Expired"),A("Cut"),
                A("Starts")+A("Resets")+A("Expired")+A("Cut"),Z("FinalSteps"),Z("ResetOnly"),A("MaskWrites"),
                V(row,"cleared"),V(row,"copied"),V(row,"denseRestore"),V(row,"denseWindow"),cells,A("Queries"),A("Visits"),A("Splits"),A("Merges")));
            var plain=row.GetProperty("plain");
            phases.WriteLine(Line(name,id,V(row,"plainMs"),V(plain,"cpuMs"),V(plain,"allocated"),A("Scratch"),A("retained"),
                A("Ms"),A("observer"),A("init"),A("geometry"),A("window"),V(row,"maskW"),A("exchange"),
                V(row,"clear"),V(row,"copy"),A("discovery"),A("pairs"),A("restore"),V(row,"maskR"),
                A("split"),A("merge"),A("routing"),A("access"),A("cue"),A("writesMs")));
            if(id.StartsWith('U')) continue;
            var lag=All(z,"SplitLag").Select(x=>x.GetInt64()).ToArray();
            long changes=w.GetProperty("Splits").GetInt64()+w.GetProperty("Merges").GetInt64();
            churn.WriteLine(Line(name,id,A("Visits"),Z("Continues"),Z("ContinuedCells"),cells,A("Splits"),A("Merges"),
                lag[1],lag[2],lag.Skip(3).Take(6).Sum(),lag.Skip(9).Sum(),A("Merges")-lag.Sum(),
                A("Merges")==0?"":100*lag[1]/A("Merges"),Z("KnownNext"),Z("KnownBeyond"),Z("Repeated"),
                changes==0?"":A("Visits")/changes));
        }
        void Compare(string file,string title,string subtitle,string[] names,string[] labels,Func<J,double> measure)
        {
            string[] models=["FXA16","C16","FXA3","C3"];
            Plot(file,title,subtitle,labels,models.Select(id=>(id,names.Select(name=>measure(matrix.Single(
                r=>Str(r,"Name")==name && Str(r,"Label")==id))).ToArray())).ToArray());
        }
        string[] heights=["height16","height32","heightForest"];
        Compare("vertical","Vertical extent   /   million window visits","Identical 256 m stand. The 16 m ceiling also clips the wake.",
            heights,["16 m","32 m","64 m"],r=>V(r.GetProperty("z"),"WindowVisits")/1e6);
        Compare("traffic","Exchange and live scratch   /   MiB","Explicit clears and copies only. Includes extension scratch resets.",
            heights,["16 m","32 m","64 m"],r=>(V(r,"cleared")+V(r,"copied"))/1048576);
        string[] longNames=["prefix2048","heightLong","longDense"];
        string[] corridors=["8 m, H32","8 m, H64","2 m, H32"];
        Compare("streamed","2,048 m traversal   /   ms","Single plain diagnostic per entry. Includes full output to a 16-plane ring.",
            longNames,corridors,r=>V(r,"plainMs"));
        Compare("resplits","Immediate resplits   /   percent of merges","Identical decisions within distance. C overlays FXA.",
            longNames,corridors,r=>100*V(r.GetProperty("w"),"Resplits")/V(r.GetProperty("w"),"Merges"));
    }
}
