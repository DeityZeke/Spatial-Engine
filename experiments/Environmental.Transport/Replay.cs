static partial class Program
{
    static void Pack(string dir)
    {
        string[] Read(string file)=>File.ReadAllLines(dir+"/"+file);
        var frames=Read("frames.tmp");
        var ids=frames.Select(f=>JsonDocument.Parse(f).RootElement.GetProperty("s").GetProperty("Id").GetString()).ToHashSet();
        string Selected(string file)=>string.Join("\n",Read(file).Where((row,i)=>i==0||ids.Contains(row.Split(',')[0])));
        string html=File.ReadAllText("experiments/Environmental.Transport/Viewer.html")
            .Replace("@@PLANES@@",Selected("planes.csv"))
            .Replace("@@TRACKS@@",Selected("tracks.csv"))
            .Replace("@@SUMMARY@@",string.Join("\n",Read("results.csv")))
            .Replace("@@CASES@@",string.Join(",\n",frames));
        File.WriteAllText(dir+"/transport.html",html);
    }
}
