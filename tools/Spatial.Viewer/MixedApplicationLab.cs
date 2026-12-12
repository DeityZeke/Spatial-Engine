using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class MixedApplicationLab
{
    private readonly OptionButton _profile = new();
    private readonly OptionButton _reference = new();
    private readonly Button _toggle = new() { Text = "Open door and stream roots" };
    private readonly Label _summary = new();
    private readonly Label[] _labels = [new(), new()];
    private readonly Plan[] _maps = [new(), new()];
    private Run[] _runs = [];
    private bool _open;
    private bool _match;
    private static readonly VoxelPatch[] Building = VoxelWorkload.Building();

    public MixedApplicationLab(VBoxContainer node)
    {
        node.AddThemeConstantOverride("separation", 10);
        var options = new HBoxContainer();
        node.AddChild(options);
        options.AddChild(new Label { Text = "H18 mixed cycle" });
        foreach (string label in new[] { "Explicit Hash256 + coordinate IDs", "Native Hash256 + terminal IDs", "Packed columns + retained bins" })
            _profile.AddItem(label);
        foreach (string label in new[] { "Pruned immediate + loose items", "Pruned copy-on-write + loose items" })
            _reference.AddItem(label);
        _profile.Select(0);
        _reference.Select(0);
        options.AddChild(_profile);
        options.AddChild(_reference);
        options.AddChild(_toggle);
        node.AddChild(_summary);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 12);
        node.AddChild(panels);
        for (int i = 0; i < _maps.Length; i++)
        {
            var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(panel);
            panel.AddChild(_labels[i]);
            panel.AddChild(_maps[i]);
        }
        node.AddChild(new Label { Text = "Y = 1 cell slice     Amber   door sample     Teal   occupied     White   obstruction ray" });
        _profile.ItemSelected += _ => Reset();
        _reference.ItemSelected += _ => Reset();
        _toggle.Pressed += Advance;
        Reset();
    }

    public void ShowOpen()
    {
        if (!_open) Advance();
    }

    public bool Verify()
    {
        for (int reference = 0; reference < _reference.ItemCount; reference++)
        for (int profile = 0; profile < _profile.ItemCount; profile++)
        {
            _profile.Select(profile);
            _reference.Select(reference);
            Reset();
            Advance();
            if (!_match || _runs[0].View.GetCell(MixedVoxelFixture.StreamProbe) != PointOccupancy.Occupied)
                return false;
            Advance();
            if (!_match || _runs[0].View.GetCell(MixedVoxelFixture.StreamProbe) != PointOccupancy.Empty)
                return false;
        }
        return true;
    }

    private void Reset()
    {
        string current = new[] { "hashed-pages", "native-hash256", "packed-columns" }[_profile.Selected];
        _runs = [new(current, _profile.Selected), new(_reference.Selected == 0 ? "pruned" : "pruned-cow", 3)];
        _open = false;
        Update();
    }

    private void Advance()
    {
        _open = !_open;
        var edits = MixedVoxelFixture.Edit(_open, Building);
        foreach (var run in _runs) run.Move(edits, _open);
        Update();
    }

    private void Update()
    {
        _toggle.Text = _open ? "Close door and retire roots" : "Open door and stream roots";
        var oracle = new LabReference();
        VoxelWorkload.ApplyOracle(oracle, Building);
        VoxelWorkload.ApplyOracle(oracle, MixedVoxelFixture.Edit(_open, Building));
        var control = _runs[1];
        _match = true;
        for (int i = 0; i < _runs.Length; i++)
        {
            var run = _runs[i];
            var live = run.View;
            string contract = run.IsHistorical ? "Immutable occupancy • single-owner object payload" : "Immediate single owner";
            var expected = run.Items.Select((item, id) => (item, id))
                .Where(pair => WorkloadGeometry.Intersects(pair.item.Bounds, MixedVoxelFixture.ActiveBox)).Select(pair => pair.id);
            var probes = MixedVoxelFixture.Sight.ToArray();
            _match &= run.Queries.Results.SequenceEqual(expected) && run.Queries.Results.SequenceEqual(control.Queries.Results) &&
                probes.All(ray => live.Query(ray, RayQuery.Any) == oracle.Query(ray, RayQuery.Any)) &&
                live.GetCell(MixedVoxelFixture.StreamProbe) == oracle.GetCell(MixedVoxelFixture.StreamProbe) &&
                live.GetCell(MixedVoxelFixture.DoorProbe) == oracle.GetCell(MixedVoxelFixture.DoorProbe);
            var memory = run.Storage();
            _labels[i].Text = $"{(i == 0 ? _profile.GetItemText(_profile.Selected) : _reference.GetItemText(_reference.Selected))}\n" +
                $"{contract}\n" +
                $"{memory.Roots:N0} roots   ·   revision {live.Revision}   ·   {run.Hits}/{MixedVoxelFixture.SightRays} ray hits\n" +
                $"Range IDs [{string.Join(", ", run.Queries.Results.Take(10))}]   ·   {run.Queries.Work.Candidates} candidates\n" +
                $"{memory.Backing:N0} B occupancy   ·   {run.Index.BackingBytes():N0} B associated IDs\n" +
                $"+{memory.History:N0} B held occupancy   ·   {run.TimeUs:F1} µs live replay";
            _maps[i].Set(live);
        }
        _summary.Text = $"Door probe {_runs[0].View.GetCell(MixedVoxelFixture.DoorProbe)}   ·   Stream probe {_runs[0].View.GetCell(MixedVoxelFixture.StreamProbe)}   ·   Exact result parity {(_match ? "PASS" : "FAIL")}";
    }

    private sealed class Run
    {
        private readonly VoxelWorkloadWorld _world;
        private readonly VoxelWorkloadView[] _history;
        private int _sequence;
        private readonly WorkloadItem _initial;
        public readonly WorkloadItem[] Items = ItemWorkload.Scene(100, "objects");
        public readonly IWorkloadItemIndex Index;
        public ItemWorkload Queries { get; }
        public VoxelWorkloadView View => _world.Current;
        public bool IsHistorical => _world.Historical;
        public double TimeUs { get; private set; }
        public int Hits { get; private set; }

        public Run(string profile, int style)
        {
            _world = new(profile, new(7, 7, 7, 7));
            _history = new VoxelWorkloadView[_world.Historical ? 8 : 0];
            _world.Apply(Building);
            _world.Publish();
            Index = style switch
            {
                0 => new AssociationItemIndex(Items, AssociationLayout.Coordinates),
                1 => new AssociationItemIndex(Items, AssociationLayout.Terminals),
                2 => new PublishedItemBins(Items, false, ItemDiscovery.Contained),
                _ => new LooseWorkloadOctree(Items)
            };
            for (int id = 0; id < Items.Length; id++) Index.Add(id);
            Index.Finish();
            _initial = Items[0];
            Queries = new(Items, Index);
            Inspect();
        }

        public void Move(VoxelPatch[] edits, bool open)
        {
            var start = Stopwatch.GetTimestamp();
            if (_history.Length > 0) _history[_sequence++ % _history.Length] = _world.Current;
            _world.Apply(edits);
            _world.Publish();
            var next = open ? _initial with { Center = MixedVoxelFixture.Relocated } : _initial;
            if (Index is AssociationItemIndex compact)
                compact.Move(0, next);
            else
            {
                Index.Remove(0);
                Items[0] = next;
                Index.Add(0);
            }
            Index.Finish();
            Inspect();
            TimeUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }

        private void Inspect()
        {
            var probes = MixedVoxelFixture.Sight;
            var view = _world.Current;
            Hits = 0;
            for (int i = 0; i < MixedVoxelFixture.SightRays; i++)
                if (view.Query(probes[i % probes.Length], RayQuery.Any).Proof == RayProof.Hit)
                    Hits++;
            Queries.Range(MixedVoxelFixture.ActiveBox);
        }

        public (long Backing, long History, int Roots) Storage() => _world.Account(_history);
    }

    private sealed partial class Plan : Control
    {
        private VoxelWorkloadView _view;
        private bool _hasView;
        public override void _Ready()
        {
            CustomMinimumSize = new(240, 270);
            SizeFlagsVertical = SizeFlags.ExpandFill;
        }

        public void Set(VoxelWorkloadView view)
        {
            _view = view;
            _hasView = true;
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawRect(new(Vector2.Zero, Size), new("#111d2b"));
            if (!_hasView) return;
            float cell = Math.Min((Size.X - 28) / 44, (Size.Y - 40) / 24);
            Vector2 Pos(long x, long z) => Size / 2 + new Vector2(x, z - 3) * cell;
            for (int z = -9; z < 15; z++)
            for (int x = -22; x < 22; x++)
            {
                var point = new GridPoint(x, 1, z);
                bool solid = _view.GetCell(point) == PointOccupancy.Occupied;
                var color = point == MixedVoxelFixture.DoorProbe ? new Color("#f9c76e") : solid ? new("#4db8a9") : new("#1d3247");
                DrawRect(new(Pos(x, z), Vector2.One * (cell - 1)), color);
            }

            var ray = DoorCorridorFixture.ObstructionRay;
            float y = ((float)ray.Origin.Z - 3) * cell + Size.Y / 2;
            DrawLine(new((float)ray.Origin.X * cell + Size.X / 2, y), new(Size.X - 25, y), new("#edf3ff"), 1.8f, true);
        }
    }
}
