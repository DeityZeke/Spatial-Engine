using Dynamics.Energy;
using Dynamics.Motion;

var mode = args.FirstOrDefault() ?? "all";
if (mode is "velocity" or "all")
{
    var steady = PrescribedVelocity.Constant(Axes.WorldVelocity(2, 3, 0));
    var changing = Breeze();
    foreach (var p in new[] { Axes.WorldPosition(7, 3, 2), (X: -3.5, Y: 4d, Z: 1d) })
    foreach (var field in new[] { steady, changing })
    for (int second = 0; second <= 5; second++)
    {
        var v = field.Sample(p.X, p.Y, p.Z, second);
        var (east, north, _) = Axes.DomainVelocity(v);
        // A vane pointing downstream, clockwise from north.
        var bearing = (Math.Atan2(east, north) * 180 / Math.PI + 360) % 360;
        Console.WriteLine($"{p} {second}s  {v} m/s  to {bearing:F1} degrees");
    }
}
if (mode is "heat" or "all") Run(null);
if (mode is "combined" or "all") Run(Breeze());

static PrescribedVelocity Breeze() =>
    PrescribedVelocity.Procedural(new(2, 0, -1), new(1, 0, 2), .02, .1, 7);

static void Run(PrescribedVelocity? wind)
{
    HeatBalance state = new(290, 295);
    var initial = state;
    for (int second = 0; second < 120; second += 2)
    {
        // Illustrative application policy only. Hold each choice for two seconds.
        double exterior = 10 + (wind?.Sample(3, 2, -4, second).Length() ?? 0);
        var pair = new HeatPair(100, 200, 15, exterior, 5); // J/K then W/K
        double dt = 2;
        while (!pair.SupportsStep(dt)) dt /= 2;
        double power = second < 40 ? 500 : 0;
        double reservoir = second < 80 ? 280 : 320;
        for (int i = 0; i < 2 / dt; i++)
            state = pair.Step(state, dt, power, 0, reservoir);
        if ((second + 2) % 10 == 0)
            Console.WriteLine($"{second + 2}s  {state}  stored change {pair.StoredJ(state) - pair.StoredJ(initial)} J");
    }
}
