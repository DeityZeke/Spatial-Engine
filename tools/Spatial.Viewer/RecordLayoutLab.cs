using System.Runtime.CompilerServices;
using Godot;
using SpatialLab;

internal sealed class RecordLayoutLab
{
    private sealed record DisplayId(int Value);
    private readonly ConditionalWeakTable<object, DisplayId> _ids = new();
    private readonly OptionButton _layout = new(), _destination = new();
    private readonly SpinBox _older = new() { MinValue = 0, MaxValue = 0, Step = 1 };
    private readonly Label _layoutStatus, _preparedStatus, _details, _scratch;
    private readonly Label[,] _rows = new Label[8, 4];
    private readonly Label[,] _blocks = new Label[8, 4];
    private readonly List<(PreparedSnapshot View, NumericContext Context)> _frames = [];
    private readonly DomainLattice _lattice = new(6, 6, 6, 6);
    private HierarchicalBrickGrid _grid = null!;
    private TreeSnapshot? _priorTree;
    private PreparedBuffer _consumer = null!;
    private PreparedChild _first = null!;
    private PreparedSnapshot _initial = null!, _view = null!;
    private NumericContext _context;
    private PreparedRefreshWork _last;
    private int _sequence, _nextId;
    private bool _edited;
    private string _action = "";

    public RecordLayoutLab(VBoxContainer page)
    {
        var columns = Row(page);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var authority = LatticeViewer.MakePanel(columns, 1);
        Label(authority, "Published occupancy", 21, "#74DFCC");
        var layoutTools = Row(authority);
        Select(layoutTools, _layout, "AoS siblings", "SoA separate", "SoA packed", "AoSoA · four rows", "Sparse hybrid");
        Button(layoutTools, "Edit occupancy tile", EditTile);
        _layoutStatus = Label(authority, "", 14);
        Table(authority, _rows, "Logical slot", "Packed rank", "Child masks", "Backing");
        Label(authority, "Child masks show presence/fullness. Tile data is owned by its parent.", 13, "#ACB9D1");

        var prepared = LatticeViewer.MakePanel(columns, 1.2f);
        Label(prepared, "Synthetic signed values", 21, "#74DFCC");
        var mutations = Row(prepared);
        Button(mutations, "Edit primary", () => EditComponent(secondary: false));
        Button(mutations, "Edit secondary", () => EditComponent(secondary: true));
        Button(mutations, "Shift inherited base", ShiftBase);
        Button(mutations, "Toggle first slot", ToggleFirst);
        var consumption = Row(prepared);
        Select(consumption, _destination, "Stable scratch", "Packed scratch");
        Button(consumption, "Refresh buffer", RefreshBuffer);
        Button(consumption, "Gather now", Gather);
        Label(consumption, "Views ago", 14, "#ACB9D1");
        consumption.AddChild(_older);
        _preparedStatus = Label(prepared, "", 14);
        Table(prepared, _blocks, "Child", "Rank", "Primary column", "Primary / secondary");
        _details = Label(prepared, "", 14, "#ACB9D1");

        var footer = LatticeViewer.MakePanel(Row(page), 1);
        _scratch = Label(footer, "", 15, "#74DFCC");
        _layout.ItemSelected += _ => ResetTree();
        _destination.ItemSelected += _ => ResetScratch();
        _older.ValueChanged += _ => DrawPrepared();
        _layout.Select(2);
        Reset();
    }

    private TreePageMode Mode => _layout.Selected switch
    {
        1 => TreePageMode.ParentSeparate,
        2 => TreePageMode.ParentPacked,
        3 => TreePageMode.ParentTiled,
        4 => TreePageMode.ParentHybrid,
        _ => TreePageMode.None
    };

    private void Reset()
    {
        ResetTree();
        _initial = PreparedFixture.Create(2, 64, mixed: true, presence: 0xD7);
        _view = _initial;
        _first = _view.Parent(0).Child(0)!;
        _context = new NumericContext(12, AggregateProvider.Create(3));
        _frames.Clear();
        _frames.Add((_view, _context));
        _older.SetValueNoSignal(0);
        _older.MaxValue = 0;
        _sequence = 0;
        ResetScratch();
    }

    private void ResetTree()
    {
        _grid = new HierarchicalBrickGrid(_lattice, TreeLayout.Octree, incremental: true, pages: Mode);
        foreach (int key in new[] { 0, 1, 2, 4, 6, 7 })
        {
            var brick = TreeCoordinates.ChildMin(default, key, 3);
            _grid.SetBrick(brick, new(3));
            if (key % 2 == 0)
                _grid.SetBrick(brick with { X = brick.X + 4 }, new(ulong.MaxValue));
        }
        _grid.Publish();
        _priorTree = null;
        _edited = false;
        DrawTree();
    }

    private void EditTile()
    {
        _priorTree = _grid.Published;
        _edited = !_edited;
        _grid.SetBrick(TreeCoordinates.ChildMin(default, 4, 3), new(_edited ? 5UL : 3UL));
        _grid.Publish();
        DrawTree();
    }

    private void DrawTree()
    {
        var snapshot = _grid.Published;
        snapshot.TryGetSibling(default, out var root);
        var record = root.Cursor.Branch(0);
        var cursor = new ParentColumnCursor(record.Children);
        int retained = 0;
        int rank = 0;
        GridPoint rootKey = default;
        SiblingNode? old = _priorTree is { } prior && prior.TryGetSibling(rootKey, out var oldRoot) ? oldRoot.Cursor.Branch(0) : null;
        for (int i = 0; i < 8; i++)
        {
            _rows[i, 0].Text = i.ToString();
            ulong bit = 1UL << i;
            if ((record.Presence & bit) == 0)
            {
                for (int cell = 1; cell < 4; cell++)
                    _rows[i, cell].Text = cell == 3 ? "Empty" : "—";
                continue;
            }
            var branch = cursor.Branch(rank);
            _rows[i, 1].Text = rank.ToString();
            _rows[i, 2].Text = $"{branch.Presence:X2} / {branch.Full:X2}";
            bool shared = old is { } priorRecord && (priorRecord.Presence & bit) != 0
                && ReferenceEquals(branch.Children, new ParentColumnCursor(priorRecord.Children).Branch(TreeReadStorage.Rank(priorRecord.Presence, bit)).Children);
            retained += shared ? 1 : 0;
            _rows[i, 3].Text = $"#{Id(branch.Children)}{(shared ? " shared" : "")}";
            rank++;
        }
        var bytes = new SnapshotAccounting();
        snapshot.Account(bytes);
        var segments = record.Children is ParentColumns columns
            ? $"numeric columns {(columns.Presence.IsEmpty ? "tiled" : "contiguous")}"
            : "inline descriptor rows";
        _layoutStatus.Text = $"Revision {snapshot.Revision} · {rank}/8 logical slots populated · {segments}\n"
            + $"{bytes.ParentRecords} columnar records · {bytes.TerminalBytes:N0} B terminal data · {retained} child blocks shared on edit\n"
            + $"{bytes.ReservedBytes + bytes.GroupHeaderEstimateBytes:N0} B tracked backing";
    }

    private void Record()
    {
        _frames.Add((_view, _context));
        if (_frames.Count > 8)
            _frames.RemoveAt(0);
        _older.SetValueNoSignal(0);
        _older.MaxValue = _frames.Count - 1;
    }

    private (PreparedSnapshot View, NumericContext Context) Active => _frames[_frames.Count - 1 - (int)_older.Value];

    private void EditComponent(bool secondary)
    {
        _view = _view.SetValue(0, 4, secondary, 0, (short)(30 + ++_sequence % 100), absolute: false);
        Record();
        _action = secondary ? "Secondary changed. Primary backing retained." : "One primary column changed.";
        RefreshBuffer();
    }

    private void ShiftBase()
    {
        _context = _context with { Base = (short)(_context.Base + 2) };
        Record();
        _action = "Base changed. Relative data borrowed from the same immutable columns.";
        DrawPrepared();
        _scratch.Text = "Relative read · 0 bytes copied\nAbsolute scratch holds its prior base. Refresh to materialize the new effective values.";
    }

    private void ToggleFirst()
    {
        _view = _view.Replace(0, 0, _view.Parent(0).Child(0) is null ? _first : null);
        Record();
        _action = "First logical slot changed. Later packed ranks can move.";
        RefreshBuffer();
    }

    private void ResetScratch()
    {
        _consumer = new PreparedBuffer(_view.ParentCount, 64, PreparedIdentity.Column,
            _destination.Selected == 0 ? PreparedDestination.Stable : PreparedDestination.Packed);
        _action = "Scratch created for the selected destination.";
        RefreshBuffer();
    }

    private void RefreshBuffer()
    {
        var (published, context) = Active;
        _last = _consumer.Refresh(published, false, context);
        var score = PreparedConsumption.Reduce(_consumer.Values);
        _scratch.Text = $"Mutable scratch · {_consumer.Values.Length:N0} slots · {_consumer.ScratchBytes:N0} B reserved\n"
            + $"Refreshed {_last.Refreshed} · reused {_last.Reused} · {_last.CopiedBytes:N0} B written · score {score.Sum:N0}";
        DrawPrepared();
    }

    private void Gather()
    {
        var (published, context) = Active;
        var scratch = new int[published.ParentCount * 8 * 64];
        int copied = PreparedConsumption.Gather(published, context, scratch);
        var score = PreparedConsumption.Reduce(scratch.AsSpan(0, copied));
        _scratch.Text = $"Gathered temporary buffer · {copied:N0} values · {copied * sizeof(int):N0} B written\n"
            + $"Score {score.Sum:N0} · retained incremental scratch still available";
        DrawPrepared();
    }

    private void DrawPrepared()
    {
        var (published, context) = Active;
        var parent = published.Parent(0);
        int rank = 0;
        for (int key = 0; key < 8; key++)
        {
            var child = parent.Child(key);
            _blocks[key, 0].Text = key.ToString();
            _blocks[key, 1].Text = child is null ? "—" : (rank++).ToString();
            _blocks[key, 2].Text = child?.Primary.Encoding.ToString() ?? "No child";
            _blocks[key, 3].Text = child is null ? "—" : $"#{Id(child.Primary)} / #{Id(child.Secondary)}";
        }
        _preparedStatus.Text = $"Prepared revision {published.Revision} · base {context.Base} · provider +{context.Provider.Delta} · {_frames.Count} held views\n"
            + _action;
        var dense = parent.Child(4)!.Primary;
        dense.TryBorrowDense(out var values);
        _details.Text = $"Child 4 borrowed deltas  [{string.Join(", ", values[..4].ToArray())}]\n"
            + $"Prepared sum {dense.RelativeSum(context):N0} · segmented score {PreparedConsumption.Segmented(published, context).Sum:N0}";
    }

    public void Demonstrate(string scene)
    {
        _layout.Select(2);
        _destination.Select(scene == "--prepared-relocate" ? 1 : 0);
        Reset();
        EditTile();
        if (scene == "--prepared-relative")
            ShiftBase();
        else if (scene == "--prepared-relocate")
            ToggleFirst();
        else
            EditComponent(secondary: false);
    }

    public bool Verify()
    {
        Demonstrate("--parent-records");
        bool passed = _last.Refreshed == 1 && _last.CopiedBytes == 256 && _view.Revision == 1;
        passed &= _priorTree!.GetCell(new GridPoint(0, 0, 32)) == PointOccupancy.Occupied;
        EditComponent(secondary: true);
        passed &= _last.Refreshed == 0;
        var backing = _view.Parent(0).Child(4)!.Primary;
        ShiftBase();
        passed &= ReferenceEquals(backing, _view.Parent(0).Child(4)!.Primary);
        RefreshBuffer();
        passed &= _last.Refreshed > 1;
        _older.Value = 3;
        passed &= Active.View == _initial && Active.Context.Base == 12;
        Demonstrate("--prepared-relocate");
        return passed && _last.Refreshed == 11 && _view.Parent(0).Child(0) is null;
    }

    private int Id(object value) => _ids.GetValue(value, _ => new DisplayId(++_nextId)).Value;

    private static void Table(Container parent, Label[,] target, params string[] headers)
    {
        var grid = new GridContainer { Columns = headers.Length };
        grid.AddThemeConstantOverride("h_separation", 14);
        grid.AddThemeConstantOverride("v_separation", 10);
        parent.AddChild(grid);
        foreach (var header in headers)
            Label(grid, header, 14, "#74DFCC");
        for (int row = 0; row < target.GetLength(0); row++)
            for (int col = 0; col < target.GetLength(1); col++)
                target[row, col] = Label(grid, "", 15);
    }

    private static HBoxContainer Row(Container parent)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 7);
        parent.AddChild(row);
        return row;
    }

    private static Label Label(Container parent, string value, int size, string color = "#F0F4FC")
    {
        var label = LatticeViewer.MakeLabel(value, size, new Color(color));
        if (parent is VBoxContainer)
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        parent.AddChild(label);
        return label;
    }

    private static void Select(Container parent, OptionButton choice, params string[] values)
    {
        foreach (string value in values)
            choice.AddItem(value);
        parent.AddChild(choice);
    }

    private static void Button(Container parent, string title, Action action)
    {
        var button = new Button { Text = title };
        button.Pressed += action;
        parent.AddChild(button);
    }
}
