using System.Globalization;
using ThroughFlow;

CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
if(args.Length is not (1 or 2))throw new ArgumentException("output-folder [timing-worker]");
using var limit=new Timer(_=>Environment.Exit(124),null,TimeSpan.FromMinutes(5),Timeout.InfiniteTimeSpan);
Directory.CreateDirectory(args[0]);
using Csv csv=new(args[0]);
if(args.Length==2)Timing.Run(csv,int.Parse(args[1]));
else foreach(var c in Case.All)new Replay().Run(c,audit:new(csv,c));
