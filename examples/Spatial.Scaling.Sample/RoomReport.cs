using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static void RoomReport()
    {
        var accuracy=All(Load("roomAccuracy"),"rows");
        J[] Series(int m)=>accuracy.Where(r=>V(r,"m")==m).ToArray();
        J D(J a)=>a.GetProperty("detail");
        double N(J a,string key,int depth)=>All(D(a),key)[depth].GetDouble();
        var c4=Series(4);
        var seconds=c4.Take(24).Select(r=>Str(r,"sec")).ToArray();
        (string,double[]) Curve(int m,string key,double offset=0)=>("C"+m,Series(m).Take(24).Select(r=>V(r,key)-offset).ToArray());
        Plot("temperature","Peak above 20 °C","Matched 0.1 s schedule  /  kelvin vs seconds  /  C2–C4 nearly overlap C0",seconds,
            Curve(0,"peak",20),Curve(1,"peak",20),Curve(3,"peak",20),Curve(4,"peak",20));
        Plot("front","Furthest warm center along X","Meters above the 20.05 °C threshold on the source line vs seconds  /  zero means none",seconds,
            Curve(0,"front"),Curve(1,"front"),Curve(3,"front"),Curve(4,"front"));
        var labels=c4.Select(r=>Str(r,"sec")).ToArray();
        const string cadence="Seconds at observation  /  last four intervals expanded or compressed to equal spacing";
        Plot("depth","C4 authority by width",cadence,labels,
            ("4 m",c4.Select(r=>N(r,"retained",0)).ToArray()),("1 m",c4.Select(r=>N(r,"retained",1)).ToArray()),
            ("0.25 m",c4.Select(r=>N(r,"retained",2)).ToArray()));
        Plot("active","Active and retained C4 volumes",cadence,labels,
            ("Retained",c4.Select(r=>V(D(r),"Count")).ToArray()),
            ("Active",c4.Select(r=>All(D(r),"active").Sum(v=>v.GetDouble())).ToArray()));
        double[] Events(string key)=>c4.Select(r=>V(D(r),key)).ToArray();
        Plot("events","Cumulative topology changes in C4",cadence,labels,
            ("Source splits",Events("SourceSplits")),("Transfer splits",Events("TransferSplits")),("Merges",Events("Merges")));
        var replay=All(All(Load("roomReplay2"),"rows")[2],"trace");
        Plot("air","Independent resolutions in the opening replay","Volumes vs simulated second  /  C4  /  1 m minimum width",seconds,
            ("Air unknowns",replay.Select(r=>V(r,"unknowns")).ToArray()),("Heat leaves",replay.Select(r=>V(r,"Count")).ToArray()));
        using var costs=Table("timing","worker,lane,warm,drift,medianMs,cpuMsPerSimSec,wallMsPerSimSec,wallMsPerTick,msPerCall,msPerSubstep,worstMs,allocationPerReplay,g0,g1,g2,pauseMs,lohAfterGCmax");
        using var breakdown=Table("phases","worker,candidate,constructionInclusiveMs,sourcesMs,updateInclusiveMs,publicationMs,pointMs,regionMs,predictMs,splitMs,mergeMs,connectMs,mapMs,stabilityMs,conductMs,advectMs");
        for(int worker=1;worker<=3;worker++)
        {
            var file=Load("roomTime"+worker);
            double unit=1000/V(file,"Frequency");
            var medians=new Dictionary<string,double>();
            foreach(var warm in All(file,"warm"))
            {
                string lane=Str(warm,"lane");
                var windows=All(file,"rows").Where(r=>Str(r,"lane")==lane).ToArray();
                J Run(J r)=>r.GetProperty("run");
                double Per(J r)=>V(r,"ticks")*unit/V(Run(r),"Trials");
                double wall=medians[lane]=Median(windows.Select(Per));
                double drift=windows.TakeLast(2).Average(Per)/windows.Take(2).Average(Per)-1;
                costs.WriteLine(Line(worker,lane,Str(warm,"stable"),drift,wall,
                    Median(windows.Select(r=>V(r,"cpuMs")/V(Run(r),"Trials")))/24,wall/24,wall/1440,
                    Median(windows.Select(r=>V(Run(r),"Update")*unit/V(Run(r),"Updates"))),
                    Median(windows.Select(r=>V(Run(r),"Update")*unit/V(Run(r),"Steps"))),
                    windows.Max(r=>V(Run(r),"Worst"))*unit,Median(windows.Select(r=>V(r,"bytes")/V(Run(r),"Trials"))),
                    windows.Sum(r=>V(r,"g0")),windows.Sum(r=>V(r,"g1")),windows.Sum(r=>V(r,"g2")),
                    windows.Sum(r=>V(r,"pauseMs")),windows.Max(r=>V(r,"lohAfterLastGC"))));
            }
            string[] phases=All(file,"phases").Select(p=>p.ToString()).ToArray();
            foreach(var diag in All(file,"diagnostics"))
            {
                var run=diag.GetProperty("run");
                var values=All(run,"Ticks").Select(x=>x.GetDouble()*unit).ToArray();
                breakdown.WriteLine(Line(worker,V(diag,"m"),V(run,"Construct")*unit,V(run,"Source")*unit,
                    V(run,"Update")*unit,V(run,"Publish")*unit,V(run,"Point")*unit,V(run,"Region")*unit)+","+
                    Line(values.Cast<object>().ToArray()));
                if(worker==1 && V(diag,"m")==4)
                    Plot("phases","Instrumented C4 work in milliseconds","Worker 1  /  24 s native replay  /  exclusive kernel phases and observation, setup included in phases",
                        [..phases,"Publish","Read"],("Elapsed",[..values,V(run,"Publish")*unit,(V(run,"Point")+V(run,"Region"))*unit]));
            }
            if(worker==1)
            {
                int[] modes=[0,2,3,4];
                Plot("trade","Worst local error and replay cost","Two units  /  matched errors in millikelvin and worker 1 native elapsed milliseconds  /  coarse fails",
                    modes.Select(m=>"C"+m).ToArray(),("Local mK",modes.Select(m=>Series(m).Max(r=>V(r,"local"))*1000).ToArray()),
                    ("Replay ms",modes.Select(m=>medians["C"+m]).ToArray()));
            }
        }
        using var scaling=Table("extent","worker,port,width,constructionBytes,growthBytes,airBytes,thermalBytes,historyBytes,bytesPerLeaf,wallMs,cpuMs,prepMs,buildMs,advanceMs,publishMs,sampleMs");
        for(int worker=1;worker<=2;worker++)
        {
            var f=Load("roomMemory"+worker);
            double unit=1000/V(f,"Frequency");
            var live=All(f,"live").Where(r=>V(r,"width")!=8).ToArray();
            foreach(var r in live)
            {
                var data=All(f,"rows").Where(a=>V(a,"width")==V(r,"width") && Str(a,"port")==Str(r,"port")).ToArray();
                double Ms(string k)=>Median(data.Select(x=>V(x,k)/V(x,"n")))*(k=="cpuMs"?1:unit);
                scaling.WriteLine(Line(worker,Str(r,"port"),V(r,"width"),V(r,"construction"),V(r,"growth"),V(r,"upstream"),
                    V(r,"thermal"),V(r,"history"),V(r,"thermal")/V(D(r),"Count"),Ms("total"),Ms("cpuMs"),Ms("prepare"),
                    Ms("build"),Ms("step"),Ms("publish"),Ms("sample")));
            }
            if(worker==1) Plot("memory","Live managed storage before publication","KiB after collection  /  width in meters  /  implicit heat and complete channel are separate fixtures",
                live.Select(r=>(r.GetProperty("port").GetBoolean()?"Port ":"Heat ")+Str(r,"width")).ToArray(),
                ("Heat",live.Select(r=>V(r,"thermal")/1024).ToArray()),("Air and adapter",live.Select(r=>V(r,"upstream")/1024).ToArray()));
        }
    }
}
