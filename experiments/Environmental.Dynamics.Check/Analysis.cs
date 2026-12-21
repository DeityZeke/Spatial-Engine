static partial class Compare
{
    sealed record Summary(string Job,string Lane,int Worker,double[] Median,bool[] Variable);
    static double Mid(IEnumerable<double> numbers)=>numbers.Order().ElementAt(1);
    static bool Noisy(IEnumerable<double> items,double ratio)=>items.Max()>ratio*items.Min();
    static void Analyze(string dir)
    {
        string[] inputs=Enumerable.Range(1,4).Select(i=>$"{dir}/w{i}.csv").ToArray();
        var metrics=File.ReadLines(inputs[0]).First().Split(',').Skip(5).ToArray();
        using var summary=File.CreateText(dir+"/medians.csv");
        summary.WriteLine("job,lane,worker,"+string.Join(',',metrics));
        List<Summary> rows=[];
        foreach(string file in inputs.Concat(Enumerable.Range(1,4).Select(i=>$"{dir}/ops{i}.csv")))
        {
            var all=File.ReadLines(file).Skip(1).Select(l=>l.Split(',')).ToArray();
            foreach(var group in all.GroupBy(a=>(Job:a[3],Lane:a[4],Worker:int.Parse(a[0]))))
            {
                Need(group.Select(a=>int.Parse(a[1])).SequenceEqual([-1,0,1,2,3]),"reps");
                var data=group.Skip(2).Select(a=>a.Skip(5).Select(double.Parse).ToArray()).ToArray();
                double[] mid=new double[metrics.Length];bool[] noisy=new bool[mid.Length];
                for(int k=0;k<mid.Length;k++)
                {
                    var col=data.Select(a=>a[k]);
                    mid[k]=Mid(col);noisy[k]=Noisy(col,1.25);
                }
                var (job,lane,worker)=group.Key;
                rows.Add(new(job,lane,worker,mid,noisy));
                summary.WriteLine($"{job},{lane},{worker},"+string.Join(',',mid));
            }
        }
        Need(rows.Count==(Jobs().Sum(j=>j.Id=="Dry"?5:4)+Operators.Length*2)*4,"missing measurement");
        using var pairs=File.CreateText(dir+"/pairs.csv");
        pairs.WriteLine("job,before,after,metric,baseMedian,newMedian,absoluteChange,percent,w1pct,w2pct,w3pct,pinnedPct,flag");
        foreach(var job in rows.GroupBy(x=>x.Job).OrderBy(x=>x.Key))
        {
            bool passive=job.Key.StartsWith("Passive");
            foreach(string from in passive?new[]{"Independent"}:job.Key.StartsWith("Op")?new[]{"Frozen"}:new[]{"Frozen","Direct","Point"})
            foreach(string to in job.Select(x=>x.Lane).Distinct().Order())
            {
                if(to==from||to=="Frozen"||from=="Point"&&to!="Mask")continue;
                var a=job.Where(x=>x.Lane==from).OrderBy(x=>x.Worker).ToArray();
                var b=job.Where(x=>x.Lane==to).OrderBy(x=>x.Worker).ToArray();
                Need(a.Length==4&&b.Length==4,"workers");
                for(int k=0;k<metrics.Length;k++)
                {
                    var name=metrics[k];
                    double[] x=a.Select(r=>r.Median[k]).ToArray(),y=b.Select(r=>r.Median[k]).ToArray();
                    double old=Mid(x.Take(3)),now=Mid(y.Take(3));
                    string Pct(double u,double v)=>u==0?"":((v/u-1)*100).ToString("G8");
                    string flag="value";
                    bool cost=name.EndsWith("Ms")||name.EndsWith("Us")||name.EndsWith("Ns");
                    if(name=="WorkflowWithEditMs"&&from!="Point")flag="unmatched";
                    else if(cost)
                    {
                        var delta=x.Zip(y,(u,v)=>v-u).ToArray();
                        double floor=name.EndsWith("Ns")?2:name.EndsWith("Us")?.002:.000002;
                        bool slow=delta.Select((d,i)=>d>Max(floor,.05*x[i])).All(z=>z);
                        bool fast=delta.Select((d,i)=>-d>Max(floor,.05*x[i])).All(z=>z);
                        bool noisy=a.Concat(b).Any(r=>r.Variable[k])||Noisy(x.Take(3),1.15)||Noisy(y.Take(3),1.15);
                        flag=x.Concat(y).All(v=>v==0)?"none":x.Concat(y).Any(v=>v==0)?"zero":
                            slow?"slower":fast?"faster":delta.Min()<0&&delta.Max()>0?"mixed":"below-gate";
                        if(noisy&&flag!="zero")flag+="-unstable";
                    }
                    pairs.WriteLine($"{job.Key},{from},{to},{name},{old},{now},{now-old:G9},{Pct(old,now)},"+
                        string.Join(',',x.Zip(y,Pct))+","+flag);
                }
            }
        }
    }
}
