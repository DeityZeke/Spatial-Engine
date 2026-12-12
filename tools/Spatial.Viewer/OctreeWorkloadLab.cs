using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class OctreeWorkloadLab
{
    private static readonly string[] Modes = ["Box", "Radius", "Nearest 8", "Frustum", "Collision pairs"];
    private static readonly GridPoint Center = new(-65, 10, 0);
    private readonly WorkloadItem[] _items = ItemWorkload.Scene(180, "clustered");
    private readonly IWorkloadItemIndex[] _indexes;
    private readonly ItemWorkload[] _queries;
    private readonly OptionButton _mode = new();
    private readonly Label[] _status = [new(), new()];
    private readonly Map[] _map;
    private bool _moved;

    public OctreeWorkloadLab(VBoxContainer page)
    {
        for (int i = 0; i < _items.Length; i++)
            _items[i] = _items[i] with { Half = 3 + i % 27 };
        _items[0] = new(new(-72, 0, 0), 20);
        _items[1] = new(new(-72, 0, 0), 11);
        _indexes = [new LooseWorkloadOctree(_items), new PublishedItemBins(_items, hashDirectory: false)];
        _queries = _indexes.Select(index => new ItemWorkload(_items, index)).ToArray();
        foreach (var index in _indexes)
        {
            for (int id = 0; id < _items.Length; id++) index.Add(id);
            index.Finish();
        }

        var controls = new HBoxContainer();
        page.AddChild(controls);
        foreach (string mode in Modes) _mode.AddItem(mode);
        _mode.Select(0);
        _mode.ItemSelected += _ => Refresh();
        controls.AddChild(_mode);
        var move = new Button { Text = "Move object between clusters" };
        move.Pressed += Move;
        controls.AddChild(move);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 14);
        page.AddChild(panels);
        _map = [new(_items), new(_items)];
        string[] labels = ["Conventional loose octree", "SpatialLab published bins"];
        for (int i = 0; i < panelsCount; i++)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(column);
            var title = new Label { Text = labels[i] };
            title.AddThemeFontSizeOverride("font_size", 19);
            column.AddChild(title);
            column.AddChild(_map[i]);
            column.AddChild(_status[i]);
        }
        var legend = new Label { Text = "XY projection of the shared 3D scene. Gold identifies exact results. The outlined area shows the query footprint." };
        page.AddChild(legend);
        Refresh();
    }

    private const int panelsCount = 2;

    private void Move()
    {
        foreach (var index in _indexes) index.Remove(0);
        _moved = !_moved;
        _items[0] = new(_moved ? new(200, 220, 0) : new(-72, 0, 0), 20);
        foreach (var index in _indexes) { index.Add(0); index.Finish(); }
        Refresh();
    }

    public bool Verify()
    {
        for (int mode = 0; mode < Modes.Length; mode++)
        {
            _mode.Select(mode);
            Refresh();
            if (!Agrees()) return false;
        }
        Move();
        if (!Agrees()) return false;
        _mode.Select(2);
        Refresh();
        bool passed = Agrees() && _queries[0].Results.Count == 8;
        Move();
        return passed;
    }

    private bool Agrees() => _mode.Selected == 4 ? _queries[0].Pairs.SequenceEqual(_queries[1].Pairs)
        : _queries[0].Results.SequenceEqual(_queries[1].Results);

    public void ShowRadius()
    {
        _mode.Select(1);
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < panelsCount; i++)
        {
            var query = _queries[i];
            long start = Stopwatch.GetTimestamp();
            switch (_mode.Selected)
            {
                case 0: query.Range(WorkloadGeometry.Around(Center, 145)); break;
                case 1: query.Radius(Center, 150); break;
                case 2: query.Nearest(Center, 8); break;
                case 3: query.Frustum(new(new(-320, 10, 0), 60, 380)); break;
                case 4: query.OverlappingPairs(_items.Length); break;
            }
            double us = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            bool pairs = _mode.Selected == 4;
            if (pairs)
                _map[i].Set(_mode.Selected, query.Pairs.SelectMany(pair => new[] { (int)(pair >> 32), (int)pair }));
            else
                _map[i].Set(_mode.Selected, query.Results);
            _status[i].Text = $"Exact {(pairs ? "pairs" : "results")} {(pairs ? query.Pairs.Count : query.Results.Count)}   ·   Candidates {(pairs ? query.CandidatePairs : query.Work.Candidates)}   ·   Regions {query.Work.Regions}\n"
                + $"Index estimate {_indexes[i].BackingBytes() / 1024d:F1} KiB   ·   Replay {us:F1} µs";
        }
    }

    private sealed partial class Map(WorkloadItem[] items) : Control
    {
        private static readonly Color Background = new("#121a28"), Dim = new("#4e6684"), Hit = new("#ffd474"), Outline = new("#76ddd6");
        private readonly HashSet<int> _selected = [];
        private int _mode;

        public override void _Ready()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(300, 420);
        }

        public void Set(int mode, IEnumerable<int> selected)
        {
            _mode = mode;
            _selected.Clear();
            _selected.UnionWith(selected);
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawRect(new(Vector2.Zero, Size), Background);
            float scale = Math.Min(Size.X, Size.Y) / 1060f;
            Vector2 Pos(GridPoint p) => Size / 2 + new Vector2(p.X + 75, -p.Y - 75) * scale;
            if (_mode == 0)
                DrawRect(new(Pos(new(Center.X - 145, Center.Y + 145, 0)), Vector2.One * 290 * scale), Outline, false, 2);
            if (_mode == 1)
                DrawArc(Pos(Center), 150 * scale, 0, Mathf.Tau, 72, Outline, 2, true);
            if (_mode == 3)
                DrawPolyline([Pos(new(-260, -50, 0)), Pos(new(60, -370, 0)), Pos(new(60, 390, 0)), Pos(new(-260, 70, 0)), Pos(new(-260, -50, 0))], Outline, 2, true);
            if (_mode == 2)
                DrawCircle(Pos(Center), 5, Outline);
            for (int id = 0; id < items.Length; id++)
            {
                var item = items[id];
                var bounds = item.Half * scale;
                var point = Pos(item.Center);
                bool selected = _selected.Contains(id);
                var rectangle = new Rect2(point - Vector2.One * bounds, Vector2.One * Math.Max(3, 2 * bounds));
                if (selected)
                    DrawRect(rectangle, Hit);
                else
                    DrawRect(rectangle, Dim, false, 1.5f);
            }
        }
    }
}
