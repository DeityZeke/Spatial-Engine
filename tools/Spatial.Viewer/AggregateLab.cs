using Godot;
using SpatialLab;

internal sealed class AggregateLab
{
    private readonly OptionButton _kind = new(), _policy = new();
    private readonly SpinBox _historyOffset = new() { MinValue = 0, Step = 1 };
    private readonly Button[] _regions = new Button[8];
    private readonly int[] _staged = new int[8];
    private readonly GridPoint[] _roots = Enumerable.Range(0, 8).Select(i => new GridPoint(i % 4, 0, i / 4)).ToArray();
    private readonly DomainLattice _lattice = new(5, 5, 5, 5);
    private readonly List<(AggregateView View, ComponentFrame Frame)> _history = [];
    private readonly Label _selection, _result, _work, _maintenance, _memory, _frameInfo, _event;
    private readonly CheckButton _absolute = new() { Text = "Absolute override in child 0" };
    private UniformBrickGrid _world = null!;
    private AggregateMaintenance _session = null!;
    private ComponentFrame _frame;
    private int _selected, _edits;

    public AggregateLab(VBoxContainer page)
    {
        var actions = Row(page);
        Select(actions, _kind, "Occupied distribution", "Spatial moments", "Inherited component");
        Select(actions, _policy, "Backing cache", "Snapshot cache", "Uncached demand", "Eager per edit", "Batched eager", "Hybrid");
        _kind.Select(1);
        Button(actions, "Stage tile edit", Stage);
        Button(actions, "Publish edits", Publish);
        Button(actions, "Request aggregate", Request);
        Button(actions, "Reset", Reset);

        var columns = Row(page);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var scene = LatticeViewer.MakePanel(columns, 2);
        Label(scene, "Root regions · XZ plane", 22, "#74DFCC");
        var rootGrid = new GridContainer { Columns = 4, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        rootGrid.AddThemeConstantOverride("h_separation", 8);
        rootGrid.AddThemeConstantOverride("v_separation", 8);
        scene.AddChild(rootGrid);
        for (int i = 0; i < _regions.Length; i++)
        {
            int id = i;
            var button = new Button { CustomMinimumSize = new Vector2(110, 96), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ExpandFill };
            button.Pressed += () => SelectRoot(id);
            _regions[i] = button;
            rootGrid.AddChild(button);
        }
        Label(scene, "Teal cache hit available   ·   Slate unresolved   ·   Amber edits staged", 14, "#ACB9D1");

        var inspector = LatticeViewer.MakePanel(columns, 1);
        _selection = Label(inspector, "", 19, "#74DFCC");
        var history = Row(inspector);
        Label(history, "Revisions ago", 14, "#ACB9D1");
        history.AddChild(_historyOffset);
        _result = Label(inspector, "", 16);
        _work = Label(inspector, "", 15, "#ACB9D1");
        _maintenance = Label(inspector, "", 15, "#ACB9D1");
        _memory = Label(inspector, "", 15, "#ACB9D1");

        var dependencies = LatticeViewer.MakePanel(Row(page), 1);
        var controls = Row(dependencies);
        Button(controls, "Shift inherited base", () => ChangeFrame(_frame with { Base = (short)(_frame.Base + 2) }, "Inherited base increased"));
        Button(controls, "Revise provider", () => ChangeFrame(_frame with { Provider = _frame.Provider.SetDelta((short)(_frame.Provider.Delta + 1)) }, "Relevant provider changed"));
        Button(controls, "Revise unrelated input", () => ChangeFrame(_frame with { Provider = _frame.Provider.ChangeUnrelated() }, "Unrelated provider input changed"));
        controls.AddChild(_absolute);
        _frameInfo = Label(dependencies, "", 15);
        _event = Label(dependencies, "", 14, "#74DFCC");
        _absolute.Toggled += enabled => ChangeFrame(_frame with { AbsoluteChild = enabled ? 0 : -1 }, "Absolute override changed");
        _kind.ItemSelected += _ => SelectionChanged();
        _policy.ItemSelected += _ => Attach();
        _historyOffset.ValueChanged += _ => SelectionChanged();
        Reset();
    }

    public void Demonstrate(bool component)
    {
        Reset();
        _kind.Select(component ? 2 : 1);
        Request();
        _selected = 3;
        Stage();
        Stage();
        Stage();
        Publish();
        _selected = 0;
        if (component)
            ChangeFrame(_frame with { Base = (short)(_frame.Base + 2), Provider = _frame.Provider.ChangeUnrelated() },
                "Inherited base and unrelated input changed. Relative contribution reused.");
        Request();
    }

    public bool Verify()
    {
        Demonstrate(component: false);
        bool passed = _work.Text.StartsWith("Warm hit", StringComparison.Ordinal) && _history.Count == 2;
        _historyOffset.SetValueNoSignal(1);
        Request();
        passed &= _work.Text.StartsWith("Warm hit", StringComparison.Ordinal);
        Demonstrate(component: true);
        passed &= _work.Text.StartsWith("Warm hit", StringComparison.Ordinal) && _result.Text.Contains("Sum  159744", StringComparison.Ordinal);
        ChangeFrame(_frame with { Provider = _frame.Provider.SetDelta(4) }, "Relevant provider changed");
        Request();
        passed &= _work.Text.StartsWith("Cold request", StringComparison.Ordinal);
        return passed;
    }

    private void Reset()
    {
        _world = new UniformBrickGrid(_lattice, UniformLayout.Overlay);
        _selected = _edits = 0;
        Array.Clear(_staged);
        for (int i = 0; i < _roots.Length; i++)
        {
            var root = _roots[i];
            foreach (int child in new[] { 0, 3, 5 })
                _world.SetRegion(new CellAddress(root, TreeCoordinates.ChildMin(default, child, 0), 1), CoverageKind.Full);
            _world.SetRegion(new CellAddress(root, new GridPoint(0, 1, 0), 1), CoverageKind.Unavailable);
        }
        _world.Publish();
        _frame = new(8, AggregateProvider.Create(3), Absolute: 2);
        _absolute.SetPressedNoSignal(false);
        _history.Clear();
        _history.Add((new AggregateView(_world.Published), _frame));
        _historyOffset.MaxValue = 0;
        _policy.Select(0);
        _event.Text = "Select a root to stage edits or request its aggregate.";
        Attach();
    }

    private void Attach()
    {
        var policy = _policy.Selected switch
        {
            2 => AggregatePolicy.OnDemand,
            3 => AggregatePolicy.Eager,
            4 => AggregatePolicy.Batched,
            5 => AggregatePolicy.Hybrid,
            _ => AggregatePolicy.Cached
        };
        _session = new AggregateMaintenance(_world, policy, _policy.Selected == 1 ? AggregateIdentity.Snapshot : AggregateIdentity.Backing, 1024);
        var work = _session.Prime(_roots);
        _maintenance.Text = $"Setup  {work.Computations:N0} computations";
        SelectionChanged();
    }

    private void SelectionChanged()
    {
        _result.Text = "Select Request aggregate to inspect this root.";
        _work.Text = "";
        Refresh();
    }

    private void SelectRoot(int index)
    {
        _selected = index;
        SelectionChanged();
    }

    private void Stage()
    {
        var origin = TreeCoordinates.RootMin(_roots[_selected], _lattice.MaxDepth);
        int edit = ++_edits;
        var cell = new GridPoint(origin.X + (edit % 4) * 4, 0, origin.Z);
        var address = _lattice.ResolveFinest(cell, 3);
        _session.SetRegion(address, (edit % 3) switch { 0 => CoverageKind.Unavailable, 1 => CoverageKind.Empty, _ => CoverageKind.Full });
        _staged[_selected]++;
        _policy.Disabled = true;
        _event.Text = $"Staged edit {edit:N0} at {cell}. Publish to expose the change.";
        Refresh();
    }

    private void Publish()
    {
        var before = _history[^1].View;
        var view = _session.Publish(out var staged, out var published);
        if (view.Revision != before.Revision)
        {
            int retained = _roots.Count(root => ReferenceEquals(before.RootIdentity(root), view.RootIdentity(root)));
            _history.Add((view, _frame));
            if (_history.Count > 8)
                _history.RemoveAt(0);
            _event.Text = $"Published revision {view.Revision}. {retained} of 8 roots kept their backing.";
        }
        Array.Clear(_staged);
        _policy.Disabled = false;
        _historyOffset.SetValueNoSignal(0);
        _historyOffset.MaxValue = _history.Count - 1;
        _maintenance.Text = $"Stage  {staged.Computations:N0} computations\nPublication  {published.Computations:N0} computations";
        SelectionChanged();
    }

    private void ChangeFrame(ComponentFrame frame, string message)
    {
        _frame = frame;
        _history[^1] = (_history[^1].View, frame);
        _event.Text = message;
        SelectionChanged();
    }

    private (AggregateView View, ComponentFrame Frame) Active => _history[_history.Count - 1 - (int)_historyOffset.Value];
    private AggregateKind Kind => _kind.Selected == 0 ? AggregateKind.Coverage : AggregateKind.Moments;

    private bool Cached(AggregateView view, GridPoint root, ComponentFrame frame) => _kind.Selected == 2
        ? _session.Reader.IsComponentCached(view, root, frame) : _session.Reader.IsRootCached(view, root, Kind);

    private void Request()
    {
        var (view, frame) = Active;
        var root = _roots[_selected];
        bool warm = Cached(view, root, frame);
        AggregateWork work;
        if (_kind.Selected == 2)
        {
            var reading = _session.Reader.ReadComponent(view, root, frame, out work);
            _result.Text = $"Sum  {reading.Sum}\nKnown occupied  {reading.Count:N0}\nUnavailable  {reading.Unavailable:N0}";
        }
        else
        {
            var reading = _session.Reader.Read(view, new CellAddress(root, default, 0), Kind, out work);
            _result.Text = $"Known occupied  {reading.Occupied:N0}\nUnavailable  {reading.Unavailable:N0}\nMixed tiles  {reading.MixedTiles:N0}";
            if (Kind == AggregateKind.Moments)
                _result.Text += $"\nLocal moments  {reading.X:N0}, {reading.Y:N0}, {reading.Z:N0}";
        }
        _work.Text = $"{(warm ? "Warm hit" : "Cold request")}\nComputations  {work.Computations + work.ComponentComputations:N0}    Hits  {work.Hits:N0}"
            + $"\nChild hits  {work.ChildHits:N0}    Validations  {work.Checks:N0}\nInspected  {work.Inspected:N0}    Relative reads  {work.RelativeReads:N0}";
        Refresh();
    }

    private void Refresh()
    {
        var (view, frame) = Active;
        for (int i = 0; i < _regions.Length; i++)
        {
            var root = _roots[i];
            bool cached = Cached(view, root, frame);
            var summary = view.Native!.Root(root).Summarize(_lattice.MaxDepth);
            _regions[i].Text = $"{(i == _selected ? "●  " : "")}({root.X}, {root.Z})\n{summary.Occupied:N0} occupied\n"
                + (cached ? "Cached" : "Unresolved") + (_staged[i] == 0 ? "" : $"  +{_staged[i]} staged");
            var color = _staged[i] > 0 ? "#634320" : cached ? "#245E63" : "#273249";
            _regions[i].AddThemeStyleboxOverride("normal", new StyleBoxFlat { BgColor = new Color(color),
                CornerRadiusTopLeft = 8, CornerRadiusBottomLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomRight = 8 });
        }
        var storage = _session.Reader.Storage;
        _selection.Text = $"Root {_roots[_selected].X}, {_roots[_selected].Z}  ·  revision {view.Revision}";
        _memory.Text = $"Optional cache  {storage.Entries:N0} populated slots · {storage.Bytes / 1024d:F1} KiB\nRetained revisions  {_history.Count}";
        _frameInfo.Text = $"Inherited base  {frame.Base}    Provider delta  {frame.Provider.Delta}    "
            + $"Relevant revision  {frame.Provider.Relevant}    Unrelated revision  {frame.Provider.Unrelated}";
    }

    private static HBoxContainer Row(Container parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        parent.AddChild(row);
        return row;
    }

    private static void Select(Container parent, OptionButton button, params string[] items)
    {
        foreach (var item in items)
            button.AddItem(item);
        parent.AddChild(button);
    }

    private static void Button(Container parent, string text, Action clicked)
    {
        var button = new Button { Text = text };
        button.Pressed += clicked;
        parent.AddChild(button);
    }

    private static Label Label(Container parent, string text, int size, string color = "#F0F4FC")
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", new Color(color));
        parent.AddChild(label);
        return label;
    }
}
