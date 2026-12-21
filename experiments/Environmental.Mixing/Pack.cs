static partial class Program
{
    static void Pack(string dir)
    {
        string[] files=["base","mixed"];
        var runs=files.SelectMany(f=>File.ReadLines($"{dir}/{f}/frames.tmp"));
        var planes=files.SelectMany(f=>File.ReadLines($"{dir}/{f}/planes.csv").Skip(1));
        var costs=File.ReadLines(dir+"/timing/medians.csv").Skip(1);
        string template=File.ReadAllText("experiments/Environmental.Mixing/Viewer.html");
        var tags=File.ReadLines(dir+"/marker.tmp").Select(l=>l.Split(',')).ToDictionary(l=>l[0],l=>l[1]);
        var html=template.Replace("@@TAGS@@",JsonSerializer.Serialize(tags)).Replace("@@ROWS@@",string.Join('\n',planes))
            .Replace("@@COST@@",string.Join('\n',costs)).Replace("@@RUNS@@",string.Join(",\n",runs));
        File.WriteAllText(dir+"/mixing.html",html);
        // Centreline U vanishes by symmetry. Sample both patch edges on
        // coincident faces to quantify the signed low inflow and upper return.
        using var cuts=File.CreateText(dir+"/return.csv");
        cuts.WriteLine("key,t,inward0to300,outward300to900,outward900to1800");
        foreach(var run in runs)
        {
            using var doc=JsonDocument.Parse(run);
            var root=doc.RootElement;
            var s=root.GetProperty("s").Deserialize<Case>()!;
            if(s.Offset!=0||s.Patch%(2*s.Dx)!=0)continue;
            int x=root.GetProperty("X").GetInt32(),z=root.GetProperty("Z").GetInt32();
            int edge=(int)(s.Patch/(2*s.Dx));
            foreach(var frame in root.GetProperty("frames").EnumerateArray())
            {
                using var stream=new MemoryStream(frame.GetProperty("fields").GetBytesFromBase64());
                using var input=new BinaryReader(new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress));
                float[] u=new float[x*z];
                for(int i=0;i<u.Length;i++)u[i]=input.ReadSingle();
                double Net(int bottom,int top)
                {
                    double sum=0;
                    for(int j=(int)(bottom/s.Dz);j<top/s.Dz;j++)
                        sum+=u[(x/2+edge-1)*z+j]-u[(x/2-edge-1)*z+j];
                    return sum*.5*s.Dz/(top-bottom);
                }
                cuts.WriteLine($"{root.GetProperty("key")},{frame.GetProperty("Time")},{-Net(0,300)},{Net(300,900)},{Net(900,1800)}");
            }
        }
    }
}
