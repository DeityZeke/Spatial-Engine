using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class OctreeWorkloadLab
{
    private static readonly string[] Modes = ["Box", "Radius", "Nearest 8", "Frustum", "Collision pairs", "Bin membership"];
    private static readonly GridPoint Center = new(-65, 10, 0);
    private readonly WorkloadItem[] _items = ItemWorkload.Scene(180, "clustered");
    private readonly IWorkloadItemIndex[] _indexes;
    private readonly ItemWorkload[] _queries;
    private readonly OptionButton _mode = new();
    private readonly Label[] _status = [new(), new(), new()];
    private readonly Map[] _map;
    private bool _moved;

    public OctreeWorkloadLab(VBoxContainer page)
    {
        for (int i = 0; i < _items.Length; i++)
            _items[i] = _items[i] with { Half = 3 + i % 27 };
        _items[0] = new(new(-72, 0, 0), 20);
        _items[1] = new(new(-72, 0, 0), 11);
        _indexes = [new LooseWorkloadOctree(_items), new PublishedItemBins(_items, false),
            new PublishedItemBins(_items, false, ItemDiscovery.Shape)];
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
        _map = [new(_items), new(_items), new(_items)];
        string[] labels = ["Loose octree", "Repeated classification", "Retained region traversal"];
        for (int i = 0; i < _indexes.Length; i++)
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

    private bool Agrees() => _queries.Skip(1).All(query => _mode.Selected == 4
        ? _queries[0].Pairs.SequenceEqual(query.Pairs) : _queries[0].Results.SequenceEqual(query.Results));

    public void ShowMode(string mode)
    {
        _mode.Select(mode switch { "radius" => 1, "frustum" => 3, "collision" => 4, "bins" => 5, _ => 0 });
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _indexes.Length; i++)
        {
            var query = _queries[i];
            Run(query);
            long start = Stopwatch.GetTimestamp();
            Run(query);
            double us = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            bool pairs = _mode.Selected == 4;
            if (pairs)
                _map[i].Set(_mode.Selected, query.Pairs.SelectMany(pair => new[] { (int)(pair >> 32), (int)pair }));
            else
                _map[i].Set(_mode.Selected, query.Results);
            _status[i].Text = $"Exact {(pairs ? "pairs" : "results")} {(pairs ? query.Pairs.Count : query.Results.Count)}  ·  Candidates {(pairs ? query.CandidatePairs : query.Work.Candidates)}\n"
                + $"Index {_indexes[i].BackingBytes() / 1024d:F1} KiB  ·  Replay {us:F1} µs\n" + Describe(i, query.Work);
        }
    }

    private void Run(ItemWorkload query)
    {
        switch (_mode.Selected)
        {
            case 0: query.Range(WorkloadGeometry.Around(Center, 145)); break;
            case 1: query.Radius(Center, 150); break;
            case 2: query.Nearest(Center, 8); break;
            case 3: query.Frustum(new(new(-320, 10, 0), 60, 380)); break;
            case 4: query.OverlappingPairs(_items.Length); break;
            case 5: query.Range(WorkloadGeometry.Around(Center, 145), points: true); break;
        }
    }

    private string Describe(int index, ItemQueryWork work)
    {
        if (_indexes[index] is not PublishedItemBins bins)
            return $"Bucket visits {work.Regions:N0}\n";
        if (_mode.Selected == 2)
            return index == 1 ? $"Logical visits {work.Regions:N0}\n" : $"Bin emissions {work.Regions:N0}\n";
        var phases = new ItemDiscoveryTrace();
        var trace = new RegionReadTrace();
        var candidates = new List<int>();
        var camera = new WorkloadFrustum(new(-320, 10, 0), 60, 380);
        if (_mode.Selected == 4)
        {
            foreach (var item in _items)
                Replay(WorkloadGeometry.Expand(item.Bounds, ItemWorkload.LargestHalf), default(RegionBox));
        }
        else if (_mode.Selected == 1)
            Replay(WorkloadGeometry.Around(Center, 150), new BinSphere(Center, 150));
        else if (_mode.Selected == 3)
            Replay(WorkloadGeometry.Expand(camera.Envelope, ItemWorkload.LargestHalf), new BinFrustum(camera));
        else
        {
            var box = WorkloadGeometry.Around(Center, 145);
            Replay(_mode.Selected == 5 ? box : WorkloadGeometry.Expand(box, ItemWorkload.LargestHalf), default(RegionBox));
        }
        if (index == 1)
            return $"Classify {phases.Classifications:N0}  ·  Point reads {phases.PointLookups:N0}\nBins {phases.SidecarLookups:N0}";
        return $"Root probes {trace.DirectoryProbes:N0}  ·  Branches {trace.Branches:N0}  ·  Terminals {trace.Terminals:N0}\n"
            + $"Child bits {trace.SelectedChildren:N0}/{trace.PresentChildren:N0}  ·  Contained regions {trace.Contained:N0}";

        void Replay<TShape>(GridBounds bounds, TShape shape) where TShape : struct, IRegionPredicate
        {
            candidates.Clear();
            if (index == 1)
                bins.TraceOriginal(bounds, candidates, phases);
            else
            {
                var diagnostic = new ItemQueryWork();
                bins.Retained(bounds, candidates, ref diagnostic, shape, trace, phases);
            }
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
            CustomMinimumSize = new(230, 360);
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
            if (_mode is 0 or 5)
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
