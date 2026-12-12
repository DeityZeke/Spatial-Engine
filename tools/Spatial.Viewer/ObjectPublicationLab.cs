using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class ObjectPublicationLab
{
    private static readonly GridPoint Probe = new(-11, 1, 0);
    private static readonly GridBounds Box = WorkloadGeometry.Around(Probe, 12);
    private static readonly string[] Modes = ["same", "cross", "promote", "demote", "group", "history"];
    private static readonly string[] Labels = ["Same-bin move", "Cross-bin move", "Promote singleton", "Demote to singleton", "Grouped move", "Retained history"];
    private readonly OptionButton _mode = new();
    private readonly OptionButton _control = new();
    private readonly OptionButton _history = new();
    private readonly SpinBox _population = new() { MinValue = 12, MaxValue = 1000, Value = 80, Step = 1 };
    private readonly SpinBox _fraction = new() { MinValue = 1, MaxValue = 100, Value = 25, Suffix = "%" };
    private readonly Label _publication = new();
    private readonly Label _comparison = new();
    private readonly Label _left = new();
    private readonly Label _right = new();
    private readonly Map _historical = new();
    private readonly Map _current = new();
    private readonly ObjectQueryScratch _scratch = new();
    private readonly List<int> _output = [];
    private readonly List<CoherentObjectView> _views = [];
    private ObjectHandle[] _handles = [];
    private WorkloadItem[] _live = [];
    private CoherentObjectWriter _writer = null!;
    private bool _queriesMatch;

    public ObjectPublicationLab(VBoxContainer page)
    {
        var toolbar = new HBoxContainer();
        page.AddChild(toolbar);
        foreach (string name in Labels) _mode.AddItem(name);
        foreach (string name in new[] { "H2 list bins", "Compact terminal bins", "64-tick mutable hash", "Loose octree" })
            _control.AddItem(name);
        toolbar.AddChild(_mode);
        toolbar.AddChild(_control);
        toolbar.AddChild(new Label { Text = "Objects" });
        toolbar.AddChild(_population);
        toolbar.AddChild(new Label { Text = "Group fraction" });
        toolbar.AddChild(_fraction);
        toolbar.AddChild(new Label { Text = "Compare revision" });
        toolbar.AddChild(_history);

        page.AddChild(_publication);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 16);
        page.AddChild(panels);
        AddPanel(panels, _left, _historical);
        AddPanel(panels, _right, _current);
        page.AddChild(_comparison);
        page.AddChild(new Label { Text = "Teal grid   8-tick bin     •     Fill   actual slot count     •     Gold   exact range hit     •     White ring   nearest four" });

        _mode.Select(0);
        _control.Select(0);
        _mode.ItemSelected += _ => Replay();
        _population.ValueChanged += _ => Replay();
        _fraction.ValueChanged += _ => Replay();
        _control.ItemSelected += _ => Render();
        _history.ItemSelected += _ => Render();
        Replay();
    }

    public void Show(string mode)
    {
        int selected = Array.IndexOf(Modes, mode);
        _mode.Select(Math.Max(0, selected));
        Replay();
    }

    public bool Verify()
    {
        Show("same");
        var before = _views[0];
        var after = _writer.Acquire();
        bool passed = _queriesMatch && _writer.LastWork.Terminals == 0 && _writer.LastWork.PayloadPages == 1 &&
            ReferenceEquals(before.Associations, after.Associations);
        Show("cross");
        passed &= _queriesMatch && _writer.LastWork.PresenceWrites == 1 &&
            MemberCount(_views[0], new(1, 10, 0)) == 1 && MemberCount(_writer.Acquire(), new(1, 10, 0)) == 0 &&
            MemberCount(_writer.Acquire(), new(24, 10, 0)) == 1;
        Show("promote");
        passed &= MemberCount(_writer.Acquire(), new(-13, 0, 0)) == 2;
        Show("demote");
        passed &= MemberCount(_writer.Acquire(), new(-13, 0, 0)) == 1;
        Show("group");
        passed &= _queriesMatch && _writer.LastWork.Objects > 1;
        Show("history");
        for (int profile = 1; profile < _control.ItemCount; profile++)
        {
            _control.Select(profile);
            Render();
            passed &= _queriesMatch;
        }
        _control.Select(0);
        Render();
        return passed && _queriesMatch && _views.Count == 3 &&
            _views[0].TryGet(_handles[0], out var oldest) && oldest.Center == new GridPoint(-14, 0, 0) &&
            _writer.Acquire().TryGet(_handles[0], out var latest) && latest.Center == new GridPoint(18, 2, 0);
    }

    private static void AddPanel(HBoxContainer panels, Label label, Map map)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        panels.AddChild(column);
        label.AddThemeFontSizeOverride("font_size", 17);
        column.AddChild(label);
        column.AddChild(map);
    }

    private void Replay()
    {
        int size = (int)_population.Value;
        _live = ItemWorkload.Scene(size, "clustered");
        _live[0] = new(new(-14, 0, 0), 2);
        _live[1] = new(_mode.Selected == 2 ? new(-29, 0, 0) : new(-13, 0, 0), 1);
        _live[2] = new(new(1, 10, 0), 1);
        _live[3] = new(new(6, -8, 0), 2);
        _live[4] = new(new(-37, 13, 0), 1);
        for (int id = 5; id < size; id++)
        {
            var point = _live[id].Center;
            if (Math.Abs(point.X) <= 64 && Math.Abs(point.Y) <= 64 && (point.Z >> 3) == 0)
                _live[id] = _live[id] with { Center = point with { Z = 32 } };
        }
        _writer = new(size);
        _handles = new ObjectHandle[size];
        for (int i = 0; i < size; i++)
            _handles[i] = _writer.Create(i, _live[i]);

        _views.Clear();
        _views.Add(_writer.Publish());
        var watch = Stopwatch.StartNew();
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        switch (_mode.Selected)
        {
            case 0:
                Move(0, new(-10, 2, 0));
                break;
            case 1:
                Move(2, new(24, 10, 0));
                break;
            case 2:
                Move(1, new(-12, 2, 0));
                break;
            case 3:
                Move(0, new(18, 2, 0));
                break;
            case 4:
                int count = Math.Clamp(size * (int)_fraction.Value / 100, 1, size);
                for (int i = 0; i < count; i++)
                {
                    var old = _live[i].Center;
                    Move(i, new(old.X + 24, old.Y + 8, old.Z));
                }
                break;
            case 5:
                Move(0, new(-10, 2, 0));
                _views.Add(_writer.Publish());
                Move(0, new(18, 2, 0));
                break;
        }
        var prior = _writer.Acquire();
        var view = _writer.Publish();
        double elapsedUs = watch.Elapsed.TotalMicroseconds;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        _views.Add(view);
        var work = _writer.LastWork;
        var storage = new ObjectBackingAccount();
        view.Account(storage);
        _publication.Text = $"Revision {prior.Revision} → {view.Revision}     {work.Objects} payload edits   ·   {work.PayloadPages} copied pages   ·   " +
            $"{work.Terminals} rebuilt terminals   ·   {work.PresenceWrites} presence writes\n" +
            $"Current backing   associations {storage.Associations:N0} B   ·   payload {storage.Payload:N0} B   ·   presence {storage.Spatial:N0} B    |    " +
            $"Replay {elapsedUs:F1} µs / {bytes:N0} allocated B";
        _history.Clear();
        foreach (var old in _views) _history.AddItem($"r{old.Revision}");
        _history.Select(0);
        Render();

        void Move(int id, GridPoint center)
        {
            _live[id] = _live[id] with { Center = center };
            _writer.Move(_handles[id], _live[id]);
        }
    }

    private void Render()
    {
        if (_views.Count == 0)
            return;
        var current = _writer.Acquire();
        var previous = _views[_history.Selected];
        var watch = Stopwatch.StartNew();
        RenderView(previous, _historical, _left, "Retained");
        var latest = RenderView(current, _current, _right, "Current");
        double elapsed = watch.Elapsed.TotalMicroseconds;
        IWorkloadItemIndex control = _control.Selected switch
        {
            0 => new PublishedItemBins(_live, false, ItemDiscovery.Contained, distanceOrder: AssociationQueries.MaskedNearest),
            1 => new AssociationItemIndex(_live, AssociationLayout.Terminals),
            2 => new AssociationItemIndex(_live, AssociationLayout.Hash, hashShift: 6),
            _ => new LooseWorkloadOctree(_live)
        };
        for (int i = 0; i < _live.Length; i++) control.Add(i);
        control.Finish();
        var query = new ItemWorkload(_live, control);
        query.Range(Box);
        bool sameRange = latest.Range.SequenceEqual(query.Results);
        query.Nearest(Probe, 4);
        _queriesMatch = sameRange && latest.Nearest.SequenceEqual(query.Results);
        _comparison.Text = $"{_control.GetItemText(_control.Selected)}   ·   current exact range / nearest parity {(_queriesMatch ? "PASS" : "FAIL")}   ·   " +
            $"control index {control.BackingBytes():N0} B   ·   coherent projection and queries {elapsed:F1} µs";
    }

    private (int[] Range, int[] Nearest) RenderView(CoherentObjectView view, Map map, Label label, string name)
    {
        ItemQueryWork work = default;
        _output.Clear();
        view.Range(Box, _output, _scratch, ref work);
        int[] range = _output.ToArray();
        _output.Clear();
        view.Nearest(Probe, 4, _output, _scratch, ref work);
        int[] nearest = _output.ToArray();
        var items = new List<(int Id, WorkloadItem Item)>();
        foreach (var handle in _handles)
            if (view.TryGet(handle, out var item))
                items.Add((handle.Id, item));
        map.Show(view, items, range, nearest);
        label.Text = $"{name} r{view.Revision}    Range [{string.Join(", ", range.Take(12))}]    Nearest [{string.Join(", ", nearest)}]\n" +
            $"Bins offered {work.Regions}   ·   candidates {work.Candidates}   ·   exact reads {work.PayloadReads}";
        return (range, nearest);
    }

    private static int MemberCount(CoherentObjectView view, GridPoint position)
    {
        var bin = AssociationQueries.Bin(position);
        var terminal = view.Associations.At(BrickCoordinates.OfCell(bin));
        return terminal is null ? 0 : terminal.At(BrickCoordinates.LocalIndex(bin)).Count;
    }

    private sealed partial class Map : Control
    {
        private static readonly Color Background = new("#111d2b"), Grid = new("#254356"), Edge = new("#5bd2c4"),
            Gold = new("#f9ce76"), Selected = new("#f2f6ff"), Multi = new("#a083f6");
        private List<(int Id, WorkloadItem Item)> _items = [];
        private Dictionary<GridPoint, int> _bins = [];
        private HashSet<int> _range = [], _nearest = [];

        public override void _Ready()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(250, 270);
            ClipContents = true;
        }

        public void Show(CoherentObjectView view, List<(int Id, WorkloadItem Item)> items, int[] range, int[] nearest)
        {
            _items = items.Where(pair => Math.Abs(pair.Item.Center.X) <= 56 && Math.Abs(pair.Item.Center.Y) <= 48 &&
                (pair.Item.Center.Z >> 3) == 0).ToList();
            _range = new(range);
            _nearest = new(nearest);
            _bins = [];
            foreach (var (_, item) in _items)
            {
                var bin = AssociationQueries.Bin(item.Center);
                _bins[bin] = MemberCount(view, item.Center);
            }
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawRect(new(Vector2.Zero, Size), Background);
            float scale = Math.Min(Size.X / 120, Size.Y / 100);
            Vector2 Pos(long x, long y) => Size / 2 + new Vector2(x, -y) * scale;
            for (int t = -64; t <= 64; t += 8)
            {
                DrawLine(Pos(t, -56), Pos(t, 56), Grid);
                DrawLine(Pos(-64, t), Pos(64, t), Grid);
            }
            var font = GetThemeDefaultFont();
            foreach (var (bin, count) in _bins)
            {
                Vector2 min = Pos(bin.X * 8, bin.Y * 8 + 8);
                var color = count > 1 ? Multi : Edge;
                var rect = new Rect2(min, Vector2.One * (8 * scale));
                DrawRect(rect, new Color(color, .20f));
                DrawRect(rect, color, false);
                DrawString(font, min + new Vector2(3, 12), count.ToString(), fontSize: 12, modulate: color);
            }
            var area = new Rect2(Pos(Box.Min.X, Box.Max.Y), new Vector2(Box.Max.X - Box.Min.X, Box.Max.Y - Box.Min.Y) * scale);
            DrawRect(area, new Color(Gold, .07f));
            DrawRect(area, Gold, false, 1);
            DrawCircle(Pos(Probe.X, Probe.Y), 2, Selected);
            foreach (var (id, item) in _items)
            {
                Vector2 center = Pos(item.Center.X, item.Center.Y);
                DrawCircle(center, 4, _range.Contains(id) ? Gold : Edge);
                if (_nearest.Contains(id)) DrawArc(center, 7, 0, Mathf.Tau, 24, Selected, 1, true);
                DrawString(font, center + new Vector2(7, (id & 1) == 0 ? -5 : 12), $"#{id}", fontSize: 12, modulate: Selected);
            }
        }
    }
}
