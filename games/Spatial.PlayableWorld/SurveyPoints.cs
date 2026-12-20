using Godot;
using Spatial.Next;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;
using static Windward.SurveyMap;

namespace Windward;

internal enum Placement { Surface,Adjacent,Free }
internal sealed partial class Survey
{
    internal Placement PlacementMode=Placement.Surface;
    internal int Offset=100,Depth=4000,HitId,ActionId;
    internal Vector3 Face,Normal,Proposed;
    internal bool CanPlace;
    internal Reading ProposedReading;
    internal readonly List<int> comparison=[];
    internal long UiTicks,MarkerTicks,MarkerDraws;
    long markerStamp=-1;
    int markerSelection=-1;
    readonly Dictionary<int,int> slots=[];
    bool inBuild;
    int Physical=>bench.Active||!bench.Flying?bench.Target:0;

    internal bool Blocked(int id)=>Active&&world.Pieces.ContainsKey(id)&&!Yard.ModelOf(bench.View.Body(id)).Visible;

    void ClearExtras()
    {
        foreach(var mesh in new[]{action,markers,preview}){mesh.Clear();mesh.Submit(false);}
        slots.Clear();Pins=ActionId=0;markerStamp=-1;
    }
    void ShowAction()
    {
        ActionId=Physical;inBuild=bench.Active;
        action.Clear();
        if(ActionId>0&&(bench.Active||ActionId!=Target||Blocked(ActionId))&&world.Pieces.TryGetValue(ActionId,out var m))
            foreach(var solid in m.Parts)
                action.Box(solid.Pose,solid.Size+One*.043f,Blocked(ActionId)?coral:mint,.08f,1);
        action.Submit(true);
    }

    internal Color PinColor(Marker p)
    {
        var h=map.Readings[p.Id];
        if(!p.Enabled)return Colors.Gray;
        if(h.Count==0)return violet;
        return h.Last.State switch{PointOccupancy.Occupied=>gold,PointOccupancy.Empty=>mint,_=>violet};
    }
    internal Color? DrawnColor(int id)=>slots.TryGetValue(id,out int slot)?markers.SubmittedLine(slot):null;
    void DrawMarkers()
    {
        long start=GetTimestamp();
        markerStamp=map.MarkerVersion;markerSelection=Probe;
        slots.Clear();markers.Clear();Pins=0;
        if(Markers)foreach(var p in map.Probes)
        {
            if(!p.Visible||p.Point.DistanceTo(camera.GlobalPosition)>Range||!InSlice(new(p.Point,One*.01f))||!InArea(new(p.Point,One*.01f)))continue;
            Color c=PinColor(p);
            slots[p.Id]=markers.LineVertices;
            markers.Line(p.Point,p.Point+Vector3.Up*.55f,c);
            markers.Box(new(p.Point-One*.068f,One*.136f),c,.8f,1);
            if(p.Id==map.Probes[Probe].Id)markers.Box(new(p.Point-One*.11f,One*.22f),Colors.White,0,1);
            Pins++;
        }
        markers.Submit(Through);MarkerDraws++;MarkerTicks+=GetTimestamp()-start;
    }

    void Preview()
    {
        preview.Clear();
        bool free=PlacementMode==Placement.Free;
        var point=free?camera.GlobalPosition-camera.GlobalBasis.Z*(Depth/1000f):
            Face+Normal*(PlacementMode==Placement.Surface?-.002f:Offset/1000f);
        Proposed=(point*1000).Round()/1000;
        CanPlace=Valid(Proposed)&&(free||HitId!=0&&Normal.LengthSquared()>.9f);
        if(CanPlace)
        {
            ProposedReading=map.Sample(Proposed,time);
            preview.Box(new(Proposed-One*.036f,One*.072f),violet,.35f,1);
            if(free)
            {
                Hit(Proposed,Proposed+Down*30,out var floor);
                preview.Line(Proposed,floor,violet);
                preview.Line(floor-Right*.15f,floor+Right*.15f,violet);
                preview.Line(floor-Back*.15f,floor+Back*.15f,violet);
            }
            else
            {
                preview.Line(Face,Face+Normal*.25f,Colors.White);
                preview.Line(Face,Proposed,violet);
            }
        }
        preview.Submit(true);
    }
    internal bool DiagnosticHit=>samples.Contains((Vector3I)(Point/Sizes[Resolution]).Floor());
}
