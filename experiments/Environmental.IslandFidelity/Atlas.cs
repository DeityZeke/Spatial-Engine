using System.IO.Compression;
using System.Text.Json;
using static System.Math;
namespace IslandLab;

static class Atlas
{
    // Display precision only. No clipping. Fixed field order in Viewer.html.
    static string Encode(Atmosphere a)
    {
        using var bytes=new MemoryStream();
        using var raw=new MemoryStream();
        using(var w=new BinaryWriter(raw))
        {
            void Q(double value,int scale)=>w.Write(checked((short)Round(value*scale)));
            void Wide(double value)=>w.Write(checked((int)Round(value*10000)));
            var s=a.S;
            var t=a.Trace!;
            for(int j=0;j<s.Area;j++)
            {
                Q(a.Ground[j]-273.15,100);Q(a.Sunlight[j],10);
                Wide(a.Rainfall[j]);Wide(t.Surface[j].Rain);Wide(t.Surface[j].Evap);Wide(a.Store[j]);
            }
            for(int i=0;i<s.Count;i++)
            {
                int k=i/s.Area;
                if(k<a.Bottom[i%s.Area])continue;
                ref var f=ref t.Air[i];
                Q(a.Air(i)-273.15,100);Q(a.X(i),500);Q(a.Y(i),500);Q(a.Z(i),500);
                Q(a.Vapour[i],500000);Q(a.Vapour[i]/Atmosphere.Saturation(a.Air(i),a.Height(k)),10000);
                Wide(a.Cloud[i]*1000);Wide(f.Form*1000);Wide(f.Rain*a.AirMass);
                Wide(a.Tag[i]*1000);Wide(a.Pressure[i]);Wide(f.Heat*Atmosphere.Rho*Atmosphere.Cp/3600);
                Wide((f.Cloud+f.Vapour)*Atmosphere.Rho);
            }
        }
        // Shuffle byte lanes so the same field in neighbouring cells compresses together.
        byte[] samples=raw.ToArray();
        using(var gzip=new GZipStream(bytes,CompressionLevel.Fastest,true))
        {
            void Shuffle(int begin,int size,int count)
            {
                byte[] plane=new byte[count];
                for(int j=0;j<size;j++)
                {
                    for(int k=0;k<count;k++)plane[k]=samples[begin+k*size+j];
                    gzip.Write(plane);
                }
            }
            Checks.Need(samples.Length==20*a.S.Area+40*a.Active,"display record");
            Shuffle(0,20,a.S.Area);
            Shuffle(20*a.S.Area,40,a.Active);
        }
        return Convert.ToBase64String(bytes.ToArray());
    }
    public static void Build(string dir,string[] ids)
    {
        var cases=new List<object>();
        foreach(var id in ids)
        {
            Scene s=Run.Case(id);
            var a=new Atmosphere(s){Trace=new(s)};
            int hours=File.ReadLines($"{dir}/{id}.csv").Count()-2;
            var frames=new Dictionary<int,string>();
            for(int h=0;h<=hours;h++)
            {
                int interval=h>72?12:id is "A" or "C" or "E"?3:6;
                if(h%interval!=0 && h!=hours)continue;
                Run.Load(a,h);
                frames[h]=Encode(a);
            }
            Console.WriteLine($"{id} · {frames.Count} frames");
            cases.Add(new{id,s,frames,a.Type,a.Bottom,a.Active,hours,hourly=File.ReadAllText($"{dir}/profiles/{id}-hourly.csv")});
        }
        string content=JsonSerializer.Serialize(new{cases,sites=Terrain.Sites.Select(t=>new{t.Name,t.X,t.Y}),
            materials=Enum.GetNames<Cover>(),days=File.ReadAllText($"{dir}/daily.csv")},
            new JsonSerializerOptions{Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping});
        string html=File.ReadAllText("experiments/Environmental.IslandFidelity/Viewer.html");
        File.WriteAllText($"{dir}/island.html",html.Replace("__DATA__",content));
    }
}
