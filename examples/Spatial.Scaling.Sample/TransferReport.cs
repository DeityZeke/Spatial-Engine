using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static void TransferReport()
    {
        using var time=Table("timing","worker,lane,warmed,drift,coldMs,wallMs,cpuMs,wallPerSimS,cpuPerSimS,wallPer60Hz,setupMs,postSetupMs,advanceMs,advancePerCallMs,publishMs,readMs,sourceMs,reverseMs,closureMs,peakClosureMs,peakOperationMs,bytes,g0,g1,g2,pauseMs,lohLastGcMax");
        using var gate=Table("gate","worker,lane,stable,wallSaving,wallFloor,wallPass,setupSaving,setupFloor,setupPass");
        string[] keys=["A0","AR","A1","A2","A3"];
        List<(string,double[])> lines=[];
        for(int i=1;i<=3;i++)
        {
            var file=Load("transferTime"+i);
            double unit=1000/V(file,"Frequency");
            Dictionary<string,(double wall,double setup,bool stable)> costs=[];
            foreach(var warm in All(file,"warm"))
            {
                string key=Str(warm,"lane");
                double seconds=key[0] switch{'A'=>24,'S'=>.1,'M'=>1,_=>10};
                var w=All(file,"rows").Where(r=>Str(r,"lane")==key).ToArray();
                J Run(J a)=>a.GetProperty("run");
                double Per(J a)=>V(a,"ticks")*unit/V(Run(a),"Trials");
                double drift=w.TakeLast(2).Average(Per)/w.Take(2).Average(Per)-1;
                double wall=Median(w.Select(Per)),cpu=Median(w.Select(a=>V(a,"cpuMs")/V(Run(a),"Trials")));
                double Ms(string k)=>Median(w.Select(a=>V(Run(a),k)*unit/V(Run(a),"Trials")));
                double setup=Ms("Setup");
                costs[key]=(wall,setup,warm.GetProperty("stable").GetBoolean() && Math.Abs(drift)<=.2);
                time.WriteLine(Line(i,key,Str(warm,"stable"),drift,All(warm,"trials")[0].GetDouble(),wall,cpu,wall/seconds,
                    cpu/seconds,wall/(seconds*60),setup,Median(w.Select(a=>Per(a)-unit*V(Run(a),"Setup")/V(Run(a),"Trials"))),
                    Ms("Update"),Median(w.Select(a=>V(Run(a),"Update")*unit/V(Run(a),"Updates"))),Ms("Publish"),Ms("Read"),
                    Ms("Source"),Ms("Reverse"),Ms("Close"),w.Max(a=>V(Run(a),"WorstClose"))*unit,w.Max(a=>V(Run(a),"Worst"))*unit,
                    Median(w.Select(a=>V(a,"bytes")/V(Run(a),"Trials"))),w.Sum(a=>V(a,"g0")),w.Sum(a=>V(a,"g1")),w.Sum(a=>V(a,"g2")),
                    w.Sum(a=>V(a,"pauseMs")),w.Max(a=>V(a,"lohAfterLastGC"))));
            }
            foreach(var (lane,c) in costs.Where(p=>p.Key[1] is not ('R' or '0')))
            {
                var b=costs[lane[0]+"0"];var dup=costs[lane[0]+"R"];
                bool stable=b.stable && dup.stable && c.stable;
                double total=1-c.wall/b.wall,initial=1-c.setup/b.setup;
                double floor=Math.Max(.1,2*Math.Abs(1-dup.wall/b.wall)),prep=Math.Max(.1,2*Math.Abs(1-dup.setup/b.setup));
                gate.WriteLine(Line(i,lane,stable,total,floor,stable&&total>floor,initial,prep,stable&&initial>prep));
            }
            lines.Add(("Worker "+i,keys.Select(k=>costs[k].wall).ToArray()));
        }
        Plot("replay","Predictive heat with prepared movement","Complete milliseconds per 24 simulated seconds including construction. R repeats D0.",["D0","R","D1","D2","D3"],lines.ToArray());

        using var demand=Table("demand","case,lane,air,connections,thermal,possible,expanded,internal,combinable,opposingPairs,directed,streams,imbalance,maps,direct,nativeFine,tilesDivided,bricks,internalFine,emitted,fullFallbacks,fallbackFaces");
        void Structural(string label,double lane,J s)
        {
            var producer=s.GetProperty("producer");
            var w=s.TryGetProperty("work",out var x)?x:s.GetProperty("Work");
            demand.WriteLine(Line(label,lane,V(producer,"volumes"),V(producer,"connections"),V(s,"thermal"),V(s,"possible"),
                V(s,"expanded"),V(s,"internalFaces"),V(s,"combinable"),V(s,"opposed"),V(s,"relationships"),V(s,"Streams"),
                V(s,"peak"),V(w,"Bindings"),V(w,"Direct"),V(w,"NativeFine"),V(w,"Divided"),V(w,"Bricks"),V(w,"Internal"),
                V(w,"Emitted"),V(w,"Fallbacks"),V(w,"FallbackFaces")));
        }
        foreach(var r in All(Load("transferChecks"),"rows"))
        {
            var data=r.GetProperty("data");
            if(data.ValueKind==System.Text.Json.JsonValueKind.Object && data.TryGetProperty("data",out var s))
                Structural(Str(r,"test"),V(data,"d"),s);
        }
        using var fidelity=Table("accuracy","worker,method,pulseD0K,nearFineK,peakFineK,centroidM,arrivalDifferenceS,regionalRelative,legRelative,pulseLedgerJ,uniformK,offsetK,adaptiveMaxK,adaptiveJ,limitS,substepS,pairRate,unchanged,compared,medianRepeatShare");
        using var memory=Table("memory","worker,island,width,d,occupancyAndFlow,airAndWind,adapter,upstream,initialHeat,binding,activeHeat,history,complete,constructionTraffic,preparationTraffic,boundTraffic,growthTraffic,windPayload,ownerPayload,leafCapacityBytes,imbalancePayload,movementPayload,rateCapacityBytes,routePayload,streamCapacityBytes,remembered,upstreamPerAir,upstreamPerConnection,thermalPerVolume,upstreamPerExpanded,completePerPair");
        using var extent=Table("extent","worker,island,width,d,totalMs,prepareMs,windMs,partitionMs,projectionMs,liftOrRetainMs,heatMs,bindAndSourceMs,advanceMs,publishMs,readMs,bytes,cpuMs,observed,streams,boundaryJ,checksum");
        for(int i=1;i<=2;i++)
        {
            var replay=Load("transferAir"+i);
            var pulse=replay.GetProperty("pulse");var adaptive=replay.GetProperty("adaptive");
            foreach(var r in All(replay,"uniform"))
            {
                int d=(int)V(r,"method");
                fidelity.WriteLine(Line(i,d,V(pulse,"maximum"),V(pulse,"near"),V(pulse,"peak"),V(pulse,"centroid"),
                    .2*(V(pulse,"arrival")-V(pulse,"expected")),V(pulse,"regional"),V(pulse,"leg"),V(pulse,"ledger"),
                    V(r,"drift"),V(r,"offset"),V(adaptive,"maxTemp"),V(adaptive,"maxEnergy"),V(adaptive,"maxLimit"),
                    V(adaptive,"maxDt"),V(adaptive,"maxQ"),All(adaptive,"reuse")[d],All(adaptive,"mapped")[d],
                    Median(All(replay,"remaps").Where(a=>V(a,"d")==d).Select(a=>V(a,"repeat")/V(a,"elapsed")))));
            }
            if(i==1) foreach(var r in All(adaptive,"rows")) Structural($"adaptive-{V(r,"i")+1}s",V(r,"d"),r.GetProperty("structure"));
            var file=Load("transferMemory"+i);
            double unit=1000/V(file,"Frequency");
            foreach(var r in All(file,"live"))
            {
                var s=r.GetProperty("demand");var p=s.GetProperty("producer");
                double width=V(r,"width"),d=V(r,"d"),up=V(r,"upstream");
                bool island=r.GetProperty("island").GetBoolean();
                if(i==1) Structural((island?"island-":"channel-")+width,d,s);
                memory.WriteLine(Line(i,island,width,d,V(r,"occupancy"),V(r,"producer"),V(r,"adapter"),up,
                    V(r,"initial"),V(r,"binding"),V(r,"thermal"),V(r,"history"),V(r,"complete"),V(r,"construction"),
                    V(r,"preparation"),V(r,"init"),V(r,"growth"),V(p,"wind"),V(p,"owners")*4,V(r,"leafCapacity")*20,
                    V(p,"imbalance")*8,V(p,"MovementBytes"),24*V(p,"capacity"),40*V(r,"routeCount"),V(r,"StreamPayload"),
                    V(r,"Remembered"),up/V(p,"volumes"),up/V(p,"connections"),V(r,"thermal")/V(s,"thermal"),
                    up/V(s,"expanded"),V(r,"complete")/V(s,"relationships")));
                var samples=All(file,"rows").Where(a=>V(a,"width")==width && V(a,"d")==d && Str(a,"island")==Str(r,"island")).ToArray();
                double Mean(string k)=>Median(samples.Select(a=>V(a,k)/V(a,"n")));
                double Ms(string k)=>Mean(k)*unit;
                extent.WriteLine(Line(i,island,width,d,Ms("total"),Ms("prepare"),Ms("wind"),Ms("partition"),Ms("projection"),
                    Ms("transfer"),Ms("build"),Ms("bind"),Ms("step"),Ms("publish"),Ms("sample"),Mean("allocation"),
                    Mean("cpuMs"),V(samples[0],"Count"),V(samples[0],"Streams"),V(samples[0],"Boundary"),Mean("checksum")));
            }
        }
        using var shop=Table("workshop","stage,d,speed,active,capacity,air,connections,windMs,partitionMs,projectionMs,liftOrRetainMs,bindMs,brickNestedMs,correctionNestedMs,orderNestedMs,fallbackNestedMs,editMs,validMs,advanceMs,publishMs,totalMs,bytes,tempDeltaK,ledgerJ");
        var fileShop=Load("transferShop");
        foreach(var r in All(fileShop,"rows"))
        {
            var p=r.GetProperty("air");var w=r.GetProperty("Work");
            double T(J v,string k)=>1000*V(v,k)/V(fileShop,"Frequency");
            shop.WriteLine(Line(V(r,"stage"),V(r,"d"),V(r,"speed"),V(r,"Used"),V(r,"capacity"),V(p,"volumes"),
                V(p,"connections"),T(p,"WindTicks"),T(p,"PartitionTicks")+T(p,"BoundaryTicks"),T(p,"ProjectionTicks"),
                T(p,"LiftTicks"),T(r,"BindTicks"),T(w,"BrickTicks"),T(w,"CorrectionTicks"),T(r,"OrderTicks"),
                T(w,"FallbackTicks"),T(r,"edit"),T(r,"valid"),T(r,"advance"),T(r,"publish"),T(r,"elapsed"),
                V(r,"alloc"),V(r,"delta"),V(r,"error")));
        }
    }
}
