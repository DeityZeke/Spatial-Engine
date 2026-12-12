using System.Diagnostics;
using Godot;
using SpatialLab;

internal sealed partial class NativeDirectoryLab
{
    private static readonly string[] Keys = ["local", "one-partition", "distributed", "streaming", "history", "regional"];
    private static readonly string[] Titles = ["Local edit", "One partition", "Distributed edits", "Stream in and retire", "Historical authority", "Regional queries"];
    private static readonly string[] Profiles = ["native", "native-hash64", "native-hash256", "hashed-pages"];
    private static readonly string[] ProfileTitles = ["Native flat", "Native Hash64", "Native Hash256", "Explicit Hash256"];
    private static readonly RootDirectoryMode[] Directories = [RootDirectoryMode.Flat, RootDirectoryMode.Hash64, RootDirectoryMode.Hash256, RootDirectoryMode.Hash256];
    private static readonly int[] RootPopulations = [64, 256, 1024, 4096];
    private static readonly int[] Retentions = [0, 2, 8, 32];
    private readonly DomainLattice _lattice = new(7, 7, 7, 7);
    private readonly OptionButton _mode = new(), _profile = new(), _population = new(), _retained = new();
    private readonly Label[] _rows = [new(), new(), new(), new()];
    private readonly Label _results = new(), _legend = new();
    private readonly DirectoryMap _roots = new();
    private readonly DirectoryMap _counts = new() { ShowPartitions = true };
    private readonly Replay[] _replays = new Replay[Profiles.Length];
    private GridPoint[] _positions = [];
    private GridPoint[] _changed = [];
    private bool _agrees;

    public NativeDirectoryLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 8);
        var controls = new HBoxContainer();
        page.AddChild(controls);
        AddOptions("Replay", _mode, Titles, 0);
        AddOptions("Map profile", _profile, ProfileTitles, 2);
        AddOptions("Resident roots", _population, RootPopulations.Select(value => value.ToString("N0")), 2);
        AddOptions("Held views", _retained, Retentions.Select(value => value.ToString()), 2);
        var header = new Label { Text = "Profile                  Active / touched partitions       Entries copied       Roots changed       Tracked backing       Held backing       Replay time / allocation" };
        page.AddChild(header);
        foreach (var row in _rows)
        {
            row.AddThemeFontSizeOverride("font_size", 15);
            page.AddChild(row);
        }
        page.AddChild(_results);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 12);
        page.AddChild(panels);
        AddMap(panels, "Root positions", _roots);
        AddMap(panels, "Contents by directory partition", _counts);
        page.AddChild(_legend);
        _mode.ItemSelected += _ => Run();
        _population.ItemSelected += _ => Run();
        _retained.ItemSelected += _ => Run();
        _profile.ItemSelected += _ => Render();
        Run();

        void AddOptions(string title, OptionButton button, IEnumerable<string> values, int selected)
        {
            controls.AddChild(new Label { Text = title });
            foreach (var text in values) button.AddItem(text);
            button.Select(selected);
            controls.AddChild(button);
        }
    }

    private static void AddMap(HBoxContainer parent, string title, DirectoryMap map)
    {
        var column = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        column.AddChild(new Label { Text = title });
        column.AddChild(map);
        parent.AddChild(column);
    }

    public void Show(string mode)
    {
        _mode.Select(Math.Max(0, Array.IndexOf(Keys, mode)));
        Run();
    }

    public bool Verify()
    {
        for (int mode = 0; mode < Keys.Length; mode++)
        {
            _mode.Select(mode);
            Run();
            var hash = _replays[2];
            if (!_agrees || (mode == 1 && hash.Touched != 1) || (mode == 2 && hash.Touched <= 1) ||
                (mode == 3 && (hash.Changes != 2 || hash.Before.RootCount != hash.RootCount + 2)) ||
                (mode == 4 && hash.Result.Before == hash.Result.After))
                return false;
        }
        return true;
    }

    private void Run()
    {
        int count = RootPopulations[_population.Selected];
        int held = Retentions[_retained.Selected];
        int mode = _mode.Selected;
        _positions = Enumerable.Range(0, count).Select(i => new GridPoint(i % 64 - 32, i / 64, 0)).ToArray();
        var keys = _positions;
        GridPoint active = keys[0];
        _changed = mode switch
        {
            1 => keys.GroupBy(k => RootPartitioning.Index(k, RootDirectoryMode.Hash256)).OrderByDescending(g => g.Count()).First().Take(6).ToArray(),
            2 => keys.DistinctBy(k => RootPartitioning.Index(k, RootDirectoryMode.Hash256)).Take(12).ToArray(),
            3 => [new(-33, 0, 0), new(-33, 1, 0)],
            5 => [keys[0], keys[1]],
            _ => [active]
        };
        GridPoint target = TreeCoordinates.RootMin(_changed[0], 7);
        var queryBox = mode == 5
            ? new GridBounds(target, new(target.X + 132, target.Y + 4, target.Z + 4))
            : TreeCoordinates.Box(target, 4);
        var point = target with { X = target.X + 1 };
        var untouched = keys.First(key => !_changed.Contains(key));
        var stable = new CellAddress(untouched, default, 0);
        for (int profile = 0; profile < Profiles.Length; profile++)
        {
            var writer = new VoxelWorkloadWorld(Profiles[profile], _lattice);
            writer.Apply(keys.Select(key => new VoxelPatch(TreeCoordinates.RootMin(key, 7), 2)).ToArray());
            writer.Publish();
            VoxelPatch[] updates = mode == 3
                ? _changed.Select(key => new VoxelPatch(TreeCoordinates.RootMin(key, 7), 2)).ToArray()
                : _changed.Select(key =>
                {
                    var min = TreeCoordinates.RootMin(key, 7);
                    return new VoxelPatch(min with { X = min.X + 1 }, 0, PointOccupancy.Empty);
                }).ToArray();
            var inverse = updates.Select(patch => patch with
                { State = patch.State == PointOccupancy.Empty ? PointOccupancy.Occupied : PointOccupancy.Empty }).ToArray();
            var history = new VoxelWorkloadView[held];
            for (int round = 0; round < held; round++)
            {
                history[round] = writer.Current;
                writer.Apply((round & 1) == 0 ? updates : inverse);
                writer.Publish();
            }
            if (mode == 3)
            {
                writer.Apply(updates);
                writer.Publish();
            }

            var prior = writer.Current;
            var aggregate = new AggregateReader(AggregateIdentity.Backing, 64);
            if (prior.Native is { } oldNative)
                aggregate.Read(new(oldNative), stable, AggregateKind.Moments, out _);
            long allocation = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            writer.Apply(mode == 3 ? inverse : updates);
            writer.Publish();
            var current = writer.Current;
            double elapsed = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
            start = Stopwatch.GetTimestamp();
            var visitor = new RegionCount();
            bool exact = current.ReadRegion(queryBox, ref visitor).IsExact;
            var currentPoint = current.GetCell(point);
            double query = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            bool observed = false;
            if (current.Native is { } native)
            {
                aggregate.Read(new(native), stable, AggregateKind.Moments, out var work);
                observed = work.Hits > 0;
            }

            var accounting = writer.Account(history);
            var last = current.Native?.Publication;
            var directory = last?.Directory ?? current.Explicit.Tree!.Publication.Directory;
            int entries = last?.DirectoryEntriesCopied ?? directory.EntriesCopied;
            int changes = last?.RootsChanged ?? directory.PartitionsChanged;
            if (last is null) changes = _changed.Length;
            int activePartitions = current.Native is { } snapshot
                ? snapshot.PartitionedRoots?.Nonempty ?? (snapshot.RootCount == 0 ? 0 : 1)
                : current.Explicit.Tree!.DirectoryOccupancy().Nonempty;
            var currentRoots = RootCount(current);
            int touched = profile == 0 && changes > 0 ? 1 : directory.PartitionsChanged;
            _replays[profile] = new(new(RootCount(prior), prior), current, (prior.GetCell(point), currentPoint, (long)visitor.Cells, exact),
                currentRoots, activePartitions, touched, changes, entries, elapsed, bytes, accounting.Backing, accounting.History, query, observed);
        }
        var reference = _replays[^1].Result;
        _agrees = _replays.All(replay => replay.Result == reference && replay.Result.Exact);
        Render();
    }

    private void Render()
    {
        for (int i = 0; i < _replays.Length; i++)
        {
            var r = _replays[i];
            _rows[i].Text = $"{ProfileTitles[i],-18}   {r.Active,3:N0} / {r.Touched,-3:N0} partitions     {r.Copied,5:N0} entries     " +
                $"{r.Changes,2} roots     {r.Backing,10:N0} B current     +{r.History,9:N0} B held     {r.Time,7:F1} µs / {r.Allocated:N0} B";
        }
        int selected = _profile.Selected;
        var chosen = _replays[selected];
        var result = chosen.Result;
        _results.Text = $"Revision {chosen.Before.View.Revision} → {chosen.Current.Revision}   ·   {chosen.Before.RootCount:N0} → {chosen.RootCount:N0} roots   ·   " +
            $"Point {result.Before} → {result.After}   ·   Region {result.Count:N0} cells   ·   Query {chosen.Query:F1} µs";
        _legend.Text = $"Gold  changed root     ○  retired root     Blue  unchanged partition     Teal  copied partition   ·   " +
            $"Exact parity {(_agrees ? "PASS" : "FAIL")}" + (selected == 3 ? "" : $"   ·   Unchanged root observation {(chosen.CacheHit ? "reused" : "computed")}");
        _roots.Set(chosen.Before.View, chosen.Current, Directories[selected], _positions.Concat(_changed).Distinct(), _changed);
        _counts.Set(chosen.Before.View, chosen.Current, Directories[selected], _positions.Concat(_changed).Distinct(), _changed);
    }

    private static int RootCount(VoxelWorkloadView view) => view.Native?.RootCount ?? view.Explicit.Tree!.Memory.Roots;

    private sealed record Frame(int RootCount, VoxelWorkloadView View);
    private sealed record Replay(Frame Before, VoxelWorkloadView Current, (PointOccupancy Before, PointOccupancy After, long Count, bool Exact) Result,
        int RootCount, int Active, int Touched, int Changes, int Copied, double Time, long Allocated, long Backing, long History, double Query, bool CacheHit);

    private sealed partial class DirectoryMap : Control
    {
        private static readonly Color Back = new("#111d2b"), Kept = new("#355173"), Updated = new("#4bc6b8"), Gold = new("#ffc975");
        private (GridPoint Key, bool Present, bool Changed, bool Copied, int Partition)[] _entries = [];
        private int _partitions;
        public bool ShowPartitions { get; init; }

        public override void _Ready()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(250, 260);
            ClipContents = true;
        }

        public void Set(VoxelWorkloadView before, VoxelWorkloadView after, RootDirectoryMode mode, IEnumerable<GridPoint> roots, GridPoint[] changes)
        {
            _partitions = mode == RootDirectoryMode.Flat ? 1 : RootPartitioning.Count(mode);
            var edited = changes.ToHashSet();
            int Partition(GridPoint key) => mode == RootDirectoryMode.Flat ? 0 : RootPartitioning.Index(key, mode);
            var copied = changes.Select(Partition).ToHashSet();
            _entries = roots.Select(key =>
            {
                bool present = Contains(after, key);
                bool prior = Contains(before, key);
                bool changed = edited.Contains(key);
                int index = Partition(key);
                bool copiedBacking = after.Native?.PartitionedRoots is { } next
                    ? !ReferenceEquals(before.Native!.PartitionedRoots!.PartitionIdentity(key), next.PartitionIdentity(key))
                    : copied.Contains(index);
                return (key, present, changed && (present || prior), copiedBacking, index);
            }).OrderBy(entry => entry.key.Y).ThenBy(entry => entry.key.X).ToArray();
            QueueRedraw();

            static bool Contains(VoxelWorkloadView view, GridPoint key) => view.Native is { } native
                ? native.Root(key).Kind != CoverageKind.Empty : view.Explicit.Tree!.TryGetSibling(key, out _);
        }

        public override void _Draw()
        {
            DrawRect(new(Vector2.Zero, Size), Back);
            if (_entries.Length == 0)
                return;
            if (ShowPartitions)
            {
                int columns = _partitions == 1 ? 1 : _partitions == 64 ? 8 : 16;
                float width = Math.Min((Size.X - 40) / columns, (Size.Y - 40) / columns);
                var populations = new int[_partitions];
                var changed = new bool[_partitions];
                foreach (var entry in _entries)
                {
                    if (entry.Present) populations[entry.Partition]++;
                    changed[entry.Partition] |= entry.Copied;
                }
                int max = Math.Max(1, populations.Max());
                for (int i = 0; i < populations.Length; i++)
                {
                    var point = new Vector2(20 + i % columns * width, 20 + i / columns * width);
                    var color = changed[i] ? Updated : Kept;
                    float alpha = populations[i] == 0 ? .12f : .35f + .65f * populations[i] / max;
                    float side = _partitions == 1 ? Math.Min(width, 146) : width - 2;
                    DrawRect(new(point, Vector2.One * side), new Color(color, alpha));
                }
                return;
            }

            long x = _entries.Min(entry => entry.Key.X), y = _entries.Min(entry => entry.Key.Y);
            long cols = _entries.Max(entry => entry.Key.X) - x + 1;
            long rows = _entries.Max(entry => entry.Key.Y) - y + 1;
            float cell = Math.Min((Size.X - 28) / cols, (Size.Y - 30) / rows);
            foreach (var entry in _entries)
            {
                if (!entry.Present && !entry.Changed)
                    continue;
                Vector2 at = new(14 + (entry.Key.X - x) * cell, 14 + (entry.Key.Y - y) * cell);
                var color = entry.Changed ? Gold : entry.Copied ? Updated : Kept;
                if (entry.Present)
                    DrawRect(new(at, Vector2.One * Math.Max(2, cell - 2)), color);
                else
                    DrawArc(at + Vector2.One * cell / 2, Math.Max(2, cell / 2 - 1), 0, Mathf.Tau, 20, color, 1.5f, true);
            }
        }
    }
}
