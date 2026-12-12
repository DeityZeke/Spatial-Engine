using Godot;
using SpatialLab;

internal sealed partial class OccupancyKernelLab
{
    private static readonly DomainLattice Lattice = new(5, 5, 5, 5);
    private static readonly GridPoint Door = new(0, 1, 1);
    private static readonly VoxelRay LocalRay = new(new(-3.5, 1.5, 1.5), new(1, 0, 0), 9);
    private static readonly VoxelRay GapRay = new(new(-10.5, 1.5, 1.5), new(1, 0, 0), 17);
    private readonly OptionButton _profile = new();
    private readonly Button _publish = new() { Text = "Publish open door" };
    private readonly CheckButton _gap = new() { Text = "Ray crosses unavailable region" };
    private readonly Label[] _labels = [new(), new()];
    private readonly Plan[] _plans = [new(), new()];
    private OccupancyWorld _world = null!;
    private OccupancyView _closed;
    private OccupancyView _current;

    public OccupancyKernelLab(VBoxContainer page)
    {
        page.AddThemeConstantOverride("separation", 10);
        var actions = new HBoxContainer();
        actions.AddThemeConstantOverride("separation", 12);
        page.AddChild(actions);
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
            _profile.AddItem(profile.ToString(), (int)profile);
        actions.AddChild(_profile);
        actions.AddChild(_publish);
        actions.AddChild(_gap);
        var notes = new Label { Text = "Signed finest-grid slice at Y = 1. The dashed line marks the X = 0 root seam." };
        page.AddChild(notes);
        var panels = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        panels.AddThemeConstantOverride("separation", 12);
        page.AddChild(panels);
        for (int i = 0; i < _plans.Length; i++)
        {
            var panel = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panels.AddChild(panel);
            panel.AddChild(_labels[i]);
            panel.AddChild(_plans[i]);
        }
        page.AddChild(new Label { Text = "Teal  occupied      Hatching  unavailable      Amber outline  door or ray candidate      White  query ray" });
        _profile.ItemSelected += _ => Reset();
        _gap.Toggled += _ => Refresh();
        _publish.Pressed += PublishOpen;
        Reset();
    }

    private void Reset()
    {
        _world = new OccupancyWorld(Lattice, (OccupancyProfile)_profile.GetSelectedId());
        for (long x = -5; x <= 7; x++)
        {
            _world.StageCell(new(x, 1, 0), true);
            _world.StageCell(new(x, 1, 5), true);
        }
        for (long z = 2; z <= 4; z++)
        {
            _world.StageCell(new(-5, 1, z), true);
            _world.StageCell(new(7, 1, z), true);
        }
        _world.StageCell(Door, true);
        _world.StageRegion(Lattice.ResolveFinest(new(-12, 0, 0), 3), OccupancyAuthority.Unavailable);
        _closed = _world.Publish();
        _current = _world.Acquire();
        _publish.Disabled = false;
        Refresh();
    }

    private void PublishOpen()
    {
        _world.StageCell(Door, false);
        _world.Publish();
        _current = _world.Acquire();
        _publish.Disabled = true;
        Refresh();
    }

    private void Refresh()
    {
        var ray = _gap.ButtonPressed ? GapRay : LocalRay;
        Present(0, _closed, "Held view", ray);
        Present(1, _current, "Current view", ray);
    }

    private void Present(int panel, OccupancyView view, string title, VoxelRay ray)
    {
        var result = view.Cast(ray, RayQuery.Closest);
        var any = view.Cast(ray, RayQuery.Any);
        string evidence = result.Proof switch
        {
            RayProof.Hit => $"Verified closest hit at {result.Candidate!.Value.Cell.X}, t = {result.Candidate.Value.Interval.Enter:0.0}",
            RayProof.Miss => "Complete known miss",
            _ when result.Candidate is { } hit => $"Verified candidate at X = {hit.Cell.X} · closest unresolved",
            _ => "Unresolved · no occupied candidate"
        };
        _labels[panel].Text = $"{title}    Revision {view.Revision}    Door {view.GetCell(Door)}\n{evidence}\nClosest stop {result.Stop}    Any-hit proof {any.Proof}";
        _plans[panel].SetView(view, ray, result.Candidate);
    }

    public void Show(OccupancyProfile profile, bool crossesGap, bool open)
    {
        _profile.Select(_profile.GetItemIndex((int)profile));
        Reset();
        _gap.ButtonPressed = crossesGap;
        if (open)
            PublishOpen();
    }

    public bool Verify()
    {
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            Show(profile, false, false);
            _publish.EmitSignal(BaseButton.SignalName.Pressed);
            if (_closed.Profile != profile || _closed.Revision >= _current.Revision ||
                _closed.Cast(LocalRay, RayQuery.Closest).Candidate != new WorldVoxelHit(Door, new(3.5, 4.5)) ||
                _current.Cast(LocalRay, RayQuery.Closest).Proof != RayProof.Miss)
                return false;
            _gap.ButtonPressed = true;
            var unresolved = _closed.Cast(GapRay, RayQuery.Closest);
            if (unresolved.Proof != RayProof.Unresolved || unresolved.Stop != QueryStop.Nonresident ||
                unresolved.Candidate?.Cell != Door || _closed.Cast(GapRay, RayQuery.Any).Proof != RayProof.Hit ||
                _current.Cast(GapRay, RayQuery.Closest).Stop != QueryStop.Nonresident)
                return false;
        }
        return true;
    }

    private sealed partial class Plan : Control
    {
        private const int MinX = -13, MaxX = 9, MinZ = -2, MaxZ = 7;
        private static readonly Color Empty = new("17283b"), Occupied = new("42bfaa"), Unavailable = new("514478");
        private static readonly Color Frame = new("101927"), Hatch = new("8974bc"), Marker = new("fbbc70");
        private OccupancyView _view;
        private VoxelRay _ray;
        private WorldVoxelHit? _hit;

        public Plan()
        {
            SizeFlagsVertical = SizeFlags.ExpandFill;
            CustomMinimumSize = new(300, 240);
        }

        public void SetView(OccupancyView view, VoxelRay ray, WorldVoxelHit? hit)
        {
            _view = view;
            _ray = ray;
            _hit = hit;
            QueueRedraw();
        }

        public override void _Draw()
        {
            DrawRect(new Rect2(Vector2.Zero, Size), Frame);
            float cell = Math.Min((Size.X - 24) / (MaxX - MinX), (Size.Y - 24) / (MaxZ - MinZ));
            var start = (Size - new Vector2(MaxX - MinX, MaxZ - MinZ) * cell) / 2;
            Vector2 At(double x, double z) => start + new Vector2((float)x - MinX, (float)z - MinZ) * cell;
            var box = new Vector2(cell - 1, cell - 1);
            for (int z = MinZ; z < MaxZ; z++)
            for (int x = MinX; x < MaxX; x++)
            {
                var state = _view.GetCell(new(x, 1, z));
                var min = At(x, z);
                var tint = state switch
                {
                    PointOccupancy.Occupied => Occupied,
                    PointOccupancy.Nonresident => Unavailable,
                    _ => Empty
                };
                DrawRect(new Rect2(min, box), tint);
                if (state == PointOccupancy.Nonresident)
                    DrawLine(min + new Vector2(4, cell - 4), min + new Vector2(cell - 4, 4), Hatch, 1.5f);
            }
            DrawDashedLine(At(0, MinZ), At(0, MaxZ), new Color("718299"), 1.5f, 6);
            var end = _ray.At(_hit?.Interval.Enter ?? _ray.MaxParameter);
            DrawLine(At(_ray.Origin.X, _ray.Origin.Z), At(end.X, end.Z), Colors.White, 2);
            DrawRect(new Rect2(At(Door.X, Door.Z), box), Marker, false, 2);
            if (_hit is { } candidate)
                DrawCircle(At(candidate.Cell.X + .5, candidate.Cell.Z + .5), 4, Marker);
        }
    }

}
