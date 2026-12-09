using System.Globalization;
using Godot;
using SpatialLab;
using SpatialLab.Reference;

internal sealed class RayLab
{
    private readonly VoxelSceneView _scene;
    private readonly DenseVoxelGrid _oracle = new(4, 4, 4);
    private readonly VoxelVisit[] _visits = new VoxelVisit[BlockRayTraversal.MaxVisits];
    private readonly HSlider _step = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly SpinBox[] _origin;
    private readonly SpinBox[] _direction;
    private readonly SpinBox _max;
    private readonly Label _summary = new();
    private readonly Label _detail = new();
    private readonly CheckBox _octants = new() { Text = "Virtual octants" };
    private SpatialBlock64 _block;
    private VoxelCell _selection;
    private VoxelRay? _ray;
    private RayInterval _blockInterval;
    private int _visitCount;
    private bool _initialized;

    public RayLab(VBoxContainer panel, VoxelSceneView scene, HBoxContainer sceneActions)
    {
        _scene = scene;
        var rows = new HBoxContainer();
        rows.AddThemeConstantOverride("separation", 18);
        panel.AddChild(rows);
        _origin = AddVector(rows, "Origin (local)", new DomainPoint(-1, 0.5, 1.5));
        _direction = AddVector(rows, "Direction", new DomainPoint(1, 0, 0));
        var limit = new VBoxContainer();
        rows.AddChild(limit);
        limit.AddChild(new Label { Text = "Max t" });
        _max = Numeric(0, 32, 8);
        limit.AddChild(_max);
        _max.ValueChanged += _ => Run();

        var steps = new HBoxContainer();
        steps.AddThemeConstantOverride("separation", 10);
        panel.AddChild(steps);
        steps.AddChild(new Label { Text = "Replay" });
        var previous = new Button { Text = "Prev" };
        var next = new Button { Text = "Next" };
        steps.AddChild(previous);
        steps.AddChild(_step);
        steps.AddChild(next);
        _step.Step = 1;
        _step.ValueChanged += _ => Show();
        previous.Pressed += () => _step.Value--;
        next.Pressed += () => _step.Value++;

        _summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _detail.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        panel.AddChild(_summary);
        panel.AddChild(_detail);

        sceneActions.AddChild(_octants);
        _octants.Toggled += _ => Show();
        var rotate = new Button { Text = "Rotate view" };
        rotate.Pressed += _scene.RotateCamera;
        sceneActions.AddChild(rotate);
    }

    public void UpdateBlock(SpatialBlock64 block, VoxelCell selected)
    {
        _selection = selected;
        if (_initialized && _block == block)
        {
            Show();
            return;
        }

        _initialized = true;
        _block = block;
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            _oracle[x, y, z] = block.IsOccupied(SpatialBlock64.Index(x, y, z));
        Run();
    }

    public void SetStep(int step) => _step.Value = step;

    public bool Verify()
    {
        if (_visitCount != 4 || !_summary.Text.Contains("DDA hit (3, 0, 1)", StringComparison.Ordinal)
            || !_summary.Text.Contains("Reference agrees", StringComparison.Ordinal))
            return false;

        _step.Value = 2;
        bool replaySelected = _detail.Text.StartsWith("Step 2/4  ·  (1, 0, 1)", StringComparison.Ordinal);
        _direction[0].Value = 0;
        bool invalidHandled = _summary.Text == "Enter a nonzero direction.";
        _direction[0].Value = 1;
        return replaySelected && invalidHandled && _visitCount == 4;
    }

    private void Run()
    {
        var ray = new VoxelRay(Read(_origin), Read(_direction), _max.Value);
        if (ray.Direction == default)
        {
            _ray = null;
            _blockInterval = default;
            _visitCount = 0;
            _summary.Text = "Enter a nonzero direction.";
        }
        else
        {
            _ray = ray;
            bool hit = BlockRayTraversal.Trace(_block, ray, _visits, out _visitCount, out _blockInterval, out var first);
            bool expected = _oracle.TryFirstHit(ray, out var reference);
            bool parity = hit == expected && (!hit || first == reference);
            string ddaResult = hit ? $"DDA hit {Cell(first.Cell)} at t={Number(first.Interval.Enter)}" : "DDA miss";
            string oracleResult = parity ? "Reference agrees" :
                expected ? $"Reference hit {Cell(reference.Cell)} at t={Number(reference.Interval.Enter)}" : "Reference miss";
            string clipping = _blockInterval.Exit > _blockInterval.Enter
                ? $"Block t={Number(_blockInterval.Enter)}…{Number(_blockInterval.Exit)}  ·  {Point(ray.At(_blockInterval.Enter))} → {Point(ray.At(_blockInterval.Exit))}"
                : "Outside block or zero interval";
            _summary.Text = $"{ddaResult}  ·  {oracleResult}  ·  {clipping}";
        }

        _step.SetValueNoSignal(0);
        _step.MaxValue = _visitCount;
        _step.SetValueNoSignal(_visitCount);
        Show();
    }

    private void Show()
    {
        int step = (int)_step.Value;
        if (step == 0)
            _detail.Text = _visitCount == 0 ? "No voxels visited." : $"Step 0/{_visitCount}  ·  Before entry";
        else
        {
            var visit = _visits[step - 1];
            _detail.Text = $"Step {step}/{_visitCount}  ·  {Cell(visit.Cell)}  ·  " +
                $"t={Number(visit.Interval.Enter)}…{Number(visit.Interval.Exit)}  ·  {(visit.Occupied ? "Occupied" : "Empty")}";
        }

        _scene.Show(_block, _ray, _blockInterval, _visits.AsSpan(0, step), _selection, _octants.ButtonPressed);
    }

    private SpinBox[] AddVector(HBoxContainer rows, string label, DomainPoint initial)
    {
        var group = new VBoxContainer();
        rows.AddChild(group);
        group.AddChild(new Label { Text = label });
        var values = new HBoxContainer();
        group.AddChild(values);
        SpinBox[] fields = [Numeric(-16, 16, initial.X), Numeric(-16, 16, initial.Y), Numeric(-16, 16, initial.Z)];
        string[] axes = ["X", "Y", "Z"];
        for (int i = 0; i < fields.Length; i++)
        {
            values.AddChild(new Label { Text = axes[i] });
            values.AddChild(fields[i]);
            fields[i].ValueChanged += _ => Run();
        }
        return fields;
    }

    private static SpinBox Numeric(double min, double max, double initial) => new()
    {
        MinValue = min, MaxValue = max, Step = 0.25, Value = initial,
        CustomMinimumSize = new Vector2(67, 0)
    };

    private static DomainPoint Read(SpinBox[] values) => new(values[0].Value, values[1].Value, values[2].Value);

    private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static string Point(DomainPoint point) => $"({Number(point.X)}, {Number(point.Y)}, {Number(point.Z)})";

    private static string Cell(VoxelCell cell) => $"({cell.X}, {cell.Y}, {cell.Z})";
}
