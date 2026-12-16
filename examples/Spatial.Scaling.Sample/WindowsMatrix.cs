using System.Text.Json;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;

internal static partial class Program
{
    static readonly WindowMode[] Candidates=[WindowMode.R,WindowMode.E,WindowMode.W,WindowMode.C];
    static Variant[] WindowVariants()=>
        (from d in new[]{16,3} from id in new[]{"FXA","R","E","W","repeat","C","U","UC"}
         select new Variant(id+d,id.StartsWith('U')?"U2":"A",d,ScalarFilter.FXA,
            id switch{"repeat" or "U"=>WindowMode.FXA,"UC"=>WindowMode.C,_=>Enum.Parse<WindowMode>(id)})).ToArray();

    static void Archived(string name,Solve a,bool large)
    {
        var data=JsonSerializer.Deserialize<JsonElement>(File.ReadAllBytes(
            Path.Combine("docs/evidence/sandbox.4b-f",large?"long.json":"matrix.json")));
        string label=(a.Probe.Uniform,a.Options.Spread) switch
        {
            (true,16)=>"UXA",(true,3)=>"shortU",(false,16)=>"FXA",_=>"shortXA"
        };
        var prior=data.EnumerateArray().Single(x=>Str(x,"Name")==name && Str(x.GetProperty("v"),"Label")==label).GetProperty("w");
        Check(a.Probe.Hash.ToString("X16")==Str(prior,"hash") &&
            a.Work.TransitionHash.ToString("X16")==Str(prior,"state"),"4B-F "+name+label);
    }

    static void WindowsBaseline()
    {
        List<object> rows=[];
        foreach(var c in PrincipalF)
        {
            var s=new World(c);
            foreach(var v in WindowVariants().Where(v=>v.Mode==0 && !v.Label.StartsWith("repeat")))
            {
                var a=new Solve(s,"E",v.Layout,spread:v.Distance,filter:v.Filter);
                Archived(c.Name,a,false);
                var b=new Solve(s,"E",v.Layout,capture:false,spread:v.Distance,filter:v.Filter);
                Check(a.Data.AsSpan().SequenceEqual(b.Data),"baseline");
                rows.Add(new{c.Name,v.Label,b.Ms,b.PublishMs,w=Cost(a)});
            }
        }
        Save("baseline2",rows);
        Console.WriteLine($"PASS {rows.Count} archived fields and front hashes, fresh FXA builds");
    }

    static void WindowsMatrix(bool large)
    {
        List<object> rows=[];
        void Test(World s,bool archive=false)
        {
            var c=s.C;
            int slab=large?16:0;
            foreach(int d in new[]{16,3})
            {
                Solve? adaptive=null;
                foreach(string layout in new[]{"A","U2"})
                {
                    Solve? oracle=null;
                    foreach(var v in WindowVariants().Where(v=>v.Distance==d && v.Layout==layout && !v.Label.StartsWith("repeat")))
                    {
                        var m=new Meter();
                        var a=new Solve(s,"E",layout,slab,spread:d,filter:v.Filter,windows:v.Mode,profile:true);
                        var cost=m.Stop();
                        if(archive && v.Mode==0 && (!large || layout=="A")) Archived(c.Name,a,large);
                        oracle??=a;
                        adaptive??=a;
                        Same(adaptive,a);
                        Exact(oracle.Work,a.Work);
                        var z=a.Work.Windows!;
                        var old=oracle.Work.Windows!;
                        Check(z.EligibilityHash==old.EligibilityHash && z.Active==old.Active &&
                            z.SplitLag[1]==a.Probe.Resplits && z.SplitLag.SequenceEqual(old.SplitLag),"eligibility or churn");
                        m=new Meter();
                        var b=new Solve(s,"E",layout,slab,false,spread:d,filter:v.Filter,windows:v.Mode);
                        var plain=m.Stop();
                        Check(a.Data.AsSpan().SequenceEqual(b.Data),"plain");
                        Match(a.Work,b.Work,true);
                        bool r=v.Mode.HasFlag(WindowMode.R),e=v.Mode.HasFlag(WindowMode.E),win=v.Mode.HasFlag(WindowMode.W);
                        long mix=a.Work.MixingPlanes;
                        long visits=r?z.RestoreVisits:mix*c.W*c.H;
                        long copied=e?0:4*mix*c.W*c.H;
                        long cleared=z.ClearedRows*c.W*24+z.Contributions*4+(win?0:8L*c.H*c.L);
                        rows.Add(new{c.Name,c.W,c.H,c.L,s.Trees,v.Label,slab,visits,copied,cleared,
                            denseRestore=r?0:mix,denseWindow=win?0:c.L,
                            maskR=Ms(z.RecoveryMaskTicks),maskW=Ms(z.WindowMaskTicks),
                            copy=Ms(z.CopyTicks),clear=Ms(z.ClearTicks),z,cost,plain,plainMs=b.Ms,w=Cost(a)});
                    }
                }
            }
            Console.WriteLine($"Matched {c.Name}");
        }
        if(large)
        {
            foreach(var c in new[]{new Case("prefix2048",Length:2048),new("heightLong",Height:64,Length:2048),
                new("longDense",Spacing:2,Length:2048)})
                try {Test(new(c),true);}
                catch(Limit ex){Console.WriteLine($"STOP {c.Name} {ex.Message}");}
        }
        else
        {
            foreach(var c in PrincipalF) Test(new(c),true);
            var tall=new World(PrincipalF[2]);
            foreach(int h in new[]{16,32,128,256})
            {
                try
                {
                    var s=new World(new Case("height"+h,Height:h,Length:256));
                    Check(tall.Cells.SetEquals(s.Cells),"vertical");
                    Test(s);
                }
                catch(Limit ex) when(h>64){Console.WriteLine($"STOP {h} m height {ex.Message}");}
            }
            foreach(var c in new[]{Case.Posts(),Case.Posts("repeatPosts") with{Rows=7},Case.Check(),Case.Check(64),
                new Case("clearing",Length:384,ForestEnd:128,Clearing:128)}) Test(new(c));
            string[] names=["empty","flat","one","corners","alternating","blocked","repeatEdges"];
            for(int i=0;i<names.Length;i++) Test(new(names[i],Adverse(i),false));
            Test(new("wall",WindScene.Wall(length:48),false));
            foreach(bool shut in new[]{false,true}) Test(new("duct"+shut,WindScene.Wall(3,shut:shut,length:48),true));
        }
        Save(large?"long2":"matrix2",rows);
        Console.WriteLine($"PASS {checks} checks, {rows.Count} profiles");
    }
}
