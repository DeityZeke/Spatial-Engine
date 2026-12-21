using System.IO.Compression;
using System.Security.Cryptography;
static partial class Program
{
    record Map(int t,int n,double[] map,int up,int down,double[] section);
    static void Pack(string dir,string template)
    {
        var coast=new Dictionary<string,Map[]>();
        foreach(string file in Directory.GetFiles(dir+"/coasts","*.json").Order())
            coast[Path.GetFileNameWithoutExtension(file)]=JsonSerializer.Deserialize<Map[]>(File.ReadAllText(file))!;
        using(var cmp=new StreamWriter(dir+"/symmetry-pairs.csv"))
        {
            cmp.WriteLine("a,b,reflected,seconds,rms,max");
            foreach(var (l,r,reflect) in new[]{("Coast","Order",false),("Coast","Order",true),
                ("Coast","Perturb",false),("Coast","Tiny",false),("Perturb","Mirror",true)})
            foreach(var (a,b) in coast[l].Zip(coast[r]))
            {
                double sum=0,peak=0;
                for(int i=0;i<a.n*a.n;i++)
                {
                    double diff=a.map[i]-b.map[reflect?(a.n-1-i/a.n)*a.n+i%a.n:i];
                    sum+=diff*diff;peak=Max(peak,Abs(diff));
                }
                cmp.WriteLine($"{l},{r},{reflect},{a.t},{Sqrt(sum/a.map.Length)},{peak}");
            }
        }
        string raw=File.ReadAllText(template);
        string[] series=File.ReadAllLines(dir+"/series.jsonl");
        byte[] bytes=File.ReadAllBytes(dir+"/frames.gz");
        using var stream=new GZipStream(new MemoryStream(bytes),CompressionMode.Decompress);
        using var uncompressed=new MemoryStream();
        stream.CopyTo(uncompressed);
        string sha=Convert.ToHexString(SHA256.HashData(uncompressed.ToArray()));
        string html=raw.Replace("@@SERIES@@","["+string.Join(',',series)+"]")
            .Replace("@@COAST@@",JsonSerializer.Serialize(coast))
            .Replace("@@SHA@@",sha)
            .Replace("@@COST@@",JsonSerializer.Serialize(File.ReadAllLines(dir+"/timing/cost.csv")))
            .Replace("@@DATA@@",Convert.ToBase64String(bytes));
        File.WriteAllText(dir+"/atmosphere.html",html);
        Console.WriteLine($"{series.Length} sections, {coast.Count} coast runs, {uncompressed.Length} bytes decoded SHA256 {sha}");
    }
}
