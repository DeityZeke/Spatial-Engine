using Godot;
using Spatial.Observations;
using Spatial.Volumes;
using SpatialLab.Thermal;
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

internal sealed record AirField(AirState State,long Split,AirSpace Space):IField<double>
{
    public Reading<double> Read(Point p)=>!Space.Clear(p)?Reading<double>.Absent(Status.Unsupported):
        new(p.Y<Split?State.LowerK:State.UpperK);
}

internal readonly record struct AirSample(Status Status,double Celsius,bool Upper,long Revision,long SourceMs,
    long Geometry,Guid Lifetime,double At)
{
    public string Label=>Status switch{
        Status.Available=>$"{Celsius:0.00} °C  {(Upper?"upper":"lower")}",
        Status.Unsupported=>"Solid · no air",Status.Outside=>"Outside room",
        Status.Missing=>"No provider",Status.Expired=>"Stale",_=>Status.ToString()};
}

internal sealed partial class WorkshopHeat
{
    public static readonly Quantity<double> Temperature=new(new(201),"Air temperature","K");
    public const long Resource=1001;
    public const string Source="Foundry 01";
    readonly Building world;
    readonly SurveyMap map;
    public readonly IronStove Stove;
    public readonly VolumeId Room;
    public readonly Spatial.Objects.Box Bounds;
    public long Split=>(Bounds.Y+Bounds.EndY)/2;
    public LayeredAir Model {get;private set;}
    public Guid Lifetime {get;private set;}=Guid.NewGuid();
    public Observation<double>? Current {get;private set;}
    Observation<double>? reader;
    AirSpace? space;
    long geometry=-1;
    public bool Installed {get;private set;}
    public bool Lit {get;private set;}
    public int Power {get;private set;}=8000;
    public int Delivered=>Installed&&Lit?Power:0;
    public int Speed=1,StepMs=100,PublishMs=200;
    public bool Paused;
    double pending;
    public long Now=>Model.State.Milliseconds+(long)pending;
    public string Issue="",Recovery="";
    public long Builds,Pubs,Reads,Validations,Resolutions,AdvanceTicks,PublishTicks,SupportTicks,ValidationTicks,ReadTicks,SaveTicks,EditAt;
    public long Geometry=>geometry;

    public WorkshopHeat(Building building,SurveyMap survey,IronStove stove,string path,bool restore)
    {
        world=building;map=survey;Stove=stove;file=path+".air.json";
        Room=new(map.Areas[3].Id);
        if(!map.View.TryGet(Room,out var room)||map.Areas[3].User||room.Bounds!=SurveyMap.MainBounds)
            throw new InvalidDataException("Missing workshop registration");
        Bounds=room.Bounds;
        Model=Initial();
        bool paired=room.TryGetChannel(Temperature.Channel,out long key)&&key==Resource;
        if(restore)Load(paired);
        if(!paired){map.Registry.SetChannel(Room,Temperature.Channel,Resource);map.Registry.Publish();}
        map.Heat=this;
        world.Refresh+=Edited;
        Refresh();
    }

    LayeredAir Initial()
    {
        double area=(Bounds.EndX-Bounds.X)*(Bounds.EndZ-Bounds.Z)*1e-6;
        var c=new AirParameters(area*(Split-Bounds.Y)*.001,area*(Bounds.EndY-Split)*.001);
        return new(c,new(c.AmbientK,c.AmbientK));
    }
    public void Detach(){world.Refresh-=Edited;Current=reader=null;map.Heat=null;}
    public void Reset()
    {
        Model=Initial();Lifetime=Guid.NewGuid();pending=0;Lit=Paused=false;Speed=1;Power=8000;
        StepMs=100;PublishMs=200;Publish();
    }
    void Edited(Change change)=>Refresh();
    void Refresh()
    {
        if(!map.View.TryGet(Room,out var room)||geometry==room.StructuralRevision)return;
        EditAt=GetTimestamp();
        geometry=room.StructuralRevision;
        var members=room.Geometry.Select(g=>world.Pieces[(int)g.PieceId]).ToArray();
        var count=members.Count(m=>m.Data.Kind==Part.FloorTile&&m.Data.Y==0);
        bool support=members.Any(m=>m.Data.Kind==Part.FloorTile&&m.Data.X==-7000&&m.Data.Y==0&&m.Data.Z==-11000);
        bool shell=count>=12&&members.Count(m=>m.Data.Kind==Part.UpperBay)>=12;
        Issue=!shell?"Workshop incomplete · model suspended":!support?"Restore floor at −7, −11 m":
            members.Any(IronStove.Conflicts)?"Clear stove footprint at −7, −11 m":"";
        Installed=Issue=="";
        if(!Installed)Lit=false;
        Stove.Show(Installed,Lit,0);
        var parts=members.SelectMany(m=>m.Parts);
        space=shell?new(Installed?parts.Concat(IronStove.Parts):parts):null;
        Builds++;SupportTicks+=GetTimestamp()-EditAt;
        Publish();
    }
    void Publish()
    {
        long start=GetTimestamp();
        var snapshot=Model.Publish();
        Current=space==null?null:new(map.View,Room,Temperature,Resource,Lifetime,Model.Revision,
            snapshot.Milliseconds,new AirField(snapshot,Split,space));
        Pubs++;PublishTicks+=GetTimestamp()-start;
    }
    public void SetPower(int watts)
    {
        if(watts is <0 or >10000)throw new ArgumentOutOfRangeException();
        if(watts>0)Power=watts;
        else Lit=false;
    }
    public void Switch()
    {
        if(!Installed)return;
        Lit=!Lit;
        Stove.Show(true,Lit,0);
    }
    public void Tick(double seconds)
    {
        Stove.Show(Installed,Lit,seconds);
        if(Paused||space==null)return;
        pending+=seconds*Speed*1000;
        long start=GetTimestamp();
        while(pending+1e-8>=StepMs)
        {
            Model.Advance(StepMs,Delivered);
            pending=Math.Max(0,pending-StepMs);
            if(Model.State.Milliseconds-Model.Published.Milliseconds>=PublishMs)
            {
                AdvanceTicks+=GetTimestamp()-start;
                Publish();
                start=GetTimestamp();
            }
        }
        AdvanceTicks+=GetTimestamp()-start;
    }
    public static Point Location(Vector3 v)
    {
        var b=SurveyMap.PointBox(v);
        return new(b.X,b.Y,b.Z);
    }
    public Observation<double>? Acquire(out Status status)
    {
        long t=GetTimestamp();
        var latest=Current;
        var view=map.View;
        status=reader?.Check(view,latest,Temperature,Now,PublishMs+StepMs)??Status.Missing;
        if(status!=Status.Available)
        {
            Resolutions++;
            reader=latest;
            status=reader?.Check(view,latest,Temperature,Now,PublishMs+StepMs)??Status.Missing;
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
