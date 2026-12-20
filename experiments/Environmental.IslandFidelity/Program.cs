using IslandLab;
string dir="docs/evidence/ed.1a";
switch(args[0])
{
    case "scalar": Scalar.Run(dir);break;
    case "series": Run.Series(args[1],int.Parse(args[2]),dir);break;
    default:throw new ArgumentException();
}
