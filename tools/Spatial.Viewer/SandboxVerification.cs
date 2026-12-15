using System.IO;
using Godot;
using SpatialLab;

public partial class SandboxLab : Node3D
{
    private async void VerifyAutomation()
    {
        try
        {
            if (!_paused) TogglePause();
            if (_expanded)
            {
                await VerifyExpanded();
                GetTree().Quit();
                return;
            }
            var checks = VerifyWorld();
            if (Arguments.Contains("--verify-sandbox-rendered")) await VerifyRendered(checks);
            if (Arguments.Contains("--verify-response")) await VerifyResponse(checks);
            if (Option("--sandbox-output") is { } output)
                WriteJson(output, new { Size = _size, Headless = DisplayServer.GetName() == "headless", Checks = checks });
            GD.Print($"PASS Sandbox.1A {checks.Count} checks");
            GetTree().Quit();
        }
        catch (Exception failure)
        {
            GD.PushError(failure.ToString());
            GetTree().Quit(1);
        }
    }

    private List<string> VerifyWorld()
    {
        var checks = new List<string>();
        Require(_initialMesh.UnavailableReads == 0 && MatchesDemand(), "Initial face counts match occupancy oracle");
        Require(_world.View.GetCell(new(-4, -4, 13)) == PointOccupancy.Empty &&
                _world.View.GetCell(new(-4, -1, 13)) == PointOccupancy.Occupied &&
                _world.View.GetCell(new(-8, 2, 0)) == PointOccupancy.Empty &&
                _world.View.GetCell(new(-8, 8, 0)) == PointOccupancy.Occupied, "Enclosed basement and workshop interior are present");
        var untouched = new GridPoint(-16, 0, -16);
        var mesh = _terrain.MeshOf(untouched);
        Require(mesh is not null, "Untouched render-region identity fixture exists");
        var cameraBefore = _camera.Position;
        long revision = _world.View.Revision;
        ViewFrom(new(12, 13, 21), new(3, 0, 9));
        RefreshPick();
        Require(cameraBefore != _camera.Position && _pick.Hit.HasValue && _world.View.Revision == revision && _world.Dirty.Count == 0 &&
            _terrain.Refresh(_world, _camera.Position).Regions == 0 && ReferenceEquals(mesh, _terrain.MeshOf(untouched)), "A navigation retains overlapping meshes and leaves occupancy unchanged");

        CheckEdit(SandboxWorld.LocalEdit, 1, "B local");
        CheckEdit(SandboxWorld.RenderSeamEdit, 2, "C render seam");
        CheckEdit(SandboxWorld.SeamEdit, 2, "C signed render and storage seam");

        var bounded = _world.Edit([new(SandboxWorld.LocalEdit, true), new(_world.Bounds.Max, true)]);
        Require(bounded.Changed == 0 && _world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Empty, "Out-of-bounds edit batch leaves occupancy unchanged");
        var floor = _world.Pick(new(new(4.5, .5, 9.5), new(0, 1, 0), 10));
        Require(floor.Hit == new GridPoint(4, 0, 9) && floor.Placement is null, "Starting inside a solid has no proved placement face");
        var gap = new OccupancyWorld(_world.Lattice, OccupancyProfile.Compact);
        gap.StageRegion(_world.Lattice.ResolveFinest(new(0, 0, 0), 2), OccupancyAuthority.Unavailable);
        gap.StageCell(new(4, 0, 0), true);
        var query = SandboxWorld.Pick(gap.Publish(), _world.Bounds, new(new(-1.5, .5, .5), new(1, 0, 0), 8));
        Require(query.Proof == RayProof.Unresolved && query.Hit is null && query.Placement is null, "Unavailable coverage blocks picking a candidate behind a gap");

        var closedView = _world.View;
        var closed = _environment.DoorWind;
        ChangeDoor(false);
        var open = _environment.DoorWind;
        Require(closed.Shelter.Evidence.Proof == RayProof.Hit && closed.Shelter.Multiplier == .25f &&
                open.Shelter.Evidence.Proof == RayProof.Miss && open.Shelter.Multiplier == 1 && open.Velocity != closed.Velocity,
            "D opening changes verified shelter and directional wind velocity");
        var door = new GridPoint(-14, 2, -1);
        Require(_world.View.GetCell(door) == PointOccupancy.Empty && closedView.GetCell(door) == PointOccupancy.Occupied &&
                _environment.BuildWind(closedView).Sample(SandboxWorld.DoorProbe, 0).Equals(closed), "D retained occupancy still yields closed-door wind");
        Require(MatchesDemand(), "D open meshes match occupancy oracle");
        ChangeDoor(true);
        Require(_environment.DoorWind.Equals(closed) && MatchesDemand(), "D re-closing restores wind and surfaces");
        ViewFrom(new(-21, 2.5f, -.5f), new(-12, 2.5f, -.5f));
        EditFromAim(false);
        Require(_doorBlocks == 5 && !DoorClosed && _world.View.GetCell(door) == PointOccupancy.Empty, "D a manual door edit updates the partial opening controls");
        ChangeDoor(true);

        var active = _environment.Active;
        var original = active.Acquire();
        var point = SandboxEnvironment.DemoPoint;
        var velocity = original.Sample(point);
        var oldView = _world.View;
        var oldMesh = _terrain.MeshOf(SandboxWorld.RegionOf(SandboxWorld.LocalEdit));
        ViewFrom(new(2000, 20, 2000), Vector3.Zero);
        Require(_terrain.VisibleRegions == 0 && _terrain.Demanded == 0 && _terrain.Faces == 0 &&
            oldMesh is not null && !GodotObject.IsInstanceValid(oldMesh) && _world.View.Revision == oldView.Revision,
            "Leaving all demand releases terrain resources and preserves the publication");
        Apply(_world.Edit([new(SandboxWorld.LocalEdit, true)]));
        Require(_meshWork.Regions == 0 && _world.Dirty.Count == 0 && _terrain.VisibleRegions == 0 &&
            _world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Occupied &&
            oldView.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Empty, "Remote edit publishes without mesh or dirty backlog");
        _environment.Advance(1);
        Require(ReferenceEquals(original, active.Acquire()), "E stepping active sources is independent of publication");
        _environment.Publish();
        var evolved = active.Acquire();
        Require(evolved.Sample(point) != velocity && original.Sample(point) == velocity && _environment.LastStep.Evolved == 2,
            "E active decay and immutable observation with no terrain demand");
        ViewFrom(new(24, 20, 29), new(-4, 0, -1));
        Require(MatchesDemand() && _terrain.MeshOf(SandboxWorld.RegionOf(SandboxWorld.LocalEdit)) is not null,
            "Reacquisition reads the remote edit and matches independent geometry");
        Apply(_world.Edit([new(SandboxWorld.LocalEdit, false)]));
        _environment.Move(1, new(-5.5, 2.5, 3.5));
        _environment.Advance(0);
        _environment.Publish();
        Require(active.Acquire().Sample(point) == original.Authored.Sample(point), "E moving source clears its previous contribution");
        _environment.Place(new(4, 1, 9));
        _environment.Advance(0);
        _environment.Publish();
        Require(active.ActiveCount == 3, "E manual placement adds one disturbance");
        _environment.RemoveManual();
        _environment.Advance(0);
        _environment.Publish();
        Require(active.ActiveCount == 2, "E manual removal removes one disturbance");
        _environment.Advance(18);
        _environment.Publish();
        _environment.Advance(.05);
        Require(active.ActiveCount == 0 && active.DisturbanceCount == 0 && active.RepresentedCells == 0 && active.Acquire().DynamicOwners == 0 &&
                _environment.LastStep == default && original.Sample(point) == velocity,
            "E retirement clears dynamic backing and idle processing while old observations remain valid");
        return checks;

        void CheckEdit(GridPoint cell, int rebuilt, string label)
        {
            var neighbors = SandboxWorld.Faces.Select(d => SandboxWorld.RegionOf(SandboxWorld.Add(cell, d)))
                .Append(SandboxWorld.RegionOf(cell)).Distinct().ToArray();
            var before = _world.View;
            AimBlock(cell, true);
            Require(_meshWork.Regions == rebuilt && _world.View.GetCell(cell) == PointOccupancy.Occupied &&
                before.GetCell(cell) == PointOccupancy.Empty && MatchesDemand() &&
                neighbors.All(key => ReferenceFaces(key) == MeshFaces(key)) && ReferenceEquals(mesh, _terrain.MeshOf(untouched)),
                $"{label} placement rebuilds {rebuilt} region(s), matches face oracle and retains untouched mesh");
            AimBlock(cell, false);
            Require(_meshWork.Regions == rebuilt && _world.View.GetCell(cell) == PointOccupancy.Empty &&
                neighbors.All(key => ReferenceFaces(key) == MeshFaces(key)) && ReferenceEquals(mesh, _terrain.MeshOf(untouched)),
                $"{label} removal rebuilds {rebuilt} region(s) and restores neighboring faces");
        }

        void Require(bool condition, string name)
        {
            Check(condition, name);
            checks.Add(name);
        }
    }

    private bool MatchesDemand()
    {
        var camera = _camera.Position;
        int demanded = 0, prepared = 0;
        foreach (var key in _world.Regions())
        {
            if (Math.Abs(key.X / 8 - Math.Floor(camera.X / 8)) > 7 ||
                Math.Abs(key.Y / 8 - Math.Floor(camera.Y / 8)) > 4 ||
                Math.Abs(key.Z / 8 - Math.Floor(camera.Z / 8)) > 7) continue;
            demanded++;
            int faces = ReferenceFaces(key);
            if (faces != MeshFaces(key)) return false;
            if (faces > 0) prepared++;
        }
        return _terrain.Demanded == demanded && _terrain.VisibleRegions == prepared;
    }

    private int MeshFaces(GridPoint region) => _terrain.MeshOf(region) is ArrayMesh mesh ? mesh.SurfaceGetArrayIndexLen(0) / 6 : 0;

    private int ReferenceFaces(GridPoint region)
    {
        var view = _world.View;
        int result = 0;
        for (int z = 0; z < 8; z++)
        for (int y = 0; y < 8; y++)
        for (int x = 0; x < 8; x++)
        {
            var p = new GridPoint(region.X + x, region.Y + y, region.Z + z);
            if (view.GetCell(p) != PointOccupancy.Occupied) continue;
            foreach (var face in SandboxWorld.Faces)
            {
                var q = SandboxWorld.Add(p, face);
                if (!_world.Contains(q) || view.GetCell(q) == PointOccupancy.Empty) result++;
            }
        }
        return result;
    }

    private async Task VerifyRendered(List<string> checks)
    {
        Check(DisplayServer.GetName() != "headless", "Graphical display server is required for capture");
        string directory = Path.GetFullPath(Option("--sandbox-captures") ?? "artifacts/sandbox-captures");
        Directory.CreateDirectory(directory);
        ResetWorld();
        _windToggle.ButtonPressed = _flowToggle.ButtonPressed = false;
        await Capture("01-world.png");

        // Enter the same Godot input path used by a player, then inspect the resulting authoritative edits.
        var center = new Vector3(4.5f, 1.5f, 9.5f);
        ViewFrom(center + new Vector3(0, 7, 0), center - new Vector3(0, .5f, .001f));
        SendMouse(MouseButton.Left);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(Input.MouseMode == Input.MouseModeEnum.Captured, "Godot input captures free-flight mouse");
        var rotation = _camera.Rotation;
        Input.ParseInputEvent(new InputEventMouseMotion { ScreenRelative = new(30, -17) });
        Input.FlushBufferedEvents();
        Check(_camera.Rotation != rotation, "Godot mouse motion rotates the camera");
        var position = _camera.Position;
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.D, Pressed = true });
        Input.FlushBufferedEvents();
        for (int i = 0; i < 3; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.D, Pressed = false });
        Input.FlushBufferedEvents();
        Check(_camera.Position != position, "Godot keyboard movement advances the camera");
        ViewFrom(center + new Vector3(0, 7, 0), center - new Vector3(0, .5f, .001f));
        SendMouse(MouseButton.Right);
        Check(_world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Occupied, "Godot secondary click places a block");
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Check(_editLatency > 0, "Rendered edit reaches FramePostDraw");
        SendMouse(MouseButton.Left);
        Check(_world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Empty, "Godot primary click removes a block");
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Pressed = true });
        Input.FlushBufferedEvents();
        Check(Input.MouseMode == Input.MouseModeEnum.Visible, "Godot Escape releases capture");
        checks.Add("Rendered Godot input captures mouse, navigates, places, presents and removes a block");

        AimBlock(SandboxWorld.LocalEdit, true);
        var edited = _world.View;
        var heldMesh = _terrain.MeshOf(SandboxWorld.RegionOf(SandboxWorld.LocalEdit));
        ViewFrom(new(40, 18, 40), new(4, 1, 9));
        Check(_meshWork.Left > 0 && _meshWork.Retired > 0 && MatchesDemand(), "Crossing retires the outgoing strip");
        await Capture("05-moving.png");
        ViewFrom(new(24, 58, 29), new(-4, 0, -1));
        Check(_terrain.VisibleRegions == 0 && !GodotObject.IsInstanceValid(heldMesh), "Empty destination releases meshes");
        await Capture("06-empty.png");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(GetNode<Node3D>("OccupancyMeshes").GetChildCount() == 0, "Retired nodes leave the scene tree");
        ViewFrom(new(10, 6, 16), new(4.5f, 1.5f, 9.5f));
        Check(_world.View.Revision == edited.Revision && _world.View.GetCell(SandboxWorld.LocalEdit) == PointOccupancy.Occupied &&
            MatchesDemand() && GetNode<Node3D>("OccupancyMeshes").GetChildCount() == _terrain.VisibleRegions,
            "Reacquisition restores the edited block and exactly one node per prepared region");
        await Capture("07-return.png");
        checks.Add("Rendered movement, retirement and reacquisition restore edited content");
        AimBlock(SandboxWorld.LocalEdit, false);
        ChangeDoor(false);
        ViewFrom(new(-22, 3.5f, -1.4f), new(-12, 2.5f, -1.4f));
        RefreshPick();
        await Capture("02-open-door.png");
        ViewFrom(new(-22, 8.3f, 12), new(-8, 1, -1));
        _windToggle.ButtonPressed = _flowToggle.ButtonPressed = true;
        TogglePause();
        await ToSignal(GetTree().CreateTimer(1.4), SceneTreeTimer.SignalName.Timeout);
        await Capture("03-flow-diagnostics.png");
        ViewFrom(new(.5f, -3.6f, 11.8f), new(.5f, -2.5f, 20));
        await Capture("04-basement.png");
        checks.Add("Graphical host saved world, opened doorway, flow and basement captures");
        if (GetParent() is LatticeViewer lab)
        {
            long revision = _world.View.Revision;
            BackToLaboratories?.Invoke();
            Check(lab.Visible && !Visible, "Returning to laboratories hides Sandbox");
            lab.OpenSandbox();
            Check(!lab.Visible && Visible && _world.View.Revision == revision && _doorBlocks == 0,
                "Reopening Sandbox retains the edited world");
            checks.Add("Laboratory switch preserves edits and occupancy revision");
        }

        async Task Capture(string name)
        {
            RefreshPick();
            UpdateHud(GetProcessDeltaTime());
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            Check(image.GetWidth() >= 1080 && image.GetHeight() >= 800 && image.SavePng(Path.Combine(directory, name)) == Error.Ok,
                $"Capture {name}");
        }

        void SendMouse(MouseButton button)
        {
            var pos = GetViewport().GetVisibleRect().Size * new Vector2(.5f, .8f);
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Position = pos, Pressed = true });
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Position = pos, Pressed = false });
            Input.FlushBufferedEvents();
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }
}
