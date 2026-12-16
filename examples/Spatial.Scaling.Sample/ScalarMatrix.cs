using SpatialLab.Flow;
using SpatialLab.Scaling;

internal static partial class Program
{
    record Variant(string Label,string Layout,int Distance,ScalarFilter Filter,WindowMode Mode=WindowMode.FXA);
    static Variant[] Variants(int d)=>
    [
        new("F0","A",16,ScalarFilter.F0),new("repeat","A",16,ScalarFilter.F0),
        new("FX","A",16,ScalarFilter.FX),new("FA","A",16,ScalarFilter.FA),
        new("FXA","A",16,ScalarFilter.FXA),new("U","U2",16,ScalarFilter.F0),
        new("UXA","U2",16,ScalarFilter.FXA),new("short","A",d,ScalarFilter.F0),
        new("shortXA","A",d,ScalarFilter.FXA),new("shortU","U2",d,ScalarFilter.FXA)
    ];
    static void FilterMatrix(bool large)
    {
        int d=ShortDistance;
        List<object> rows=[];
        void CaseRun(World s,bool primary)
        {
            var c=s.C;
            int slab=large?16:0;
            var a=new Solve(s,"E","A",slab,spread:16);
            var b=new Solve(s,"E","A",slab,spread:d);
            if(primary || large)
                Check(Str(All(LoadReference(c.Name),"trials").First(t=>Str(t,"mode")=="E"),"hash")==
                    a.Probe.Hash.ToString("X16"),"accepted long field");
            foreach(var v in Variants(d))
            {
                if(v.Label=="repeat" || !primary && v.Layout=="U2" ||
                    !primary && !large && v.Distance!=16) continue;
                var reference=v.Distance==16?a:b;
                var meter=new Meter();
                var run=new Solve(s,"E",v.Layout,slab,reference:large?null:reference.Data,spread:v.Distance,filter:v.Filter);
                var costs=meter.Stop();
                Same(reference,run);
                if(v.Layout=="U2" && v.Filter!=ScalarFilter.F0)
                {
                    var uniform=new Solve(s,"E","U2",spread:v.Distance);
                    Exact(uniform.Work,run.Work);
                    Check(uniform.Probe.Hash==run.Probe.Hash,"exact U2");
                }
                var plainMeter=new Meter();
                var plain=new Solve(s,"E",v.Layout,slab,capture:false,spread:v.Distance,filter:v.Filter);
                var plainCost=plainMeter.Stop();
                Check(plain.Data.AsSpan().SequenceEqual(run.Data),"uninstrumented output");
                Match(plain.Work,run.Work,true);
                rows.Add(new{c.Name,v,costs,plainCost,plainMs=plain.Ms,w=Cost(run)});
            }
            Console.WriteLine($"{c.Name} matched");
        }
        if(large)
        {
            foreach(var c in new[]{new Case("prefix2048",Length:2048),new("heightLong",Height:64,Length:2048),
                new("longDense",Spacing:2,Length:2048)}) CaseRun(new(c),false);
        }
        else
        {
            foreach(var c in PrincipalF) CaseRun(new(c),true);
            foreach(var c in new[]{Case.Check(),Case.Posts(),new Case("clearing",Length:256,ForestEnd:128,Clearing:128)})
                CaseRun(new(c),false);
            for(int i=0;i<7;i++) CaseRun(new("stress"+i,Adverse(i),false),false);
            var s=new World(PrincipalF[0]);
            foreach(var mode in new[]{"R","E"})
            {
                var x=new Solve(s,mode,"A",spread:0);
                rows.Add(new{Name="sparse",v=new Variant(mode=="R"?"A3":"B2","A",0,ScalarFilter.F0),w=Cost(x)});
            }
        }
        Save(large?"long":"matrix",rows);
        Console.WriteLine($"PASS {(large?"long":"matrix")} {checks}");
    }
}
