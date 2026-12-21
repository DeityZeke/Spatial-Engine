using Godot;
using static Godot.Control;
using static System.Diagnostics.Stopwatch;

namespace Windward;

internal sealed class LightDesk
{
    readonly PanelContainer panel=new();
    readonly Label status=new(),meter=new(),heading=new();
    readonly Button compare=new();
    readonly OptionButton preset=new(),slot=new();
    readonly VBoxContainer list=new();
    readonly List<Action> sync=[];
    readonly Landscape world;
    readonly Outfitter scout;
    readonly Viewport viewport;
    readonly string file;
    readonly Look original=Look.Preset(0);
    Look look=Look.Preset(3);
    bool before,refreshing;
    long started;
    int frames;
    public bool Open {get;private set;}
    public bool Comparing=>before;
    public bool Detailed=>!before&&look.Surfaces;

    public LightDesk(Node owner,Landscape world,Outfitter scout,string testDirectory)
    {
        this.world=world;this.scout=scout;
        viewport=owner.GetViewport();
        file=testDirectory==""?"user://ed01-atmosphere.cfg":testDirectory+"/lighting.cfg";
        var canvas=new CanvasLayer{Layer=2};owner.AddChild(canvas);canvas.AddChild(panel);
        panel.Visible=false;
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.RightWide);
        panel.OffsetLeft=-464;panel.OffsetRight=-22;panel.OffsetTop=22;panel.OffsetBottom=-22;
        panel.AddThemeStyleboxOverride("panel",new StyleBoxFlat{
            BgColor=new("102334f7"),CornerRadiusTopLeft=16,CornerRadiusBottomLeft=16,
            CornerRadiusTopRight=16,CornerRadiusBottomRight=16,ContentMarginLeft=22,
            ContentMarginRight=22,ContentMarginTop=18,ContentMarginBottom=18});
        var stack=new VBoxContainer();panel.AddChild(stack);
        stack.AddThemeConstantOverride("separation",10);
        stack.AddChild(new Label{Text="W I N D W A R D     /     F6",Modulate=new("ffc86e")});
        heading.AddThemeFontSizeOverride("font_size",25);stack.AddChild(heading);
        var choices=new HBoxContainer();stack.AddChild(choices);
        foreach(var name in Look.Names)preset.AddItem(name);
        preset.AddItem("Custom");preset.SetItemDisabled(Look.Names.Length,true);
        preset.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        preset.ItemSelected+=i=>Select((int)i);
        choices.AddChild(preset);choices.AddChild(compare);
        compare.Pressed+=Compare;
        meter.Modulate=new("80e1c5");stack.AddChild(meter);
        var scroll=new ScrollContainer{SizeFlagsVertical=SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        list.SizeFlagsHorizontal=SizeFlags.ExpandFill;scroll.AddChild(list);stack.AddChild(scroll);
        Group("SUN & SHADOWS");
        Bar(nameof(Look.Azimuth),-180,180,1);Bar(nameof(Look.Elevation),2,89,1);
        Bar(nameof(Look.Sun),0,5,.02f,"Sun energy");Tint(nameof(Look.Day),"Sun colour");
        Bar(nameof(Look.Softness),0,3,.05f,"Sun angle");Bar(nameof(Look.Bias),.005f,.3f,.005f);
        Bar(nameof(Look.Distance),20,200,1,"Shadow distance");
        Choice(nameof(Look.Filter),"Shadow filter","Hard","Very low","Low","Medium","High","Ultra");
        Group("AMBIENT & MATERIALS");
        Flag(nameof(Look.Sky),"Mix ambient with sky");
        Bar(nameof(Look.Ambient),0,2);Tint(nameof(Look.Shade),"Ambient colour");
        Flag(nameof(Look.Surfaces),"Material finishes");
        Group("CONTACT SHADING");
        Flag(nameof(Look.AO),"Ambient occlusion  /  SSAO");
        Choice(nameof(Look.Occlusion),"Quality","Very low","Low","Medium","High","Ultra");
        Bar(nameof(Look.Radius),.1f,3);Bar(nameof(Look.Intensity),0,5);
        Bar(nameof(Look.Sharpness),0,1);Bar(nameof(Look.Direct),0,1,.01f,"Light influence");
        Group("INDIRECT LIGHT");
        Flag(nameof(Look.Indirect),"Screen-space bounce  /  SSIL");
        Bar(nameof(Look.Reach),.1f,10,.05f,"SSIL radius");Bar(nameof(Look.Bounce),0,5,.02f,"SSIL intensity");
        Flag(nameof(Look.GI),"Dynamic global light  /  SDFGI");
        Bar(nameof(Look.GIAmount),0,3,.02f,"GI energy");
        Group("TONE & COLOUR");
        Choice(nameof(Look.Tone),"Tonemapper","Linear","Reinhard","Filmic","ACES","AgX");
        Bar(nameof(Look.Exposure),.3f,2);Bar(nameof(Look.White),1,12,.1f,"White point");
        Bar(nameof(Look.Contrast),.65f,1.4f);Bar(nameof(Look.Saturation),0,1.6f);Bar(nameof(Look.Brightness),.7f,1.3f);
        Group("ATMOSPHERE & EDGES");
        Flag(nameof(Look.Fog),"Haze");Flag(nameof(Look.Depth),"Distance-based haze");
        Bar(nameof(Look.Density),0,1,.0001f);Bar(nameof(Look.Start),0,50,1,"Near distance");
        Bar(nameof(Look.End),51,350,1,"Far distance");Bar(nameof(Look.Curve),.25f,4);
        Tint(nameof(Look.Mist),"Haze colour");
        Choice(nameof(Look.AA),"MSAA","Off","2×","4×","8×");
        Flag(nameof(Look.Glow),"Glow");Bar(nameof(Look.GlowAmount),0,1,.01f,"Glow intensity");

        var files=new HBoxContainer();stack.AddChild(files);
        for(int i=1;i<=3;i++)slot.AddItem($"Local {i}");
        files.AddChild(slot);
        void Button(string label,Action pressed)
        {
            var b=new Button{Text=label,SizeFlagsHorizontal=SizeFlags.ExpandFill};
            b.Pressed+=pressed;files.AddChild(b);
        }
        Button("Save",Save);Button("Load",Load);Button("Done",()=>Show(false));
        status.Modulate=new("ffc86e");stack.AddChild(status);
        stack.AddChild(new Label{Text="F7   Compare     Tab   Hide panel     Esc   Play"});
        Select(3);
        if(testDirectory==""&&Godot.FileAccess.FileExists(file))
        {
            using var cfg=new ConfigFile();
            if(cfg.Load(file)==Error.Ok)
            {
                slot.Select(Math.Clamp(cfg.GetValue("last","slot",0).AsInt32(),0,2));
                Load();
            }
        }
    }
    public void Show(bool open)
    {
        Open=panel.Visible=open;
        before=false;Apply();
        Input.MouseMode=open?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
    }
    public void HidePanel()=>panel.Visible=!panel.Visible;
    public void Compare(){before=!before;Apply();}
    public void Select(int which)
    {
        preset.Select(which);look=Look.Preset(which);Refresh();
        status.Text="Camera and pose locked while open";
    }
    public void Trial(int index)
    {
        Select(index<5?index:3);
        if(index==5)look.Tone=(int)Godot.Environment.ToneMapper.Filmic;
        if(index==6)look.Tone=(int)Godot.Environment.ToneMapper.Agx;
        if(index==7)look.Tone=(int)Godot.Environment.ToneMapper.Linear;
        if(index==8)look.GI=true;
        Apply();
    }
    void Apply()
    {
        (before?original:look).Apply(world,scout,viewport);
        heading.Text=before?"Original  /  PW.0A":"Rendering & atmosphere";
        compare.Text=before?"F7   Return":"F7   Original";
        frames=0;started=GetTimestamp();meter.Text="Sampling frame time…";
    }
    public void Measure()
    {
        double elapsed=(GetTimestamp()-started)*1000d/Frequency;
        if(++frames<2||elapsed<500)return;
        meter.Text=$"{frames*1000/elapsed:F0} FPS    ·    {elapsed/frames:F2} ms / frame    ·    {DisplayServer.WindowGetSize().X} × {DisplayServer.WindowGetSize().Y}";
        started=GetTimestamp();frames=0;
    }
    void Refresh()
    {
        refreshing=true;
        foreach(var read in sync)read();
        refreshing=false;before=false;Apply();
    }
    void Changed()
    {
        if(refreshing)return;
        before=false;preset.Select(Look.Names.Length);Apply();
        status.Text="Custom    ·    Save to keep";
    }
    void Group(string text)=>list.AddChild(new Label{Text=text,Modulate=new("80e1c5"),CustomMinimumSize=new(0,38)});
    HBoxContainer Row(string text)
    {
        var line=new HBoxContainer{CustomMinimumSize=new(0,34)};
        line.AddChild(new Label{Text=text,CustomMinimumSize=new(145,0)});
        list.AddChild(line);return line;
    }
    void Bar(string key,float min,float max,float step=.01f,string? label=null)
    {
        var row=Row(label??key);var field=typeof(Look).GetField(key)!;
        var bar=new HSlider{MinValue=min,MaxValue=max,Step=step,SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter};
        var text=new Label{CustomMinimumSize=new(62,0),HorizontalAlignment=HorizontalAlignment.Right};
        row.AddChild(bar);row.AddChild(text);
        void Set(double v){text.Text=v.ToString("0.####");field.SetValue(look,(float)v);}
        bar.ValueChanged+=v=>{Set(v);Changed();};
        sync.Add(()=>{bar.SetValueNoSignal((float)field.GetValue(look)!);Set(bar.Value);});
    }
    void Flag(string key,string text)
    {
        var field=typeof(Look).GetField(key)!;
        var b=new CheckButton{Text=text};list.AddChild(b);
        b.Toggled+=v=>{field.SetValue(look,v);Changed();};
        sync.Add(()=>b.SetPressedNoSignal((bool)field.GetValue(look)!));
    }
    void Tint(string key,string text)
    {
        var field=typeof(Look).GetField(key)!;
        var b=new ColorPickerButton{EditAlpha=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};Row(text).AddChild(b);
        b.ColorChanged+=c=>{field.SetValue(look,c);Changed();};
        sync.Add(()=>b.Color=(Color)field.GetValue(look)!);
    }
    void Choice(string key,string text,params string[] options)
    {
        var field=typeof(Look).GetField(key)!;
        var b=new OptionButton{SizeFlagsHorizontal=SizeFlags.ExpandFill};Row(text).AddChild(b);
        foreach(string option in options)b.AddItem(option);
        b.ItemSelected+=i=>{field.SetValue(look,(int)i);Changed();};
        sync.Add(()=>{
            int i=Math.Clamp((int)field.GetValue(look)!,0,options.Length-1);
            b.Select(i);field.SetValue(look,i);
        });
    }
    void Save()
    {
        if(before){status.Text="Return to the edited look to save";return;}
        using var cfg=new ConfigFile();
        if(Godot.FileAccess.FileExists(file)&&cfg.Load(file)!=Error.Ok){status.Text="Could not read local presets";return;}
        cfg.SetValue("last","slot",slot.Selected);
        foreach(var field in typeof(Look).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public))
        {
            Variant value=field.GetValue(look) switch
            {
                float f=>Variant.From(f),int i=>Variant.From(i),bool b=>Variant.From(b),Color c=>Variant.From(c),
                _=>throw new InvalidDataException(field.Name)
            };
            cfg.SetValue(slot.Text,field.Name,value);
        }
        status.Text=cfg.Save(file)==Error.Ok?$"{slot.Text} saved    ·    Active on launch":"Could not save";
    }
    void Load()
    {
        using var cfg=new ConfigFile();
        if(cfg.Load(file)!=Error.Ok||!cfg.HasSection(slot.Text)){status.Text="Empty slot";return;}
        look=Look.Preset(3);
        foreach(var f in typeof(Look).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public))
        {
            if(!cfg.HasSectionKey(slot.Text,f.Name))continue;
            var v=cfg.GetValue(slot.Text,f.Name);
            if(f.FieldType==typeof(float)&&float.IsFinite(v.AsSingle()))f.SetValue(look,v.AsSingle());
            if(f.FieldType==typeof(int))f.SetValue(look,v.AsInt32());
            if(f.FieldType==typeof(bool))f.SetValue(look,v.AsBool());
            if(f.FieldType==typeof(Color)&&v.VariantType==Variant.Type.Color)f.SetValue(look,v.AsColor());
        }
        preset.Select(Look.Names.Length);Refresh();status.Text=$"{slot.Text} loaded";
    }
    public void Check()
    {
        Select(1);Save();slot.Select(1);Select(2);Save();
        slot.Select(0);Load();
        if(!Mathf.IsEqualApprox(look.Saturation,1.13f)||look.Sky)throw new InvalidDataException("preset slots");
        Compare();
        if(world.SkyLight.AmbientLightEnergy!=1.05f||Detailed)throw new InvalidDataException("original");
        Select(3);
    }
}
