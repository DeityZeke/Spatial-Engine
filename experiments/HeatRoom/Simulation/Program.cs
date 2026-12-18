using HeatRoom;
using System.Globalization;
using System.Diagnostics;
using static HeatRoom.Flow;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
var timer = Stopwatch.StartNew();
var room = new Room();
var control = new Flow(room,0.2);
for (int i=0; i<100; i++) control.Step(0);
if (control.T.Any(t=>t!=0) || control.V.Any(v=>v!=0)) throw new Exception("Ambient control failed");
var pulse = new Flow(room,0.2,true);
for (int i=0; i<300; i++) pulse.Step(i<50 ? 500 : 0);
if (Math.Abs(pulse.T.Sum()*Capacity-5000)>1e-7 || pulse.Wall.Any(t=>t!=0))
    throw new Exception("Insulated pulse failed");
for (int i=0; i<500; i++) control.Step(1800);
double warmup = timer.Elapsed.TotalSeconds;
Console.WriteLine($"Controls passed. Warm-up {warmup:F3} s");
var output = Path.GetFullPath(args.Length == 0 ? "Results" : args[0]);
Directory.CreateDirectory(output);
var main = new Experiment(5);
main.Run();
foreach (var e in main.Events)
    Console.WriteLine($"{main.Time(e.S),8:F1} s   {e.Name,-24} mean {Ambient+e.S.R.Mean:F3} °C");
Console.WriteLine($"Primary complete in {main.Seconds:F3} s. Running half-step check...");
var fine = new Experiment(10);
fine.Run();
var export = Stopwatch.StartNew();
Report.Write(output, main, fine, warmup);
Console.WriteLine($"Exported in {export.Elapsed.TotalSeconds:F3} s to {output}");
Console.WriteLine($"Total elapsed {timer.Elapsed.TotalSeconds:F3} s");

