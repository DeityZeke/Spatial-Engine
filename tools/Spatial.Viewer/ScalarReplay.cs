using SpatialLab.Flow;
using Godot;

public partial class SandboxLab
{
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
