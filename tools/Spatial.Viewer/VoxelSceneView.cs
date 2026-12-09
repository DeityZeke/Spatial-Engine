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
    private MeshInstance3D _marker = null!;
    private Camera3D _camera = null!;
    private int _quarterTurn;

    public override void _Ready()
    {
        Stretch = true;
        MouseFilter = MouseFilterEnum.Ignore;
        var viewport = new SubViewport
        {
            OwnWorld3D = true,
            RenderTargetUpdateMode = SubViewport.UpdateMode.Always
        };
        AddChild(viewport);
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

        var cube = new BoxMesh { Size = Vector3.One * 0.89f };
        var solid = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor = new Color(0.19f, 0.55f, 0.59f, 0.63f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha
        };
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            var instance = new MeshInstance3D
            {
                Mesh = cube,
                Position = new Vector3(x + 0.5f, y + 0.5f, z + 0.5f),
                MaterialOverride = solid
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
        ReadOnlySpan<VoxelVisit> visits, VoxelCell selection, bool octants)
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

    private void AimCamera()
    {
        Vector3 center = new(2, 1.9f, 2);
        var offset = new Vector3(6.8f, 4.9f, 8).Rotated(Vector3.Up, _quarterTurn * Mathf.Pi / 2);
        _camera.Position = center + offset;
        _camera.LookAt(center);
    }

    private void Box(Vector3 origin, float width, Color color)
    {
        Vector3 x = Vector3.Right * width;
        Vector3 y = Vector3.Up * width;
        Vector3 z = Vector3.Back * width;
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

    private static Vector3 PositionOf(VoxelCell cell) => new(cell.X, cell.Y, cell.Z);

    private static Vector3 ToVector(DomainPoint point) => new((float)point.X, (float)point.Y, (float)point.Z);
}
