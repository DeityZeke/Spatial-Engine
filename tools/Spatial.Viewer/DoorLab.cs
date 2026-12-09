using System.Globalization;
using Godot;
using SpatialLab;
using SpatialLab.Reference;

internal sealed class DoorLab
{
    private static readonly Color Accent = new("#74DFCC");
    private static readonly Color Foreground = new("#F0F4FC");
    private static readonly Color Muted = new("#ACB9D1");

    private readonly ComparisonWorld[] _worlds = Enum.GetValues<ComparedBackend>()
        .Select(backend => ComparisonWorld.Door(backend, true)).ToArray();
    private readonly TreeRayTrace _hierarchy = new(256, 128);
    private readonly OptionButton _backend = new();
    private readonly VoxelRay _ray = DoorCorridorFixture.ObstructionRay;
    private readonly BrickStep[] _bricks = new BrickStep[64];
    private readonly VoxelVisit[] _fine = new VoxelVisit[128];
    private readonly GridBounds _bounds;
    private readonly VoxelSceneView _view;
    private readonly DenseVoxelGrid _reference;
    private readonly Label _publication;
    private readonly Label _query;
    private readonly Label _oracle;
    private readonly Label _counters;
    private readonly Label _selected;
    private readonly Label _step;
    private readonly Label _region;
    private readonly SpinBox _depth;
    private readonly SpinBox _budget;
    private readonly Button _stage = new();
    private readonly Button _publish = new() { Text = "Publish edit" };
    private readonly CheckBox _boundaries = new() { Text = "Brick bounds", ButtonPressed = true };
    private readonly CheckBox _overlay = new() { Text = "Trace overlay", ButtonPressed = true };
    private readonly HSlider _coarse = new() { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private readonly HSlider _local = new() { Step = 1, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
    private BrickRayResult _last;
    private bool _closed = true;
    private bool _pending;

    private ComparedSnapshot Current => _worlds[_backend.Selected].Published;

    public DoorLab(VBoxContainer page)
    {
        var min = DoorCorridorFixture.DenseMin;
        var size = DoorCorridorFixture.DenseSize;
        _bounds = new GridBounds(min, new GridPoint(min.X + size.X, min.Y + size.Y, min.Z + size.Z));
        _reference = new DenseVoxelGrid((int)size.X, (int)size.Y, (int)size.Z);

        var columns = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 16);
        page.AddChild(columns);

        var display = LatticeViewer.MakePanel(columns, 3);
        var sceneTools = new HBoxContainer();
        sceneTools.AddThemeConstantOverride("separation", 14);
        display.AddChild(sceneTools);
        sceneTools.AddChild(LatticeViewer.MakeLabel("Door corridor", 23, Foreground));
        sceneTools.AddChild(_boundaries);
        sceneTools.AddChild(_overlay);
        var rotate = new Button { Text = "Orbit 90°" };
        sceneTools.AddChild(rotate);
        _view = new VoxelSceneView { DirectoryMode = true, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        display.AddChild(_view);
        rotate.Pressed += _view.RotateCamera;
        display.AddChild(LatticeViewer.MakeLabel("Blue  empty space     Violet  selected node     Gold  voxel step     Green  hit", 15, Muted));

        var inspector = LatticeViewer.MakePanel(columns, 1);
        inspector.AddThemeConstantOverride("separation", 6);
        inspector.AddChild(LatticeViewer.MakeLabel("Published state", 23, Foreground));
        _publication = AddLabel(inspector, 16, Accent);
        var edits = new HBoxContainer();
        edits.AddThemeConstantOverride("separation", 10);
        inspector.AddChild(edits);
        edits.AddChild(_stage);
        edits.AddChild(_publish);
        var choices = new HBoxContainer();
        choices.AddChild(LatticeViewer.MakeLabel("Backend", 15, Muted));
        inspector.AddChild(choices);
        _backend.AddItem("Brick grid");
        _backend.AddItem("Compact octree");
        _backend.AddItem("64-tree");
        _backend.Select(0);
        choices.AddChild(_backend);
        _backend.ItemSelected += _ => Run();
        _query = AddLabel(inspector, 16, Foreground);
        _oracle = AddLabel(inspector, 15, Muted);
        _region = AddLabel(inspector, 15, Muted);
        inspector.AddChild(LatticeViewer.MakeLabel("Selected region", 20, Foreground));
        _selected = AddLabel(inspector, 15, Accent);
        _counters = AddLabel(inspector, 15, Muted);

        var footerRow = new HBoxContainer();
        page.AddChild(footerRow);
        var footer = LatticeViewer.MakePanel(footerRow, 1);
        footer.AddThemeConstantOverride("separation", 8);
        var parameters = new HBoxContainer();
        parameters.AddThemeConstantOverride("separation", 12);
        footer.AddChild(parameters);
        parameters.AddChild(LatticeViewer.MakeLabel($"Origin {Point(_ray.Origin)}  →  Direction {Point(_ray.Direction)}  ·  max t={_ray.MaxParameter}", 15, Foreground));
        _depth = LatticeViewer.AddSpinBox(parameters, "Inspection depth", 12, 12);
        _budget = LatticeViewer.AddSpinBox(parameters, "Work limit", 64, 32);
        _budget.TooltipText = "Grid: directory probes. Hierarchies: root probes and child region tests.";
        AddSlider(footer, "Index replay", _coarse);
        AddSlider(footer, "Voxel replay", _local);
        _step = AddLabel(footer, 15, Foreground);

        _stage.Pressed += Stage;
        _publish.Pressed += Publish;
        _depth.ValueChanged += _ => Run();
        _budget.ValueChanged += _ => Run();
        _coarse.ValueChanged += _ => SelectStep();
        _local.ValueChanged += _ => Draw();
        _boundaries.Toggled += _ => Draw();
        _overlay.Toggled += _ => Draw();
        LoadReference();
        Run();
    }

    public void OpenForCapture()
    {
        if (_closed)
        {
            Stage();
            Publish();
        }
    }

    public void SetBrickStep(int step) => _coarse.Value = step;

    public void SelectBackend(ComparedBackend backend)
    {
        _backend.Select((int)backend);
        Run();
    }

    public bool Verify()
    {
        bool initial = _last.Proof == RayProof.Hit && _last.Candidate?.Cell == new GridPoint(0, 1, 1)
            && _oracle.Text == "Dense reference agrees." && _coarse.MaxValue == 4;
        long revision = Current.Revision;
        _stage.EmitSignal(BaseButton.SignalName.Pressed);
        bool staged = _last.Proof == RayProof.Hit && Current.Revision == revision;
        _publish.EmitSignal(BaseButton.SignalName.Pressed);
        bool opened = _last.Proof == RayProof.Miss && Current.Revision == revision + 1
            && _coarse.MaxValue == 6 && _oracle.Text == "Dense reference agrees.";
        _budget.Value = 1;
        bool bounded = _last.Proof == RayProof.Unresolved && _last.Stop == QueryStop.WorkBudget;
        _budget.Value = 32;
        _depth.Value = 9;
        bool shallow = _last.Stop == QueryStop.InspectionDepth;
        _depth.Value = 12;
        _stage.EmitSignal(BaseButton.SignalName.Pressed);
        _publish.EmitSignal(BaseButton.SignalName.Pressed);
        SetBrickStep(2);
        bool replay = _step.Text.Contains("(-2, 0, 0)", StringComparison.Ordinal) && _last.Proof == RayProof.Hit;
        bool treeParity = true;
        foreach (var backend in new[] { ComparedBackend.Octree, ComparedBackend.Wide64 })
        {
            SelectBackend(backend);
            treeParity &= _last.Proof == RayProof.Hit && _oracle.Text == "Dense reference agrees."
                && _hierarchy.Descents > 0 && _hierarchy.Terminals > 0
                && _step.Text.Contains("Terminal", StringComparison.Ordinal);
            _stage.EmitSignal(BaseButton.SignalName.Pressed);
            _publish.EmitSignal(BaseButton.SignalName.Pressed);
            treeParity &= _last.Proof == RayProof.Miss && _oracle.Text == "Dense reference agrees.";
            _stage.EmitSignal(BaseButton.SignalName.Pressed);
            _publish.EmitSignal(BaseButton.SignalName.Pressed);
        }
        return initial && staged && opened && bounded && shallow && replay && treeParity;
    }

    private void Stage()
    {
        foreach (var world in _worlds)
            DoorCorridorFixture.SetDoor(world.SetCell, !_closed);
        _pending = true;
        ShowPublication();
    }

    private void Publish()
    {
        if (!_pending)
            return;

        foreach (var world in _worlds)
            world.Publish();
        _closed = !_closed;
        _pending = false;
        LoadReference();
        Run();
    }

    private void ShowPublication()
    {
        var snapshot = Current;
        _publication.Text = $"Revision {snapshot.Revision}  ·  Door {(_closed ? "closed" : "open")}"
            + (_pending ? $"\nStaged: {(_closed ? "open" : "close")} door" : "");
        _stage.Text = _closed ? "Stage open" : "Stage close";
        _stage.Disabled = _pending;
        _publish.Disabled = !_pending;
    }

    private void Run()
    {
        var snapshot = Current;
        var trace = new BrickRayTrace(_bricks, _fine);
        int depth = (int)_depth.Value;
        int budget = (int)_budget.Value;
        _last = snapshot.Flat is { } flat ? BrickRayTraversal.Query(flat, _ray, RayQuery.Closest, ref trace, depth, budget)
            : TreeRayTraversal.Query(snapshot.Tree!, _ray, RayQuery.Closest, depth, budget, _hierarchy);
        var any = snapshot.Query(_ray, RayQuery.Any, depth, budget);
        bool expected = _reference.TryFirstHitWorld(_ray, _bounds.Min, out var expectedCell, out var expectedInterval);
        var proof = expected ? RayProof.Hit : RayProof.Miss;
        bool evidenceMatches = _last.Candidate is not { } candidate ||
            (expected && candidate == new WorldVoxelHit(expectedCell, expectedInterval));
        bool agrees = (_last.Proof is RayProof.Unresolved || _last.Proof == proof) &&
            (any.Proof is RayProof.Unresolved || any.Proof == proof) && evidenceMatches;

        RayProof gridProof = _worlds[0].Published.Query(_ray, RayQuery.Closest, depth, budget).Proof;
        RayProof octreeProof = _worlds[1].Published.Query(_ray, RayQuery.Closest, depth, budget).Proof;
        RayProof wideProof = _worlds[2].Published.Query(_ray, RayQuery.Closest, depth, budget).Proof;
        _query.Text = $"Any-hit   {Result(any)}\nClosest   {Result(_last)}"
            + $"\nGrid {gridProof}  ·  Octree {octreeProof}  ·  64-tree {wideProof}";
        _oracle.Text = !agrees ? "Dense reference disagrees." :
            _last.Proof == RayProof.Unresolved ? $"Dense reference (uncapped): {proof}." : "Dense reference agrees.";
        var lattice = snapshot.Flat?.Lattice ?? snapshot.Tree!.Lattice;
        var region = lattice.ResolveFinest(new GridPoint(0, 1, 1), 11);
        var classification = snapshot.Classify(region, depth);
        _region.Text = $"Door cell at level 11: {classification.Occupancy}"
            + (classification.Stop == QueryStop.Complete ? "" : $" · {Stop(classification.Stop)}");
        var counts = trace.Counters;
        _counters.Text = snapshot.Flat is not null
            ? $"Directory probes {counts.DirectoryProbes}  ·  Empty {counts.EmptyBricks}\nResident {counts.ResidentBricks}  ·  Nonresident {counts.NonresidentBricks}\nOccupancy words {counts.OccupancyLoads}  ·  Voxel visits {counts.LocalSteps}"
            : $"Root probes {_hierarchy.RootProbes}  ·  Nodes {_hierarchy.NodeVisits}\nChild tests {_hierarchy.ChildTests}  ·  Down / Up {_hierarchy.Descents} / {_hierarchy.Ascents}\nMasks {_hierarchy.MasksUsed}  ·  Voxel visits {_hierarchy.LocalSteps}\nDeepest L{_hierarchy.Deepest}  ·  Empty t={Number(_hierarchy.EmptyParameter)}";
        _counters.Text += $"\nBricks {snapshot.ResidentBricks}  ·  Voxels {snapshot.OccupiedVoxels}";
        if (snapshot.Flat is not null ? trace.Truncated : _hierarchy.Truncated)
            _counters.Text += "\nReplay buffer truncated.";
        ShowPublication();
        _coarse.SetValueNoSignal(0);
        _coarse.MaxValue = snapshot.Flat is not null ? trace.BrickCount : _hierarchy.Count;
        _coarse.SetValueNoSignal(_coarse.MaxValue);
        SelectStep();
    }

    private void SelectStep()
    {
        int index = (int)_coarse.Value - 1;
        _local.SetValueNoSignal(0);
        int count = index < 0 ? 0 : Current.Flat is not null ? _bricks[index].FineCount : _hierarchy.Steps[index].FineCount;
        _local.MaxValue = count;
        _local.SetValueNoSignal(count);
        Draw();
    }

    private void Draw()
    {
        int index = (int)_coarse.Value - 1;
        var snapshot = Current;
        if (snapshot.Tree is not null)
        {
            DrawHierarchy(snapshot, index);
            return;
        }

        if (index < 0)
        {
            _selected.Text = "No brick selected.";
            _step.Text = "Before traversal";
            _view.ShowDirectory(snapshot, _bounds, _ray, [], [], null, 0, _boundaries.ButtonPressed);
            return;
        }

        var brick = _bricks[index];
        var word = snapshot.GetBrick(brick.Brick).Block;
        int shown = (int)_local.Value;
        _view.ShowDirectory(snapshot, _bounds, _ray, _bricks.AsSpan(0, _overlay.ButtonPressed ? index + 1 : 0), _fine, _overlay.ButtonPressed ? brick.Brick : null, shown, _boundaries.ButtonPressed);
        _selected.Text = $"{Point(brick.Brick)}  ·  {brick.Kind}\n"
            + (brick.Kind == BrickKind.Resident ? $"0x{word.Mask:X16}  ·  {word.Count}/64 occupied" : "No resident occupancy word");
        _step.Text = $"Brick {index + 1}/{_coarse.MaxValue:0}  ·  {Point(brick.Brick)}  ·  t={Number(brick.Interval.Enter)}…{Number(brick.Interval.Exit)}";
        if (shown > 0)
        {
            var visit = _fine[brick.FineStart + shown - 1];
            var min = BrickCoordinates.MinCell(brick.Brick);
            var cell = new GridPoint(min.X + visit.Cell.X, min.Y + visit.Cell.Y, min.Z + visit.Cell.Z);
            _step.Text += $"   |   Voxel {shown}/{brick.FineCount}  ·  {Point(cell)}  ·  {(visit.Occupied ? "occupied" : "empty")}";
        }
    }

    private void DrawHierarchy(ComparedSnapshot snapshot, int index)
    {
        int shown = (int)_local.Value;
        _view.ShowHierarchy(snapshot, _bounds, _ray, _hierarchy.Steps.AsSpan(0, _overlay.ButtonPressed ? index + 1 : 0), _hierarchy.Fine, shown, _boundaries.ButtonPressed);
        if (index < 0)
        {
            _selected.Text = "No region selected.";
            _step.Text = "Before traversal";
            return;
        }

        var step = _hierarchy.Steps[index];
        _selected.Text = $"{Point(step.Bounds.Min)}  ·  L{step.Depth}  ·  {step.Kind}";
        if (step.Kind == TreeStepKind.Node)
            _selected.Text += $"\nPresent 0x{step.Presence:X}\nFull 0x{step.Full:X}";
        else if (step.Kind == TreeStepKind.Terminal)
            _selected.Text += $"\nOccupancy 0x{step.Presence:X16}";
        _step.Text = $"Event {index + 1}/{_coarse.MaxValue:0}  ·  {step.Kind}  ·  L{step.Depth}  ·  t={Number(step.Interval.Enter)}…{Number(step.Interval.Exit)}";
        if (shown > 0)
        {
            var visit = _hierarchy.Fine[step.FineStart + shown - 1];
            var min = step.Bounds.Min;
            _step.Text += $"   |   Voxel {shown}/{step.FineCount}  ·  {Point(new GridPoint(min.X + visit.Cell.X, min.Y + visit.Cell.Y, min.Z + visit.Cell.Z))}";
        }
    }

    private void LoadReference()
    {
        var min = _bounds.Min;
        for (int z = 0; z < _reference.Depth; z++)
        for (int y = 0; y < _reference.Height; y++)
        for (int x = 0; x < _reference.Width; x++)
            _reference[x, y, z] = DoorCorridorFixture.Contains(new GridPoint(min.X + x, min.Y + y, min.Z + z), _closed);
    }

    private static void AddSlider(VBoxContainer parent, string label, HSlider slider)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        parent.AddChild(row);
        var heading = LatticeViewer.MakeLabel(label, 15, Muted);
        heading.CustomMinimumSize = new Vector2(116, 0);
        row.AddChild(heading);
        var previous = new Button { Text = "Prev" };
        previous.Pressed += () => slider.Value--;
        row.AddChild(previous);
        row.AddChild(slider);
        var next = new Button { Text = "Next" };
        next.Pressed += () => slider.Value++;
        row.AddChild(next);
    }

    private static Label AddLabel(VBoxContainer parent, int size, Color color)
    {
        var label = LatticeViewer.MakeLabel("", size, color);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        parent.AddChild(label);
        return label;
    }

    private static string Result(BrickRayResult result)
    {
        string outcome = result.Stop == QueryStop.Complete ? $"{result.Proof}" : $"{result.Proof} ({Stop(result.Stop)})";
        if (result.EarlierGap != QueryStop.Complete)
            outcome += $" · earlier {Stop(result.EarlierGap)}";
        return result.Candidate is { } hit ? $"{outcome} {Point(hit.Cell)} at t={Number(hit.Interval.Enter)}" : outcome;
    }

    private static string Stop(QueryStop stop) => stop switch
    {
        QueryStop.InspectionDepth => "inspection depth",
        QueryStop.WorkBudget => "work budget",
        QueryStop.Nonresident => "nonresident",
        _ => "complete"
    };

    private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
    private static string Point(GridPoint value) => $"({value.X}, {value.Y}, {value.Z})";
    private static string Point(DomainPoint value) => $"({Number(value.X)}, {Number(value.Y)}, {Number(value.Z)})";
}
