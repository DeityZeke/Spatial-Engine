using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class OctreeWorkloadLab
{
    private static readonly string[] Modes = ["Box", "Radius", "Nearest", "Frustum", "Collision pairs", "Bin membership"];
    private static readonly GridPoint Center = new(-65, 10, 0);
    private readonly WorkloadItem[] _items = ItemWorkload.Scene(180, "clustered");
    private readonly IWorkloadItemIndex[] _indexes;
    private readonly ItemWorkload[] _queries;
    private readonly OptionButton _mode = new();
    private readonly Label[] _status = [new(), new(), new()];
    private readonly Label[] _titles = [new(), new(), new()];
    private readonly HBoxContainer _nearestControls = new();
    private readonly OptionButton _order = new();
    private readonly OptionButton _preset = new();
    private readonly SpinBox _queryX = new() { MinValue = -600, MaxValue = 600, Step = 1, Value = -65 };
    private readonly SpinBox _queryY = new() { MinValue = -550, MaxValue = 550, Step = 1, Value = 10 };
    private readonly SpinBox _nearestCount = new() { MinValue = 1, MaxValue = 32, Step = 1, Value = 8 };
    private readonly Label _legend = new();
    private readonly Map[] _map;
    private PublishedItemBins? _nearestBaseline;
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
        page.AddChild(_nearestControls);
        foreach (string label in new[] { "Best first", "Near first" })
            _order.AddItem(label);
        foreach (string label in new[] { "Dense cluster", "Empty space", "Between roots", "Equal-distance ties" })
            _preset.AddItem(label);
        _nearestControls.AddChild(_order);
        _nearestControls.AddChild(_preset);
        _order.ItemSelected += _ => Refresh();
        _preset.ItemSelected += SelectPreset;
        AddNearestInput("X", _queryX);
        AddNearestInput("Y", _queryY);
        AddNearestInput("k", _nearestCount);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 14);
        page.AddChild(panels);
        _map = [new(_items), new(_items), new(_items)];
        for (int i = 0; i < _indexes.Length; i++)
        {
            var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(column);
            var title = _titles[i];
            title.AddThemeFontSizeOverride("font_size", 19);
            column.AddChild(title);
            column.AddChild(_map[i]);
            column.AddChild(_status[i]);
        }
        page.AddChild(_legend);
        Refresh();

        void AddNearestInput(string label, SpinBox input)
        {
            _nearestControls.AddChild(new Label { Text = label });
            _nearestControls.AddChild(input);
            input.ValueChanged += _ => Refresh();
        }
    }

    private void Move()
    {
        foreach (var index in _indexes) index.Remove(0);
        _nearestBaseline?.Remove(0);
        _moved = !_moved;
        _items[0] = new(_moved ? new(200, 220, 0) : new(-72, 0, 0), 20);
        foreach (var index in _indexes) { index.Add(0); index.Finish(); }
        if (_nearestBaseline is { } baseline)
        {
            baseline.Add(0);
            baseline.Finish();
        }
        Refresh();
    }

    private PublishedItemBins GetNearestBaseline()
    {
        if (_nearestBaseline is { } existing)
            return existing;
        var bins = new PublishedItemBins(_items, false, ItemDiscovery.Contained);
        for (int id = 0; id < _items.Length; id++)
            bins.Add(id);
        bins.Finish();
        return _nearestBaseline = bins;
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
        ShowMode("nearest-ties");
        passed &= Agrees() && _queries[0].Results.SequenceEqual(new[] { 0, 1 });
        ShowMode("nearest-near");
        passed &= Agrees() && _queries[0].Results.Count == 8;
        return passed;
    }

    private bool Agrees() => _queries.Skip(1).All(query => _mode.Selected == 4
        ? _queries[0].Pairs.SequenceEqual(query.Pairs) : _queries[0].Results.SequenceEqual(query.Results));

    public void ShowMode(string mode)
    {
        if (mode.StartsWith("nearest", StringComparison.Ordinal))
        {
            _mode.Select(2);
            _order.Select(mode == "nearest-near" ? 1 : 0);
            SelectPreset(mode switch { "nearest-empty" => 1, "nearest-seam" => 2, "nearest-ties" => 3, _ => 0 });
            return;
        }
        _mode.Select(mode switch { "radius" => 1, "frustum" => 3, "collision" => 4, "bins" => 5, _ => 0 });
        Refresh();
    }

    private GridPoint NearestCenter => new((long)_queryX.Value, (long)_queryY.Value, 0);
    private DistanceOptions SearchOrder => new(_order.Selected == 1 ? DistanceOrder.SortedChildren : DistanceOrder.BestFirst, ReuseAxes: true);

    private void SelectPreset(long preset)
    {
        _preset.Select((int)preset);
        var point = preset switch { 1 => new GridPoint(430, -480, 0), 2 => new GridPoint(0, 370, 0), 3 => new GridPoint(-72, 0, 0), _ => Center };
        _queryX.SetValueNoSignal(point.X);
        _queryY.SetValueNoSignal(point.Y);
        _nearestCount.SetValueNoSignal(preset == 3 ? 2 : 8);
        Refresh();
    }

    private void Refresh()
    {
        bool nearest = _mode.Selected == 2;
        _nearestControls.Visible = nearest;
        _legend.Text = nearest
            ? "XY projection. Gold marks exact results. Teal marks the query point and visited regions."
            : "XY projection of the shared 3D scene. Gold identifies exact results. The outline shows the query footprint.";
        _titles[0].Text = "Loose octree";
        _titles[1].Text = nearest ? "H1 expanding boxes" : "Repeated classification";
        _titles[2].Text = nearest ? (_order.Selected == 1 ? "Near-first children" : "Best-first frontier") : "Shape-aware region traversal";
        for (int i = 0; i < _indexes.Length; i++)
        {
            var query = _queries[i];
            Run(query, i);
            long start = Stopwatch.GetTimestamp();
            Run(query, i);
            double us = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            bool pairs = _mode.Selected == 4;
            if (pairs)
                _map[i].Set(_mode.Selected, query.Pairs.SelectMany(pair => new[] { (int)(pair >> 32), (int)pair }));
            else
                _map[i].Set(_mode.Selected, query.Results);
            if (nearest)
                _map[i].NearestCenter = NearestCenter;
            _status[i].Text = $"Exact {(pairs ? "pairs" : "results")} {(pairs ? query.Pairs.Count : query.Results.Count)}  ·  Candidates {(pairs ? query.CandidatePairs : query.Work.Candidates)}\n"
                + $"Index {_indexes[i].BackingBytes() / 1024d:F1} KiB  ·  Replay {us:F1} µs\n" + Describe(i, query.Work);
        }
    }

    private void Run(ItemWorkload query, int index)
    {
        switch (_mode.Selected)
        {
            case 0: query.Range(WorkloadGeometry.Around(Center, 145)); break;
            case 1: query.Radius(Center, 150); break;
            case 2:
                if (index == 0)
                    query.Nearest(NearestCenter, (int)_nearestCount.Value);
                else
                {
                    query.Work = default;
                    query.Results.Clear();
                    if (index == 1)
                        GetNearestBaseline().Nearest(NearestCenter, (int)_nearestCount.Value, query.Results, ref query.Work);
                    else
                        ((PublishedItemBins)_indexes[index]).NearestOrdered(NearestCenter, (int)_nearestCount.Value,
                            query.Results, ref query.Work, SearchOrder);
                }
                break;
            case 3: query.Frustum(new(new(-320, 10, 0), 60, 380)); break;
            case 4: query.OverlappingPairs(_items.Length); break;
            case 5: query.Range(WorkloadGeometry.Around(Center, 145), points: true); break;
        }
    }

    private string Describe(int index, ItemQueryWork work)
    {
        if (_mode.Selected == 2)
        {
            var ids = new List<int>();
            int k = (int)_nearestCount.Value;
            if (index == 2)
            {
                var traceDistance = new OrderedItemTrace(capture: true);
                var queryWork = new ItemQueryWork();
                ((PublishedItemBins)_indexes[index]).NearestOrdered(NearestCenter, k, ids, ref queryWork, SearchOrder, traceDistance);
                _map[index].Visits = traceDistance.Traversal.Visits!;
                return $"Roots {traceDistance.Traversal.RootsEntered}  ·  Branches {traceDistance.Traversal.Branches}  ·  Frontier peak {traceDistance.Traversal.PeakFrontier}\n"
                    + $"Reads {traceDistance.ExactDistances}  ·  Cutoff d² {WorkloadGeometry.Distance(NearestCenter, _items[ids[^1]].Center)}  ·  IDs {FirstIds(ids)}";
            }
            var baseline = new NearestBaseline();
            if (_indexes[index] is LooseWorkloadOctree loose)
                loose.TraceNearest(NearestCenter, k, ids, baseline);
            else
                GetNearestBaseline().TraceNearest(NearestCenter, k, ids, baseline);
            return (index == 0 ? $"Buckets {baseline.Branches}  ·  Frontier peak {baseline.PeakFrontier}\n"
                : $"Expansions {baseline.Ranges}  ·  Branches {baseline.Branches}\n")
                + $"Exact reads {baseline.Payloads}  ·  First IDs {FirstIds(ids)}";
        }
        if (_indexes[index] is not PublishedItemBins bins)
            return $"Bucket visits {work.Regions:N0}\n";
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

    private static string FirstIds(List<int> ids) => string.Join(", ", ids.Take(4));

    private sealed partial class Map(WorkloadItem[] items) : Control
    {
        private static readonly Color Background = new("#121a28"), Dim = new("#4e6684"), Hit = new("#ffd474"), Outline = new("#76ddd6");
        private readonly HashSet<int> _selected = [];
        public GridPoint NearestCenter { get; set; }
        public List<DistanceVisit> Visits { get; set; } = [];
        private int _mode;

        public override void _Ready()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(230, 360);
            ClipContents = true;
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
            {
                for (int i = 0; i < Visits.Count; i++)
                {
                    var visit = Visits[i];
                    if (visit.Shift > 6)
                        continue;
                    long width = 1L << (visit.Shift + 3);
                    var min = TreeCoordinates.RootMin(visit.Min, 3);
                    var rect = new Rect2(Pos(min with { Y = min.Y + width }), Vector2.One * (width * scale));
                    DrawRect(rect, new Color(Outline, i < 10 ? .55f : .24f), false, 1.0f);
                }
                DrawCircle(Pos(NearestCenter), 5, Outline);
            }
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
