using Godot;
using Spatial.Next;
using Spatial.Objects;
using Spatial.Volumes;
using static Godot.Vector3;
using static Godot.Mathf;
using static System.Diagnostics.Stopwatch;
using static Windward.SurveyMap;

namespace Windward;

internal enum Tint { None,Material,Durability,Support,Identity }
internal enum GridMode { Published,Counts,Overlap,Centre,History }

internal sealed partial class Survey
{
    readonly Node3D root;
    readonly Camera3D camera;
    readonly Workbench bench;
    readonly Motor player;
    readonly SurveyMesh layer,focus,markers,action,preview;
    SurveyMesh.GridBatch? gridBatch;
    readonly PhysicsRayQueryParameters3D ray=new(){CollisionMask=1};
    readonly Godot.Collections.Array<Rid> cut=[];
    SurveyMap map;
    Building world=>bench.World;
    internal bool Active,Hidden,Detail,Labels=true,Through,Isolate,Collision,Grid,Regions,Markers,Slice;
    internal Tint Surface=Tint.Material;
    internal GridMode Mode;
    internal int Page,Area=3,Probe,Axis=1,Resolution=1,Range=14,Step=1;
    internal float Height,Thickness=1,Opacity=.45f,Border=.8f;
    internal static readonly float[] Sizes=[1,.5f,.25f,.125f],Steps=[1,.5f,.1f,.01f,.001f];
    internal OccupancyView? Held;
    internal VolumeView? Prior;
    internal Vector3 Aim,Point;
    internal int Target,LockedId;
    internal bool Locked;
    Vector3? corner;
    Vector3 lastCentre,lastEye;
    GridPoint lastCell;
    int lastSelected=-1;
    long lastConstruction=-1,lastMap=-1;
    bool redraw=true;
    double time,nextSample;
    public long PrepareTicks,SubmitTicks,ObservationTicks,Refreshes;
    public int Vertices=>markers.Vertices+action.Vertices+preview.Vertices+layer.Vertices+focus.Vertices+60*Cells;
    internal int Pieces,Cells,Volumes,Pins,Candidates;
    internal string Warning="";
    internal string Bore="";
    Vector3? chimney;
    readonly List<Member> local=[],near=[],supports=[],dependents=[];
    readonly HashSet<int> painted=[];
    readonly Dictionary<Color,StandardMaterial3D> paints=[];
    internal Volume Selected=>map.View.TryGet(new(map.Areas[Area].Id),out var v)?v:throw new InvalidDataException();

    public Survey(Node3D owner,Camera3D cam,Workbench builder,Motor actor)
    {
        root=owner;camera=cam;bench=builder;player=actor;map=builder.Map!;
        layer=new(root);focus=new(root);markers=new(root);action=new(root);preview=new(root);
        bench.SurveyBlock=Blocked;Setup();
    }

    internal void Toggle()
    {
        Active=!Active;Hidden=false;
        SetCursor(false);Open(-1);Minimal=false;
        if(!Active)
        {
            heatMesh.Hide();ClearExtras();ClearPaint();layer.Clear();focus.Clear();layer.Submit(false);focus.Submit(false);
            gridBatch?.Show(0,0,0,false);Cells=0;
            Release();Locked=false;corner=chimney=null;Bore="";hud.Visible=false;rename.Visible=false;
        }
        else
        {
            foreach(var record in map.Readings.Values)record.Due=0;
            if(map.Notice!="")bench.Tell(map.Notice,5);
            redraw=true;nextSample=0;
        }
    }
    void Release()
    {
        Held=null;Prior=null;
        if(Mode==GridMode.History)Mode=GridMode.Published;
    }

    internal long MarkerChangedAt,MeasuredAt;
    internal void Dirty(){redraw=true;nextSample=0;}
    public void Suspend(bool hidden)=>hud.Visible=Active&&!hidden&&!Hidden;
    public bool Editing=>rename.Visible;
    public bool InputEvent(InputEvent e)
    {
        if(Editing)
        {
            if(e is InputEventKey{Pressed:true,PhysicalKeycode:Key.Escape})rename.Visible=false;
            return true;
        }
        if(e is not InputEventKey {Pressed:true} key)return false;
        var k=key.PhysicalKeycode;
        if(k is Key.F8 or Key.I)
        {
            if(!key.Echo)Toggle();
            return true;
        }
        if(!Active||bench.Active)return false;
        if(k==Key.F7){if(!key.Echo)SetCursor(!Cursor);return true;}
        if(k==Key.Escape&&Drawer>=0){Open(-1);return true;}
        if(k==Key.B)Open(-1);
        if(k==Key.B||k==Key.F4||k is Key.F1 or Key.F3 or Key.F6)SetCursor(false);
        int d=key.ShiftPressed?-1:1;
        bool move=k is Key.Up or Key.Down or Key.Right or Key.Left or Key.Pageup or Key.Pagedown;
        if(key.Echo&&!move)return false;
        if(k is >=Key.Key1 and <=Key.Key4)
        {
            var t=(Tint)(k-Key.Key1+1);
            Surface=Surface==t?Tint.None:t;
        }
        else switch(k)
        {
            case Key.Key5:Collision=!Collision;break;
            case Key.Key6:Grid=!Grid;break;
            case Key.Key7:Regions=!Regions;break;
            case Key.Key8:Markers=!Markers;break;
            case Key.Key9:Slice=!Slice;Height=Point[Axis];break;
            case Key.Key0:Through=!Through;break;
            case Key.Tab:
                Page=PosMod(Page+d,3);corner=null;Hidden=false;
                if(Page==1)Regions=true;
                if(Page==2)Markers=true;
                Open(Page==0?-1:Page+6);
                break;
            case Key.Backspace when Page==0:
                Open(-1);ShowHeat(false);Release();Surface=Tint.None;Grid=Collision=Regions=Markers=Through=Slice=Isolate=Locked=false;
                chimney=null;Bore="";break;
            case Key.H:SetCursor(false);Open(-1);Hidden=!Hidden;break;
            case Key.J:Detail=!Detail;break;
            case Key.M:Labels=!Labels;break;
            case Key.L:Locked=!Locked;LockedId=Locked?Target:0;chimney=null;Bore="";break;
            case Key.Minus:case Key.Equal:
                float inc=k==Key.Minus?-.1f:.1f;
                if(key.ShiftPressed)Border=Clamp(Border+inc,.1f,1);
                else Opacity=Clamp(Opacity+inc,.05f,.95f);
                paints.Clear();break;
            case Key.Bracketleft:case Key.Bracketright:Range=Clamp(Range+(k==Key.Bracketleft?-2:2),4,32);break;
            case Key.K:
                if(Held!=null)Release();
                else {Held=world.Observation;Prior=map.View;Mode=GridMode.History;Grid=true;}
                break;
            case Key.O:
                Release();Grid=true;Mode=(GridMode)PosMod((int)Mode+d,4);break;
            case Key.U:
                Release();Grid=true;Resolution=PosMod(Resolution+d,Sizes.Length);
                if(Mode<GridMode.Overlap)Mode=GridMode.Overlap;
                break;
            case Key.Y:Axis=PosMod(Axis+d,3);Height=Point[Axis];Slice=true;break;
            case Key.Comma:case Key.Period:Thickness=Clamp(Thickness+(k==Key.Comma?-.25f:.25f),.25f,10);break;
            case Key.G:Step=PosMod(Step+d,Steps.Length);break;
            case Key.P:
                if(chimney!=null){chimney=null;Bore="";break;}
                var stack=world.Pieces.Values.Where(m=>m.Data.Kind==Part.Chimney)
                    .OrderBy(m=>m.Data.P.DistanceSquaredTo(Aim)).FirstOrDefault();
                if(stack==null){bench.Tell("No chimney in this world");break;}
                chimney=stack.Data.P;
                Locked=true;LockedId=stack.Data.Id;Point=stack.Bounds.GetCenter();
                Grid=Collision=true;Surface=Tint.None;Mode=GridMode.Published;Release();
                int flue=map.Areas.FindIndex(t=>!t.User&&map.View.TryGet(new(t.Id),out var v)&&
                    v.Geometry.Any(g=>g.PieceId==stack.Data.Id)&&v.Bounds.EndX-v.Bounds.X<1000);
                Isolate=flue>=0;
                if(Isolate)Area=flue;
                Slice=true;Axis=1;Height=Point.Y;Thickness=1;Through=true;
                break;
            case Key.Pageup:case Key.Pagedown when Page==0:
                if(Page!=0)goto default;
                Slice=true;Height+=(k==Key.Pageup?1:-1)*Steps[Step];break;
            default:
                if(Page==0||!Manage(k,key.ShiftPressed,move))return false;
                break;
        }
        if(Page==2&&(move||k is Key.T or Key.C or Key.N or Key.V or Key.Delete or Key.X or Key.Enter))
            nextSample=0;
        else Dirty();
        return true;
    }

    Vector3 Snap(Vector3 p)=>(p/Steps[Step]).Round()*Steps[Step];
    bool Manage(Key k,bool reverse,bool move)
    {
        if(!Managing)return false;
        if(k is not (Key.N or Key.Backspace)&&!CanEdit())return false;
        bool region=Page==1;
        var tag=map.Areas[Area];
        var mark=map.Probes.Count==0?null:map.Probes[Probe];
        if(k==Key.T)
        {
            int delta=reverse?-1:1;
            int item=indices[PosMod(indices.IndexOf(SelectedIndex)+delta,indices.Count)];
            if(region)Area=item;else Probe=item;
            return true;
        }
        if(k==Key.N)
        {
            search.Clear();
            if(!Valid(Aim)&&region){bench.Tell("Outside the 100 m survey limit");return true;}
            if(region)
            {
                var point=Snap(Aim);
                if(corner is not {} first){corner=point;return true;}
                var a=(Vector3I)(first.Min(point)*1000).Round();
                var b=(Vector3I)(first.Max(point)*1000).Round();
                int min=RoundToInt(Steps[Step]*1000);
                int i=map.AddArea(new(a.X,a.Y,a.Z,Max(b.X,a.X+min),Max(b.Y,a.Y+min),Max(b.Z,a.Z+min)),"Region "+(map.Areas.Count-10));
                if(i>=0){Area=i;corner=null;Regions=true;}else bench.Tell("Region limit reached");
            }
            else
            {
                if(!CanPlace)return true;
                int i=map.AddProbe(Proposed,"Probe "+(map.Probes.Count+1));
                if(i>=0){Probe=i;Markers=true;}else bench.Tell("Probe limit reached");
            }
            return true;
        }
        if(k==Key.Backspace){corner=null;return true;}
        if(!region&&mark==null)return false;
        if(k==Key.R)
        {
            renameId=ManagedId;
            rename.Text=region?tag.Name:mark!.Name;
            Hidden=false;rename.Visible=true;rename.GrabFocus();rename.SelectAll();return true;
        }
        if(k==Key.V)
        {
            if(region)map.Style(Area,tag with{Visible=!tag.Visible});
            else map.Edit(Probe,mark! with{Visible=!mark.Visible});
        }
        else if(k==Key.X)
        {
            if(region)Isolate=!Isolate;
            else map.Edit(Probe,mark! with{Enabled=!mark.Enabled});
        }
        else if(k==Key.C)
        {
            if(region)map.Style(Area,tag with{Hue=PosMod(tag.Hue+(reverse?-1:1),Palette.Length)});
            else map.Edit(Probe,mark! with{Interval=mark.Interval switch{100=>500,500=>1000,1000=>5000,_=>100}});
        }
        else if(k==Key.Delete)
        {
            if(region)
            {
                if(!tag.User){bench.Tell("Settlement designation · hide with V");return true;}
                map.DropArea(Area);Area--;Isolate=false;
            }
            else {comparison.Remove(mark!.Id);map.DropProbe(Probe);Probe=Max(0,Probe-1);}
        }
        else if(!region&&k==Key.Enter)
        {
            if(!CanPlace)return true;
            var p=(Vector3I)(Proposed*1000).Round();
            map.Edit(Probe,mark! with{X=p.X,Y=p.Y,Z=p.Z});
        }
        else if(move)
        {
            Vector3I shift=(k switch{Key.Up=>Vector3I.Forward,Key.Down=>Vector3I.Back,Key.Left=>Vector3I.Left,
                Key.Right=>Vector3I.Right,Key.Pageup=>Vector3I.Up,_=>Vector3I.Down})*RoundToInt(Steps[Step]*1000);
            if(region)
            {
                if(!tag.User){bench.Tell("Only user regions can move");return true;}
                var b=Selected.Bounds;
                var delta=reverse?Vector3I.Zero:shift;
                Box changed=new(b.X+delta.X,b.Y+delta.Y,b.Z+delta.Z,b.EndX+shift.X,b.EndY+shift.Y,b.EndZ+shift.Z);
                if(Valid(changed))map.Resize(Area,changed);else bench.Tell("Invalid region bounds");
            }
            else map.Edit(Probe,mark! with{X=mark.X+shift.X,Y=mark.Y+shift.Y,Z=mark.Z+shift.Z});
        }
        else return false;
        return true;
    }

    int Hit(Vector3 from,Vector3 to,out Vector3 at,bool reticle=false)
    {
        ray.From=from;ray.To=to;
        using var hit=root.GetWorld3D().DirectSpaceState.IntersectRay(ray);
        if(hit.Count==0){at=to;return 0;}
        var normal=hit["normal"].AsVector3();
        var face=hit["position"].AsVector3();
        if(reticle){Normal=normal;Face=face;}
        at=face-normal*.002f;
        int id=bench.View.Identify(hit["collider"].AsGodotObject());
        return id==0?-1:id;
    }
    public void Update(float dt)
    {
        if(map!=bench.Map)
        {
            heldAir=null;Open(-1);map=bench.Map!;Area=3;Probe=0;Isolate=Locked=false;corner=chimney=null;Bore="";
            ClearExtras();comparison.Clear();listSignature="";painted.Clear();cut.Clear();Release();Dirty();
        }
        time+=dt;
        if(!Active)return;
        hud.Visible=!Hidden;
        bool changed=lastConstruction!=world.Revision||lastMap!=map.View.Revision;
        bool physicalChanged=ActionId!=Physical||inBuild!=bench.Active;
        if(!redraw&&!changed&&!physicalChanged&&time<nextSample)return;
        long start=GetTimestamp();
        nextSample=time+.095;
        var eye=camera.GlobalPosition;
        ray.Exclude=cut;
        int aimed=Hit(eye,eye-camera.GlobalBasis.Z*55,out var location,true);
        HitId=aimed;
        ray.Exclude=[];
        Aim=aimed==0?eye-camera.GlobalBasis.Z*6:location;
        if(!Locked)Point=Aim;
        Target=Locked?LockedId:aimed;
        MeasuredAt=GetTimestamp();
        if(Markers)
        {
            long version=map.MarkerVersion;
            map.Observe(time,bench.Heat);
            if(version!=map.MarkerVersion)MarkerChangedAt=GetTimestamp();
        }
        if(Thermal)heatMesh.Update(Heat,Heat.Acquire(out _),Plane,SectionMm,HeatMin,HeatMax,Alpha,Through,AirLayer);
        bool selected=lastSelected!=Target||Grid&&Cell(Point)!=lastCell;
        lastCell=Cell(Point);
        float spacing=Mode is GridMode.Overlap or GridMode.Centre?Sizes[Resolution]:.5f;
        var centre=(Point/spacing).Floor()*spacing;
        if(!Grid)centre=default;
        bool rebuild=changed||redraw||lastCentre!=centre||lastEye!=eye.Floor();
        ObservationTicks+=GetTimestamp()-start;
        if(rebuild)
        {
            lastConstruction=world.Revision;lastMap=map.View.Revision;lastCentre=centre;lastEye=eye.Floor();
            Prepare(eye);Refreshes++;
        }
        start=GetTimestamp();
        if(rebuild||selected||corner!=null)
        {
            lastSelected=Target;
            Highlight();
        }
        if(rebuild||physicalChanged||selected)ShowAction();
        if(Page==2&&!bench.Active)Preview();else if(preview.Vertices>0){preview.Clear();preview.Submit(false);}
        ObservationTicks+=GetTimestamp()-start;
        if(Markers?(rebuild||markerStamp!=map.MarkerVersion||markerSelection!=Probe):Pins!=0)DrawMarkers();
        start=GetTimestamp();
        if(!Hidden)Card();
        UiTicks+=GetTimestamp()-start;
        redraw=false;
    }
}
