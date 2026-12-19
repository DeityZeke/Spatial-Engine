using Godot;
using Spatial.Next;
using static Godot.Vector3;
using static Godot.Mathf;
using static Windward.Part;
using static Windward.Kit;
using static System.Diagnostics.Stopwatch;

namespace Windward;

internal sealed class Member
{
    public readonly Piece Data;
    public readonly Solid[] Parts;
    public readonly Aabb Bounds;
    public Member(Piece p)
    {
        Data=p;
        var t=p.Pose;
        var local=Boxes(p.Kind,p.Open);
        Parts=new Solid[local.Length];
        for(int i=0;i<local.Length;i++)
        {
            Parts[i]=local[i].World(t);
            Bounds=i==0?Parts[i].Bounds:Bounds.Merge(Parts[i].Bounds);
        }
    }
    public bool Touches(Member other,float tolerance)
    {
        if(!Bounds.Grow(tolerance).Intersects(other.Bounds))return false;
        foreach(var a in Parts)foreach(var b in other.Parts)if(a.Overlaps(b,tolerance))return true;
        return false;
    }
}

internal readonly record struct Change(Piece[] Before,Piece[] After);
internal sealed partial class Building
{
    public readonly Dictionary<int,Member> Pieces=[];
    readonly Dictionary<Vector3I,List<Member>> local=[];
    readonly Dictionary<GridPoint,int> counts=[];
    readonly OccupancyWorld spatial=new();
    readonly Landscape? land;
    public OccupancyView Observation=>spatial.Acquire();
    public int Cells=>counts.Count;
    public long PublicationTicks,Revision;
    public int NextId=1;
    public Action<Change>? Refresh{get;set;}
    public Building(Landscape? terrain)=>land=terrain; // null only in isolated, flat synthetic tests
    public float Ground(Vector3 point)=>land==null?0:Landscape.SurfaceY(point);
    (float Low,float High) Footprint(Piece p)
    {
        float low=float.PositiveInfinity,high=float.NegativeInfinity;
        var pose=p.Pose;
        for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)
        {
            float inset=p.Y<0?.002f:0;
            float ground=Ground(pose*new Vector3(x*(Width(p.Kind)*.5f-inset),0,z*((p.Kind==TowerFoot?2.8f:1)-inset)));
            if(!float.IsFinite(ground))return (float.NaN,float.NaN);
            low=Min(low,ground);high=Max(high,ground);
        }
        return (low,high);
    }
    public float BaseY(Piece p)=>Footprint(p).High+(Plinth(p.Kind)?.18f:0);
    internal bool TerrainRoot(Piece p)
    {
        if(Plinth(p.Kind))return true; // checked during placement and load
        if(p.Kind is Fence or Steps)return Abs(p.P.Y-Ground(p.P))<.002f;
        if(!FloorPanel(p.Kind))return false;
        var (low,high)=Footprint(p);
        return high-low<=.362f&&Abs(p.P.Y-high)<=.001f;
    }
    static Vector3I Bucket(Vector3 p)=>new(FloorToInt(p.X/3),FloorToInt(p.Y/3),FloorToInt(p.Z/3));
    public void Nearby(Vector3 p,float radius,List<Member> result)
    {
        result.Clear();
        var lo=Bucket(p-One*radius);var hi=Bucket(p+One*radius);
        for(int x=lo.X;x<=hi.X;x++)for(int y=lo.Y;y<=hi.Y;y++)for(int z=lo.Z;z<=hi.Z;z++)
            if(local.TryGetValue(new(x,y,z),out var list))
                foreach(var m in list)if(m.Data.P.DistanceSquaredTo(p)<=radius*radius)result.Add(m);
    }
    void Insert(Member m)
    {
        Pieces.Add(m.Data.Id,m);
        var key=Bucket(m.Data.P);
        if(!local.TryGetValue(key,out var list))local.Add(key,list=[]);
        list.Add(m);
    }
    Member Erase(int id)
    {
        var m=Pieces[id];Pieces.Remove(id);
        var key=Bucket(m.Data.P);
        local[key].Remove(m);
        if(local[key].Count==0)local.Remove(key);
        return m;
    }
    void Occupy(Member m,int delta)
    {
        // Conservative 50 cm discovery cells. Count every contributing box so
        // removing one owner or changing a hinge cannot erase another owner.
        foreach(var b in m.Parts)
        {
            var (lo,hi)=Coverage(b);
            for(int x=lo.X;x<hi.X;x++)for(int y=lo.Y;y<hi.Y;y++)for(int z=lo.Z;z<hi.Z;z++)
            {
                var key=new GridPoint(x,y,z);
                int n=counts.GetValueOrDefault(key)+delta;
                if(n==0){counts.Remove(key);spatial.Set(key,PointOccupancy.Empty);}
                else
                {
                    counts[key]=n;
                    if(n==1&&delta>0)spatial.Set(key,PointOccupancy.Occupied);
                }
            }
        }
    }
    public static bool Match(Piece p,Piece q,bool angle=true)=>p.Kind==q.Kind&&
        (!angle||p.Angle==q.Angle)&&p.P.DistanceSquaredTo(q.P)<.003f*.003f;
    public static Part InsertKind(Part k)=>k==Door?DoorFrame:WindowFrame;
    public static Part Filling(Part k)=>k switch{Doorway=>DoorFrame,WindowBay=>WindowFrame,Wall=>InfillPanel,_=>k};
    readonly List<Member> around=[];
    public Piece[] Plan(Piece p,Framing mode)
    {
        int id=NextId;
        if(!Direct(p.Kind))return [p with{Id=id}];
        Nearby(p.P,3,around);
        List<Piece> batch=[];
        void Add(Piece part,bool angle)
        {
            foreach(var m in around)if(Match(m.Data,part,false)&&(!angle||m.Data.Angle%1800==part.Angle%1800))return;
            if(mode!=Framing.Required)batch.Add(part with{Id=id++});
        }
        Add(p.Offset(Stud,-1,0,0),false);Add(p.Offset(Stud,1,0,0),false);
        Add(p.Offset(Beam,0,2.4f,0),true);
        batch.Add(p with{Kind=Filling(p.Kind),Id=id});
        return batch.ToArray();
    }

    static bool Pair(Piece a,Piece b)=>a.Leaf&&b.Kind==InsertKind(a.Kind)&&Match(a with{Kind=b.Kind},b);
    // A partition may end on the centreline of a plain bay. Only the end
    // stud and the end of its header can intersect the receiving wall.
    static bool Tee(Piece end,Piece receiver)
    {
        if(end.Y!=receiver.Y||Abs(end.Angle-receiver.Angle)%1800!=900)return false;
        var local=receiver.Pose.AffineInverse()*end.P;
        if(Abs(local.X)>.82f)return false;
        if(end.Kind==Stud&&receiver.Kind==InfillPanel)return Abs(local.Z)<.003f;
        return end.Kind==Beam&&receiver.Kind==Beam&&Abs(Abs(local.Z)-1)<.003f;
    }
    static bool Joint(Piece a,Piece b)
    {
        if(Pair(a,b)||Pair(b,a)||Tee(a,b)||Tee(b,a))return true;
        if(a.Kind==b.Kind&&a.Kind is UpperBay or Retaining&&a.Y==b.Y&&Abs(a.Angle-b.Angle)%1800==900)
        {
            var local=a.Pose.AffineInverse()*b.P;
            if(Abs(Abs(local.X)-1)<.01f&&Abs(Abs(local.Z)-1)<.01f)return true;
        }
        if(Slope(a.Kind)&&Slope(b.Kind)&&a.Y==b.Y&&Math.Abs(a.Angle-b.Angle)==1800&&
            (a.Pose*(Forward*2)).DistanceTo(b.Pose*(Forward*2))<.01f)return true;
        if(Slope(a.Kind)&&b.Kind is GreatGable or LoftGable||Slope(b.Kind)&&a.Kind is GreatGable or LoftGable)
        {
            var roof=Slope(a.Kind)?a:b;
            var end=Slope(a.Kind)?b:a;
            var d=roof.Pose.AffineInverse()*end.P;
            float run=Width(end.Kind)/2+1+d.Z;
            return Abs(Abs(d.X)-1)<.01f&&d.Z<0&&run>-.01f&&Abs(d.Y+run*.5f-.45f)<.01f&&
                Abs(roof.Angle-end.Angle)%1800==900;
        }
        if(Slope(a.Kind)&&b.Kind==Gable||a.Kind==Gable&&Slope(b.Kind))
        {
            var slope=Slope(a.Kind)?a:b;
            var end=a.Kind==Gable?a:b;
            var delta=slope.Pose.AffineInverse()*end.P;
            return Abs(Abs(delta.X)-1)<.01f&&Abs(delta.Z+2)<.01f&&Abs(delta.Y)<.01f&&
                Abs(a.Angle-b.Angle)%1800==900;
        }
        if(Bar(a.Kind)&&Bar(b.Kind)&&a.Y==b.Y&&a.Angle%1800!=b.Angle%1800)
        {
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})
                if((a.Pose*(Right*x*Width(a.Kind)/2)).DistanceTo(b.Pose*(Right*y*Width(b.Kind)/2))<.01f)return true;
        }
        if(a.Kind==Brace||b.Kind==Brace)
        {
            var other=a.Kind==Brace?b:a;
            var brace=a.Kind==Brace?a:b;
            return other.Kind switch{
                Stud=>Match(other,brace.Offset(Stud,-1,0,0),false)||Match(other,brace.Offset(Stud,1,0,0),false),
                Beam=>Match(other,brace.Offset(Beam,0,2.4f,0),false),
                InfillPanel=>Match(other,brace with{Kind=InfillPanel},false),
                _=>false};
        }
        return false;
    }

    public static bool HitsPlayer(Member m,Vector3? feet)
    {
        if(feet is not {} p)return false;
        var body=new Solid(new(Basis.Identity,p+Up*.93f),new(.63f,1.79f,.63f));
        foreach(var box in m.Parts)if(box.Overlaps(body))return true;
        return false;
    }
    string Space(Member m,Vector3? feet)
    {
        var p=m.Data;
        if(HitsPlayer(m,feet))return "Step clear of the piece";
        if(land!=null)
        {
            if(m.Bounds.Intersects(new Aabb(Motor.Spawn-new Vector3(.5f,.6f,.5f),new(1,2.7f,1))))return "Keep the trailhead clear";
            foreach(var b in land.Obstacles)
                if(m.Bounds.Intersects(b.Bounds))foreach(var a in m.Parts)
                    if(a.Overlaps(b,-.006f))return "Blocked by island scenery";
            if(m.Bounds.End.Y>36)return "Above build limit";
        }
        if(Plinth(p.Kind))
        {
            var (low,high)=Footprint(p);
            if(!(p.P.Y-high>=.025f&&p.P.Y-low<=(p.Kind==TowerFoot?4:.542f)))return "Foundation needs ground under all corners";
        }
        else if(FloorPanel(p.Kind))
        {
            var (_,high)=Footprint(p);
            if(!(high<=p.P.Y+.018f))return "Ground rises through the floor";
        }
        else foreach(var box in m.Parts)
        {
            var bounds=box.Bounds;
            for(int i=0;i<4;i++)
            {
                var corner=bounds.Position+new Vector3(i%2*bounds.Size.X,0,i/2*bounds.Size.Z);
                if(corner.Y<0)
                {
                    corner=corner.MoveToward(new(bounds.GetCenter().X,corner.Y,bounds.GetCenter().Z),.01f);
                    // A retaining wall can straddle a bank by half its thickness.
                    if(p.Kind==Retaining&&Ground(corner)>corner.Y+.018f)
                    {
                        var inset=p.Axis.Z*(box.Size.Z+.002f);
                        if(Ground(corner+inset)<=corner.Y+.018f||Ground(corner-inset)<=corner.Y+.018f)continue;
                    }
                }
                if(!(Ground(corner)<=corner.Y+.018f))return "Outside buildable terrain";
            }
        }
        foreach(var n in around)
        {
            if(Match(n.Data,p))return "Already built here";
            if(m.Touches(n,-.006f)&&!Joint(n.Data,p))return "Overlaps "+Title(n.Data.Kind);
        }
        return "";
    }

    internal static bool Carries(Part k)=>Deck(k)||Upright(k)||Bar(k)||Slope(k)||Tower(k)||
        k is HalfWall or NarrowWall or Stairs or Retaining or UpperBay or CellarFlight or Chimney or TowerFoot;
    // A frame needs both studs and a header. Other legal contacts supply all required bits.
    static int SupportBits(Member m,Member n)
    {
        var p=m.Data;var q=n.Data;
        if(q.Id==p.Id)return 0;
        if(p.Leaf)return Pair(p,q)?7:0;
        if(Infill(p.Kind)||p.Kind==Brace)
        {
            if(q.Kind==Stud)
            {
                if(Match(q,p.Offset(Stud,-1,0,0),false))return 1;
                if(Match(q,p.Offset(Stud,1,0,0),false))return 2;
            }
            return q.Kind==Beam&&Match(q,p.Offset(Beam,0,2.4f,0),false)&&q.Angle%1800==p.Angle%1800?4:0;
        }
        if(!Carries(q.Kind)||!m.Touches(n,.014f))return 0;
        if(Deck(p.Kind)&&Deck(q.Kind))return 7;
        if(Deck(p.Kind)&&q.Kind==Stairs&&Abs(m.Bounds.End.Y-n.Bounds.End.Y)<.014f)return 7;
        if(p.Kind==Ridge&&!Slope(q.Kind)||Upright(p.Kind)&&Slope(q.Kind))return 0;
        if(Slope(p.Kind)&&q.Kind==UpperBay&&Abs(q.P.Y+1.3f-p.P.Y-.45f)<.01f)return 7;
        return n.Bounds.End.Y<=m.Bounds.Position.Y+.05f||Bar(p.Kind)&&Bar(q.Kind)||
            Slope(p.Kind)&&Slope(q.Kind)||p.Kind is Stairs or CellarFlight&&Deck(q.Kind)?7:0;
    }

    bool Supports(Member m,List<Member> neighbors,HashSet<int>? grounded=null)
    {
        if(TerrainRoot(m.Data))return true;
        int frame=0;
        foreach(var n in neighbors)
        {
            if(grounded!=null&&!grounded.Contains(n.Data.Id))continue;
            frame|=SupportBits(m,n);
            if(frame==7)return true;
        }
        return false;
    }

    internal void Contacts(Member target,List<Member> supports,List<Member> dependents)
    {
        supports.Clear();dependents.Clear();
        Nearby(target.Data.P,9,around);
        bool grounded=TerrainRoot(target.Data);
        foreach(var n in around)
        {
            if(!grounded&&SupportBits(target,n)!=0)supports.Add(n);
            if(SupportBits(n,target)!=0&&!TerrainRoot(n.Data))dependents.Add(n);
        }
    }

    static (Vector3I,Vector3I) Coverage(Solid b)=>
        ((Vector3I)(b.Bounds.Position*2+One*.0001f).Floor(),(Vector3I)(b.Bounds.End*2-One*.0001f).Ceil());

    internal int Contributions(GridPoint cell)=>counts.GetValueOrDefault(cell);
    internal static bool Contributes(Solid b,GridPoint c)
    {
        var (lo,hi)=Coverage(b);
        return c.X>=lo.X&&c.Y>=lo.Y&&c.Z>=lo.Z&&c.X<hi.X&&c.Y<hi.Y&&c.Z<hi.Z;
    }

    static string Missing(Part k)=>Infill(k)||k==Brace?"Needs two 2.4 m posts and a header":
        FloorPanel(k)?"Rest the floor on gentle terrain or connect it to a support":
        k is Door or Shutter or Casement?"Aim at a matching frame":"Needs a grounded support";
    public string Preview(Piece[] batch,Vector3? feet)
    {
        if(Pieces.Count+batch.Length>100000||batch.Any(p=>p.Id>=2000000000))return "Construction save limit";
        // Validate the same ordered assembly without changing any live index.
        List<Member> staged=[];
        foreach(var p in batch)
        {
            var m=new Member(p);
            Nearby(p.P,9,around);around.AddRange(staged);
            string why=Space(m,feet);
            if(why!="")return why;
            if(!Supports(m,around))return Missing(p.Kind);
            staged.Add(m);
        }
        return "";
    }
}
