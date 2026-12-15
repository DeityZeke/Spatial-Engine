using Godot;
using SpatialLab;
using SpatialLab.Thermal;

internal sealed partial class ThermalLab
{
    private readonly HBoxContainer _page;
    private readonly Slice _plot;
    private readonly Button _run = new(), _heater = new(), _second = new();
    private readonly Button _mode = new(), _wall = new(), _door = new(), _block = new();
    private readonly Label _sides = new(), _materials = new();
    private readonly Button _patchMode = new(), _layer = new(), _gap = new(), _overlay = new();
    private readonly Label _description = new();
    private ThermalGeometry? _geometry;
    private RefinedThermalField? _patch;
    private bool _hasWall, _showGrid;
    private static readonly DomainPoint Entry = new(.5,2.5,1.5), Exit = new(2.5,2.5,1.5);
    private int SourceCount => _patch?.SourceCount ?? _field.SourceCount;
    private OccupancyWorld? _world;
    private bool _conducting, _open;
    private static readonly DomainPoint West = new(-.5,2.5,.5), East = new(.5,2.5,.5);
    private static readonly DomainBounds WestBox = new(new(-4,0,-2),new(0,4,2)), EastBox = new(new(0,0,-2),new(4,4,2));
    private ThermalPartition? Partition => _conducting ? null : _open ? new(0,0,4,-2,2) : new(0);
    private GridPoint CursorCell => new((long)Math.Floor(_cursor.X),2,(long)Math.Floor(_cursor.Z));

    private readonly SpinBox _watts = new() { MinValue = 0, MaxValue = 10000, Step = 500, Value = 4000 };
    private readonly Label _probe = new(), _energy = new(), _status = new(), _location = new();
    private readonly double[] _slice = new double[64*64];
    private ThermalField _field = null!;
    private DomainPoint _cursor, _source;
    private bool _on, _extra, _running, _dirty;
    private double _due;
    private int _ticks;
    private static readonly Color Text = new("#e3eff6"), Muted = new("#acbfd3"), Accent = new("#73e2d2");

    internal ThermalLab(HBoxContainer page)
    {
        _page = page;
        page.AddThemeConstantOverride("separation",24);
        _plot = new Slice { Lab=this, SizeFlagsHorizontal=Control.SizeFlags.ExpandFill, MouseDefaultCursorShape=Control.CursorShape.Cross };
        page.AddChild(_plot);
        var panel = new VBoxContainer { CustomMinimumSize = new(410,0) };
        panel.AddThemeConstantOverride("separation",5);
        page.AddChild(panel);
        var header = Row();
        header.AddChild(new Label { Text = "Thermal field    " });
        ActionButton(header,_mode,SwitchMode);
        ActionButton(header,_patchMode,TogglePatch);
        Style(_description,14,Muted);
        var time = Row();
        ActionButton(time,_run,ToggleRun);
        ActionButton(time,new() { Text = "Step 2 s" },Step);
        ActionButton(time,new() { Text = "Publish" },() => { Publish(); Refresh(); });
        ActionButton(time,new() { Text = "Reset" },Reset);
        Label("20× speed   /   Advance 10 Hz   /   Publish 5 Hz",14,Muted);
        panel.AddChild(new HSeparator());
        var wall = Row();
        ActionButton(wall,_wall,ToggleWall);
        ActionButton(wall,_door,ToggleDoor);
        ActionButton(wall,_block,ToggleBlock);
        var patches = Row();
        ActionButton(patches,_layer,ToggleLayer);
        ActionButton(patches,_gap,ToggleGap);
        ActionButton(patches,_overlay,()=>{ _showGrid = !_showGrid; Refresh(); });
        Style(_materials,14,Muted);
        var row = Row();
        ActionButton(row,_heater,ToggleHeater);
        ActionButton(row,new() { Text = "Move to probe" },Move);
        row.AddChild(_watts);
        row.AddChild(new Label { Text = "W" });
        _watts.ValueChanged += watts => { if (_on) { if (_patch != null) _patch.SetPower(1,watts); else _field.SetPower(1,watts); Refresh(); } };
        ActionButton(Row(),_second,ToggleSecond);
        Style(_location,14,Muted);
        panel.AddChild(new HSeparator());
        Style(_sides,15,Text);
        Style(_probe,17,Accent);
        Style(_energy,15,Text);
        Style(_status,14,Muted);
        Label("Fixed nonlinear scale   ·   20–32 °C",14,Muted);
        Label("Click the slice to move the probe.\nThe dashed box marks the 8 m cube average.",14,Muted);
        Reset();

        HBoxContainer Row()
        {
            var r = new HBoxContainer();
            panel.AddChild(r);
            return r;
        }
        void Style(Label label, int size, Color color)
        {
            label.AddThemeColorOverride("font_color",color);
            label.AddThemeFontSizeOverride("font_size",size);
            panel.AddChild(label);
        }
        void Label(string text, int size, Color color) => Style(new() { Text=text },size,color);
        static void ActionButton(HBoxContainer r, Button b, Action action)
        {
            r.AddChild(b);
            b.Pressed += action;
        }
    }

    private void ToggleRun()
    {
        _running = !_running;
        Refresh();
    }

    private void SwitchMode()
    {
        _world = _world == null ? new(new(4,4,4,4)) : null;
        Reset();
    }

    private void TogglePatch()
    {
        _geometry = _geometry == null ? new() : null;
        _world = null;
        Reset();
    }

    private void ToggleLayer()
    {
        _hasWall = !_hasWall;
        _open = false;
        var edits = new ThermalEdit[32*64];
        int i = 0;
        for (int z = -32; z < 32; z++)
        for (int y = -8; y < 24; y++) edits[i++] = new(new(1,y,z),_hasWall);
        _patch!.BindGeometry(_geometry!.Apply(edits));
        Publish();
        Refresh();
    }

    private void ToggleGap()
    {
        _open = !_open;
        _patch!.BindGeometry(_geometry!.Apply([new(new(1,2,1),!_open)]));
        Publish();
        Refresh();
    }

    private void Publish()
    {
        if (_patch != null) _patch.Publish();
        else _field.Publish();
    }

    private void Advance()
    {
        if (_patch != null) _patch.Advance(2);
        else _field.Advance(2);
    }

    private void ToggleDoor()
    {
        _open = !_open;
        Rebind();
    }

    private void ToggleWall()
    {
        _conducting = !_conducting;
        Rebind();
    }

    private void ToggleBlock()
    {
        var w = _world!;
        w.StageCell(CursorCell,w.Acquire().GetCell(CursorCell) == PointOccupancy.Empty);
        w.Publish();
        Rebind();
    }

    private void Rebind()
    {
        _field.BindGeometry(_world!.Acquire(),Partition);
        Publish();
        Refresh();
    }

    private void Reset()
    {
        _running = _extra = false;
        _ticks = 0;
        _due = 0;
        _cursor = _source = ThermalSlice.Left;
        _conducting = _open = _hasWall = false;
        _showGrid = true;
        _on = false;
        _patch = null;
        if (_geometry != null)
        {
            _geometry = new();
            _field = null!;
            _patch = new(new(new(-32,-8,-32),16,8,16,4),_geometry.Acquire(),new(1000,100),new(4000,0));
            _cursor = _source = Entry;
        }
        else if (_world != null)
        {
            _world = new(new(4,4,4,4));
            _cursor = _source = West;
            _field = new(ThermalSlice.Grid(1),_world.Acquire(),new(1000,100),new(4000,50,22),partition:Partition);
        }
        else _field = new(ThermalSlice.Grid(1));
        _on = false;
        _watts.Value = 4000;
        ToggleHeater();
    }

    private void ToggleHeater()
    {
        if (_patch != null)
        {
            if (_on) _patch.RemoveSource(1);
            else _patch.RegisterSource(1,_source,_watts.Value);
        }
        else if (_on) _field.RemoveSource(1);
        else _field.RegisterSource(1,_source,_watts.Value);
        _on = !_on;
        Refresh();
    }

    private void Move()
    {
        _source = _cursor;
        if (_on && _patch != null) _patch.MoveSource(1,_source);
        else if (_on) _field.MoveSource(1,_source);
        Refresh();
    }

    private void ToggleSecond()
    {
        if (_patch != null)
        {
            if (_extra) _patch.RemoveSource(2);
            else _patch.RegisterSource(2,_cursor,2000);
        }
        else if (_extra) _field.RemoveSource(2);
        else _field.RegisterSource(2,_cursor,2000);
        _extra = !_extra;
        _secondAt = _cursor;
        Refresh();
    }

    private DomainPoint _secondAt;

    private void Step()
    {
        _running = false;
        Advance();
        _ticks++;
        Publish();
        Refresh();
    }

    public void Frame(double delta)
    {
        if (_frames != null) RecordInterval();
        if (_running)
        {
            _due += delta*10;
            // Limit work per display frame, carrying every pending advance into later frames.
            for (int i = 0; i < 8 && _due >= 1; i++)
            {
                _due--;
                Advance();
                if (++_ticks % 2 == 0) Publish();
                _dirty = true;
            }
        }
        if (_dirty && _page.IsVisibleInTree()) Refresh();
    }

    private DomainBounds Region()
    {
        double x = Math.Clamp(_cursor.X,-28,28), z = Math.Clamp(_cursor.Z,-28,28);
        return new(new(x-4,_cursor.Y-4,z-4),new(x+4,_cursor.Y+4,z+4));
    }

    private void Refresh()
    {
        _dirty = false;
        _run.Text = _running ? "Pause" : "Run";
        _heater.Text = _on ? "Remove A" : "Enable A";
        _second.Text = _extra ? "Remove B" : "Add B at probe  ·  2,000 W";
        _location.Text = $"A   X {_source.X:F1}   Z {_source.Z:F1}   ·   {(_on?_watts.Value:0)+(_extra?2000:0):N0} W total";
        _mode.Visible = _patch == null;
        _patchMode.Text = _patch == null ? "Local detail" : "Load original";
        _description.Text = _patch == null ? "Synthetic materials   ·   1 m   ·   Conduction only"
            : "Synthetic   ·   4 m / 1 m   ·   Conduction only";
        _wall.GetParent<Control>().Visible = _world != null;
        _layer.GetParent<Control>().Visible = _patch != null;
        _materials.Visible = _sides.Visible = _patch != null || _world != null;
        if (_patch != null)
        {
            RefreshPatch();
            return;
        }
        var view = _field.Acquire();
        ThermalSlice.Prepare(view,_slice);
        var ledger = view.Measure();
        _mode.Text = _world == null ? "Load partition" : "Load original";
        if (_world != null)
        {
            bool solid = _world.Acquire().GetCell(CursorCell) == PointOccupancy.Occupied;
            _wall.Text = _conducting ? "Insulate" : "Conduct";
            _door.Text = _open ? "Close door" : "Open door";
            _door.Disabled = _conducting;
            _block.Text = solid ? "Remove block" : "Place block";
            string wall = _conducting ? "Transmitting" : _open ? "4 × 4 m opening" : "Insulated";
            _materials.Text = $"{wall}   ·   Probe in {(solid ? "block" : "air")}   ·   Geometry {view.GeometryRevision}\n" +
                $"Block enters at 22 °C   ·   Air at 20 °C";
            _sides.Text = $"West / East    {view.Sample(West):F3}  /  {view.Sample(East):F3} °C\n" +
                $"4 m means    {view.Average(WestBox):F3}  /  {view.Average(EastBox):F3} °C";
        }
        _probe.Text = $"Point    {view.Sample(_cursor):F3} °C    /    Box    {view.Average(Region()):F3} °C";
        _energy.Text = $"Input     {ledger.InjectedJ:N0} J     /     Stored     {ledger.CurrentJ:N0} J\n" +
            $"Residual   {ledger.ResidualJ:E2} J    ·    Peak   {ledger.MaxCelsius:F3} °C";
        if (_world != null) _energy.Text += $"\nMaterial in   {view.ImportedJ:N1} J   /   out   {view.ExportedJ:N1} J";
        _status.Text = $"Solver   {_field.SimulationSeconds:F0} s   ·   {_field.Substeps} substeps\n" +
            $"Published   {view.SimulationSeconds:F0} s   ·   Revision {view.Revision}";
        _plot.QueueRedraw();
    }

    private void RefreshPatch()
    {
        var field = _patch!;
        var v = field.Acquire();
        var ledger = v.Measure();
        for (int z = 0; z < 64; z++)
        for (int x = 0; x < 64; x++)
            _slice[z*64+x] = v.Sample(new(x-31.5,2.5,z-31.5));
        _layer.Text = _hasWall ? "Remove wall" : "Add 1 m wall";
        _gap.Disabled = !_hasWall;
        _gap.Text = _open ? "Seal gap" : "Open 1 m gap";
        _overlay.Text = _showGrid ? "Hide grid" : "Show grid";
        _materials.Text = $"{2048-v.FineBlocks:N0} coarse   ·   {64*v.FineBlocks:N0} fine   ·   {v.FineBlocks} patches\n" +
            $"{v.DeferredBlocks} waiting for ΔT ≤ 0.01 K   ·   {field.Merges} merged";
        _sides.Text = $"West / East    {v.Sample(Entry):F3}  /  {v.Sample(Exit):F3} °C";
        _probe.Text = $"Point    {v.Sample(_cursor):F3} °C    /    Box    {v.Average(Region()):F3} °C";
        _energy.Text = $"Input   {v.InjectedJ:N0} J   /   Stored   {ledger.CurrentJ:N1} J\n" +
            $"Material in   {v.ImportedJ:N1} J   /   out   {v.ExportedJ:N1} J\nResidual   {ledger.ResidualJ:E2} J";
        _status.Text = $"Solver   {field.SimulationSeconds:F0} s   ·   {field.Substeps} substeps\n" +
            $"Published   {v.SimulationSeconds:F0} s   ·   Geometry {v.GeometryRevision}";
        _plot.QueueRedraw();
    }

    private sealed partial class Slice : Control
    {
        internal ThermalLab Lab = null!;
        private static readonly Color[] Palette = [new("#192f50"),new("#147e9a"),new("#35d6c4"),new("#ffe487"),new("#ff9048"),new("#e44255")];
        private static readonly double[] Stops = [20,20.05,20.25,21,24,32];
        private Rect2 Area()
        {
            float edge = Math.Max(1,Math.Min(Size.X-40,Size.Y-90));
            return new((Size.X-edge)/2,36,edge,edge);
        }
        private static Color Heat(double temperature)
        {
            int i = 0;
            while (i < 4 && temperature > Stops[i+1]) i++;
            return Palette[i].Lerp(Palette[i+1],(float)Math.Clamp((temperature-Stops[i])/(Stops[i+1]-Stops[i]),0,1));
        }
        public override void _GuiInput(InputEvent e)
        {
            if (e is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed:true } m) return;
            var a = Area();
            if (!a.HasPoint(m.Position)) return;
            var pos = (m.Position-a.Position)/a.Size * 64;
            Lab._cursor = new(Math.Floor(pos.X)-31.5,2.5,Math.Floor(pos.Y)-31.5);
            Lab.Refresh();
        }
        public override void _Draw()
        {
            var a = Area();
            float cell = a.Size.X/64;
            Vector2 At(DomainPoint p) => a.Position+new Vector2((float)p.X+32,(float)p.Z+32)*cell;
            void Caption(Vector2 p, string title) => DrawString(ThemeDB.FallbackFont,p,title,HorizontalAlignment.Left,-1,14,Text);
            Caption(a.Position-new Vector2(0,12),$"XZ at Y = 2.5 m    ·    X →   Z ↓    ·    Probe ({Lab._cursor.X:F1}, {Lab._cursor.Z:F1})");
            for (int z = 0; z < 64; z++)
            for (int x = 0; x < 64; x++)
                DrawRect(new(a.Position+new Vector2(x,z)*cell,Vector2.One*(cell+.1f)),Heat(Lab._slice[z*64+x]));
            for (int i = 0; i <= 64; i+=8)
            {
                var line = new Color(1,1,1,i == 32 ? .22f : .08f);
                DrawLine(a.Position+Vector2.Right*i*cell,a.End-Vector2.Right*(64-i)*cell,line);
                DrawLine(a.Position+Vector2.Down*i*cell,a.End-Vector2.Down*(64-i)*cell,line);
            }
            if (Lab._world != null)
            {
                var v = Lab._world.Acquire();
                for (int z = -32; z < 32; z++)
                for (int x = -32; x < 32; x++)
                    if (v.GetCell(new(x,2,z)) == PointOccupancy.Occupied)
                        DrawRect(new(At(new(x,2,z)),Vector2.One*cell),Colors.White,false,2);
                for (int z = -32; z < 32; z++)
                {
                    bool sealedFace = !Lab._conducting && (!Lab._open || z < -2 || z >= 2);
                    DrawLine(At(new(0,2,z)),At(new(0,2,z+1)),sealedFace ? Text : Accent,sealedFace ? 4 : 1);
                }
                Caption(At(new(-6,2,-7)),"West");
                Caption(At(new(2,2,-7)),"East");
            }
            if (Lab._patch != null)
            {
                var view = Lab._patch.Acquire();
                for (int z = -32; z < 32; z++)
                for (int x = -32; x < 32; x++)
                {
                    DomainPoint p = new(x,2,z);
                    var corner = At(p);
                    if (view.IsOccupied(p)) DrawRect(new(corner,Vector2.One*cell),new Color("#d9e1ea"));
                    if (!Lab._showGrid) continue;
                    int h = view.CellMetresAt(p);
                    if (x%h==0 && z%h==0)
                        DrawRect(new(corner,Vector2.One*(cell*h)),new Color(1,1,1,h==4?.12f:.35f),false,1);
                    if (h==1 && x%4==0 && z%4==0)
                        DrawRect(new(corner,Vector2.One*(4*cell)),Accent,false,1.5f);
                }
                Caption(At(new(-6,2,-7)),"West");
                Caption(At(new(5,2,-7)),"East");
            }
            var box = Lab.Region();
            var lo = At(box.Min);
            var hi = At(box.Max);
            Vector2[] corners = [lo,new(hi.X,lo.Y),hi,new(lo.X,hi.Y)];
            for (int i = 0; i < 4; i++) DrawDashedLine(corners[i],corners[(i+1)%4],Colors.White,1,4);
            if (Lab._on) Caption(At(Lab._source)+new Vector2(-16,-11),"A");
            if (Lab._extra) Caption(At(Lab._secondAt)+new Vector2(7,-11),"B");
            DrawCircle(At(Lab._cursor),6,Colors.White,false,1.5f);
            var start = a.Position+new Vector2(0,a.Size.Y+12);
            for (int i = 0; i < 100; i++)
                DrawRect(new(start+Vector2.Right*i*a.Size.X/100,new(a.Size.X/100+.2f,10)),
                    Palette[i/20].Lerp(Palette[i/20+1],(i%20)/20f));
            for (int i = 0; i < Stops.Length; i++)
                Caption(start+new Vector2(a.Size.X*i/5-(i == 0 ? 0 : i == 5 ? 52 : 18),30),
                    i == 5 ? "≥32 °C" : $"{Stops[i]:0.##} °C");
        }
    }
}
