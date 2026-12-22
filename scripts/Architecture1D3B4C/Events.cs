using System.Globalization;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
string root=args[0];
using var tails=new StreamWriter(root+"/tails.csv");
tails.WriteLine("id,shape,kind,n,visibleChanges,shared,growthOrShrink,medianNs,p95,p99,worst,meanAlloc,g0,g1,g2,publishMedian,publishP95,publishP99,publishWorst");
foreach(var file in Directory.GetFiles(root+"/capture","events.csv",SearchOption.AllDirectories).Order()){
    var id=Path.GetFileName(Path.GetDirectoryName(file));
    var events=File.ReadLines(file).Skip(1).Select(line=>line.Split(',')).ToArray();
    foreach(var g in events.GroupBy(f=>f[0])){
        void Row(string label,IEnumerable<string[]> subset){
            var a=subset.ToArray();
            if(a.Length==0)return;
            int changed=a.Count(f=>f[7]!="0"),shared=a.Count(f=>bool.Parse(f[8]));
            if(a.Any(f=>f[7]!="0"&&bool.Parse(f[8])))throw new InvalidDataException(id);
            if(id is "Key" or "Set" or "Mask" && shared+changed!=a.Length)throw new InvalidDataException("sharing");
            string Stats(int i){
                var t=a.Select(f=>double.Parse(f[i])).Order().ToArray();
                double At(double q)=>t[(int)Math.Ceiling(t.Length*q)-1];
                return $"{(t[(t.Length-1)/2]+t[t.Length/2])/2},{At(.95)},{At(.99)},{t[^1]}";
            }
            int Total(int i)=>a.Sum(f=>int.Parse(f[i]));
            tails.WriteLine($"{id},{g.Key},{label},{a.Length},{changed},{shared},{a.Count(f=>f[9]!=f[10])},{Stats(13)},{a.Average(f=>double.Parse(f[14]))},{Total(17)},{Total(18)},{Total(19)},{Stats(12)}");
        }
        Row("all",g);
        Row("steady",g.Where(f=>f[7]=="0"));Row("flip",g.Where(f=>f[7]!="0"));
        Row("capacity",g.Where(f=>f[9]!=f[10]));
        if(g.Key is "shared" or "isolated" or "swap"){
            if(g.Count()!=4096)throw new InvalidDataException("length");
            Row("remove",g.Where(f=>int.Parse(f[1])%2==0));Row("restore",g.Where(f=>int.Parse(f[1])%2!=0));
        }
    }
}
