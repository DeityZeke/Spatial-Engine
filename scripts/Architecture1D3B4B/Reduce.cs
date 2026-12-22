using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
string root=args[0];
string[] workers=["a","b","c","pinned"];
var all=workers.SelectMany(worker=>File.ReadLines($"{root}/{worker}.csv").Skip(1).Select(line=>line.Split(','))
    .Where(f=>f[1]!="-1").Select(f=>new{worker,spec=f[0],id=f[3],ns=double.Parse(f[9]),bytes=double.Parse(f[10]),ms=double.Parse(f[8]),checksum=f[7]})).ToArray();
static double Med(IEnumerable<double> seq){
    var a=seq.Order().ToArray();
    return (a[(a.Length-1)/2]+a[a.Length/2])/2;
}
static double Drift(double[] a)=>100*(a[^1]/a[0]-1);
static double Spread(double[] a)=>100*(a.Max()-a.Min())/Med(a);
using var summary=new StreamWriter(root+"/summary.csv");
using var log=new StreamWriter(root+"/paired.csv");
log.WriteLine("case,control,id,worker,baseNs,ns,baseB,bytes,medianDeltaNs,pairedPct,baseDrift,drift,ratioDrift,groupTrend,baseSpread,spread,ratioSpread");
summary.WriteLine("case,control,id,baseNs,ns,baseB,bytes,deltaNs,pairedPct,a,b,c,pinned,rangePct,direction,medianTrend,strict,maxDrift");
foreach(var g in all.GroupBy(a=>a.spec)){
    if(g.Any(r=>r.ms<20)||g.DistinctBy(r=>r.checksum).Count()!=1)throw new Exception(g.Key);
    var ids=g.Select(r=>r.id).Distinct().ToArray();
    foreach(string baseline in ids.Take(ids[0]=="Direct"?2:1))
    foreach(string id in ids.SkipWhile(k=>k!=baseline).Skip(1)){
        var results=workers.Select(worker=>{
            var x=g.Where(r=>r.worker==worker).ToArray();
            double[] Get(string name)=>x.Where(r=>r.id==name).Select(r=>r.ns).ToArray();
            double Bytes(string name)=>Med(x.Where(r=>r.id==name).Select(r=>r.bytes));
            var a=Get(baseline);var b=Get(id);
            var ratios=b.Zip(a,(m,n)=>m/n).ToArray();
            double pct=100*(Med(ratios)-1),diff=Med(b.Zip(a,(m,n)=>m-n));
            double d=Drift(a),e=Drift(b),r=Drift(ratios),trend=Med(ids.Select(k=>Drift(Get(k))));
            log.WriteLine($"{g.Key},{baseline},{id},{worker},{Med(a)},{Med(b)},{Bytes(baseline)},{Bytes(id)},{diff},{pct},{d},{e},{r},{trend},{Spread(a)},{Spread(b)},{Spread(ratios)}");
            return new{baseNs=Med(a),ns=Med(b),baseB=Bytes(baseline),bytes=Bytes(id),pct,diff,trend,max=new[]{Math.Abs(d),Math.Abs(e),Math.Abs(r)}.Max()};
        }).ToArray();
        string op=g.Key.Split('/')[1];
        double floor=op switch{"acquire" or "short" or "late" or "miss" or "budget" or "fixed" or "advance" or "hot" or "shuffle" or "sweep"=>2,"build"=>1000,_=>50};
        double gate=op=="build"?10:5;
        bool target=baseline!="Direct"&&(op is "center" or "corner" or "retire")&&g.Key.EndsWith("/Clip");
        string disposition=results.All(r=>r.pct< -gate&&r.diff< -floor)?
            (target&&results.All(r=>r.pct<=-50&&r.diff<=-500)?"target":"gain"):
            results.All(r=>r.pct>gate&&r.diff>floor)?"loss":"inconclusive";
        string direction=results.All(r=>r.pct<0)?"faster":results.All(r=>r.pct>0)?"slower":"split";
        string prior=results.Any(r=>Math.Abs(r.trend)>15)?"unstable":disposition;
        double max=results.Max(r=>r.max);
        var main=results.Take(3);
        summary.WriteLine($"{g.Key},{baseline},{id},{Med(main.Select(r=>r.baseNs))},{Med(main.Select(r=>r.ns))},{Med(main.Select(r=>r.baseB))},{Med(main.Select(r=>r.bytes))},{Med(main.Select(r=>r.diff))},{Med(main.Select(r=>r.pct))},{string.Join(',',results.Select(r=>r.pct))},{results.Max(r=>r.pct)-results.Min(r=>r.pct)},{direction},{prior},{(max>15?"unstable":disposition)},{max}");
    }
}
if(!Directory.Exists(root+"/capture"))return;
using var tails=new StreamWriter(root+"/tails.csv");
tails.WriteLine("id,shape,op,metric,n,median,p95,p99,worst,rescanned,coords,g0,g1,g2");
foreach(string path in Directory.GetDirectories(root+"/capture").Order()){
    var data=File.ReadAllLines(path+"/tails.csv");
    var fields=data[0].Split(',');
    foreach(var group in data.Skip(1).Select(x=>x.Split(',')).GroupBy(f=>(layout:f[0],op:int.Parse(f[1])%2==0?"remove":"add"))){
        long Total(int k)=>group.Sum(x=>long.Parse(x[k]));
        for(int j=2;j<=8;j++){
            double[] a=group.Select(f=>double.Parse(f[j])).Order().ToArray();
            if(a.Length!=2048)throw new Exception("incomplete tails");
            tails.WriteLine($"{Path.GetFileName(path)},{group.Key.layout},{group.Key.op},{fields[j]},{a.Length},{Med(a)},{a[1945]},{a[2027]},{a[^1]},{Total(9)},{Total(10)},{Total(12)},{Total(13)},{Total(14)}");
        }
    }
}
