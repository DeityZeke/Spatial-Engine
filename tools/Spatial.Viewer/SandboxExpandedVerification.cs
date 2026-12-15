using System.IO;
using Godot;
using SpatialLab;
using static SandboxWorld;
using static SandboxExpanded;

public partial class SandboxLab
{
    private async Task VerifyExpanded()
    {
        bool capture = Arguments.Contains("--verify-sandbox-rendered");
        string directory = Path.GetFullPath(Option("--sandbox-captures") ?? "artifacts/expanded");
        var truth = Generate(true, 8192).ToHashSet();
        var visits = new List<object>();
        var precision = new List<object>();
        Check(truth.Count == _world.Occupied, "Expanded authority");
        foreach (var p in truth) Check(_world.Read.GetCell(p) == PointOccupancy.Occupied, "Published point");
        foreach (int site in new[] { 0, 1, 2, 3, 4, 5, 6 })
        {
            _destinations.EmitSignal(OptionButton.SignalName.ItemSelected, site);
            Check(_destination == site, "Destination selection");
            var pos = _camera.Position;
            var window = SandboxDemand.Around(new(pos.X, pos.Y, pos.Z), _world.Bounds);
            var local = truth.Where(p => Inside(p, window)).ToArray();
            var regions = local.GroupBy(RegionOf).ToArray();
            int count = 0;
            var expected = new HashSet<GridPoint>();
            foreach (var p in local)
                foreach (var normal in Faces)
                    if (!truth.Contains(Add(p, normal)))
                    {
                        expected.Add(RegionOf(p));
                        count++;
                    }
            Check(_terrain.Demanded == 2025 && expected.SetEquals(_terrain.PreparedKeys) && _terrain.Faces == count, "Destination mesh parity");
            visits.Add(new
            {
                Site = Destinations[site],
                Position = pos.ToString(),
                Cells = local.Length,
                Roots = local.Select(SandboxChunks.Key).Distinct().Count(),
                Full = regions.Count(g => g.Count() == 512),
                Mixed = regions.Count(g => g.Count() != 512),
                _terrain.Demanded,
                _terrain.VisibleRegions,
                _terrain.Faces,
                Vertices = 4 * count,
                Triangles = 2 * count,
                BufferBytes = count * 184
            });
            await Save(Destinations[site]);
        }
        foreach (int offset in new[] { 0, Far })
        {
            Visit(offset == 0 ? 0 : 5);
            GridPoint p = new(offset + 8, 1, 9);
            var key = RegionOf(p);
            var left = Add(key, new(-8, 0, 0));
            Check(_terrain.Origin(left) + Vector3.Right * 8 == _terrain.Origin(key), "Seam origins");
            foreach (var region in new[] { key, left })
            {
                using var data = _terrain.MeshOf(region)!.SurfaceGetArrays(0);
                var verts = data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                Check(verts.All(v => v == v.Round() && v + _terrain.Origin(region) - _terrain.Origin(region) == v) &&
                    verts.Any(v => v.X + region.X == p.X), "Mesh seam vertices");
            }
            for (int repeat = 0; repeat < 3; repeat++)
            {
                AimBlock(p, true);
                Check(_world.Read.GetCell(p) == PointOccupancy.Occupied && _meshWork.Regions == 2, "Seam placement");
                RefreshPick();
                Check(_pick.Hit == p, "Repeated selection");
                if (repeat == 0)
                {
                    var camera = _camera.Position;
                    float x = camera.X;
                    _camera.Position = camera + Vector3.Right * .01f;
                    float smallMove = _camera.GlobalPosition.X - x;
                    _camera.Position = camera + Vector3.Right * .125f;
                    float move = _camera.GlobalPosition.X - x;
                    RefreshPick();
                    Check(move == .125f && _pick.Hit == p, "Moving camera retains seam selection");
                    _camera.Position = camera;
                    RefreshPick();
                    precision.Add(new
                    {
                        Offset = offset,
                        Camera = _camera.Position.ToString(),
                        _pick.Hit,
                        ULP = MathF.BitIncrement(x) - x,
                        Move01 = smallMove,
                        Move125 = move
                    });
                    await Save("seam-" + offset);
                }
                AimBlock(p, false);
                Check(_world.Read.GetCell(p) == PointOccupancy.Empty, "Seam removal");
            }
        }
        Visit(6);
        Apply(_world.Edit([new(LocalEdit, true)]));
        Check(_terrain.VisibleRegions == 0 && _meshWork.Regions == 0, "Off-demand edit");
        Visit(0);
        Check(_world.Read.GetCell(LocalEdit) == PointOccupancy.Occupied, "Reentry");
        ViewFrom(new(8, 5, 14), new(4.5f, 1.5f, 9.5f));
        await Save("edited");
        if (!_terrainOnly)
        {
            if (Arguments.Contains("--verify-response"))
            {
                _shelterToggle.ButtonPressed = true;
                Visit(6);
                ChangeDoor(false);
                SingleStep();
                Visit(0);
                Check(_environment.FlowQueries == SandboxEnvironment.FlowParticles &&
                    _environment.AcquireResponse().Sample(DoorLeft).Velocity.X == 2 &&
                    _environment.AcquireResponse().Geometry.SharesPublicationWith(_world.View), "Off-demand open at home");
                ChangeDoor(true);
                Check(_environment.AcquireResponse().Sample(DoorLeft).Velocity.X == .5f, "Expanded reclosure");
                GD.Print("PASS responsive expanded remote edit, 192 queries and return");
            }
            _fixture.EmitSignal(BaseButton.SignalName.Pressed);
            Check(!_expanded && _world.Bounds == _size.Bounds && !_destinations.Visible, "Original scene restored");
            _fixture.EmitSignal(BaseButton.SignalName.Pressed);
            Check(_expanded && _world.Occupied == truth.Count && _destinations.Visible, "Expanded scene restored");
        }
        if (Option("--sandbox-output") is { } output)
            WriteJson(output, new { Backend = _backend, _world.Bounds, Points = truth.Count, Visits = visits, Precision = precision });
        GD.Print($"PASS Sandbox.1B {_backend} {truth.Count} points, {visits.Count} destinations, 6 seam edit pairs and remote reentry");

        async Task Save(string name)
        {
            if (!capture) return;
            Directory.CreateDirectory(directory);
            RefreshPick();
            UpdateHud(0);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.GetWidth() >= 1080 && image.SavePng(Path.Combine(directory, name + ".png")) == Error.Ok, "Rendered capture");
        }
    }
}
