using IslandLab;
string dir=Environment.GetEnvironmentVariable("ED1_OUT")??"docs/evidence/ed.1a";
Directory.CreateDirectory(dir);
switch(args[0])
{
    case "report":Report.Build(dir,args[1..]);break;
    case "paired":Report.Paired(dir);break;
    case "pack":Atlas.Build(dir,args[1..]);break;
    case "verify":Checks.Verify();break;
    case "drag":Checks.DragLedger(dir,args[1],int.Parse(args[2]));break;
    case "bench":Bench.RunWorker(dir,args[1],int.Parse(args[2]));break;
    case "scalar": Scalar.Run(dir);break;
    case "series": Run.Series(args[1],int.Parse(args[2]),dir);break;
    default:throw new ArgumentException();
}
