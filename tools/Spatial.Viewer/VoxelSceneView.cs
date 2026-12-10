using Godot;
using SpatialLab;

internal sealed partial class VoxelSceneView : SubViewportContainer
{
    private static readonly Color Outline = new("#526782");
    private static readonly Color Octant = new("#8275B4");
    private static readonly Color Visited = new("#F4CA76");
    private static readonly Color Hit = new("#76F3BD");
    private static readonly Color Ray = new("#8DA3DD");

    private readonly MeshInstance3D[] _cubes = new MeshInstance3D[64];
    private readonly ImmediateMesh _lines = new();
    private readonly List<MeshInstance3D> _worldCells = [];
    private SubViewport _viewport = null!;
    private BoxMesh _cube = null!;
    private StandardMaterial3D _solid = null!;
    private ComparedSnapshot? _rendered;
    private MultiMeshInstance3D? _scenarioMesh;
    private ComparedSnapshot? _scenarioSnapshot;
    private GridBounds? _scenarioBounds;
    private Vector3 _center = new(2, 1.9f, 2);
    private Vector3 _pan;
    private float _size = 7.4f;
    private float _zoom = 1;
    private MeshInstance3D _marker = null!;
    private Camera3D _camera = null!;
    private int _quarterTurn;

    public bool DirectoryMode { get; init; }

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Stop;
        var viewport = new SubViewport
        {
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        AddChild(viewport);
        _viewport = viewport;
        viewport.AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color,
                BackgroundColor = new Color("#101827")
            }
        });

        _camera = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 7.4f };
        viewport.AddChild(_camera);
        AimCamera();

        _cube = new BoxMesh { Size = Vector3.One * 0.89f };
        _solid = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(0.19f, 0.55f, 0.59f, 0.63f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        };
        if (!DirectoryMode)
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            var instance = new MeshInstance3D
            {
                Mesh = _cube,
                Position = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f),
                MaterialOverride = _solid
            };
            _cubes[SpatialBlock64.Index(x, y, z)] = instance;
            viewport.AddChild(instance);
        }

        viewport.AddChild(new MeshInstance3D
        {
            Mesh = _lines,
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                VertexColorUseAsAlbedo = true,
                NoDepthTest = true
            }
        });
        _marker = new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.12f, Height = 0.24f },
            MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = Hit, NoDepthTest = true
            },
            Visible = false
        };
        viewport.AddChild(_marker);
    }

    public void RotateCamera()
    {
        _quarterTurn = (_quarterTurn + 1) % 4;
        AimCamera();
    }

    public void Show(
        SpatialBlock64 block, VoxelRay? ray, RayInterval blockInterval,
        ReadOnlySpan<VoxelVisit> visits, VoxelCell selection, bool octants, ulong candidates = 0, ulong rejected = 0)
    {
        for (int i = 0; i < _cubes.Length; i++)
            _cubes[i].Visible = block.IsOccupied(i);

        _lines.ClearSurfaces();
        _lines.SurfaceBegin(Mesh.PrimitiveType.Lines);
        Box(Vector3.Zero, 4, Outline);
        Box(PositionOf(selection) + Vector3.One * 0.05f, 0.9f, new Color("#7ECDE0"));
        if (octants)
        {
            for (int octant = 0; octant < 8; octant++)
                Box(new Vector3(2 * (octant & 1), 2 * ((octant >> 1) & 1), 2 * (octant >> 2)), 2, Octant);
        }
        for (int key = 0; key < 8; key++)
            if ((rejected & (1UL << key)) != 0)
                Box(PositionOf(TreeCoordinates.ChildMin(default, key, 1)), 2, new Color("#C67589"));
        for (ulong bits = candidates; bits != 0; bits &= bits - 1)
        {
            int key = System.Numerics.BitOperations.TrailingZeroCount(bits);
            Box(PositionOf(TreeCoordinates.ChildMin(default, key, 0)) + Vector3.One * .025f, .95f, new Color("#5E9FE7"));
        }

        _marker.Visible = false;
        if (ray is { } active)
        {
            double displayEnd = blockInterval.Exit > blockInterval.Enter
                ? blockInterval.Exit : Math.Min(active.MaxParameter, 8);
            Line(ToVector(active.Origin), ToVector(active.At(displayEnd)), Ray);
            if (blockInterval.Exit > blockInterval.Enter)
            {
                Point(ToVector(active.At(blockInterval.Enter)), Ray);
                Point(ToVector(active.At(blockInterval.Exit)), Ray);
            }

            foreach (var visit in visits)
            {
                Box(PositionOf(visit.Cell) + Vector3.One * 0.10f, 0.8f, visit.Occupied ? Hit : Visited);
                Line(ToVector(active.At(visit.Interval.Enter)), ToVector(active.At(visit.Interval.Exit)), Visited);
                if (visit.Occupied)
                {
                    _marker.Visible = true;
                    _marker.Position = ToVector(active.At(visit.Interval.Enter));
                }
            }
        }
        _lines.SurfaceEnd();
    }

    public void ShowDirectory(ComparedSnapshot snapshot, GridBounds visible, VoxelRay ray,
        ReadOnlySpan<BrickStep> bricks, ReadOnlySpan<VoxelVisit> fine, GridPoint? selected, int selectedFineCount, bool boundaries)
    {
        BeginWorldTrace(snapshot, visible, ray, boundaries);
        foreach (var step in bricks)
        {
            var start = PositionOf(BrickCoordinates.MinCell(step.Brick));
            Color coarse = step.Kind == BrickKind.Empty ? new Color("#749DF5") : new Color("#CF9FF0");
            if (step.Stop != QueryStop.Complete)
                coarse = new Color("#F09090");
            Box(start + Vector3.One * 0.06f, 3.88f, coarse);
            Line(ToVector(ray.At(step.Interval.Enter)), ToVector(ray.At(step.Interval.Exit)), coarse);
            int count = step.Brick == selected ? selectedFineCount : step.FineCount;
            foreach (var visit in fine.Slice(step.FineStart, count))
            {
                Box(start + PositionOf(visit.Cell) + Vector3.One * 0.09f, 0.82f, visit.Occupied ? Hit : Visited);
                if (visit.Occupied)
                {
                    _marker.Visible = true;
                    _marker.Position = ToVector(ray.At(visit.Interval.Enter));
                }
            }
        }
        if (selected is { } brick)
            Box(PositionOf(BrickCoordinates.MinCell(brick)), 4, new Color("#BBE6F7"));
        _lines.SurfaceEnd();
    }

    public void ShowHierarchy(ComparedSnapshot snapshot, GridBounds visible, VoxelRay ray,
        ReadOnlySpan<TreeRayStep> steps, ReadOnlySpan<VoxelVisit> fine, int selectedFineCount, bool boundaries)
    {
        BeginWorldTrace(snapshot, visible, ray, boundaries);
        for (int i = 0; i < steps.Length; i++)
        {
            var step = steps[i];
            if (step.Kind is TreeStepKind.Empty or TreeStepKind.EmptySpan)
                Line(ToVector(ray.At(step.Interval.Enter)), ToVector(ray.At(step.Interval.Exit)), new Color("#749DF5"));
            if (step.Kind == TreeStepKind.Limited || step.Kind == TreeStepKind.Nonresident)
                Line(ToVector(ray.At(step.Interval.Enter)), ToVector(ray.At(step.Interval.Exit)), new Color("#F09090"));
            if (step.Kind != TreeStepKind.Terminal)
                continue;

            var offset = PositionOf(step.Bounds.Min);
            int count = i == steps.Length - 1 ? selectedFineCount : step.FineCount;
            foreach (var visit in fine.Slice(step.FineStart, count))
            {
                Box(offset + PositionOf(visit.Cell) + Vector3.One * 0.09f, 0.82f, visit.Occupied ? Hit : Visited);
                if (visit.Occupied)
                {
                    _marker.Visible = true;
                    _marker.Position = ToVector(ray.At(visit.Interval.Enter));
                }
            }
        }

        if (!steps.IsEmpty && steps[^1].Kind != TreeStepKind.EmptySpan)
        {
            var step = steps[^1];
            if (BrickCoordinates.Overlaps(step.Bounds, visible))
            {
                Vector3 low = PositionOf(step.Bounds.Min).Max(PositionOf(visible.Min));
                Vector3 high = PositionOf(step.Bounds.Max).Min(PositionOf(visible.Max));
                var color = step.Kind == TreeStepKind.Ascend ? new Color("#74DFCC") : new Color("#CF9FF0");
                Box(low, high - low, color);
            }
        }

        _lines.SurfaceEnd();
    }

    private void BeginWorldTrace(ComparedSnapshot snapshot, GridBounds visible, VoxelRay ray, bool boundaries)
    {
        if (_rendered != snapshot)
        {
            if (_rendered is null)
            {
                _center = (PositionOf(visible.Min) + PositionOf(visible.Max)) * 0.5f;
                _size = Math.Max(visible.Max.X - visible.Min.X, visible.Max.Z - visible.Min.Z) * 0.72f;
                AimCamera();
            }
            PopulateDirectory(snapshot, visible);
            _rendered = snapshot;
        }

        _lines.ClearSurfaces();
        _lines.SurfaceBegin(Mesh.PrimitiveType.Lines);
        if (boundaries)
        {
            for (long z = visible.Min.Z; z < visible.Max.Z; z += 4)
            for (long y = visible.Min.Y; y < visible.Max.Y; y += 4)
            for (long x = visible.Min.X; x < visible.Max.X; x += 4)
            {
                var min = new GridPoint(x, y, z);
                var entry = snapshot.GetBrick(BrickCoordinates.OfCell(min));
                Box(PositionOf(min), 4, entry.Kind == BrickKind.Resident ? Outline : new Color("#26384D"));
            }
        }

        Line(ToVector(ray.Origin), ToVector(ray.At(ray.MaxParameter)), Ray);
        _marker.Visible = false;
    }

    public void ShowScenario(ComparedSnapshot snapshot, GridBounds visible, VoxelRay ray,
        ReadOnlySpan<SpatialRegion> occupancy, ReadOnlySpan<SpatialRegion> overlays, int selected,
        ReadOnlySpan<ScenarioRayStep> replay, ReadOnlySpan<VoxelVisit> fine, WorldVoxelHit? candidate,
        ReadOnlySpan<RootIndexNode> index, ReadOnlySpan<GridBounds> coverage)
    {
        if (_scenarioBounds != visible)
        {
            _center = (PositionOf(visible.Min) + PositionOf(visible.Max)) * 0.5f;
            _size = Math.Max(visible.Max.X - visible.Min.X, visible.Max.Z - visible.Min.Z) * 0.69f;
            _zoom = 1;
            _pan = Vector3.Zero;
            AimCamera();
            _scenarioBounds = visible;
            _scenarioSnapshot = null;
        }

        if (_scenarioSnapshot != snapshot)
        {
            LoadScenarioVoxels(occupancy, visible);
            _scenarioSnapshot = snapshot;
        }

        _lines.ClearSurfaces();
        _lines.SurfaceBegin(Mesh.PrimitiveType.Lines);
        Box(PositionOf(visible.Min), PositionOf(visible.Max) - PositionOf(visible.Min), Outline);
        Line(ToVector(ray.Origin), ToVector(ray.At(ray.MaxParameter)), Ray);
        foreach (var node in index)
            DrawClipped(node.Bounds, visible, node.Leaf ? new Color("#547FB6") : new Color("#4B958E"));
        foreach (var bounds in coverage)
            DrawClipped(bounds, visible, new Color("#80D5B7"));
        for (int i = 0; i < overlays.Length; i++)
        {
            var region = overlays[i];
            Color color = region.Kind switch
            {
                SpatialRegionKind.Virtual => new Color("#846DC0"),
                SpatialRegionKind.CompressedPath => new Color("#D1AB66"),
                SpatialRegionKind.PathPrefix => new Color("#82644B"),
                SpatialRegionKind.ImplicitEmpty => new Color("#2D425F"),
                SpatialRegionKind.UniformTerminal => new Color("#579D89"),
                SpatialRegionKind.Nonresident => new Color("#F09090"),
                SpatialRegionKind.Branch => new Color("#7A93B6"),
                _ => new Color("#49687D")
            };
            DrawClipped(region.Bounds, visible, i == selected ? new Color("#E5B6FF") : color);
        }

        foreach (var step in replay)
        {
            if (step.Kind is ScenarioRayKind.Empty or ScenarioRayKind.Gap or ScenarioRayKind.RootSkip)
                Line(ToVector(ray.At(step.Interval.Enter)), ToVector(ray.At(step.Interval.Exit)),
                    step.Kind == ScenarioRayKind.Gap ? new Color("#F09090") : new Color("#749DF5"));
            if (step.Kind is ScenarioRayKind.IndexRejected or ScenarioRayKind.IndexCandidate)
                DrawClipped(step.Bounds, visible, step.Kind == ScenarioRayKind.IndexCandidate ? new Color("#E2B86E") : new Color("#667489"));
            foreach (var visit in fine.Slice(step.FineStart, step.FineCount))
            {
                var position = PositionOf(step.Bounds.Min) + PositionOf(visit.Cell) + Vector3.One * 0.1f;
                Box(position, 0.8f, visit.Occupied ? Hit : Visited);
            }
        }
        if (!replay.IsEmpty && replay[^1].Kind != ScenarioRayKind.Empty)
            DrawClipped(replay[^1].Bounds, visible, new Color("#CF9FF0"));

        _marker.Visible = candidate.HasValue;
        if (candidate is { } verified)
        {
            _marker.Position = ToVector(ray.At(verified.Interval.Enter));
            _marker.Scale = Vector3.One * Math.Max(1, _camera.Size / 18);
        }
        _lines.SurfaceEnd();
    }

    public void ShowUniform(GridBounds visible, VoxelRay ray, ReadOnlySpan<UniformRegion> regions, ReadOnlySpan<TreeRayStep> replay,
        WorldVoxelHit? candidate)
    {
        if (_scenarioBounds != visible)
        {
            _center = (PositionOf(visible.Min) + PositionOf(visible.Max)) * .5f;
            _size = (visible.Max.X - visible.Min.X) * 1.78f;
            _zoom = 1;
            _pan = Vector3.Zero;
            AimCamera();
            _scenarioBounds = visible;
        }
        _lines.ClearSurfaces();
        _lines.SurfaceBegin(Mesh.PrimitiveType.Lines);
        DrawClipped(visible, visible, Outline);
        Line(ToVector(ray.Origin), ToVector(ray.At(ray.MaxParameter)), Ray);
        foreach (var region in regions)
            if (region.Role == UniformRegionRole.Inherited)
                DrawClipped(region.Bounds, visible, region.Kind == CoverageKind.Unavailable ? new Color("#F09090") : new Color("#536F68"));
        foreach (var region in regions)
        {
            if (region.Role == UniformRegionRole.Inherited)
                continue;
            Color color = region.Kind == CoverageKind.Unavailable ? new Color("#F09090") : region.Role switch
            {
                UniformRegionRole.Branch or UniformRegionRole.Terminal => new Color("#7897C0"),
                UniformRegionRole.Override when region.Kind == CoverageKind.Empty => new Color("#DBAA70"),
                UniformRegionRole.Override => new Color("#B0E1A1"),
                _ => new Color("#5FBFA5")
            };
            DrawClipped(region.Bounds, visible, color);
        }
        foreach (var step in replay)
        {
            if (step.Kind is TreeStepKind.Empty or TreeStepKind.EmptySpan or TreeStepKind.Nonresident)
                Line(ToVector(ray.At(step.Interval.Enter)), ToVector(ray.At(step.Interval.Exit)),
                    step.Kind == TreeStepKind.Nonresident ? new Color("#F09090") : new Color("#87B0FA"));
        }
        if (!replay.IsEmpty && replay[^1].Kind is not (TreeStepKind.Empty or TreeStepKind.EmptySpan))
            DrawClipped(replay[^1].Bounds, visible, new Color("#E5B6FF"));

        _marker.Visible = candidate.HasValue;
        if (candidate is { } hit)
        {
            _marker.Position = ToVector(ray.At(hit.Interval.Enter));
            _marker.Scale = Vector3.One * Math.Max(1, _camera.Size / 18);
        }
        _lines.SurfaceEnd();
    }

    private void LoadScenarioVoxels(ReadOnlySpan<SpatialRegion> regions, GridBounds visible)
    {
        if (_scenarioMesh is null)
        {
            _scenarioMesh = new MultiMeshInstance3D { MaterialOverride = _solid };
            _scenarioMesh.Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = _cube };
            _viewport.AddChild(_scenarioMesh);
        }

        var instances = _scenarioMesh.Multimesh;
        int count = 0;
        foreach (var region in regions)
            if (region.Kind is SpatialRegionKind.Terminal or SpatialRegionKind.UniformTerminal)
                count += System.Numerics.BitOperations.PopCount(region.Presence);
        instances.InstanceCount = Math.Min(LabScenario.MaxInitialVoxels, count);

        int used = 0;
        foreach (var region in regions)
        {
            if (region.Kind is not (SpatialRegionKind.Terminal or SpatialRegionKind.UniformTerminal))
                continue;

            var min = region.Bounds.Min;
            for (int z = 0; z < 4; z++)
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                if (used == instances.InstanceCount)
                    break;
                var cell = new GridPoint(min.X + x, min.Y + y, min.Z + z);
                if ((region.Presence & (1UL << SpatialBlock64.Index(x, y, z))) == 0 ||
                    cell.X < visible.Min.X || cell.Y < visible.Min.Y || cell.Z < visible.Min.Z ||
                    cell.X >= visible.Max.X || cell.Y >= visible.Max.Y || cell.Z >= visible.Max.Z)
                    continue;
                instances.SetInstanceTransform(used++, new Transform3D(Basis.Identity, PositionOf(cell) + Vector3.One * 0.5f));
            }
        }
        instances.VisibleInstanceCount = used;
    }

    private void DrawClipped(GridBounds bounds, GridBounds visible, Color color)
    {
        if (!BrickCoordinates.Overlaps(bounds, visible))
            return;

        Vector3 low = PositionOf(bounds.Min).Max(PositionOf(visible.Min));
        Vector3 high = PositionOf(bounds.Max).Min(PositionOf(visible.Max));
        Box(low, high - low, color);
    }

    private void PopulateDirectory(ComparedSnapshot snapshot, GridBounds visible)
    {
        int used = 0;
        for (long z = visible.Min.Z; z < visible.Max.Z; z += 4)
        for (long y = visible.Min.Y; y < visible.Max.Y; y += 4)
        for (long x = visible.Min.X; x < visible.Max.X; x += 4)
        {
            var entry = snapshot.GetBrick(BrickCoordinates.OfCell(new GridPoint(x, y, z)));
            if (entry.Kind != BrickKind.Resident)
                continue;

            for (int iz = 0; iz < 4; iz++)
            for (int iy = 0; iy < 4; iy++)
            for (int ix = 0; ix < 4; ix++)
            {
                if (!entry.Block.IsOccupied(SpatialBlock64.Index(ix, iy, iz)))
                    continue;

                if (used == _worldCells.Count)
                {
                    var mesh = new MeshInstance3D { Mesh = _cube, MaterialOverride = _solid };
                    _worldCells.Add(mesh);
                    _viewport.AddChild(mesh);
                }

                var instance = _worldCells[used++];
                instance.Position = new Vector3(x + ix + 0.5f, y + iy + 0.5f, z + iz + 0.5f);
                instance.Visible = true;
            }
        }
        for (int i = used; i < _worldCells.Count; i++)
            _worldCells[i].Visible = false;
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true } button
            && button.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            _zoom = Mathf.Clamp(_zoom * (button.ButtonIndex == MouseButton.WheelUp ? 0.9f : 1.1f), 0.4f, 3);
            AimCamera();
            AcceptEvent();
        }
        else if (input is InputEventMouseMotion motion && (motion.ButtonMask & MouseButtonMask.Middle) != 0)
        {
            var basis = _camera.GlobalTransform.Basis;
            _pan += (basis.Y * motion.Relative.Y - basis.X * motion.Relative.X) * (0.0025f * _camera.Size);
            AimCamera();
            AcceptEvent();
        }
    }

    private void AimCamera()
    {
        Vector3 center = _center + _pan;
        var direction = (DirectoryMode ? new Vector3(7, 9, 16) : new Vector3(6.8f, 4.9f, 8)).Normalized();
        var offset = (direction * _size * 2).Rotated(Vector3.Up, _quarterTurn * Mathf.Pi / 2);
        _camera.Size = _size * _zoom;
        _camera.Far = Math.Max(4000, _size * 6);
        _camera.Position = center + offset;
        _camera.LookAt(center);
    }

    private void Box(Vector3 origin, float width, Color color) => Box(origin, Vector3.One * width, color);

    private void Box(Vector3 origin, Vector3 size, Color color)
    {
        Vector3 x = Vector3.Right * size.X;
        Vector3 y = Vector3.Up * size.Y;
        Vector3 z = Vector3.Back * size.Z;
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = origin + ((i & 1) == 0 ? Vector3.Zero : y) + ((i & 2) == 0 ? Vector3.Zero : z);
            Vector3 b = origin + ((i & 1) == 0 ? Vector3.Zero : x) + ((i & 2) == 0 ? Vector3.Zero : z);
            Vector3 c = origin + ((i & 1) == 0 ? Vector3.Zero : x) + ((i & 2) == 0 ? Vector3.Zero : y);
            Line(a, a + x, color);
            Line(b, b + y, color);
            Line(c, c + z, color);
        }
    }

    private void Point(Vector3 point, Color color)
    {
        Line(point - Vector3.Right * 0.11f, point + Vector3.Right * 0.11f, color);
        Line(point - Vector3.Up * 0.11f, point + Vector3.Up * 0.11f, color);
        Line(point - Vector3.Back * 0.11f, point + Vector3.Back * 0.11f, color);
    }

    private void Line(Vector3 start, Vector3 end, Color color)
    {
        _lines.SurfaceSetColor(color);
        _lines.SurfaceAddVertex(start);
        _lines.SurfaceSetColor(color);
        _lines.SurfaceAddVertex(end);
    }

    private static Vector3 PositionOf(GridPoint cell) => new(cell.X, cell.Y, cell.Z);

    private static Vector3 PositionOf(VoxelCell cell) => new(cell.X, cell.Y, cell.Z);

    private static Vector3 ToVector(DomainPoint point) => new((float)point.X, (float)point.Y, (float)point.Z);
}
