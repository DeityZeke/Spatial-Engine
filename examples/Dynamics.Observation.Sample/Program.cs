using Dynamics.Energy;
using Spatial.Observations;
using Spatial.Volumes;

var registry = new VolumeRegistry();
var room = registry.Register(1, new(0, 0, 0, 3000, 3000, 3000));
Quantity<double> heat = new(new(1), "Body A", "K");
registry.SetChannel(room, heat.Channel, 17);
var view = registry.Publish();
var lifetime = Guid.NewGuid();
Observation<double> Capture(HeatBalance state, long revision, long ms) =>
    new(view, room, heat, 17, lifetime, revision, ms, new Uniform(state.A));

var pair = new HeatPair(500, 200, 20, 3, 4);
HeatBalance initial = new(290, 290), current = initial;
var past = Capture(initial, 1, 0);
for (int i = 0; i < 10; i++) current = pair.Step(current, .1, 100, 0, 280);
var latest = Capture(current, 2, 1000);
Point p = new(500, 500, 500);
if (registry.Acquire() != view || past.Read(p).Value != initial.A ||
    latest.Read(p).Value != current.A || current.A <= initial.A ||
    past.Check(view, latest, heat, 1000, 1000) != Status.Incompatible ||
    latest.Check(view, latest, heat, 1000, 0) != Status.Available ||
    latest.Read(new(-1, 0, 0)).Status != Status.Outside) throw new InvalidDataException();
Console.WriteLine($"0 ms {past.Read(p).Value} K, 1000 ms {latest.Read(p).Value} K");

sealed class Uniform(double kelvin) : IField<double>
{
    public Reading<double> Read(Point point) => new(kelvin);
}
