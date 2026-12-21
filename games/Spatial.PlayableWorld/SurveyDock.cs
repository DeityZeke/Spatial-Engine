using Godot;
using static Godot.Vector3;
using static Windward.SurveyMap;

namespace Windward;

internal sealed partial class Survey
{
    internal bool Cursor,Minimal;
    internal int Drawer=-1;
    readonly VBoxContainer rail=new(),sheet=new();
    readonly PanelContainer railBox=new(),sheetBox=new(),buttonsBox=new();
    readonly HBoxContainer controls=new();
    readonly Dictionary<int,VBoxContainer> pages=[];
    internal readonly Dictionary<string,Button> Buttons=[];
    internal readonly Dictionary<string,HSlider> Sliders=[];
    readonly List<Action> sync=[];
    readonly Label hint=new(),caption=new();
    internal readonly ItemList list=new();
    internal readonly LineEdit number=new(){PlaceholderText="Millimetres",MaxLength=6};
    internal readonly LineEdit search=new(){PlaceholderText="Filter by name or ID",MaxLength=32};
    readonly List<int> indices=[];
    string listSignature="";
    bool syncing,showCard=true;

    internal string WatchText=>watch.Text;
    internal void SetCursor(bool value)
    {
        if(value){Hidden=false;Minimal=false;}
        if(Cursor!=value)
        {
            Cursor=value;
            Input.MouseMode=value?Input.MouseModeEnum.Visible:Input.MouseModeEnum.Captured;
            if(!Cursor)camera.GetViewport().GuiReleaseFocus();
        }
        nextSample=0;
    }
    // Let Godot deliver mouse, text and scroll events to its GUI. No gameplay
    // dispatch while browsing. Capture changes consume the triggering event.
    internal bool PointerInput(InputEvent e,out bool handled)
    {
        handled=false;
        if(e is InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Right})
        {
            handled=true;SetCursor(false);return true;
        }
        if(e is not InputEventKey{Pressed:true} key)return true;
        var k=key.PhysicalKeycode;
        var field=camera.GetViewport().GuiGetFocusOwner() as LineEdit;
        if(k==Key.Escape)
        {
            if(field!=null)field.ReleaseFocus();
            else if(Drawer>=0)Open(-1);
            else SetCursor(false);
            handled=true;return true;
        }
        if(field!=null&&k!=Key.F7&&k!=Key.F8)return true;
        if(k is Key.F1 or Key.F3 or Key.F4 or Key.F6 or Key.B){SetCursor(false);return false;}
        return k is not (Key.F7 or Key.F8 or Key.I or Key.H or Key.J or Key.Tab or Key.L);
    }

    void Hot(Key key,bool shift=false)
    {
        using var e=new InputEventKey{PhysicalKeycode=key,Pressed=true,ShiftPressed=shift};
        InputEvent(e);
    }
    internal void Open(int id)
    {
        Drawer=id;Page=id is 7 or 8?id-6:0;
        if(Page!=1)corner=null;
        if(id==7)Regions=true;
        if(id==8)Markers=true;
        if(id>=0)Minimal=false;
        listSignature="";search.Clear();Dirty();
    }

    static Label LabelIn(Control parent,string text,int size=18,string color=Muted)
    {
        var l=new Label{Text=text,MouseFilter=Control.MouseFilterEnum.Ignore};
        l.AddThemeFontSizeOverride("font_size",size);l.AddThemeColorOverride("font_color",new(color));
        parent.AddChild(l);return l;
    }
    static HBoxContainer Row(Control parent)
    {
        var row=new HBoxContainer();parent.AddChild(row);return row;
    }
    static StyleBoxFlat Tile(string color)
    {
        var box=Backdrop(8);box.BgColor=new(color);box.BorderWidthBottom=box.BorderWidthTop=box.BorderWidthLeft=box.BorderWidthRight=0;
        box.CornerRadiusBottomLeft=box.CornerRadiusBottomRight=box.CornerRadiusTopLeft=box.CornerRadiusTopRight=7;
        return box;
    }
    Button ButtonIn(Control parent,string id,string label,string help,Action press,Func<bool>? selected=null)
    {
        var b=new Button{Text=label,TooltipText=help,CustomMinimumSize=new(0,41),FocusMode=Control.FocusModeEnum.None,
            SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,MouseDefaultCursorShape=Control.CursorShape.PointingHand};
        b.AddThemeFontSizeOverride("font_size",18);
        b.AddThemeStyleboxOverride("normal",Tile("19374a"));
        b.AddThemeStyleboxOverride("hover",Tile("32607a"));
        b.AddThemeStyleboxOverride("pressed",Tile("146762"));
        b.AddThemeStyleboxOverride("hover_pressed",Tile("167e76"));
        b.AddThemeColorOverride("font_pressed_color",new("adffdf"));
        b.AddThemeStyleboxOverride("disabled",Tile("142b3b"));
        b.ToggleMode=selected!=null;
        if(selected!=null)sync.Add(()=>b.SetPressedNoSignal(selected()));
        b.Pressed+=()=>{press();nextSample=0;};
        parent.AddChild(b);Buttons.Add(id,b);return b;
    }
    void Slide(Control parent,string id,string label,double min,double max,double step,Func<double> read,Action<double> write)
    {
        var l=LabelIn(parent,label);
        HSlider slider=new(){MinValue=min,MaxValue=max,Step=step,CustomMinimumSize=new(0,32),Scrollable=false};
        parent.AddChild(slider);Sliders.Add(id,slider);
        slider.ValueChanged+=v=>{if(!syncing){write(v);Dirty();}};
        sync.Add(()=>{slider.SetValueNoSignal(read());l.Text=$"{label}    {read():0.###}";});
    }
    void SetupDock()
    {
        void Panel(PanelContainer box,Control child)
        {
            hud.AddChild(box);box.AddThemeStyleboxOverride("panel",Backdrop(12));box.AddChild(child);
        }
        Panel(railBox,rail);Panel(sheetBox,sheet);Panel(buttonsBox,controls);
        railBox.Position=new(26,26);railBox.CustomMinimumSize=new(235,0);
        sheetBox.Position=new(275,26);sheetBox.CustomMinimumSize=new(374,0);
        LabelIn(rail,"  W I N D W A R D    /    01",16,Sea);
        LabelIn(rail,"  Survey",27,"ffffff");
        string[] names=["Materials","Durability","Structure","Identity","Collision","Occupancy","Volumes","Probes","Cutaway","X-ray"];
        string[] tips=["Colour by construction stock","Show current health","Grounds, carriers and support links",
            "Colour each piece by ID","Draw physical shapes and ramps","Published cells and local tests",
            "Explore or author regions","Place, monitor and compare points","Filter by a horizontal or vertical slab","See overlay geometry through walls"];
        for(int i=1;i<=10;i++)
        {
            int n=i;
            var row=Row(rail);
            var b=ButtonIn(row,"layer"+n,$"  {n%10}     {names[n-1]}",tips[n-1]+"  ·  "+n%10,()=>{
                Hot(Key.Key1+(n%10)-1);
                if(n is >=6 and <=9)Open(On(n)?n:-1);
            },()=>On(n));
            b.Alignment=HorizontalAlignment.Left;
            if(n is >=6 and <=9)
            {
                var opts=ButtonIn(row,"page"+n,"›","Manage "+names[n-1],()=>Open(Drawer==n?-1:n),()=>Drawer==n);
                opts.CustomMinimumSize=new(42,0);opts.SizeFlagsHorizontal=Control.SizeFlags.ShrinkEnd;
            }
        }
        ButtonIn(rail,"style","Display settings","Opacity, range and labels",()=>Open(Drawer==0?-1:0),()=>Drawer==0);
        var bottom=Row(rail);
        ButtonIn(bottom,"mini","Minimal","Leave just the measurements",()=>{Open(-1);Minimal=true;SetCursor(false);});
        ButtonIn(bottom,"exit","Close","I or F8",Toggle);
        rail.AddChild(hint);hint.AddThemeFontSizeOverride("font_size",17);hint.AddThemeColorOverride("font_color",new(Sea));
        var head=Row(sheet);
        head.AddChild(caption);caption.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        caption.AddThemeFontSizeOverride("font_size",22);
        ButtonIn(head,"dismiss","×","Collapse settings",()=>Open(-1)).SizeFlagsHorizontal=Control.SizeFlags.ShrinkEnd;
        foreach(int id in new[]{0,6,7,8,9,11,12})
        {
            var page=new VBoxContainer();pages[id]=page;sheet.AddChild(page);
        }
        SetupLayers();SetupAuthoring();SetupHeat();
        rail.MoveChild(Buttons["thermal"].GetParent(),12);
        ButtonIn(controls,"details","Details   J","Expand technical information",()=>{showCard=true;if(Page==2)Open(-1);Hot(Key.J);},()=>Detail);
        ButtonIn(controls,"lock","Lock   L","Freeze the survey selection",()=>Hot(Key.L),()=>Locked);
        ButtonIn(controls,"card","Hide","Show or hide the selection card",()=>showCard=!showCard);
    }

    bool On(int n)=>n switch{<=4=>(int)Surface==n,5=>Collision,6=>Grid,7=>Regions,8=>Markers,9=>Slice,_=>Through};
    void SetupLayers()
    {
        var settings=pages[0];
        Slide(settings,"alpha","Fill  %",5,95,1,()=>Math.Round(Opacity*100),v=>{Opacity=(float)v/100;paints.Clear();});
        Slide(settings,"border","Outline  %",10,100,1,()=>Math.Round(Border*100),v=>Border=(float)v/100);
        Slide(settings,"range","Range  m",4,32,1,()=>Range,v=>Range=(int)v);
        ButtonIn(settings,"labels","Names   M","World-space labels",()=>Hot(Key.M),()=>Labels);
        ButtonIn(settings,"hide","Hide interface   H","Press H again to restore",()=>Hot(Key.H));
        ButtonIn(settings,"clear","Clear overlays","Backspace on Layers",()=>Hot(Key.Backspace));
        var grid=pages[6];
        LabelIn(grid,"Construction   /   500 mm");
        foreach(var mode in new[]{GridMode.Published,GridMode.Counts,GridMode.Overlap,GridMode.Centre})
        {
            if(mode==GridMode.Overlap)LabelIn(grid,"Local reconstruction   /   17³");
            ButtonIn(grid,mode.ToString(),mode switch{GridMode.Counts=>"Contribution counts",GridMode.Centre=>"Centre sampling",GridMode.Overlap=>"Geometric overlap",_=>"Published cells"},
                "O   ·   Cycle mode",()=>{Release();Mode=mode;Grid=true;Dirty();},()=>Mode==mode&&Grid);
        }
        var sizes=Row(grid);
        for(int i=0;i<Sizes.Length;i++)
        {
            int r=i;
            ButtonIn(sizes,"size"+i,Sizes[i]+" m","U   ·   Local resolution",()=>{
                Release();Grid=true;Resolution=r;if(Mode<GridMode.Overlap)Mode=GridMode.Overlap;Dirty();
            },()=>Mode is GridMode.Overlap or GridMode.Centre&&Resolution==r);
        }
        ButtonIn(grid,"hold","Hold comparison   K","Retain the published view or release it",()=>Hot(Key.K),()=>Held!=null);
        ButtonIn(grid,"flue","Chimney test   P","Aim near a chimney to inspect its bore",()=>Hot(Key.P),()=>chimney!=null);
        var cut=pages[9];
        ButtonIn(cut,"slice","Slice   9","Show intersecting construction",()=>Hot(Key.Key9),()=>Slice);
        var axes=Row(cut);
        for(int i=0;i<3;i++)
        {
            int axis=i;
            ButtonIn(axes,"axis"+axis,"XYZ"[axis].ToString(),"Choose slice normal",()=>{Axis=axis;Slice=true;Height=Point[axis];Dirty();},()=>Axis==axis);
        }
        Slide(cut,"height","Plane  m",-40,40,.01,()=>Height,v=>{Height=(float)v;Slice=true;});
        Slide(cut,"width","Thickness  m",.25,10,.25,()=>Thickness,v=>Thickness=(float)v);
        ButtonIn(cut,"isolate","Isolate selected volume","Apply the volume filter",()=>{Isolate=!Isolate;Dirty();},()=>Isolate);
        LabelIn(cut,"PgUp / PgDn    Move plane\n, / .    Change thickness");
    }

    readonly VBoxContainer manager=new();
    void SetupAuthoring()
    {
        var probes=pages[8];
        var modes=Row(probes);
        foreach(var mode in Enum.GetValues<Placement>())
            ButtonIn(modes,mode.ToString(),mode.ToString(),mode switch{
                Placement.Surface=>"2 mm inside the struck face",Placement.Adjacent=>"Outward along the face normal",_=>"Distance along the camera ray"},
                ()=>{PlacementMode=mode;Markers=true;},()=>PlacementMode==mode);
        var presets=Row(probes);
        foreach(int mm in new[]{10,50,100,250,500,1000})
            ButtonIn(presets,"mm"+mm,mm.ToString(),"Adjacent offset in millimetres",()=>{PlacementMode=Placement.Adjacent;Offset=mm;});
        var distance=Row(probes);
        var unit=LabelIn(distance,"Depth   mm");
        distance.AddChild(number);number.CustomMinimumSize=new(90,39);number.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        number.TextSubmitted+=_=>ApplyDistance();
        ButtonIn(distance,"apply","Set","Apply integer millimetres",ApplyDistance);
        sync.Add(()=>{
            presets.Visible=PlacementMode==Placement.Adjacent;distance.Visible=PlacementMode!=Placement.Surface;
            unit.Text=PlacementMode==Placement.Free?"Depth   mm":"Offset   mm";
            if(!number.HasFocus())number.Text=(PlacementMode==Placement.Free?Depth:Offset).ToString();
        });
        var add=Row(probes);
        ButtonIn(add,"place","Place   N","Place the preview at fixed world coordinates",()=>Hot(Key.N));
        ButtonIn(add,"relocate","Move here","Enter   ·   Relocate and clear previous history",()=>Hot(Key.Enter));
        var region=pages[7];
        ButtonIn(region,"corner","First corner   N","Pick opposite corners with the reticle",()=>Hot(Key.N));
        ButtonIn(region,"island","Isolate   X","Show only selected region contributors",()=>Hot(Key.X),()=>Isolate);
        sheet.AddChild(manager);
        manager.AddChild(search);search.CustomMinimumSize=new(0,39);
        search.TextChanged+=_=>{listSignature="";if(Managing)UpdateList();nextSample=0;};
        manager.AddChild(list);list.CustomMinimumSize=new(0,188);list.AddThemeFontSizeOverride("font_size",19);
        list.AddThemeConstantOverride("v_separation",7);
        list.ItemSelected+=i=>{
            if(!Managing||i<0||i>=indices.Count)return;
            if(Page==1){Area=indices[(int)i];Dirty();}
            else {Probe=indices[(int)i];nextSample=0;}
        };
        var row=Row(manager);
        ButtonIn(row,"name","Rename","R   ·   Enter confirms",()=>Hot(Key.R));
        ButtonIn(row,"visible","Visible","V   ·   Toggle visibility",()=>Hot(Key.V),
            ()=>Page==1?map.Areas[Area].Visible:map.Probes.Count>0&&map.Probes[Probe].Visible);
        ButtonIn(row,"delete","Delete","Remove user item",()=>Hot(Key.Delete));
        row=Row(manager);
        ButtonIn(row,"color","Colour","Cycle display colour",()=>Hot(Key.C));
        ButtonIn(row,"rate","Interval","C   ·   Change observation interval",()=>Hot(Key.C));
        ButtonIn(row,"pause","Paused","X   ·   Toggle observation",()=>Hot(Key.X),
            ()=>map.Probes.Count>0&&!map.Probes[Probe].Enabled);
        ButtonIn(row,"pin","Pin","Monitor up to four points",Pin,()=>map.Probes.Count>0&&comparison.Contains(map.Probes[Probe].Id));
        ButtonIn(manager,"focus","Inspect centre","Lock Survey to the selected world position",()=>{
            if(!CanEdit())return;
            Point=Page==1?Bounds(Selected.Bounds).GetCenter():map.Probes[Probe].Point;
            Locked=true;LockedId=0;Bore="";chimney=null;Dirty();
        });
        ButtonIn(manager,"step","Step","G   ·   Cycle movement increment",()=>Hot(Key.G));
        foreach(bool resize in new[]{false,true})
        {
            var move=Row(manager);LabelIn(move,resize?"Size":"Move");
            foreach(var (key,label) in new[]{(Key.Left,"X−"),(Key.Right,"X+"),(Key.Pagedown,"Y−"),(Key.Pageup,"Y+"),(Key.Up,"Z−"),(Key.Down,"Z+")})
                ButtonIn(move,(resize?"resize":"move")+key,label,"Adjust by one step",()=>Hot(key,resize));
            sync.Add(()=>move.Visible=Page==1?map.Areas[Area].User:!resize&&map.Probes.Count>0);
        }
    }

    void ApplyDistance()
    {
        if(int.TryParse(number.Text,out int mm))
        {
            if(PlacementMode==Placement.Free)Depth=Math.Clamp(mm,10,60000);
            else Offset=Math.Clamp(mm,1,10000);
        }
        number.ReleaseFocus();nextSample=0;
    }
    bool Managing=>Active&&!Hidden&&!Minimal&&!bench.Active&&Page is 1 or 2&&Drawer==Page+6;
    int SelectedIndex=>Page==1?Area:Probe;
    long ManagedId=>Page==1?map.Areas[Area].Id:map.Probes[Probe].Id;
    long renameId;
    bool CanEdit()
    {
        if(!Managing)return false;
        UpdateList();
        return indices.Contains(SelectedIndex);
    }
    void Pin()
    {
        if(!CanEdit()||Page!=2)return;
        int id=map.Probes[Probe].Id;
        if(!comparison.Remove(id)&&comparison.Count<4)comparison.Add(id);
        Markers=true;
    }
    void UpdateList()
    {
        bool region=Page==1;
        int count=region?map.Areas.Count:map.Probes.Count;
        int index=region?Area:Probe;
        string signature=$"{Page}/{count}/{search.Text}";
        if(signature!=listSignature)
        {
            listSignature=signature;list.Clear();indices.Clear();
            for(int i=0;i<count;i++)
            {
                string title=region?$"#{map.Areas[i].Id}    {map.Areas[i].Name}":$"#{map.Probes[i].Id}    {map.Probes[i].Name}";
                if(!title.Contains(search.Text,StringComparison.OrdinalIgnoreCase))continue;
                indices.Add(i);list.AddItem(title);
            }
        }
        int selected=indices.IndexOf(index);
        if(selected<0&&indices.Count>0)
        {
            selected=0;
            if(region){Area=indices[0];Dirty();}else Probe=indices[0];
        }
        if(selected>=0&&!list.IsSelected(selected)){list.Select(selected);list.EnsureCurrentIsVisible();}
        if(selected<0)list.DeselectAll();
        Buttons["corner"].Text=corner==null?"First corner   N":"Finish box   N";
        Buttons["place"].Disabled=!CanPlace||count>=MaxProbes;
        Buttons["relocate"].Disabled=!CanPlace||count==0;
        Buttons["color"].Visible=region;
        Buttons["rate"].Visible=Buttons["pin"].Visible=Buttons["pause"].Visible=!region;
        Buttons["name"].Disabled=Buttons["focus"].Disabled=Buttons["visible"].Disabled=count==0;
        Buttons["delete"].Disabled=count==0||region&&!map.Areas[Area].User;
        Buttons["pause"].Disabled=Buttons["rate"].Disabled=count==0;
        Buttons["pin"].Disabled=count==0||comparison.Count==4&&!comparison.Contains(map.Probes[Probe].Id);
        if(selected<0)foreach(string id in new[]{"name","focus","visible","delete","pause","rate","pin","relocate"})
            Buttons[id].Disabled=true;
        Buttons["color"].Disabled=Buttons["island"].Disabled=selected<0;
        foreach(var (id,button) in Buttons)
            if(id.StartsWith("move",StringComparison.Ordinal)||id.StartsWith("resize",StringComparison.Ordinal))
                button.Disabled=selected<0;
        if(count==0)Buttons["pause"].Text="Pause";
        if(!region&&count>0)
        {
            Buttons["rate"].Text=map.Probes[Probe].Interval+" ms";
            Buttons["pause"].Text=map.Probes[Probe].Enabled?"Pause":"Resume";
            Buttons["pin"].Text=comparison.Contains(map.Probes[Probe].Id)?"Unpin":"Pin";
        }
        Buttons["step"].Text=$"Step    {Steps[Step]*1000:0} mm    ·    G";
    }

    void RenderDock(Vector2 size,bool build)
    {
        cross.Visible=!build;cross.Position=size/2-new Vector2(10,21);
        railBox.Visible=!build&&!Minimal;
        sheetBox.Visible=railBox.Visible&&Drawer>=0;
        controls.Visible=buttonsBox.Visible=railBox.Visible;
        if(railBox.Visible)
        {
            hint.Text=Cursor?"  F7  /  RMB    Resume":"  F7    Use mouse";
            if(sheetBox.Visible)
            {
                caption.Text=Drawer switch{6=>"Occupancy",7=>"Volumes",8=>"Probes",9=>"Cutaway",11=>"Temperature",12=>"Air history",_=>"Display"};
                foreach(var pair in pages)pair.Value.Visible=Drawer==pair.Key;
                manager.Visible=Page!=0;
                if(Page!=0)UpdateList();
            }
            syncing=true;foreach(var refresh in sync)refresh();syncing=false;
            if(sheetBox.Visible)sheetBox.ResetSize();
            Buttons["card"].Text=showCard?"Hide":"Show";
            buttonsBox.Position=new(size.X-442,26);
        }
        menu.Visible=!build;
        if(menu.Visible)
        {
            menu.Position=new(26,Minimal?26:railBox.Position.Y+railBox.Size.Y+12);
            menu.Text=Minimal?Title("F7  Menu     I  Exit"):Legend()+
                (Slice?$"\nSlab  {"XYZ"[Axis]}   {Height:0.##} ± {Thickness/2:0.##} m":"")+
                (Isolate?"\nIsolated   "+Safe(map.Areas[Area].Name):"")+
                (Markers?"\n"+Ink(Dawn,"■ Filled")+"  "+Ink(Sea,"■ Empty")+"  "+Ink("c5a6ff","■ Waiting"):"")+
                (Warning==""?"":"\n"+Ink(Dawn,Warning));
        }
        menu.ResetSize();
        bool conflict=ActionId>0&&(ActionId!=Target||Blocked(ActionId));
        card.Visible=build||conflict||!Minimal&&showCard;
        if(card.Visible)
        {
            string info=(Detail||Grid||Bore!="")&&Page!=2?AimInfo():Compact();
            if(build||conflict)
            {
                string status=Blocked(ActionId)?"HIDDEN   ·   ACTION BLOCKED":ActionId==0?"NO EDIT TARGET":"PHYSICAL TARGET";
                info=Ink(Blocked(ActionId)?"ff907e":Sea,$"[b]{status}   {(ActionId>0?"#"+ActionId:"")}[/b]")+
                    (conflict&&ActionId!=Target?"\nSurvey selection differs":"")+"\n"+info;
            }
            if(!build&&Page!=0&&indices.Count==0)info+="\n\nNo matching selection";
            else if(!build&&Page==1)info+="\n\n"+RegionInfo();
            else if(!build&&Page==2)info+="\n\n"+ProbeInfo();
            if(!build&&Drawer is 11 or 12)info=ThermalInfo();
            if(map.RecoveryWarning!="")info+="\n"+Ink(Dawn,map.RecoveryWarning);
            card.Text=info;card.ResetSize();card.Position=new(size.X-442,build?26:97);
        }
        if(bench.Heat!=null)ThermalHud(size,build);
        watch.Visible=comparison.Count!=0;
        if(watch.Visible)
        {
            string text=Title("PINNED    /    "+comparison.Count)+(Markers?"":Dim("    Sampling off"));
            foreach(int id in comparison)
            {
                var p=map.Probes.Find(m=>m.Id==id);
                if(p!=null)text+="\n"+Safe(p.Name[..Math.Min(11,p.Name.Length)])+"    "+(AirPins?AirText(p):ReadingText(p));
            }
            watch.Text=text;watch.ResetSize();watch.Position=new(size.X-442,size.Y-(build?330:190));
            if(card.Visible&&card.Position.Y+card.Size.Y>watch.Position.Y-10)watch.Position=new(294,size.Y-(build?330:185));
        }
    }
    string Compact()
    {
        string title=Title(Locked?"LOCKED":"SURVEY");
        if(!world.Pieces.TryGetValue(Target,out var m))
            return title+"   "+(Target<0?"Terrain / prop":Target==0?"Free point":"Removed #"+Target)+"\n"+Dim(PositionText(Point));
        var p=m.Data;
        return title+"    "+Ink(Dawn,"#"+Target)+"\n[b]"+Kit.Title(p.Kind)+"[/b]   ·   "+p.Stock+
            $"   ·   {p.Life-p.Wear}/{p.Life} HP"+(p.Leaf?(p.Open?"   Open":"   Closed"):"")+
            (Surface==Tint.Support?$"\n{supports.Count} supports    ·    {dependents.Count} dependents":"")+
            (Page==1?"\n"+Dim(Meets(m,Selected.Bounds,false)?"Intersects region":Meets(m,Selected.Bounds)?"Touches boundary":"Outside region"):"");
    }
}
