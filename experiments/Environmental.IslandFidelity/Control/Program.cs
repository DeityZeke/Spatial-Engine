using IslandLab;
using static System.Diagnostics.Stopwatch;
var a=new Atmosphere(new("Island",Moist:true,Rain:true));
var history=File.ReadLines("docs/evidence/ed.0/hourly.csv").Where(l=>l.StartsWith("Island,")).ToArray();
Console.WriteLine("hour,state,steps,seconds,condensed,rain,cloud,top,peakSpeed");
for(int h=0;h<=72;h++)
{
    var t=GetTimestamp();
    a.Advance(h*3600);
    var elapsed=GetElapsedTime(t).TotalSeconds;
    var r=history[h].Split(',');
    double factor=a.AirMass/1024;
    foreach(var (index,value) in new (int,double)[]{(2,a.Solar),(3,a.Reflected),(4,a.Loss),(5,a.Sensible),
        (6,a.Balance().DeltaJ),(7,a.Balance().EnergyError),(8,a.Balance().DeltaWater),
        (10,a.Evaporated),(11,a.Condensed),(12,a.Recycled),(13,a.Deposited),
        (14,a.Vapour.Sum()*factor),(15,a.Cloud.Sum()*factor),(16,a.Tag.Sum()*factor),
        (20,a.Ground.Min()-273.15),(21,a.Ground.Max()-273.15),(23,a.W.Max()),(24,a.W.Min()),
        (25,a.MaxSpeed),(26,a.MaxCfl),(27,a.WorstResidual),(28,a.Steps)})
        Checks.Need(double.Parse(r[index])==value,$"hour {h} field {index}");
    Console.WriteLine($"{h},{Checks.Fingerprint(a)},{a.Steps},{elapsed},{a.Condensed},{a.Deposited},{a.Cloud.Sum()*factor},{a.Cloud.TakeLast(1024).Sum()*factor},{a.MaxSpeed}");
}
