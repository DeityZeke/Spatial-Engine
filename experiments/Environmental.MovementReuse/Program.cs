using System.Globalization;
using ThroughFlow;

CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
using var stop=new Timer(_=>Environment.Exit(124),null,TimeSpan.FromMinutes(5),Timeout.InfiniteTimeSpan);
Directory.CreateDirectory(args[0]);
using Csv csv=new(args[0]);
if(args.Length==2)Timing.Run(csv,int.Parse(args[1]));
else
{
    Audit.Run(csv);
    Movement.Feedback.Audit(csv);
}
