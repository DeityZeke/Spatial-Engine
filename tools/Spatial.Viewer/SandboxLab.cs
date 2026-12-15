using System.Diagnostics;
using Godot;
using SpatialLab;

public partial class SandboxLab : Node3D
{
    private static readonly Color Ink = new("#edf5f3"), Muted = new("#a7bebd"), Teal = new("#74e6ed"), Amber = new("#ffbc65");
    private static readonly string[] Arguments = OS.GetCmdlineUserArgs();
    private SandboxSize _size;
    private SandboxWorld _world = null!;
    private SandboxTerrain _terrain = null!;
    private SandboxEnvironment _environment = null!;
    private Node3D _effects = null!;
    private Camera3D _camera = null!;
    private CanvasLayer _hud = null!;
    private MeshInstance3D _selection = null!, _regionOverlay = null!, _sourceOverlay = null!;
    private Label _diagnostics = null!, _target = null!, _instructions = null!, _crosshair = null!;
    private Button _pauseButton = null!, _doorButton = null!;
    private CheckButton _windToggle = null!, _flowToggle = null!;
    private SandboxPick _pick;
    private SandboxMeshWork _meshWork;
    private CheckButton _shelterToggle = null!;
    private int _doorBlocks = 6;
    private bool _paused, _regions, _windOn = true, _flowOn = true;
    private bool DoorClosed => _doorBlocks == 6;
    private double _advanceHz = 20, _publishHz = 12;
    private const double ConsumerHz = 30, Reach = 32;
    private double _advanceTime, _publishTime, _consumerTime, _hudTime;
    private long _queries, _selectionTicks, _lastUpdate, _lastPublish, _editLatency;
    public Action? BackToLaboratories { get; set; }

    public override void _Ready()
    {
        try
        {
            _expanded = Arguments.Contains("--sandbox-expanded");
            _terrainOnly = Arguments.Contains("--sandbox-terrain");
            _backend = Option("--sandbox-occupancy") ?? "compact";
            if (_backend is "mutable" or "published" && (!_expanded || !_terrainOnly || Option("--sandbox-ray-capture") is not null))
                throw new ArgumentException("Dictionary controls require expanded terrain-only mode without wind ray capture.");
            if (_expanded && _backend is not ("compact" or "mutable" or "published"))
                throw new ArgumentException("Use compact, mutable or published for expanded terrain.");
            _size = ParseSize(Option("--sandbox-size") ?? "64x32x64");
        }
        catch (Exception error) when (error is ArgumentException or FormatException or OverflowException)
        {
            ProcessMode = ProcessModeEnum.Disabled;
            GD.PushError(error.Message);
            GetTree().Quit(1);
            return;
        }
        var landscape = new Node3D { Name = "OccupancyMeshes" };
        AddChild(landscape);
        _terrain = new(landscape);
        _effects = new() { Name = "EnvironmentOverlays" };
        AddChild(_effects);
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("#869da5"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("#dbe5ec"),
                AmbientLightEnergy = .6f
            }
        });
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-62, -28, 0), LightEnergy = .65f, LightColor = new("#ffe0b8"),
            ShadowEnabled = true, DirectionalShadowMaxDistance = 110
        });
        _camera = new Camera3D { Current = true, Near = .09f, Far = 240, Fov = 67 };
        AddChild(_camera);
        _camera.AddChild(new OmniLight3D { OmniRange = 10, LightEnergy = .44f, LightColor = new("#fff0da") });
        _selection = Wire("Selection");
        _regionOverlay = Wire("RenderRegions");
        _sourceOverlay = Wire("ActiveInfluence");
        BuildHud();
        ResetWorld();
        RenderingServer.FramePostDraw += Presented;
        StartAutomation();
    }

    public override void _ExitTree()
    {
        if (_camera is not null) RenderingServer.FramePostDraw -= Presented;
        _diagnostic?.Dispose();
        _runtime?.Dispose();
        _replayTimer?.Dispose();
        _process.Dispose();
        if (Input.MouseMode == Input.MouseModeEnum.Captured) Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    public void SetOpen(bool open)
    {
        Visible = open;
        _hud.Visible = open;
        _camera.Current = open;
        ProcessMode = open ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
        if (!open) CaptureMouse(false);
    }

    private void ResetWorld()
    {
        long now = Stopwatch.GetTimestamp();
        _terrain.Clear();
        _destination = 0;
        _destinations.Select(0);
        _destinations.Visible = _expanded;
        _fixture.Text = _expanded ? "Reset to original" : "New expanded world";
        _world = _expanded ? new(1000, _backend, SandboxExpanded.Generate(true, 8192)) : new(_size, Option("--sandbox-occupancy") switch
        {
            "w1" => WsvtLayout.Contiguous, "w2" => WsvtLayout.Paged, null or "compact" => null,
            _ => throw new ArgumentException("Use compact, w1 or w2 for --sandbox-occupancy.")
        });
        _constructionTicks = Stopwatch.GetTimestamp() - now;
        _camera.LookAtFromPosition(new(24, 20, 29), new(-4, 0, -1), Vector3.Up);
        _meshWork = _terrain.Refresh(_world, _camera.Position);
        _initialMesh = _meshWork;
        _environment?.Clear();
        _environment = new(_effects, _world, Option("--sandbox-run") == "stress-held" ? 8 : 0,
            Option("--sandbox-ray-capture") is null ? null : RecordOccupancyRays, _terrainOnly);
        _environment.Responsive = !_terrainOnly && _shelterToggle.ButtonPressed;
        _environment.WindVisible = !_terrainOnly && _windOn;
        _environment.FlowVisible = !_terrainOnly && _flowOn;
        if (!_terrainOnly)
        {
            if (Option("--sandbox-run") is not ("stress-current" or "stress-held")) _environment.StartDemo();
            _environment.Advance(0);
            _environment.Publish();
            UpdateSources();
        }
        UpdateDoor(6);
        _advanceTime = _publishTime = _consumerTime = 0;
        UpdateRegionOverlay();
        RefreshPick();
        UpdateHud(0);
    }

    public override void _Process(double delta)
    {
        long started = Stopwatch.GetTimestamp();
        ReplayFrame();
        if (Input.MouseMode == Input.MouseModeEnum.Captured) Fly(delta);
        long phase = Stopwatch.GetTimestamp();
        RefreshPick();
        long ray = Stopwatch.GetTimestamp() - phase;
        long update = 0, publish = 0, consumer = 0;
        if (!_paused && !_terrainOnly)
        {
            int steps = Due(ref _advanceTime, delta, _advanceHz);
            for (int i = 0; i < steps; i++) update += AdvanceOnce();
            steps = Due(ref _publishTime, delta, _publishHz);
            for (int i = 0; i < steps; i++) publish += PublishOnce();
            steps = Due(ref _consumerTime, delta, ConsumerHz);
            for (int i = 0; i < steps; i++)
            {
                phase = Stopwatch.GetTimestamp();
                _environment.Consume(1 / ConsumerHz);
                long finished = Stopwatch.GetTimestamp();
                consumer += finished - phase;
                if (_measuring && !_retired && _run == "ordinary")
                    _batches.Add(new(_stage, Ms(phase - _runStart), Ms(finished - phase), Ms(_environment.LastSampleTicks),
                        Ms(_environment.LastIntegrationTicks), Ms(_environment.LastPresentationTicks),
                        _environment.FlowQueries, _environment.Unresolved));
            }
        }
        long hud = 0;
        _hudTime += delta;
        if (_hudTime >= .25)
        {
            phase = Stopwatch.GetTimestamp();
            _hudTime = 0;
            UpdateHud(delta);
            hud = Stopwatch.GetTimestamp() - phase;
        }
        RecordFrame(started, delta, ray, update, publish, consumer, hud);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Echo: false } key)
        {
            switch (key.PhysicalKeycode)
            {
                case Key.Escape: CaptureMouse(false); break;
                case Key.F when !_terrainOnly: PlaceDisturbance(); break;
                case Key.G when !_terrainOnly: MoveDisturbance(); break;
                case Key.X when !_terrainOnly: _environment.RemoveManual(); break;
                case Key.B: ChangeDoor(!DoorClosed); break;
                case Key.P: TogglePause(); break;
                case Key.R: ResetWorld(); break;
            }
        }
        if (e is InputEventMouseButton { Pressed: true } button && button.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            if (Input.MouseMode != Input.MouseModeEnum.Captured)
            {
                if (button.ButtonIndex == MouseButton.Left) CaptureMouse(true);
                return;
            }
            EditFromAim(button.ButtonIndex == MouseButton.Right);
        }
        if (e is InputEventMouseMotion motion && Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            var rotation = _camera.Rotation;
            rotation.Y -= motion.ScreenRelative.X * .0024f;
            rotation.X = Mathf.Clamp(rotation.X - motion.ScreenRelative.Y * .0024f, -1.54f, 1.54f);
            _camera.Rotation = rotation;
        }
    }

    private void Fly(double delta)
    {
        var basis = _camera.GlobalBasis;
        var movement = basis.Z * (Down(Key.S) - Down(Key.W)) + basis.X * (Down(Key.D) - Down(Key.A)) +
            Vector3.Up * (Down(Key.Space) - Down(Key.Ctrl));
        if (movement == Vector3.Zero) return;
        var next = _camera.Position + movement.Normalized() * (float)(delta * (Down(Key.Shift) != 0 ? 20 : 8));
        var min = SandboxTerrain.Position(_world.Bounds.Min) - new Vector3(16, 12, 16);
        var max = SandboxTerrain.Position(_world.Bounds.Max) + new Vector3(16, 35, 16);
        _camera.Position = next.Clamp(min, max);
        RefreshTerrain();
        static int Down(Key key) => Input.IsPhysicalKeyPressed(key) ? 1 : 0;
    }

    private void CaptureMouse(bool captured)
    {
        Input.MouseMode = captured ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        _instructions.Text = captured ? "Esc releases mouse · LMB remove · RMB place" : "Click the world to fly · editing uses the center reticle";
        _crosshair.Modulate = captured ? Ink : Muted;
    }

    private void RefreshPick()
    {
        var facing = -_camera.GlobalBasis.Z;
        var pos = _camera.GlobalPosition;
        var prior = _pick;
        long start = Stopwatch.GetTimestamp();
        VoxelRay ray = new(new(pos.X, pos.Y, pos.Z), new(facing.X, facing.Y, facing.Z), Reach);
        _pick = _rayInputs is null ? _world.Pick(ray) : SandboxWorld.Pick(RecordOccupancyRays(_world.View), _world.Bounds, ray);
        _selectionTicks += Stopwatch.GetTimestamp() - start;
        _queries++;
        if (_studyActive) return;
        if (prior == _pick && _selection.Mesh is not null) return;
        var mesh = (ImmediateMesh)_selection.Mesh!;
        mesh.ClearSurfaces();
        if (_pick.Hit is not { } hit) return;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, LineMaterial());
        Box(mesh, SandboxTerrain.Position(hit) - Vector3.One * .012f, 1.024f, Amber);
        if (_pick.Placement is { } build)
            Box(mesh, SandboxTerrain.Position(build) + Vector3.One * .022f, .956f, Teal);
        mesh.SurfaceEnd();
    }

    private void EditFromAim(bool occupied)
    {
        RefreshPick();
        if ((occupied ? _pick.Placement : _pick.Hit) is not { } cell) return;
        var edit = _world.Edit([new(cell, occupied)]);
        Apply(edit);
        if (edit.Changed > 0 && SandboxWorld.DoorCell(cell)) UpdateDoor(_doorBlocks + (occupied ? 1 : -1));
    }

    private void ChangeDoor(bool closed)
    {
        Apply(_world.Door(closed));
        UpdateDoor(closed ? 6 : 0);
    }

    private void UpdateDoor(int blocks)
    {
        _doorBlocks = blocks;
        _doorButton.Text = DoorClosed ? "Open doorway" : "Close doorway";
    }

    private void Apply(SandboxEditResult edit)
    {
        if (edit.Changed == 0) return;
        if (_studyActive)
        {
            _studyEdits++;
            _world.ClearDirty();
            return;
        }
        long start = Stopwatch.GetTimestamp();
        if (!_terrainOnly) _environment.UpdateOccupancy(_world.View);
        long windBinding = _terrainOnly ? 0 : Stopwatch.GetTimestamp() - start;
        RefreshTerrain();
        RecordEdit(edit, windBinding);
    }

    private void PlaceDisturbance()
    {
        RefreshPick();
        if (_pick.Placement is { } cell) _environment.Place(cell);
    }

    private void MoveDisturbance()
    {
        RefreshPick();
        if (_pick.Placement is { } cell) _environment.Move(10, new(cell.X + .5, cell.Y + .5, cell.Z + .5));
    }

    private long AdvanceOnce()
    {
        var work = _diagnostic?.Work;
        long start = Stopwatch.GetTimestamp();
        long allocated = work is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        _environment.Advance(1 / _advanceHz, work);
        _lastUpdate = Stopwatch.GetTimestamp() - start;
        if (work is not null) _diagnostic!.WriterAllocation(true, GC.GetAllocatedBytesForCurrentThread() - allocated);
        RecordService(true, start, _lastUpdate);
        return _lastUpdate;
    }

    private long PublishOnce()
    {
        var work = _diagnostic?.Work;
        long start = Stopwatch.GetTimestamp();
        long allocated = work is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        _environment.Publish(work);
        _lastPublish = Stopwatch.GetTimestamp() - start;
        if (work is not null) _diagnostic!.WriterAllocation(false, GC.GetAllocatedBytesForCurrentThread() - allocated);
        RecordService(false, start, _lastPublish);
        if (_environment.LastPublication.Changed) UpdateSources();
        return _lastPublish;
    }

    private static int Due(ref double accumulator, double delta, double hz)
    {
        accumulator += delta * hz;
        int due = (int)(accumulator + 1e-9);
        accumulator = Math.Max(0, accumulator - due);
        return Math.Min(due, 3);
    }

    private void ViewFrom(Vector3 position, Vector3 target)
    {
        _camera.LookAtFromPosition(position, target, Vector3.Up);
        RefreshTerrain();
    }

    private void RefreshTerrain()
    {
        if (_studyActive) return;
        var work = _terrain.Refresh(_world, _camera.Position);
        if (work.Started == 0) return;
        _meshWork = work;
        if (_measuring) _refreshes.Add(new(_stage, Ms(work.Started - _runStart), work));
        if (_regions) UpdateRegionOverlay();
    }

    private void TogglePause()
    {
        _paused = !_paused;
        _pauseButton.Text = _paused ? "Resume" : "Pause";
    }

    private void SingleStep()
    {
        if (!_paused) TogglePause();
        AdvanceOnce();
        PublishOnce();
        _environment.Consume(1 / ConsumerHz);
        UpdateHud(0);
    }

    private void BuildHud()
    {
        _hud = new CanvasLayer();
        AddChild(_hud);
        var header = Panel(new(22, 22), new(0, 0));
        header.AddChild(LabelFor("SpatialLab / Sandbox", 25, Ink));
        _instructions = LabelFor("Click the world to fly · editing uses the center reticle", 14, Muted);
        header.AddChild(_instructions);
        header.AddChild(LabelFor("WASD move · Space / Ctrl rise / descend · Shift boost", 13, Muted));
        _fixture = ButtonFor("", () => { _expanded = !_expanded; ResetWorld(); });
        _fixture.Visible = !_terrainOnly && _backend == "compact";
        _destinations = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var site in SandboxExpanded.Destinations) _destinations.AddItem(site);
        _destinations.ItemSelected += index => Visit((int)index);
        Row(header, _fixture, _destinations, ButtonFor("Go", () => Visit(_destinations.Selected)));
        _location = LabelFor("", 13, Teal);
        header.AddChild(_location);
        var footer = Panel(new(22, -93), new(0, 1));
        _target = LabelFor("", 15, Ink);
        footer.AddChild(_target);
        footer.AddChild(LabelFor("Amber selected block   /   Cyan placement face", 12, Muted));

        _crosshair = LabelFor("+", 23, Muted);
        _hud.AddChild(_crosshair);
        _crosshair.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.Center);
        _crosshair.OffsetLeft = -12;
        _crosshair.OffsetRight = 12;
        _crosshair.OffsetTop = -16;
        _crosshair.HorizontalAlignment = HorizontalAlignment.Center;
        _crosshair.MouseFilter = Control.MouseFilterEnum.Ignore;

        var sidebar = Panel(new(-356, 22), new(1, 0));
        sidebar.CustomMinimumSize = new(285, 0);
        sidebar.AddChild(LabelFor("Environment", 19, Ink));
        sidebar.AddChild(LabelFor("Prevailing + shelter + steering", 14, Teal));
        sidebar.AddChild(LabelFor("Authored flow + active disturbances", 14, Amber));
        _windToggle = Toggle("Wind", true, on => _environment.WindVisible = _windOn = on);
        _flowToggle = Toggle("Active flow", true, on => { _environment.FlowVisible = _flowOn = on; UpdateSources(); });
        Row(sidebar, _windToggle, _flowToggle);
        _shelterToggle = Toggle("Shelter active flow", Arguments.Contains("--sandbox-responsive"), on =>
        {
            _environment.Responsive = on;
            UpdateHud(0);
        });
        Row(sidebar, _shelterToggle);
        Row(sidebar, ButtonFor("Disturb (F)", PlaceDisturbance), ButtonFor("Move (G)", MoveDisturbance),
            ButtonFor("Remove (X)", () => _environment.RemoveManual()));
        _pauseButton = ButtonFor("Pause", TogglePause);
        Row(sidebar, _pauseButton, ButtonFor("Step", SingleStep), ButtonFor("Publish", () => PublishOnce()));
        Row(sidebar, Rate("Update Hz", 20, value => _advanceHz = value), Rate("Publish Hz", 12, value => _publishHz = value));
        if (_terrainOnly)
        {
            foreach (var child in sidebar.GetChildren()) ((Control)child).Hide();
            sidebar.AddChild(LabelFor($"Terrain only · {_backend}", 18, Ink));
        }
        _doorButton = ButtonFor("Open doorway", () => ChangeDoor(!DoorClosed));
        Row(sidebar, _doorButton, ButtonFor("Reset", ResetWorld));
        Row(sidebar, Toggle("Region bounds", false, on => { _regions = on; UpdateRegionOverlay(); }));
        sidebar.AddChild(new HSeparator());
        sidebar.AddChild(LabelFor("Live diagnostics", 19, Ink));
        _diagnostics = LabelFor("", 13, Muted);
        sidebar.AddChild(_diagnostics);
        if (BackToLaboratories is not null) sidebar.AddChild(ButtonFor("Back to laboratories", () => BackToLaboratories?.Invoke()));
    }

    private VBoxContainer Panel(Vector2 offset, Vector2 anchor)
    {
        var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new(.037f, .082f, .101f, .96f), BorderColor = new("#35545b"),
            BorderWidthBottom = 1, BorderWidthTop = 1, BorderWidthLeft = 1, BorderWidthRight = 1,
            CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8, CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8,
            ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 12, ContentMarginBottom = 12
        });
        _hud.AddChild(panel);
        panel.AnchorLeft = panel.AnchorRight = anchor.X;
        panel.AnchorTop = panel.AnchorBottom = anchor.Y;
        panel.OffsetLeft = panel.OffsetRight = offset.X;
        panel.OffsetTop = panel.OffsetBottom = offset.Y;
        var entries = new VBoxContainer();
        entries.AddThemeConstantOverride("separation", 6);
        panel.AddChild(entries);
        return entries;
    }

    private static Label LabelFor(string text, int size, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeFontSizeOverride("font_size", size);
        return label;
    }

    private static void Row(VBoxContainer parent, params Control[] controls)
    {
        var row = new HBoxContainer();
        parent.AddChild(row);
        foreach (var control in controls) row.AddChild(control);
    }

    private static Button ButtonFor(string text, Action action)
    {
        var button = new Button { Text = text, FocusMode = Control.FocusModeEnum.None };
        button.Pressed += action;
        return button;
    }

    private static CheckButton Toggle(string text, bool initial, Action<bool> action)
    {
        var toggle = new CheckButton { Text = text, ButtonPressed = initial, FocusMode = Control.FocusModeEnum.None };
        toggle.Toggled += on => action(on);
        return toggle;
    }

    private VBoxContainer Rate(string text, int initial, Action<double> action)
    {
        var parent = new VBoxContainer { CustomMinimumSize = new(130, 0) };
        parent.AddChild(LabelFor(text, 12, Muted));
        var rate = new SpinBox { MinValue = 1, MaxValue = 60, Value = initial, Step = 1 };
        rate.ValueChanged += value => action(value);
        parent.AddChild(rate);
        return parent;
    }

    private void UpdateHud(double delta)
    {
        var flow = _environment.Active;
        string hit = _pick.Hit is { } p ? $"{p.X}, {p.Y}, {p.Z}" : _pick.Proof.ToString();
        string door = _doorBlocks switch { 0 => "Door open", 6 => "Door closed", _ => "Door partly open" };
        _target.Text = $"Target  {hit}   ·   {door}";
        var pos = _camera.Position;
        _location.Text = (_expanded ? $"1,024,000 × 256,000 × 1,024,000 m · {SandboxExpanded.Destinations[_destination]}" :
            $"{_size.Width} × {_size.Height} × {_size.Depth} m · Original") + $"\nX {pos.X:F2}    Y {pos.Y:F2}    Z {pos.Z:F2}";
        _diagnostics.Text = $"{_world.Occupied:N0} occupied · revision {_world.Read.Revision}\n" +
            $"{_terrain.Demanded} demanded · {_terrain.VisibleRegions} meshes · {_terrain.Faces * 2:N0} triangles\n" +
            $"{_meshWork.Entered} in · {_meshWork.Left} out · {_meshWork.Retired} meshes retired\n" +
            $"{_meshWork.Regions} checked · {Ms(_meshWork.Finished - _meshWork.Started):F2} ms last refresh\n" +
            $"{_queries:N0} aim rays · {_environment.WindRays:N0} wind rays\n" +
            $"{flow.ActiveCount} active · {flow.RepresentedCells} dynamic cells\n" +
            $"{flow.Acquire().DynamicOwners} owners · {_environment.Publications:N0} flow publishes\n" +
            $"{_environment.DoorWind.Shelter.Multiplier:P0} doorway wind multiplier\n" +
            FlowReadout() +
            $"{Ms(_lastUpdate):F2} / {Ms(_lastPublish):F2} ms step / publish\n" +
            $"{delta * 1000:F1} ms frame · {Ms(_editLatency):F1} ms last visible edit\n" +
            $"{GC.GetTotalAllocatedBytes(false) / 1048576.0:F1} MiB allocated since host start";
    }

    private static readonly DomainPoint DoorLeft = new(-12.5, 2.5, -1.5), DoorRight = new(-12.5, 2.5, -.5);

    private string FlowReadout()
    {
        if (_terrainOnly) return "";
        var view = _environment.AcquireResponse();
        string Read(DomainPoint position)
        {
            var result = _environment.Responsive ? view.Sample(position) : new SpatialLab.Flow.FlowSample(view.Flow.Sample(position), true);
            return result.Resolved ? $"{result.Velocity.X:F1}, {result.Velocity.Z:F1}" : "unknown";
        }
        return $"Amber {(_environment.Responsive ? "sheltered" : "original")} · flow {view.Flow.Revision}\n" +
            $"Door X,Z   {Read(DoorLeft)}   |   {Read(DoorRight)}\n" +
            $"{_environment.FlowQueries:N0} tracer rays · {_environment.Unresolved} unresolved\n";
    }

    private void UpdateRegionOverlay()
    {
        var mesh = (ImmediateMesh)_regionOverlay.Mesh;
        mesh.ClearSurfaces();
        if (!_regions || _terrain.VisibleRegions == 0) return;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, LineMaterial());
        foreach (var region in _terrain.PreparedKeys) Box(mesh, SandboxTerrain.Position(region), 8, new("#76d2db"));
        mesh.SurfaceEnd();
    }

    private CellAddress? _demoMarker, _manualMarker;
    private void UpdateSources()
    {
        CellAddress? demo = _flowOn && _environment.Active.TryGetDisturbance(1, out var seed) ? seed.Cell : null;
        CellAddress? manual = _flowOn && _environment.Active.TryGetDisturbance(10, out var added) ? added.Cell : null;
        if (demo == _demoMarker && manual == _manualMarker) return;
        (_demoMarker, _manualMarker) = (demo, manual);
        var mesh = (ImmediateMesh)_sourceOverlay.Mesh!;
        mesh.ClearSurfaces();
        if (demo is null && manual is null) return;
        mesh.SurfaceBegin(Mesh.PrimitiveType.Lines, LineMaterial());
        if (demo is { } d) Outline(d);
        if (manual is { } m) Outline(m);
        mesh.SurfaceEnd();

        void Outline(CellAddress address)
        {
            var bounds = _world.Lattice.GetFinestBounds(address);
            Box(mesh, SandboxTerrain.Position(bounds.Min) + Vector3.One * .03f, bounds.Max.X - bounds.Min.X - .06f, Amber);
        }
    }

    private MeshInstance3D Wire(string name)
    {
        var item = new MeshInstance3D { Name = name, Mesh = new ImmediateMesh(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(item);
        return item;
    }

    private StandardMaterial3D? _lineMaterial;
    private StandardMaterial3D LineMaterial() => _lineMaterial ??= new()
    {
        VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
    };

    private static void Box(ImmediateMesh mesh, Vector3 min, float edge, Color color)
    {
        for (int i = 0; i < 8; i++)
        for (int axis = 0; axis < 3; axis++)
        {
            int mask = 1 << axis;
            if ((i & mask) != 0) continue;
            mesh.SurfaceSetColor(color);
            mesh.SurfaceAddVertex(Corner(i));
            mesh.SurfaceAddVertex(Corner(i | mask));
        }
        Vector3 Corner(int c) => min + new Vector3(c & 1, (c >> 1) & 1, (c >> 2) & 1) * edge;
    }

    private static string? Option(string name) => Arguments.FirstOrDefault(value => value.StartsWith(name + "=", StringComparison.Ordinal))?[(name.Length + 1)..];
    private static SandboxSize ParseSize(string value)
    {
        var dimensions = value.Split('x');
        if (dimensions.Length != 3) throw new ArgumentException("Use --sandbox-size=WIDTHxHEIGHTxDEPTH.");
        var size = new SandboxSize(int.Parse(dimensions[0]), int.Parse(dimensions[1]), int.Parse(dimensions[2]));
        size.Validate();
        return size;
    }

    private static double Ms(long ticks) => ticks * 1_000.0 / Stopwatch.Frequency;
}
