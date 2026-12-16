using SpatialLab.Scaling;
internal static partial class Program
{
    static readonly Case[] PrincipalF=[Case.Principal[0],Case.Principal[1],new("heightForest",Height:64,Length:256)];
    static void Baseline()
    {
        List<object> data=[];
        foreach(var c in PrincipalF)
        {
            var s=new World(c);
            foreach(var layout in new[]{"A","U2"})
            {
                var a=new Solve(s,"E",layout);
                string hash=a.Probe.Hash.ToString("X16");
                var old=LoadReference(c.Name);
                Check(hash==Str(All(old,"trials").First(t=>Str(t,"mode")=="E"),"hash"),"4B-S reference");
                var plain=new Solve(s,"E",layout,capture:false);
                Check(a.Data.AsSpan().SequenceEqual(plain.Data),"baseline");
                data.Add(new{c.Name,layout,hash,a.Ms,plainMs=plain.Ms,plain.PublishMs,checksum=plain.Consume(),
                    a.Work.Lookups,a.Work.Candidates,a.Work.Exchanges});
            }
        }
        Save("baseline",data);
        Console.WriteLine($"Accepted baseline {checks}");
    }
    static System.Text.Json.JsonElement LoadReference(string name)=>
        System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(
            File.ReadAllBytes(Path.Combine("docs/evidence/sandbox.4b-s",name+".json")));
}
