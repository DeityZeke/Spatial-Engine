using Godot;
using Spatial.Next;
using Spatial.Volumes;
using static Godot.Vector3;
using static Windward.SurveyMap;

namespace Windward;

internal sealed partial class Survey
{
    readonly CanvasLayer hud=new(){Layer=4,Visible=false};
    readonly RichTextLabel menu=new(),card=new(),watch=new();
    readonly Label cross=new(){Text="+"};
    readonly LineEdit rename=new(){MaxLength=32,PlaceholderText="Name · Enter to apply"};
    readonly Label[] tags=new Label[16];
    readonly VolumeId[] found=new VolumeId[MaxAreas];
    int tagCount;
    const string Sea="71e7d2",Dawn="ffcf79",Muted="abc4d2";
    static string Ink(string html,string text)=>$"[color=#{html}]{text}[/color]";
    static string Title(string text)=>Ink(Sea,$"[b]{text}[/b]");
    static string Dim(string text)=>Ink(Muted,text);
    static string Safe(string s)=>s.Replace("[","(").Replace("]",")");
    static StyleBoxFlat Backdrop(int margin)=>new(){
        BgColor=new("0d2132ef"),CornerRadiusTopLeft=13,CornerRadiusTopRight=13,CornerRadiusBottomLeft=13,CornerRadiusBottomRight=13,
        ContentMarginLeft=margin,ContentMarginRight=margin,ContentMarginTop=margin*.75f,ContentMarginBottom=margin*.75f,
        BorderColor=new("476574"),BorderWidthBottom=1,BorderWidthTop=1,BorderWidthLeft=1,BorderWidthRight=1};
    void Setup()
    {
        root.AddChild(hud);
        void Panel(RichTextLabel box,int width,int size)
        {
            hud.AddChild(box);box.BbcodeEnabled=true;box.FitContent=true;box.ScrollActive=false;
            box.MouseFilter=Control.MouseFilterEnum.Ignore;box.CustomMinimumSize=new(width,0);
            box.AddThemeFontSizeOverride("normal_font_size",size);box.AddThemeFontSizeOverride("bold_font_size",size);
            box.AddThemeConstantOverride("line_separation",2);
            box.AddThemeStyleboxOverride("normal",Backdrop(19));
        }
        Panel(menu,235,16);Panel(card,418,18);Panel(watch,410,18);
        SetupDock();
        hud.AddChild(cross);cross.AddThemeFontSizeOverride("font_size",27);cross.AddThemeConstantOverride("outline_size",5);
        for(int i=0;i<tags.Length;i++)
        {
            var l=tags[i]=new(){Visible=false,MouseFilter=Control.MouseFilterEnum.Ignore};
            l.AddThemeStyleboxOverride("normal",Backdrop(8));l.AddThemeFontSizeOverride("font_size",17);
            hud.AddChild(l);
        }
        hud.AddChild(rename);rename.Visible=false;rename.Size=new(425,55);
        rename.AddThemeFontSizeOverride("font_size",22);
        rename.TextSubmitted+=FinishName;
    }
    internal void FinishName(string text)
    {
        string name=Safe(text.Trim());
        if(name.Length is >0 and <=32&&CanEdit()&&ManagedId==renameId)
        {
            if(Page==1)map.Style(Area,map.Areas[Area] with{Name=name});
            if(Page==2)map.Edit(Probe,map.Probes[Probe] with{Name=name});
        }
        rename.Visible=false;listSignature="";Dirty();
    }

    string CandidateNames(Vector3 p)
    {
        int total=map.Query(p,found);
        if(total==0)return "None";
        string s="";
        for(int i=0;i<Math.Min(6,total);i++)
        {
            var a=map.Areas.Find(r=>r.Id==found[i].Value)!;
            s+=(i==0?"":" · ")+Safe(a.Name);
        }
        return s+(total>6?$"  +{total-6}":"");
    }
    static string PositionText(Vector3 p)=>$"{p.X:0.000}    {p.Y:0.000}    {p.Z:0.000} m";
    static string CellText(GridPoint c)=>$"{c.X}, {c.Y}, {c.Z}";
    static string ListIds(IEnumerable<int> ids)
    {
        var a=ids.ToArray();
        return a.Length==0?"none":string.Join(", ",a.Take(6))+(a.Length>6?$"  +{a.Length-6}":"");
    }
    string Legend()
    {
        string Chip(string color,string name)=>Ink(color,"■ "+name);
        string legend=Surface switch{
            Tint.Material=>Chip("ff9a37","Timber")+"   "+Chip("80baff","Stone")+"   "+Chip("d982ff","Iron"),
            Tint.Durability=>Chip("50efad","Full")+"   "+Chip(Dawn,"Worn")+"   "+Chip("ff635e","Critical"),
            Tint.Support=>Chip("50efad","Root")+"   "+Chip("48ecff","Carrier")+"   "+Chip("b891ff","Other")+
                "\n"+Dim("Mint links in · coral links out"),
            Tint.Identity=>Dim("One stable colour per piece ID"),
            _=>Dim("Original finishes")
        };
        if(Collision)legend+="\n"+Chip("48ecff","Construction colliders");
        if(Grid)legend+="\n"+(Mode switch{
            GridMode.Counts=>Chip("48ecff","1")+"  "+Chip("50efad","2")+"  "+Chip("ffcf59","3–4")+"  "+Chip("ff883e","5–8")+"  "+Chip("ff635e","9+")+" boxes",
            GridMode.History=>Chip("50efad","Added")+"  "+Chip("ff635e","Lost")+"  "+Chip("8caacc","Same"),
            GridMode.Published=>Chip("48ecff","Published   0.5 m"),
            _=>Chip(Mode==GridMode.Centre?"ffcf59":"b891ff",$"Diagnostic   {Mode}   {Sizes[Resolution]} m")
        });
        return legend;
    }
    static string Boxes(int n)=>n==1?"1 box":$"{n} boxes";
    string AimInfo()
    {
        var cell=Cell(Point);
        string text=Title(Locked?"LOCKED POINT":"RETICLE")+"     "+Dim(PositionText(Point));
        if(world.Pieces.TryGetValue(Target,out var m))
        {
            var p=m.Data;
            text+=$"\n[font_size=25][b]{Kit.Title(p.Kind)}[/b][/font_size]    "+Ink(Dawn,"#"+p.Id)+
                $"\n{p.Stock}    ·    {p.Life-p.Wear} / {p.Life} HP"+(p.Leaf?(p.Open?"    ·    Open":"    ·    Closed"):"");
            if(p.Kind is Part.CellarFlight or Part.Stairs&&Collision)text+="\n"+Ink(Sea,"Cyan ramp")+"   ·   "+Ink(Dawn,"Gold treads");
            if(p.Kind==Part.Casement)text+="\n"+Dim("Glass finish · stock is the frame");
            if(Surface==Tint.Support||Detail)
            {
                text+="\n"+Dim(world.TerrainRoot(p)?"Ground contact   ·   ":"Supports below / adjacent   ")+ListIds(supports.Select(n=>n.Data.Id))+
                    "\n"+Dim("Dependent contacts   ")+ListIds(dependents.Select(n=>n.Data.Id));
            }
            if(Page==1)text+="\n"+Dim(Meets(m,Selected.Bounds,false)?"Intersects selected region":Meets(m,Selected.Bounds)?"Touches region boundary":"Outside selected region");
            if(Detail)
            {
                var s=Kit.Materials[(int)p.Stock];
                text+=$"\nYaw {p.Angle*.1f:0.#}°   ·   {Boxes(m.Parts.Length)}\nBounds   {PositionText(m.Bounds.Size)}"+
                    $"\n{ s.Thermal }   ·   {s.Structural}\nDensity {s.Density}   ·   strength {s.Strength}  (kit)"+
                    "\n"+Dim("Contributor to   ")+string.Join(" · ",map.Areas.Where(t=>map.View.TryGet(new(t.Id),out var v)&&
                        v.Geometry.Any(g=>g.PieceId==Target)).Take(5).Select(t=>Safe(t.Name)));
            }
        }
        else text+="\n"+(Target<0?"Terrain or prop · stock unavailable":Target>0?"Removed component":"Free point · no collider");
        int boxes=world.Contributions(cell);
        text+="\n\n"+Title("PUBLISHED   /   0.5 m")+"     "+Dim("rev "+world.Observation.Revision)+
            $"\n[{CellText(cell)}]   {world.Observation.GetCell(cell)}    ·    {Boxes(boxes)}";
        if(Detail||Grid&&Mode==GridMode.Counts)
        {
            world.Nearby(Origin(cell),9,near);
            var parts=near.Where(m=>m.Parts.Any(b=>Building.Contributes(b,cell))).ToArray();
            text+=$"\n{parts.Length} {(parts.Length==1?"piece":"pieces")}    "+string.Join("  ",parts.Take(4).Select(m=>$"#{m.Data.Id} {m.Data.Stock}"));
            if(parts.Length>4)text+="  +"+(parts.Length-4);
        }
        if(Held!=null)
        {
            text+="\n"+Ink(Dawn,$"Held r{Held.Revision}   {Held.GetCell(cell)}")+
                $"\nRegions r{Prior!.Revision} → r{map.View.Revision}";
            if(Prior.TryGet(Selected.Id,out var old))text+=$"    refs {old.Geometry.Length} → {Selected.Geometry.Length}";
        }
        if(Grid&&Mode is GridMode.Overlap or GridMode.Centre)
        {
            var sample=(Vector3I)(Point/Sizes[Resolution]).Floor();
            var box=new Aabb((Vector3)sample*Sizes[Resolution],One*Sizes[Resolution]);
            string result=!InSlice(box)||!InArea(box)?"filtered":samples.Contains(sample)?"occupied":"empty";
            text+="\n"+Ink("cbb0fe",$"Diagnostic   {Sizes[Resolution]} m   ·   {result}");
        }
        if(Bore!="")text+="\n\n"+Ink(Dawn,Bore);
        text+="\n\n"+Title("BOUNDS CANDIDATES")+"\n"+Dim("Aim    ")+CandidateNames(Point)+"\n"+Dim("Body   ")+CandidateNames(player.Position+Vector3.Up);
        return text;
    }

    string RegionInfo()
    {
        var tag=map.Areas[Area];var v=Selected;
        var b=Bounds(v.Bounds);
        int overlaps=map.View.Query(v.Bounds,found)-1;
        string channels=v.Channels.Length==0?"Unbound":string.Join("  ",v.Channels.Take(4).Select(c=>$"{c.Channel.Value} → {c.ResourceId}"));
        return Title($"REGION    {Area+1} / {map.Areas.Count}")+"     "+Ink(Dawn,tag.User?"Custom":"Settlement")+
            $"\n[b]{Safe(tag.Name)}[/b]    #{tag.Id}    {(tag.Visible?"Visible":"Hidden")}"+
            $"\nStructure {v.StructuralRevision}   ·   Membership {v.MembershipRevision}"+
            $"\nSize   {PositionText(b.Size)}\n{v.Geometry.Length} contributors   ·   {overlaps} overlaps"+
            $"\nChannels   {channels}    ·    {(v.Id==bench.Heat?.Room?"Workshop air":"No air binding")}"+
            (Detail?"\n"+Dim("IDs  ")+ListIds(v.Geometry.Select(g=>(int)g.PieceId)):"");
    }
    string AirText(Marker p)
    {
        var h=map.Readings[p.Id];
        if(!p.Enabled)return Dim("Paused");
        if(!Markers)return Dim("Sampling off");
        if(Heat?.Current==null)return Dim("No provider");
        if(h.AirCount==0)return Dim("Waiting");
        var a=h.Latest;
        if(a.Geometry!=Heat.Geometry||a.Lifetime!=Heat.Lifetime)
            return Dim("Changed · waiting");
        if(time-a.At>p.Interval*.001+.25)return Dim("Stale");
        return a.Label+$"   {a.SourceMs*.001:0.0}s · read {time-a.At:0.0}s ago";
    }
    string ReadingText(Marker p)
    {
        var h=map.Readings[p.Id];
        if(!p.Enabled)return Dim("Paused");
        if(h.Count==0)return Ink("c5a6ff","Waiting");
        return Ink(PinColor(p).ToHtml(false),$"{h.Last.State}  {time-h.Last.Time:0.0}s ago");
    }
    string ProbeInfo()
    {
        string text=Title("PLACEMENT")+"   "+PlacementMode+"\n"+(CanPlace?PositionText(Proposed):"Aim at a surface");
        if(CanPlace)
        {
            if(PlacementMode!=Placement.Free)
                text+=$"\nHit {(HitId>0?"#"+HitId:"terrain / prop")}   {PositionText(Face)}\nNormal   {Normal.X:0.00}   {Normal.Y:0.00}   {Normal.Z:0.00}";
            text+="\n"+PointInfo(ProposedReading)+"\nAir   "+(bench.Heat?.Read(Proposed,time).Label??"No provider");
        }
        if(map.Probes.Count>0)
        {
            var p=map.Probes[Probe];var h=map.Readings[p.Id];
            text+="\n\n"+Title($"#{p.Id}   {Safe(p.Name)}")+$"\n{PositionText(p.Point)}\n"+ReadingText(p)+$"   ·   {p.Interval} ms";
            if(h.AirCount>0)text+="\nAir   "+AirText(p)+$"\nr{h.Latest.Revision}   ·   source {h.Latest.SourceMs*.001:0.0} s";
            if(h.Count>0)
            {
                text+="\n"+PointInfo(h.Last)+$"\n{h.Last.Time:0.0}s    r{h.Last.Revision}    [{CellText(h.Last.Cell)}]\n";
                for(int i=h.Count;i>0;i--)
                {
                    var r=h.Values[(h.Next-i+h.Values.Length)%h.Values.Length];
                    text+=Ink(r.State==PointOccupancy.Occupied?Dawn:Sea,r.State==PointOccupancy.Occupied?"■":"·");
                }
            }
        }
        text+="\n\n"+Title("BODY")+"    "+Dim("Cell / Air");
        foreach(var (name,y) in new[]{("Feet",.04f),("Knees",.48f),("Torso",player.Low?.76f:1.03f),("Eyes",player.Low?1.29f:1.64f)})
        {
            var r=map.Sample(player.Position+Vector3.Up*y,time);
            text+=$"\n{name}  +{y:0.00} m   {r.State}   ·   {bench.Heat?.Read(player.Position+Vector3.Up*y,time).Label??"No provider"}";
        }
        return text;
    }
    static string PointInfo(Reading r)=>$"Kit solid   {(r.Piece==0?"clear":"#"+r.Piece)}    ·    Cell   {r.State}\n{Boxes(r.Boxes)}   ·   {r.Contributors} {(r.Contributors==1?"part":"parts")}   ·   {r.Regions} areas";
    void Tag(Vector3 p,string text,Color color,Vector2 size)
    {
        if(tagCount==tags.Length||camera.IsPositionBehind(p))return;
        var pos=camera.UnprojectPosition(p);
        if(pos.X<(Drawer<0?380:744)||pos.X>size.X-546||pos.Y<60||pos.Y>size.Y-95)return;
        for(int i=0;i<tagCount;i++)
            if(Math.Abs(tags[i].Position.X+75-pos.X)<173&&Math.Abs(tags[i].Position.Y-pos.Y)<45)return;
        var label=tags[tagCount++];label.Visible=true;label.Text=text.Length>15?text[..14]+"…":text;label.ResetSize();label.Position=pos-new Vector2(75,0);
        label.AddThemeColorOverride("font_color",color);
    }
    void Card()
    {
        var size=camera.GetViewport().GetVisibleRect().Size;
        bool build=bench.Active;
        RenderDock(size,build);
        rename.Position=size/2-new Vector2(212,85);
        foreach(var l in tags)l.Visible=false;
        tagCount=0;
        if(!Labels||build||Minimal)return;
        if(Markers)foreach(var p in map.Probes)
            if(p.Visible&&p.Point.DistanceTo(camera.GlobalPosition)<=Range&&InSlice(new(p.Point,One*.01f))&&InArea(new(p.Point,One*.01f)))
                Tag(p.Point+Vector3.Up*.55f,p.Name,PinColor(p),size);
        if(Regions)foreach(var t in map.Areas)
            if(t.Visible&&(!Isolate||Selected.Id.Value==t.Id)&&map.View.TryGet(new(t.Id),out var v)&&
                Bounds(v.Bounds).Grow(Range).HasPoint(camera.GlobalPosition)&&InSlice(Bounds(v.Bounds)))
                Tag(Bounds(v.Bounds).GetCenter(),t.Name+"   #"+t.Id,new(Palette[t.Hue]),size);
        if(tagCount==tags.Length&&menu.Visible)menu.AppendText("\n"+Ink(Dawn,"16 label limit"));
    }
}
