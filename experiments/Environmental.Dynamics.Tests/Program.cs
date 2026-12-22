global using static System.Math;
global using static System.Diagnostics.Stopwatch;
global using System.Text.Json;
static partial class Program
{
    static void Require(bool pass,string msg){if(!pass)throw new InvalidDataException(msg);}
    static double Gap(double[] a,double[] b)=>a.Zip(b,(p,q)=>Abs(p-q)).Max();
    static double Gap(Frame a,Frame b)=>new[]{Gap(a.U,b.U),Gap(a.W,b.W),Gap(a.T,b.T),
        Gap(a.Ground,b.Ground),Gap(a.P,b.P),Abs(a.Time-b.Time)}.Max();
    internal static IEnumerable<(Case s,bool c)> Matrix()=>Campaign();
    static void Main(string[] args)
    {
        Directory.CreateDirectory(args[0]);
        Operations();
        RestartInterval();
        ObservationBoundaries();
        WindCoordinates();
        InventoryChecks.Run();
        InventoryRegression.Run();
        IntervalChecks.Run();
        Depletion.Run();
        DepletionCycles.Run();
        EnergyChecks();
        Manufactured(args[0]);
        if(!args.Contains("--quick"))Run(args[0]);
    }
}
