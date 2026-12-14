using Godot;
using SpatialLab;

public partial class SandboxLab
{
    private bool _expanded, _terrainOnly;
    private string _backend = "compact";
    private int _destination;
    private OptionButton _destinations = null!;
    private Button _fixture = null!;
    private Label _location = null!;
    private SandboxRuntimeTrace? _runtime;
    private readonly List<object> _native = [];
    private double _sampleAt = .65;

    private void Visit(int index)
    {
        _destinations.Select(index);
        _destination = index;
        const int x = SandboxExpanded.Far;
        switch (index)
        {
            case 0: ViewFrom(new(24, 20, 29), new(-4, 0, -1)); break;
            case 1: ViewFrom(new(225, 30, 38), new(194, 6, 1)); break;
            case 2: ViewFrom(new(0, -3.5f, 16), new(-4, -3.5f, 11)); break;
            case 3: ViewFrom(new(-179, 12, 18), new(-192, 2, 0)); break;
            case 4: ViewFrom(new(399, 16, 20), new(384, 3, 0)); break;
            case 5: ViewFrom(new(x + 19, 16, 24), new(x - 3, 1, 0)); break;
            case 6: ViewFrom(new(200000, 20, 29), new(199976, 0, 0)); break;
        }
        RefreshPick();
        UpdateHud(0);
    }

    private void ExpandedFrame(double seconds)
    {
        if (_runtime is not null && seconds >= _sampleAt)
        {
            _sampleAt = double.PositiveInfinity;
            var pos = _camera.Position;
            _native.Add(new
            {
                Stage = _stage,
                At = seconds,
                Position = pos.ToString(),
                _terrain.Faces,
                _terrain.Demanded,
                _terrain.VisibleRegions,
                _terrain.Capacity,
                Managed = SandboxWindowsTiming.Memory(),
                Host = SampleHost(seconds * 1000),
                Objects = Performance.GetMonitor(Performance.Monitor.ObjectCount),
                Resources = Performance.GetMonitor(Performance.Monitor.ObjectResourceCount),
                Nodes = Performance.GetMonitor(Performance.Monitor.ObjectNodeCount),
                Rendered = Performance.GetMonitor(Performance.Monitor.RenderTotalObjectsInFrame),
                Draws = Performance.GetMonitor(Performance.Monitor.RenderTotalDrawCallsInFrame),
                VideoBytes = Positive(Performance.Monitor.RenderVideoMemUsed),
                BufferBytes = Positive(Performance.Monitor.RenderBufferMemUsed)
            });
        }
        if (_sequence >= 40 || seconds < _sequence + 1) return;
        int step = ++_sequence;
        _sampleAt = seconds + .65;
        switch (step)
        {
            case 1: _stage = "cross"; ViewFrom(new(32, 20, 29), new(-4, 0, -1)); break;
            case 2: _stage = "reverse"; Visit(0); break;
            case 3: _stage = "local"; AimBlock(SandboxWorld.LocalEdit, true); break;
            case 4: _stage = "seam"; AimBlock(SandboxWorld.RenderSeamEdit, true); break;
            case 5: _stage = "edited"; Visit(0); break;
            case 6: _stage = "denseFirst"; Visit(1); break;
            case 7: _stage = "basement"; Visit(2); break;
            case 8: _stage = "sparse"; Visit(3); break;
            case 9: _stage = "island"; Visit(4); break;
            case 10: case 35: _stage = "distant"; Visit(5); break;
            case 36: _stage = "farEdit"; AimBlock(new(SandboxExpanded.Far + 8, 1, 9), true); break;
            case 37: case 39: _stage = "returnEdited"; Visit(0); break;
            case 38: _stage = "farReturn"; Visit(5); break;
            default:
                if (step % 4 == 0 && step < 40) { _stage = step == 12 ? "firstReturn" : "warmReturn"; Visit(0); }
                else if (step % 4 == 2) { _stage = "denseReturn"; Visit(1); }
                else { _stage = "empty"; Visit(6); }
                break;
        }
        static double? Positive(Performance.Monitor id) => Performance.GetMonitor(id) is > 0 and var value ? value : null;
    }
}
