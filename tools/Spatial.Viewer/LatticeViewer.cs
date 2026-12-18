using System.Globalization;
using Godot;
using SpatialLab;

public partial class LatticeViewer : Control
{
    private static readonly Color Background = new("#111624");
    private static readonly Color Panel = new("#1B2334");
    private static readonly Color Text = new("#F0F4FC");
    private static readonly Color Muted = new("#ACB9D1");
    private static readonly Color Empty = new("#273249");
    private static readonly Color Filled = new("#245E63");
    private static readonly Color Accent = new("#74DFCC");

    private readonly DomainLattice _lattice = KickoffFixture.CreateLattice();
    private SpatialBlock64 _block = KickoffFixture.CreateBlock();
    private readonly Button[] _cells = new Button[16];
    private readonly GridPoint _blockMin = KickoffFixture.BlockMin;
    private SpinBox _depth = null!;
    private SpinBox _slice = null!;
    private Label _address = null!;
    private Label _bounds = null!;
    private Label _sample = null!;
    private Label _sliceInfo = null!;
    private Label _maskSummary = null!;
    private Button _toggle = null!;
    private RayLab _rayLab = null!;
    private DoorLab _doorLab = null!;
    private ScenarioLab _scenarioLab = null!;
    private UniformLab _uniformLab = null!;
    private WindLab? _windLab;
    private WindShelterLab? _shelterLab;
    private Control? _windPage;
    private Control? _shelterPage;
    private Control? _activeFlowPage;
    private ActiveFlowLab? _activeFlowLab;
    private ThermalLab? _thermal;
    private SandboxLab? _sandbox;
    private int _x;
    private int _z;

    public override void _Process(double delta)
    {
        _thermal?.Frame(delta);
        if (_windPage?.IsVisibleInTree() == true)
            _windLab?.Frame(delta);
        if (_shelterPage?.IsVisibleInTree() == true)
            _shelterLab?.Frame(delta);
        if (_activeFlowPage?.IsVisibleInTree() == true)
            _activeFlowLab?.Frame(delta);
    }

    public override void _Ready()
    {
        var background = new ColorRect { Color = Background, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background);
        background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var margin = new MarginContainer();
        AddChild(margin);
        margin.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        SetMargins(margin, 28);
        var page = new VBoxContainer();
        page.AddThemeConstantOverride("separation", 14);
        margin.AddChild(page);
        var heading=new HBoxContainer();
        page.AddChild(heading);
        heading.AddChild(MakeLabel("SpatialLab", 34, Text));
        heading.AddThemeConstantOverride("separation", 14);
        heading.AddChild(MakeLabel("Occupancy and traversal", 17, Muted));
        heading.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var thermalButton = new Button { Text = "Thermal" };
        var sandboxButton = new Button { Text = "Sandbox" };
        sandboxButton.Pressed += OpenSandbox;
        heading.AddChild(sandboxButton);
        heading.AddChild(thermalButton);
        var smoke = new Button { Text = "Smoke" };
        smoke.Pressed += OpenSmoke;
        heading.AddChild(smoke);

        void Menu(string title, params (string Name, Action Run)[] entries)
        {
            var menu = new MenuButton { Text = title, SwitchOnHover = true };
            heading.AddChild(menu);
            var popup = menu.GetPopup();
            for (int i = 0; i < entries.Length; i++)
                popup.AddItem(entries[i].Name, i);
            popup.IdPressed += id => entries[id].Run();
        }

        // Keep the current scene and all historical switches intact. Separate labs own their windows.
        void Launch(string scene)
        {
            var root = ProjectSettings.GlobalizePath("res://").TrimEnd('/', '\\');
            if (OS.CreateProcess(OS.GetExecutablePath(), new[] { "--path", root, "res://" + scene + ".tscn" }) < 0)
                GD.PushError($"Cannot launch {scene}");
        }

        Menu("Engine", ("Ordinary occupancy", () => Launch("ConsolidationLab")),
            ("Independent modules", () => Launch("ModuleLab")),
            ("Smoke activity", () => Launch("ActivityLab")));
        Menu("Specialists", ("Fine detail", () => Launch("DetailLab")),
            ("Microvoxels", () => Launch("MicroLab")), ("Adaptive chunks", () => Launch("ChunkLab")));
        Menu("Research", ("Advection", OpenAdvection), ("Downstream wind", OpenWind),
            ("Wind recovery", OpenRecovery), ("Ray refinement", OpenRefinement),
            ("Wind scaling", OpenScaling), ("Traversal diagnostics", OpenWeb));
        Menu("History", ("Ordinary prototype", () => Launch("OrdinaryLab")),
            ("Hybrid comparison", () => Launch("HybridLab")));

        var player = ProjectSettings.GlobalizePath("res://../../experiments/HeatRoom/Player").SimplifyPath();
        if (System.IO.File.Exists(System.IO.Path.Combine(player, "project.godot")) &&
            System.IO.File.Exists(System.IO.Path.Combine(player, "../Results/replay.json.gz")))
        {
            var heatRoom = new Button { Text = "HeatRoom replay", TooltipText = "Open the recorded room in a separate window" };
            heading.AddChild(heatRoom);
            heatRoom.Pressed += () =>
            {
                if (OS.CreateProcess(OS.GetExecutablePath(), new[] { "--path", player }) < 0)
                    GD.PushError("Cannot launch HeatRoom playback");
            };
        }

        void OpenSmoke()
        {
            var lab=new SmokeLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenAdvection()
        {
            var lab = new AdvectionLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenWind()
        {
            var lab = new DownstreamLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenRecovery()
        {
            var lab = new WindRecoveryLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenRefinement()
        {
            var lab = new RefinementLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenScaling()
        {
            var lab = new ScalingLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        void OpenWeb()
        {
            var lab=new WindWebLab();
            AddChild(lab);
            lab.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }
        if(OS.GetCmdlineUserArgs().Contains("--smoke")) Callable.From(OpenSmoke).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--advection")) Callable.From(OpenAdvection).CallDeferred();
        if(OS.GetCmdlineUserArgs().Contains("--wind-web")) Callable.From(OpenWeb).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--scaling")) Callable.From(OpenScaling).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--refinement")) Callable.From(OpenRefinement).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--continuity")) Callable.From(OpenRecovery).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--downstream")) Callable.From(OpenWind).CallDeferred();
        if (OS.GetCmdlineUserArgs().Contains("--sandbox")) Callable.From(OpenSandbox).CallDeferred();
        var tabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        page.AddChild(tabs);
        var doorPage = new VBoxContainer { Name = "Door corridor" };
        doorPage.AddThemeConstantOverride("separation", 14);
        tabs.AddChild(doorPage);
        _doorLab = new DoorLab(doorPage);
        var singlePage = new VBoxContainer { Name = "Single block" };
        singlePage.AddThemeConstantOverride("separation", 14);
        tabs.AddChild(singlePage);

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 16);
        singlePage.AddChild(columns);

        var slicePanel = MakePanel(columns, 2);
        slicePanel.AddChild(MakeLabel("XZ slice", 23, Text));
        var sliceControls = new HBoxContainer();
        sliceControls.AddThemeConstantOverride("separation", 14);
        slicePanel.AddChild(sliceControls);
        _slice = AddSpinBox(sliceControls, "Local Y", 3, 0);
        _sliceInfo = MakeLabel("", 14, Muted);
        sliceControls.AddChild(_sliceInfo);

        var grid = new GridContainer { Columns = 4, SizeFlagsVertical = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        slicePanel.AddChild(grid);
        for (int z = 0; z < 4; z++)
        for (int x = 0; x < 4; x++)
        {
            int cellX = x;
            int cellZ = z;
            var button = new Button
            {
                CustomMinimumSize = new Vector2(48, 43),
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ExpandFill
            };
            button.AddThemeFontSizeOverride("font_size", 19);
            button.Pressed += () =>
            {
                _x = cellX;
                _z = cellZ;
                Refresh();
            };
            _cells[z * 4 + x] = button;
            grid.AddChild(button);
        }

        _maskSummary = MakeLabel("", 14, Accent);
        _maskSummary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        slicePanel.AddChild(_maskSummary);
        var edits = new HBoxContainer();
        slicePanel.AddChild(edits);
        _toggle = new Button { Text = "Toggle selected" };
        _toggle.Pressed += ToggleSelected;
        edits.AddChild(_toggle);
        AddEditButton(edits, "Fill", new SpatialBlock64(ulong.MaxValue));
        AddEditButton(edits, "Clear", default);
        AddEditButton(edits, "Reset", KickoffFixture.CreateBlock());

        var spatial = MakePanel(columns, 3);
        spatial.AddChild(MakeLabel("3D traversal", 23, Text));
        var scene = new VoxelSceneView { SizeFlagsVertical = SizeFlags.ExpandFill };
        spatial.AddChild(scene);
        var sceneActions = new HBoxContainer();
        spatial.AddChild(sceneActions);

        var inspector = MakePanel(columns, 2);
        inspector.AddChild(MakeLabel("Cell inspector", 23, Text));
        var depthControls = new HBoxContainer();
        depthControls.AddThemeConstantOverride("separation", 14);
        inspector.AddChild(depthControls);
        _depth = AddSpinBox(depthControls, "Logical depth", _lattice.MaxDepth, _lattice.MaxDepth);

        inspector.AddChild(MakeLabel("Address", 16, Accent));
        _address = MakeLabel("", 16, Text);
        inspector.AddChild(_address);

        inspector.AddChild(MakeLabel("Domain-local geometry (m)", 16, Accent));
        _bounds = MakeLabel("", 16, Text);
        inspector.AddChild(_bounds);

        inspector.AddChild(MakeLabel("Finest-cell sample", 16, Accent));
        _sample = MakeLabel("", 15, Text);
        inspector.AddChild(_sample);
        var rayRow = new HBoxContainer();
        singlePage.AddChild(rayRow);
        var rayPanel = MakePanel(rayRow, 1);
        _rayLab = new RayLab(rayPanel, scene, sceneActions);
        _slice.ValueChanged += _ => Refresh();
        _depth.ValueChanged += _ => Refresh();
        Refresh();

        var scenarioPage = new VBoxContainer { Name = "Scenarios" };
        scenarioPage.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(scenarioPage);
        _scenarioLab = new ScenarioLab(scenarioPage, () =>
        {
            tabs.CurrentTab = 3;
            _uniformLab.ShowExcavation();
        });
        var uniformPage = new VBoxContainer { Name = "Uniform regions" };
        uniformPage.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(uniformPage);
        _uniformLab = new UniformLab(uniformPage);
        var aggregatePage = new VBoxContainer { Name = "Aggregates" };
        aggregatePage.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(aggregatePage);
        AggregateLab? aggregateLab = null;
        AggregateLab GetAggregateLab() => aggregateLab ??= new AggregateLab(aggregatePage);
        tabs.TabChanged += tab =>
        {
            if (tab == 4)
                GetAggregateLab();
        };
        var recordsPage = new VBoxContainer { Name = "Parent records" };
        recordsPage.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(recordsPage);
        RecordLayoutLab? recordLab = null;
        RecordLayoutLab GetRecordLab() => recordLab ??= new RecordLayoutLab(recordsPage);
        tabs.TabChanged += tab =>
        {
            if (tab == 5)
                GetRecordLab();
        };
        var octreePage = new VBoxContainer { Name = "Octree comparison" };
        octreePage.AddThemeConstantOverride("separation", 8);
        tabs.AddChild(octreePage);
        var octreeTabs = new TabContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        octreePage.AddChild(octreeTabs);
        var comparison = new VBoxContainer { Name = "Query comparison" };
        var publication = new VBoxContainer { Name = "Object publication" };
        octreeTabs.AddChild(comparison);
        octreeTabs.AddChild(publication);
        OctreeWorkloadLab? octreeLab = null;
        ObjectPublicationLab? objectLab = null;
        OctreeWorkloadLab GetOctreeLab() => octreeLab ??= new OctreeWorkloadLab(comparison);
        ObjectPublicationLab GetObjectLab() => objectLab ??= new ObjectPublicationLab(publication);
        octreeTabs.TabChanged += tab =>
        {
            if (tab == 1)
                GetObjectLab();
        };
        tabs.TabChanged += tab =>
        {
            if (tab == 6)
                GetOctreeLab();
        };

        var nativeDirectoryPage = new VBoxContainer { Name = "Native publication" };
        tabs.AddChild(nativeDirectoryPage);
        NativeDirectoryLab? nativeDirectoryLab = null;
        NativeDirectoryLab GetNativeDirectoryLab() => nativeDirectoryLab ??= new NativeDirectoryLab(nativeDirectoryPage);
        tabs.TabChanged += tab =>
        {
            if (tab == 7)
                GetNativeDirectoryLab();
        };

        var applicationPage = new VBoxContainer { Name = "Mixed application" };
        tabs.AddChild(applicationPage);
        MixedApplicationLab? mixedApplication = null;
        MixedApplicationLab GetMixedApplication() => mixedApplication ??= new MixedApplicationLab(applicationPage);
        tabs.TabChanged += tab =>
        {
            if (tab == 8)
                GetMixedApplication();
        };
        var occupancyPage = new VBoxContainer { Name = "Occupancy API" };
        tabs.AddChild(occupancyPage);
        OccupancyKernelLab? occupancyLab = null;
        OccupancyKernelLab GetOccupancyLab() => occupancyLab ??= new OccupancyKernelLab(occupancyPage);
        tabs.TabChanged += tab =>
        {
            if (tab == 9)
                GetOccupancyLab();
        };
        var windTabs = new TabContainer { Name = "Wind" };
        var windPage = new VBoxContainer { Name = "Field Sampling" };
        var shelterPage = new VBoxContainer { Name = "Upstream Shelter" };
        _windPage = windPage;
        _shelterPage = shelterPage;
        windTabs.AddChild(windPage);
        windTabs.AddChild(shelterPage);
        tabs.AddChild(windTabs);
        WindLab GetWindLab() => _windLab ??= new WindLab(windPage);
        WindShelterLab GetShelterLab() => _shelterLab ??= new WindShelterLab(shelterPage);
        windTabs.TabChanged += tab => { if (tab == 1) GetShelterLab(); };
        tabs.TabChanged += tab =>
        {
            if (tab == 10)
                GetWindLab();
        };
        var flowTabs = new TabContainer { Name = "AHFF" };
        var flowPage = new VBoxContainer { Name = "Prevailing" };
        var localFlowPage = new VBoxContainer { Name = "Local Operations" };
        var activeFlowPage = new VBoxContainer { Name = "Active Flow" };
        _activeFlowPage = activeFlowPage;
        flowTabs.AddChild(flowPage);
        flowTabs.AddChild(localFlowPage);
        flowTabs.AddChild(activeFlowPage);
        tabs.AddChild(flowTabs);
        FlowLab? flowLab = null;
        LocalFlowLab? localFlowLab = null;
        FlowLab GetFlowLab() => flowLab ??= new FlowLab(flowPage);
        LocalFlowLab GetLocalFlowLab() => localFlowLab ??= new LocalFlowLab(localFlowPage);
        ActiveFlowLab GetActiveFlowLab() => _activeFlowLab ??= new ActiveFlowLab(activeFlowPage);
        flowTabs.TabChanged += tab =>
        {
            if (tab == 1) GetLocalFlowLab();
            if (tab == 2) GetActiveFlowLab();
        };
        tabs.TabChanged += tab => { if (tab == 11 && flowTabs.CurrentTab == 0) GetFlowLab(); };

        var thermalPage = new HBoxContainer { Name = "Thermal" };
        tabs.AddChild(thermalPage);
        thermalButton.Pressed += () => tabs.CurrentTab = thermalPage.GetIndex();
        tabs.TabChanged += tab =>
        {
            if (tab == thermalPage.GetIndex()) _thermal ??= new ThermalLab(thermalPage);
        };
        var thermalArgs = OS.GetCmdlineUserArgs();
        if (thermalArgs.Contains("--thermal") || thermalArgs.Contains("--verify-thermal"))
        {
            tabs.CurrentTab = thermalPage.GetIndex();
            if (thermalArgs.Contains("--verify-thermal")) Callable.From(() => _thermal!.Verify(tabs)).CallDeferred();
            return;
        }

        foreach (string argument in OS.GetCmdlineUserArgs())
        {
            if (argument == "--verify-ahff-active")
            {
                tabs.CurrentTab = 11;
                flowTabs.CurrentTab = 2;
                bool passed = GetActiveFlowLab().Verify();
                if (passed) GD.Print("AHFF ACTIVE VIEWER PASS: staged evolution, movement, retained observations and tracers.");
                else GD.PushError("AHFF ACTIVE VIEWER FAIL");
                GetTree().Quit(passed ? 0 : 1);
                return;
            }
            const string activeFlowPrefix = "--ahff-active=";
            if (argument.StartsWith(activeFlowPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 11;
                flowTabs.CurrentTab = 2;
                GetActiveFlowLab().Show(argument[activeFlowPrefix.Length..]);
            }
            if (argument == "--verify-ahff-local")
            {
                tabs.CurrentTab = 11;
                flowTabs.CurrentTab = 1;
                bool passed = GetLocalFlowLab().Verify();
                if (passed) GD.Print("AHFF LOCAL VIEWER PASS: operations, coverage, replacement, layers and retained views.");
                else GD.PushError("AHFF LOCAL VIEWER FAIL");
                GetTree().Quit(passed ? 0 : 1);
                return;
            }
            const string localFlowPrefix = "--ahff-local=";
            if (argument.StartsWith(localFlowPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 11;
                flowTabs.CurrentTab = 1;
                GetLocalFlowLab().Show(argument[localFlowPrefix.Length..]);
            }
            if (argument == "--verify-ahff")
            {
                tabs.CurrentTab = 11;
                bool passed = GetFlowLab().Verify();
                if (passed) GD.Print("AHFF VIEWER PASS: configurations, signed samples, views and ownership.");
                else GD.PushError("AHFF VIEWER FAIL");
                GetTree().Quit(passed ? 0 : 1);
                return;
            }
            const string flowPrefix = "--ahff=";
            if (argument.StartsWith(flowPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 11;
                flowTabs.CurrentTab = 0;
                GetFlowLab().Show(argument[flowPrefix.Length..]);
            }
            if (argument == "--verify")
            {
                VerifyInteraction(GetAggregateLab(), GetRecordLab(), GetOctreeLab(), GetObjectLab(), GetNativeDirectoryLab(), GetMixedApplication(), GetOccupancyLab(), GetWindLab(), GetShelterLab());
                return;
            }

            const string windPrefix = "--wind=";
            if (argument.StartsWith(windPrefix, StringComparison.Ordinal) &&
                int.TryParse(argument.AsSpan(windPrefix.Length), out int windDepth) && windDepth is >= 0 and <= DomainLattice.MaximumDepth)
            {
                tabs.CurrentTab = 10;
                var options = OS.GetCmdlineUserArgs();
                GetWindLab().Show(windDepth, options.Contains("--wind-held") ? "held" : options.Contains("--wind-sparse") ? "sparse" : "");
            }
            const string shelterPrefix = "--wind-shelter=";
            if (argument.StartsWith(shelterPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 10;
                windTabs.CurrentTab = 1;
                GetShelterLab().Show(argument[shelterPrefix.Length..]);
            }
            const string directionalPrefix = "--wind-directional=";
            if (argument.StartsWith(directionalPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 10;
                windTabs.CurrentTab = 1;
                GetShelterLab().ShowDirectional(argument[directionalPrefix.Length..]);
            }
            const string integratedWindPrefix = "--wind-integrated=";
            if (argument.StartsWith(integratedWindPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 10;
                windTabs.CurrentTab = 1;
                GetShelterLab().ShowIntegrated(argument[integratedWindPrefix.Length..]);
            }
            const string stepPrefix = "--replay-step=";
            if (argument.StartsWith(stepPrefix, StringComparison.Ordinal)
                && int.TryParse(argument.AsSpan(stepPrefix.Length), out int step))
            {
                tabs.CurrentTab = 1;
                _rayLab.SetStep(step);
            }

            if (argument == "--door-open")
                _doorLab.OpenForCapture();
            if (argument == "--octree-comparison" || argument.StartsWith("--octree-comparison-", StringComparison.Ordinal))
            {
                tabs.CurrentTab = 6;
                if (argument.Length > "--octree-comparison-".Length)
                    GetOctreeLab().ShowMode(argument["--octree-comparison-".Length..]);
            }
            const string publicationPrefix = "--object-publication-";
            if (argument.StartsWith(publicationPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 6;
                octreeTabs.CurrentTab = 1;
                GetObjectLab().Show(argument[publicationPrefix.Length..]);
            }
            const string nativeDirectoryPrefix = "--native-directory-";
            if (argument.StartsWith(nativeDirectoryPrefix, StringComparison.Ordinal))
            {
                tabs.CurrentTab = 7;
                GetNativeDirectoryLab().Show(argument[nativeDirectoryPrefix.Length..]);
            }
            if (argument == "--application-mixed")
            {
                tabs.CurrentTab = 8;
                GetMixedApplication().ShowOpen();
            }
            const string occupancyPrefix = "--occupancy-api=";
            if (argument.StartsWith(occupancyPrefix, StringComparison.Ordinal)
                && Enum.TryParse<OccupancyProfile>(argument.AsSpan(occupancyPrefix.Length), true, out var profile)
                && Enum.IsDefined(profile))
            {
                tabs.CurrentTab = 9;
                var arguments = OS.GetCmdlineUserArgs();
                GetOccupancyLab().Show(profile, arguments.Contains("--occupancy-gap"), arguments.Contains("--occupancy-open"));
            }
            const string scenarioPrefix = "--scenario=";
            if (argument.StartsWith(scenarioPrefix, StringComparison.Ordinal)
                && Enum.TryParse<LabScene>(argument.AsSpan(scenarioPrefix.Length), true, out var scenario)
                && Enum.IsDefined(scenario))
            {
                tabs.CurrentTab = 2;
                _scenarioLab.SelectScene(scenario);
            }
            if (argument == "--scenario-edit")
                _scenarioLab.PublishFirstEdit();
            if (argument == "--uniform-region")
            {
                tabs.CurrentTab = 3;
                _uniformLab.ShowLarge();
            }
            if (argument == "--uniform-carve")
                _uniformLab.CarveForCapture();
            if (argument is "--mutation-staged" or "--mutation-tunnel" or "--mutation-canceled")
            {
                tabs.CurrentTab = 3;
                _uniformLab.ShowBatch(argument == "--mutation-canceled", argument != "--mutation-staged");
            }
            if (argument is "--native-composition" or "--native-cancellation")
            {
                tabs.CurrentTab = 3;
                _uniformLab.ShowComposition(argument == "--native-cancellation");
            }
            if (argument is "--native-compact" or "--native-packed" or "--native-packed-staged")
            {
                tabs.CurrentTab = 3;
                _uniformLab.ShowCompact(argument != "--native-compact", staged: argument == "--native-packed-staged");
            }
            if (argument == "--native-direct-points")
            {
                tabs.CurrentTab = 3;
                _uniformLab.ShowCompact(packed: true, direct: true);
            }
            if (argument is "--aggregates" or "--aggregate-context")
            {
                tabs.CurrentTab = 4;
                GetAggregateLab().Demonstrate(argument == "--aggregate-context");
            }
            if (argument is "--parent-records" or "--prepared-relative" or "--prepared-relocate" or "--column-prefix-split" or "--column-prefix-merge"
                or "--upper-page-split" or "--upper-page-merge" or "--upper-page-replace" or "--compact-native-records" or "--packed-native-records")
            {
                tabs.CurrentTab = 5;
                GetRecordLab().Demonstrate(argument);
            }
            if (argument is "--ray-rows" or "--ray-octants")
            {
                tabs.CurrentTab = 1;
                _rayLab.SelectExperiment(argument == "--ray-octants");
            }
            if (argument == "--root-index")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowRootAcceleration();
            }
            if (argument is "--compressed-paths" or "--compressed-column-scenario")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowCompressedPaths(argument == "--compressed-column-scenario");
            }
            if (argument == "--upper-page-scenario")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowUpperPages();
            }
            if (argument == "--direct-column-roots")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowDirectColumns();
            }
            if (argument is "--subtree-pages" or "--subtree-pages-cleared" or "--subtree-columns")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowSubtreeReaders(argument == "--subtree-columns");
                if (argument == "--subtree-pages-cleared")
                    _scenarioLab.PublishFirstEdit();
            }
            if (argument is "--analytical-full" or "--analytical-full-control")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowAnalyticalFull(argument == "--analytical-full");
            }
            if (argument is "--compose-routing" or "--compose-singleton")
            {
                tabs.CurrentTab = 2;
                _scenarioLab.ShowComposition(argument == "--compose-singleton");
            }
            if (argument == "--virtual")
                _scenarioLab.ShowVirtualRegions();
            const string displayPrefix = "--display-level=";
            if (argument.StartsWith(displayPrefix, StringComparison.Ordinal)
                && int.TryParse(argument.AsSpan(displayPrefix.Length), out int displayDepth))
                _scenarioLab.SetDisplayDepth(displayDepth);
            if (argument is "--backend=octree" or "--backend=wide64")
            {
                var backend = argument == "--backend=octree" ? ComparedBackend.Octree : ComparedBackend.Wide64;
                if (tabs.CurrentTab == 2)
                    _scenarioLab.SelectBackend(backend);
                else
                    _doorLab.SelectBackend(backend);
            }
            const string brickPrefix = "--brick-step=";
            if (argument.StartsWith(brickPrefix, StringComparison.Ordinal)
                && int.TryParse(argument.AsSpan(brickPrefix.Length), out int brickStep))
                _doorLab.SetBrickStep(brickStep);

            const string prefix = "--capture=";
            if (argument.StartsWith(prefix, StringComparison.Ordinal))
            {
                _ = Capture(argument[prefix.Length..]);
                return;
            }
        }
    }

    internal void OpenSandbox()
    {
        Hide();
        if (_sandbox is null)
        {
            _sandbox = GD.Load<PackedScene>("res://Sandbox.tscn").Instantiate<SandboxLab>();
            _sandbox.BackToLaboratories = () => { _sandbox.SetOpen(false); Show(); };
            AddChild(_sandbox);
        }
        else _sandbox.SetOpen(true);
    }

    private void Refresh()
    {
        int y = (int)_slice.Value;
        _sliceInfo.Text = $"Y {_blockMin.Y + y} m  ·  X → Z ↓";
        _maskSummary.Text = $"0x{_block.Mask:X16}  ·  {_block.Count}/64 occupied";
        for (int z = 0; z < 4; z++)
        for (int x = 0; x < 4; x++)
        {
            int index = SpatialBlock64.Index(x, y, z);
            bool occupied = _block.IsOccupied(index);
            bool selected = x == _x && z == _z;
            var button = _cells[z * 4 + x];
            button.Text = $"{index:00}  {(occupied ? "●" : "○")}";
            button.TooltipText = $"Local ({x}, {y}, {z})";
            button.AddThemeStyleboxOverride("normal", Box(occupied ? Filled : Empty, selected ? Accent : Panel));
            button.AddThemeStyleboxOverride("hover", Box(occupied ? Filled.Lightened(0.15f) : Empty.Lightened(0.15f), Accent));
            button.AddThemeStyleboxOverride("pressed", Box(occupied ? Filled.Lightened(0.2f) : Empty.Lightened(0.2f), Accent));
        }

        var sample = new GridPoint(_blockMin.X + _x, _blockMin.Y + y, _blockMin.Z + _z);
        int depth = (int)_depth.Value;
        var cell = _lattice.ResolveFinest(sample, depth);
        var bounds = _lattice.GetBounds(cell);
        var center = _lattice.GetCenter(cell);
        var size = _lattice.GetCellSize(depth);
        int bit = SpatialBlock64.Index(_x, y, _z);
        _address.Text = $"Root   {Format(cell.Root)}\nLocal   {Format(cell.Local)}";
        _bounds.Text = $"Min   {Format(bounds.Min)}\nMax   {Format(bounds.Max)}  (exclusive)\nCenter   {Format(center)}\nSize   {Format(size)}";
        _sample.Text = $"Finest index   {Format(sample)}\nBit   {bit}  ·  {(_block.IsOccupied(bit) ? "Occupied" : "Empty")}";
        _rayLab.UpdateBlock(_block, new VoxelCell(_x, y, _z));
    }

    private void AddEditButton(HBoxContainer buttons, string label, SpatialBlock64 value)
    {
        var button = new Button { Text = label };
        button.Pressed += () =>
        {
            _block = value;
            Refresh();
        };
        buttons.AddChild(button);
    }

    private void ToggleSelected()
    {
        int bit = SpatialBlock64.Index(_x, (int)_slice.Value, _z);
        _block = _block.IsOccupied(bit) ? _block.WithoutOccupied(bit) : _block.WithOccupied(bit);
        Refresh();
    }

    private void VerifyInteraction(AggregateLab aggregateLab, RecordLayoutLab recordLab, OctreeWorkloadLab octreeLab, ObjectPublicationLab objectLab, NativeDirectoryLab nativeDirectoryLab, MixedApplicationLab mixedApplication, OccupancyKernelLab occupancyLab, WindLab windLab, WindShelterLab shelterLab)
    {
        // Use the same signals as interactive slice, depth, and cell changes.
        bool rayPassed = _rayLab.Verify();
        _slice.Value = 2;
        _depth.Value = 10;
        _cells[15].EmitSignal(BaseButton.SignalName.Pressed);
        bool passed = _address.Text == "Root   (-1, 0, -1)\nLocal   (1023, 0, 1023)"
            && _bounds.Text.StartsWith("Min   (-4, 0, -4)\nMax   (0, 4, 0)", StringComparison.Ordinal)
            && _sample.Text == "Finest index   (-1, 2, -1)\nBit   61  ·  Empty";
        _toggle.EmitSignal(BaseButton.SignalName.Pressed);
        bool changed = _sample.Text.EndsWith("Bit   61  ·  Occupied", StringComparison.Ordinal);
        _toggle.EmitSignal(BaseButton.SignalName.Pressed);
        bool doorPassed = _doorLab.Verify();
        bool scenariosPassed = _scenarioLab.Verify();
        bool uniformPassed = _uniformLab.Verify();
        bool aggregatePassed = aggregateLab.Verify();
        bool recordPassed = recordLab.Verify();
        bool octreePassed = octreeLab.Verify();
        bool objectPassed = objectLab.Verify();
        bool nativeDirectoryPassed = nativeDirectoryLab.Verify();
        bool mixedApplicationPassed = mixedApplication.Verify();
        bool occupancyPassed = occupancyLab.Verify();
        bool windPassed = windLab.Verify();
        bool shelterPassed = shelterLab.Verify();
        bool directionPassed = shelterLab.VerifyDirectional();
        bool integratedPassed = shelterLab.VerifyIntegrated();
        passed = passed && changed && rayPassed && doorPassed && scenariosPassed && uniformPassed && aggregatePassed && recordPassed
            && octreePassed && objectPassed && nativeDirectoryPassed && mixedApplicationPassed && occupancyPassed && windPassed && shelterPassed && directionPassed && integratedPassed && _block == KickoffFixture.CreateBlock();
        if (passed)
            GD.Print($"VIEWER PASS: occupancy, independent wind, shelter, directional and integrated scenes on fixture 0x{_block.Mask:X16}.");
        else
            GD.PushError($"VIEWER FAIL: {_address.Text} | {_bounds.Text} | {_sample.Text} | scenarios {scenariosPassed} | native uniform {uniformPassed} | aggregates {aggregatePassed} | records {recordPassed} | octree workloads {octreePassed} | object publication {objectPassed} | native directories {nativeDirectoryPassed} | mixed application {mixedApplicationPassed} | occupancy API {occupancyPassed} | wind {windPassed} | shelter {shelterPassed} | directional {directionPassed} | integrated wind {integratedPassed}");
        GetTree().Quit(passed ? 0 : 1);
    }

    private async Task Capture(string path)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        Error error = GetViewport().GetTexture().GetImage().SavePng(path);
        if (error == Error.Ok)
            GD.Print($"Captured viewer to {path}");
        else
            GD.PushError($"Could not save viewer capture: {error}");
        GetTree().Quit(error == Error.Ok ? 0 : 1);
    }

    internal static VBoxContainer MakePanel(HBoxContainer parent, float ratio)
    {
        var card = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = ratio
        };
        card.AddThemeStyleboxOverride("panel", Box(Panel, Empty));
        parent.AddChild(card);
        var inset = new MarginContainer();
        SetMargins(inset, 20);
        card.AddChild(inset);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 13);
        inset.AddChild(content);
        return content;
    }

    internal static SpinBox AddSpinBox(HBoxContainer parent, string label, int max, int initial)
    {
        parent.AddChild(MakeLabel(label, 15, Muted));
        var spin = new SpinBox { MinValue = 0, MaxValue = max, Step = 1, Value = initial };
        parent.AddChild(spin);
        return spin;
    }

    internal static Label MakeLabel(string value, int size, Color color)
    {
        var label = new Label { Text = value };
        label.AddThemeFontSizeOverride("font_size", size);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private static void SetMargins(MarginContainer margin, int padding)
    {
        margin.AddThemeConstantOverride("margin_left", padding);
        margin.AddThemeConstantOverride("margin_right", padding);
        margin.AddThemeConstantOverride("margin_top", padding);
        margin.AddThemeConstantOverride("margin_bottom", padding);
    }

    private static StyleBoxFlat Box(Color fill, Color border) => new()
    {
        BgColor = fill,
        BorderColor = border,
        BorderWidthLeft = 2,
        BorderWidthRight = 2,
        BorderWidthTop = 2,
        BorderWidthBottom = 2,
        CornerRadiusTopLeft = 8,
        CornerRadiusTopRight = 8,
        CornerRadiusBottomLeft = 8,
        CornerRadiusBottomRight = 8
    };

    private static string Format(GridPoint point) => string.Create(
        CultureInfo.InvariantCulture, $"({point.X}, {point.Y}, {point.Z})");

    private static string Format(DomainPoint point) => string.Create(
        CultureInfo.InvariantCulture, $"({point.X:G}, {point.Y:G}, {point.Z:G})");
}
