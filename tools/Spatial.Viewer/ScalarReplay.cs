using SpatialLab.Flow;
using Godot;

public partial class SandboxLab
{
    private void WindowReplay(int round,List<object> rows)
    {
        string[] labels=["FXA16","C3","repeat16","FXA3","C16","repeat3"];
        Dictionary<int,double> checksums=new();
        for(int j=0;j<labels.Length;j++)
        {
            var label=labels[(round*2+j)%labels.Length];
            int distance=label.EndsWith("3")?3:16;
            string model=$"scalar-FXA-{distance}"+(label.StartsWith("C")?"-C":"");
            LocalTrial Run()
            {
                var trial=(LocalTrial)StudyCase("B",model,512,true,false,timing:true);
                checksums.TryAdd(distance,trial.Checksum);
                if(trial.Checksum!=checksums[distance] || trial.Builds.Length!=61)
                    throw new InvalidOperationException("Consumer mismatch");
                return trial;
            }
            var warm=new[]{Run(),Run()};
            var trials=Enumerable.Range(0,6).Select(_=>Run()).ToArray();
            rows.Add(new{label,warm,trials,live=GC.GetTotalMemory(false)});
            GD.Print($"F2 replay {label}");
        }
        foreach(int d in new[]{16,3})
        {
            var opt=LocalWind with{Spread=d,Filter=ScalarFilter.FXA};
            var workshop=CheckEnclosure(opt);
            var candidate=CheckEnclosure(opt with{Windows=WindowMode.C});
            if(System.Text.Json.JsonSerializer.Serialize(workshop)!=System.Text.Json.JsonSerializer.Serialize(candidate))
                throw new InvalidOperationException("Workshop mismatch");
            rows.Add(new{d,workshop});
        }
    }

    // The exact candidate and distance come from the console's sealed selection.
    private void ScalarReplay(string mode,List<object> rows)
    {
        var args=mode.Split('-');
        int index=int.Parse(args[1])-1;
        var filter=Enum.Parse<ScalarFilter>(args[2]);
        int d=int.Parse(args[3]);
        string[] labels=["local",$"scalar-{filter}-16","scalar-F0-16",$"scalar-{filter}-{d}"];
        if(index is <0 or >2 || d is <1 or >=16 || filter==ScalarFilter.F0) throw new ArgumentException();
        double? checksum=null;
        for(int j=0;j<labels.Length;j++)
        {
            var model=labels[(index+j)%labels.Length];
            LocalTrial Run()=>(LocalTrial)StudyCase("B",model,512,true,false,timing:true);
            var warm=Run();
            var trials=new[]{Run(),Run(),Run()};
            if(model!=labels[3])
            {
                checksum??=warm.Checksum;
                if(checksum!=warm.Checksum || trials.Any(x=>x.Checksum!=checksum))
                    throw new InvalidOperationException("Particle checksum mismatch");
            }
            rows.Add(new{model,warm,trials});
            GD.Print($"Scalar replay {model}");
        }
        rows.Add(StudyCase("B",labels[1],512,true,false,detail:true));
        rows.Add(StudyCase("B",labels[3],512,true,false,detail:true));
    }
}
