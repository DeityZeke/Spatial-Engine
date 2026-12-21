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
    }
}
