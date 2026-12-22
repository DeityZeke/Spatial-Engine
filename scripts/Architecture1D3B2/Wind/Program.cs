using Dynamics.Motion;
using SpatialLab.Wind;
using System.Numerics;

Vector3 mean = new(-1.25f,2,4.5f), amplitude = new(1,3,-2);
int checks = 0;
foreach (bool constant in new[] { true, false })
foreach (int seed in new[] { 0, int.MinValue, 113, -7 })
{
    var history = constant ? WindSource.Constant(mean) :
        WindSource.Procedural(new(mean, amplitude, .003, .125, seed));
    var field = constant ? PrescribedVelocity.Constant(mean) :
        PrescribedVelocity.Procedural(mean, amplitude, .003, .125, seed);
    for (int i=-256; i<=256; i++)
    {
        double x=i*16777216.5, z=Math.Sin(i)*112.5, time=i/8d;
        if (history.Sample(new(x,i,z),time) != field.Sample(x,i,z,time)) throw new Exception("wind");
        checks++;
    }
}
Console.WriteLine($"PASS {checks} exact public comparisons against compatibility Wind");
