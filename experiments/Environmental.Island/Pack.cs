using System.Diagnostics;
using System.Text.Json;
namespace IslandLab;

static class Pack
{
    public static void Write(string dir,string destination)
    {
        var watch=Stopwatch.StartNew();
        string data=File.ReadAllText(Path.Combine(dir,"manifest.json"));
        using var json=JsonDocument.Parse(data);
        var template=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Island.html"));
        var parts=template.Split("/*FRAMES*/");
        if(parts.Length!=2) throw new InvalidDataException("replay template");
        using var file=new StreamWriter(destination);
        file.Write(parts[0].Replace("/*DATA*/",data));
        foreach(var s in json.RootElement.GetProperty("runs").EnumerateArray())
        {
            string key=s.GetProperty("file").GetString()!;
            var b=File.ReadAllBytes(Path.Combine(dir,key));
            file.Write($"'{key}':'{Convert.ToBase64String(b)}',");
        }
        file.Write(parts[1]);
        file.Flush();
        Console.WriteLine($"Packed {file.BaseStream.Length} B in {watch.Elapsed.TotalSeconds:F4} s");
        Checks.Need(file.BaseStream.Length<80L*1024*1024,"replay size");
    }
}
