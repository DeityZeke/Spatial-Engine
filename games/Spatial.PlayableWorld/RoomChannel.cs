using Godot;
using Spatial.Observations;
using Spatial.Volumes;
using Dynamics.Energy;
using static System.Diagnostics.Stopwatch;
using Point=Spatial.Observations.Point;
using Status=Spatial.Observations.Status;

namespace Windward;

// Geometry is retained by value. No read of a historical field reaches the live construction.
internal sealed class AirSpace(IEnumerable<Solid> parts)
{
    readonly record struct Shape(Aabb Bounds,Transform3D Inverse,Aabb Local);
    readonly Shape[] shapes=parts.Select(s=>new Shape(s.Bounds,s.Pose.AffineInverse(),new(-s.Size*.5f,s.Size))).ToArray();
    // Project each candidate onto a bounded display plane. The exact centre predicate
    // is identical to a point read. No acceleration structure persists with the provider.
    public void Mask(int axis,int mm,int a0,int a1,int b0,int b1,Span<bool> excluded)
    {
        int u=axis==0?2:0,v=axis==1?2:1;
        int width=(a1-a0+124)/125,height=(b1-b0+124)/125;
        excluded.Clear();
        float plane=mm/1000f;
        foreach(ref readonly var shape in shapes.AsSpan())
        {
            var box=shape.Bounds;
            if(plane<box.Position[axis]||plane>box.End[axis])continue;
            int left=Math.Max(0,(int)((box.Position[u]*1000-a0)/125)-1);
            int right=Math.Min(width,(int)((box.End[u]*1000-a0)/125)+2);
            int top=Math.Max(0,(int)((box.Position[v]*1000-b0)/125)-1);
            int bottom=Math.Min(height,(int)((box.End[v]*1000-b0)/125)+2);
            Vector3 point=default;
            point[axis]=plane;
            for(int y=top;y<bottom;y++)
            {
                int start=b0+y*125;
                point[v]=((start+Math.Min(start+125,b1))/2)/1000f;
                for(int x=left;x<right;x++)
                {
                    start=a0+x*125;
                    point[u]=((start+Math.Min(start+125,a1))/2)/1000f;
                    if(box.HasPoint(point)&&shape.Local.HasPoint(shape.Inverse*point))excluded[y*width+x]=true;
                }
            }
        }
    }
    public bool Clear(Point p)
    {
        Vector3 v=new(p.X/1000f,p.Y/1000f,p.Z/1000f);
        foreach(ref readonly var shape in shapes.AsSpan())
            if(shape.Bounds.HasPoint(v)&&shape.Local.HasPoint(shape.Inverse*v))return false;
        return true;
    }
}

internal sealed record AirField(HeatBalance State,long Split,AirSpace Space):IField<double>
{
    public Reading<double> Read(Point p)=>!Space.Clear(p)?Reading<double>.Absent(Status.Unsupported):
        new(p.Y<Split?State.A:State.B);
}

internal readonly record struct AirSample(Status Status,double Celsius,bool Upper,long Revision,long SourceMs,
    long Geometry,Guid Lifetime,double At)
{
    public string Label=>Status switch{
        Status.Available=>$"{Celsius:0.00} °C  {(Upper?"upper":"lower")}",
        Status.Unsupported=>"Solid · no air",Status.Outside=>"Outside room",
        Status.Missing=>"No provider",Status.Expired=>"Stale",_=>Status.ToString()};
}

internal sealed class RoomChannel
{
    public static readonly Quantity<double> Temperature=new(new(201),"Air temperature","K");
    public const long Resource=1001;
    readonly SettlementSpace site;
    public readonly EnvironmentRun Run;
    public readonly VolumeId Room;
    public readonly Spatial.Objects.Box Bounds=SettlementSpace.MainBounds;
    public long Split=>(Bounds.Y+Bounds.EndY)/2;
    public Guid Lifetime=>Run.State.Lifetime;
    public RunState Published {get;private set;}
    public Observation<double>? Current {get;private set;}
    Observation<double>? reader;
    AirSpace? space;
    public bool Installed=>Run.State.Support.Appliance;
    public long Now=>Run.State.Milliseconds+(long)Run.State.Pending;
    public string Issue="";
    public long Builds,Pubs,Reads,Validations,Resolutions,PublishTicks,SupportTicks,ValidationTicks,ReadTicks,EditAt;
    public long Geometry {get;private set;}=-1;

    public RoomChannel(SettlementSpace space,EnvironmentRun run)
    {
        site=space;Run=run;Room=site.Room;
        if(site.Registry.SetChannel(Room,Temperature.Channel,Resource))site.Registry.Publish();
        site.World.Refresh+=Edited;
        Run.Published+=Publish;
        Refresh();
    }
    public void Detach(){site.World.Refresh-=Edited;Run.Published-=Publish;Current=reader=null;}
    void Edited(Change change)=>Refresh();

    // Eligibility for this authored volume only. Openings and editable infill
    // affect exact point support, never the assumed heat-transfer coefficients.
    internal static Support Check(IEnumerable<Member> members)
    {
        var anchors=new HashSet<(int,int)>();
        bool floor=false,conflict=false;
        foreach(var member in members)
        {
            var p=member.Data;
            if(p.Kind==Part.UpperBay&&p.Y==2780)anchors.Add((p.X,p.Z));
            if(p.Kind==Part.FloorTile&&p.Y==0&&p.X==-7000&&p.Z==-11000)floor=true;
            conflict|=IronStove.Conflicts(member);
        }
        bool valid=anchors.Contains((-13000,-4000))&&anchors.Contains((-5000,-4000))&&
            anchors.Contains((-13000,-16000))&&anchors.Contains((-5000,-16000));
        return new(valid,valid&&floor&&!conflict);
    }
    void Refresh()
    {
        if(!site.View.TryGet(Room,out var room)||Geometry==room.StructuralRevision)return;
        EditAt=GetTimestamp();
        Geometry=room.StructuralRevision;
        var members=room.Geometry.Select(g=>site.World.Pieces[(int)g.PieceId]).ToArray();
        var support=Check(members);
        Issue=!support.Valid?"Missing room anchors · heat suspended":!support.Appliance?
            "Restore floor and clear stove at −7, −11 m":"";
        var parts=members.SelectMany(m=>m.Parts);
        space=support.Valid?new(support.Appliance?parts.Concat(IronStove.Parts):parts):null;
        Builds++;SupportTicks+=GetTimestamp()-EditAt;
        Run.Edit(support);
    }
    void Publish()
    {
        long start=GetTimestamp();
        Published=Run.State;
        Current=space==null?null:new(site.View,Room,Temperature,Resource,Lifetime,++revision,
            Published.Milliseconds,new AirField(Published.Energy!.Value,Split,space));
        Pubs++;PublishTicks+=GetTimestamp()-start;
    }
    long revision; // Per provider, independent of structural revision.
    public static Point Location(Vector3 v)
    {
        var b=SurveyMap.PointBox(v);
        return new(b.X,b.Y,b.Z);
    }
    public Observation<double>? Acquire(out Status status)
    {
        long t=GetTimestamp();
        var latest=Current;
        var view=site.View;
        status=reader?.Check(view,latest,Temperature,Now,Run.State.PublishMs+Run.State.StepMs)??Status.Missing;
        if(status!=Status.Available)
        {
            Resolutions++;
            reader=latest;
            status=reader?.Check(view,latest,Temperature,Now,Run.State.PublishMs+Run.State.StepMs)??Status.Missing;
        }
        Validations++;ValidationTicks+=GetTimestamp()-t;
        return status==Status.Available?reader:null;
    }
    public AirSample Read(Vector3 position,double at)
    {
        var binding=Acquire(out var status);
        return Sample(binding,position,at,status);
    }
    public AirSample Sample(Observation<double>? binding,Vector3 position,double at,Status absent=Status.Missing)
    {
        long t=GetTimestamp();
        var p=Location(position);
        var r=binding?.Read(p)??Reading<double>.Absent(absent);
        Reads++;ReadTicks+=GetTimestamp()-t;
        return new(r.Status,r.Status==Status.Available?r.Value-273.15:double.NaN,p.Y>=Split,
            binding?.Revision??0,binding?.SourceMs??0,binding?.Volume.StructuralRevision??-1,binding?.Lifetime??Guid.Empty,at);
    }
}
