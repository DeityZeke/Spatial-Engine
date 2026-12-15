using System.Diagnostics;
using Godot;

public partial class SandboxLab
{
    private sealed record LocalTrial(long Prep,long Ready,long Sample,long Total,long Cpu100ns,long Alloc,long Pause100ns,
        int[] GCCounts,long LOH,long[] Builds,long[] Available,long Handoff,double Checksum);
    private sealed record LocalWindow(double Seconds,double[] Median,List<LocalTrial> Trials);

    private void LocalRound(string mode,List<object> rows)
    {
        static double Median(IEnumerable<double> values)
        {
            var a=values.Order().ToArray();
            return (a[(a.Length-1)/2]+a[a.Length/2])*.5;
        }
        string[] labels=mode switch {
            "round1"=>["a3","blend","plane","local","repeat"],
            "round2"=>["plane","local","repeat","a3","blend"],
            _=>["repeat","local","blend","plane","a3"]
        };
        foreach(var model in labels)
        {
            LocalTrial Run()=>(LocalTrial)StudyCase("B",model,512,true,false,timing:true);
            LocalWindow Collect()
            {
                List<LocalTrial> trials=[];
                long t=Stopwatch.GetTimestamp();
                do { trials.Add(Run()); } while(Stopwatch.GetElapsedTime(t).TotalSeconds<1);
                return new(Stopwatch.GetElapsedTime(t).TotalSeconds,
                    [Median(trials.Select(a=>(double)a.Prep)),Median(trials.Select(a=>(double)a.Ready)),
                     Median(trials.Select(a=>(double)a.Sample)),Median(trials.Select(a=>(double)a.Total))],trials);
            }
            var cold=Run();
            List<LocalWindow> warm=[];
            bool stable=false;
            while(warm.Sum(x=>x.Seconds)<30)
            {
                warm.Add(Collect());
                if(warm.Sum(x=>x.Seconds)<5 || warm.Sum(x=>x.Trials.Count)<10 || warm.Count<3) continue;
                var tail=warm.TakeLast(3).ToArray();
                double center=Median(tail.SelectMany(x=>x.Trials.Select(t=>(double)t.Total)));
                if(tail.All(x=>Math.Abs(x.Median[3]/center-1)<=.05) &&
                    Math.Abs(tail[2].Median[3]/tail[0].Median[3]-1)<=.03){stable=true;break;}
            }
            var windows=Enumerable.Range(0,10).Select(_=>Collect()).ToArray();
            var drift=Enumerable.Range(0,4).Select(i=>Median(windows.Skip(7).Select(w=>w.Median[i]))/
                Median(windows.Take(3).Select(w=>w.Median[i]))-1).ToArray();
            rows.Add(new{model,cold,warm,stable,windows,drift});
            GD.Print($"{mode} {model} stable {stable} windows {warm.Count}");
        }
    }
}
