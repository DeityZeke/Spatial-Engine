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
    private readonly SpatialBlock64 _block = KickoffFixture.CreateBlock();
    private readonly Button[] _cells = new Button[16];
    private readonly GridPoint _blockMin = KickoffFixture.BlockMin;
    private SpinBox _depth = null!;
    private SpinBox _slice = null!;
    private Label _address = null!;
    private Label _bounds = null!;
    private Label _sample = null!;
    private Label _sliceInfo = null!;
    private int _x;
    private int _z;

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
        page.AddChild(MakeLabel("SpatialLab", 34, Text));
        page.AddChild(MakeLabel("Logical lattice and 64-bit occupancy", 17, Muted));

        var columns = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 16);
        page.AddChild(columns);

        var slicePanel = MakePanel(columns, 3);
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
                CustomMinimumSize = new Vector2(58, 55),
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

        slicePanel.AddChild(MakeLabel("Filled cells have a solid dot. Numbers are bit indices.", 14, Muted));
        slicePanel.AddChild(MakeLabel($"Occupancy word  0x{_block.Mask:X16}   ·   {_block.Count}/64 occupied", 14, Accent));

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
        _slice.ValueChanged += _ => Refresh();
        _depth.ValueChanged += _ => Refresh();
        Refresh();

        foreach (string argument in OS.GetCmdlineUserArgs())
        {
            if (argument == "--verify")
            {
                VerifyInteraction();
                return;
            }

            const string prefix = "--capture=";
            if (argument.StartsWith(prefix, StringComparison.Ordinal))
            {
                _ = Capture(argument[prefix.Length..]);
                return;
            }
        }
    }

    private void Refresh()
    {
        int y = (int)_slice.Value;
        _sliceInfo.Text = $"Domain Y  {_blockMin.Y + y} m   ·   X →   Z ↓";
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
    }

    private void VerifyInteraction()
    {
        // Use the same signals as interactive slice, depth, and cell changes.
        _slice.Value = 2;
        _depth.Value = 10;
        _cells[15].EmitSignal(BaseButton.SignalName.Pressed);
        bool passed = _address.Text == "Root   (-1, 0, -1)\nLocal   (1023, 0, 1023)"
            && _bounds.Text.StartsWith("Min   (-4, 0, -4)\nMax   (0, 4, 0)", StringComparison.Ordinal)
            && _sample.Text == "Finest index   (-1, 2, -1)\nBit   61  ·  Empty";
        if (passed)
            GD.Print($"VIEWER PASS: slice, depth and selection updated from fixture 0x{_block.Mask:X16}.");
        else
            GD.PushError($"VIEWER FAIL: {_address.Text} | {_bounds.Text} | {_sample.Text}");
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

    private static VBoxContainer MakePanel(HBoxContainer parent, float ratio)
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

    private static SpinBox AddSpinBox(HBoxContainer parent, string label, int max, int initial)
    {
        parent.AddChild(MakeLabel(label, 15, Muted));
        var spin = new SpinBox { MinValue = 0, MaxValue = max, Step = 1, Value = initial };
        parent.AddChild(spin);
        return spin;
    }

    private static Label MakeLabel(string value, int size, Color color)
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
