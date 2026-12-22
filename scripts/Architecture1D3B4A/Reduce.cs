using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var root=args[0];
string[] ids=["Next","S64","S256"],workers=["a","b","c","pinned"];
var measured=new Dictionary<(string key,string id,string worker),List<(double ns,double bytes)>>();
var sums=new Dictionary<string,long>();
var plan=File.ReadAllLines($"{root}/a.plan");
if(plan.Length!=1674)throw new Exception("plan");
var cases=plan.Select(x=>x.Split(',')[0]).Distinct().ToArray();
foreach(string worker in workers){
    var rows=File.ReadLines($"{root}/{worker}.csv").Skip(1).Select(x=>x.Split(',')).ToArray();
    if(rows.Length!=1953||!rows.Where(r=>r[1]!="-1").Select(r=>string.Join(',',r.Take(4))).SequenceEqual(plan))throw new Exception("order");
    foreach(var f in rows){
        var key=f[0];long sum=long.Parse(f[7]);
        if(!sums.TryAdd(key,sum)&&sums[key]!=sum)throw new Exception("worker checksum");
        if(long.Parse(f[6])!=sum*long.Parse(f[5])||double.Parse(f[8])<(f[1]=="-1"?30:20))throw new Exception("window");
        var k=(key,f[3],worker);
        if(f[1]=="-1"){measured.Add(k,new());continue;}
        var values=measured[k];
        if(values.Count!=int.Parse(f[1]))throw new Exception("round");
        values.Add((double.Parse(f[9]),double.Parse(f[10])));
    }
}
static double Med(IEnumerable<double> xs){
    var a=xs.Order().ToArray();return (a[(a.Length-1)/2]+a[a.Length/2])/2;
}
using var file=new StreamWriter($"{root}/summary.csv");
file.WriteLine("case,id,nextNs,ns,baseBytes,bytes,pairedPct,pinnedPct,aPct,bPct,cPct,aDrift,bDrift,cDrift,pDrift,class");
using var audit=new StreamWriter($"{root}/workers.csv");
audit.WriteLine("case,id,worker,ns,bytes,deltaNs,pairedPct,firstLastPct,medianDriftPct");
foreach(string spec in cases){
    var f=spec.Split('/');
    bool small=f[0]=="build"||f[0]=="local"&&int.Parse(f[1])<4096;
    bool pub=f[0]=="local"&&f[4]=="1"&&(f[1]=="65536"||f[2]=="collision");
    bool read=f[4]=="0"&&f[0]!="voxel"&&!small;
    double guard=small?15:5,floor=small?100:read?2:50;
    foreach(string id in ids.Skip(1)){
        List<double> time=[],original=[],bytes=[],baseBytes=[],paired=[],diff=[],trend=[];
        foreach(string worker in workers){
            var a=measured[(spec,"Next",worker)];var b=measured[(spec,id,worker)];
            double Drift(string k){
                var v=measured[(spec,k,worker)];
                return (v[^1].ns/v[0].ns-1)*100;
            }
            time.Add(Med(b.Select(x=>x.ns)));original.Add(Med(a.Select(x=>x.ns)));
            bytes.Add(Med(b.Select(x=>x.bytes)));baseBytes.Add(Med(a.Select(x=>x.bytes)));
            paired.Add(Med(a.Zip(b,(x,y)=>100*(y.ns/x.ns-1))));
            diff.Add(Med(a.Zip(b,(x,y)=>y.ns-x.ns)));
            trend.Add(Med(ids.Select(Drift)));
            foreach(string k in new[]{"Next",id}){
                if(k=="Next"&&id==ids[2])continue;
                bool baseline=k=="Next";
                audit.WriteLine($"{spec},{k},{worker},{(baseline?original:time)[^1]},{(baseline?baseBytes:bytes)[^1]},{(baseline?0:diff[^1])},{(baseline?0:paired[^1])},{Drift(k)},{trend[^1]}");
            }
        }
        var win=paired.All(x=>x<=-(pub?20:guard))&&diff.All(x=>x<=-(pub?200:floor));
        var loss=paired.All(x=>x>=guard)&&diff.All(x=>x>=floor);
        string result=trend.Any(x=>Math.Abs(x)>15)?"drift":win?"gain":loss?"loss":"open";
        double Ordinary(List<double> x)=>Med(x.Take(3));
        file.WriteLine($"{spec},{id},{Ordinary(original)},{Ordinary(time)},{Ordinary(baseBytes)},{Ordinary(bytes)},{Ordinary(paired)},{paired[3]},{paired[0]},{paired[1]},{paired[2]},{string.Join(',',trend)},{result}");
    }
}
Console.WriteLine($"PASS {workers.Length*plan.Length} balanced slots, {cases.Length*12} warmups, matching order, minima and checksums");
