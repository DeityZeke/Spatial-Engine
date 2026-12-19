using Godot;
using static Godot.Vector3;
using static Godot.Mathf;
using static Windward.Part;
using static Windward.Kit;

namespace Windward;

// Snap sites are derived from nearby owners. Aiming through an empty opening
// works even when the camera ray hits the grass several metres behind it.
internal sealed class Joinery
{
    public Part Kind=Foundation;
    public Stock Material;
    public Framing Mode;
    public int Turn,Grid=2,Step;
    public bool Snap=true;
    public Vector3 Trim;
    public Piece? Origin;
    public static readonly int[] Spacing=[2000,1000,500,250,100,0],Angles=[900,450,150,10,1];
    public static readonly Part[][] Pages=[
        [Foundation,Wall,Doorway,Door,WindowBay,Shutter,Ceiling,Roof,Stairs],
        [Stud,Beam,InfillPanel,DoorFrame,WindowFrame,Brace,Post,ShortPost,LongBeam],
        [FloorTile,HalfFloor,ShortBeam,HalfWall,NarrowWall,Ridge,Gable,Fence,Rail]];
    public int Page,Slot;
    public void Select(int page,int slot)
    {
        Page=page;Slot=slot;Kind=Pages[Page][Slot];Reset();
    }
    public void Reset(){Turn=0;Trim=Zero;prior=null;cycle=false;}
    public static Vector3 Align(Vector3 point,int mm,Piece? origin)
    {
        if(mm==0)return point;
        var t=origin?.Pose??Transform3D.Identity;
        var local=t.AffineInverse()*point;
        float unit=mm*.001f;
        local.X=Round(local.X/unit)*unit;local.Z=Round(local.Z/unit)*unit;
        return t*local;
    }
    public Piece Stabilize(Piece p)
    {
        if(Origin is not {} seed||seed.Angle%900!=p.Angle%900)return p;
        var exact=Align(p.P,100,seed);
        return exact.DistanceTo(p.P)<.003f?Piece.At(p.Kind,exact,p.Angle,p.Stock):p;
    }
    readonly List<Member> near=[];
    readonly List<(float Score,Piece Part)> sites=[];
    Piece? prior;
    bool cycle,locked;
    public void Cycle()=>cycle=true;
    public bool Joined=>prior!=null;
    public int Candidates=>sites.Count;
    public int Local=>near.Count;
    public Vector3 Marker;
    public Piece Find(Building world,Vector3 point,Vector3 eye,Vector3 dir,Vector3 feet)
    {
        sites.Clear();
        var grid=Align(point,Spacing[Grid],Origin);
        int angle=(Origin?.Angle??0)+Turn;
        var raw=Piece.At(Kind,grid,angle,Material);
        if(Kind==Foundation)
        {
            float y=world.BaseY(raw);
            raw=raw with{Y=float.IsFinite(y)?RoundToInt(y*1000):0};
        }
        float reach=eye.DistanceTo(point);
        bool socket=Kind is Door or Shutter||Infill(Kind)||Kind==Brace;
        void Offer(Piece slot,Vector3 focus)
        {
            var d=focus-eye;
            float along=d.Dot(dir);
            if(along<0||along>reach+1.35f||slot.P.DistanceTo(feet)>8.1f)return;
            float miss=(d-dir*along).Length();
            float score=Min(miss+.085f*Abs(reach-along),point.DistanceTo(focus));
            if(score>(socket?1.85f:1.32f))return;
            var p=Stabilize(slot with{Stock=Material,Angle=PosMod(slot.Angle+Turn,3600)});
            for(int i=0;i<sites.Count;i++)if(sites[i].Part==p)
            {
                if(sites[i].Score>score)sites[i]=(score,p);
                return;
            }
            sites.Add((score,p));
        }
        if(Snap)world.Nearby(feet,11,near);else near.Clear();
        foreach(var m in near)
        {
            var q=m.Data;
            if(Kind is Door or Shutter)
            {
                if(q.Kind==Building.InsertKind(Kind))
                {
                    var leaf=q with{Kind=Kind,Id=0,Wear=0};
                    Offer(leaf,q.P+Up*(Kind==Door?1.08f:1.5f));
                    Offer(leaf,q.P+Up*2.2f);
                }
                continue;
            }
            if(socket&&q.Kind==Beam)
            {
                var bay=q.Offset(Kind,0,-2.4f,0);
                Offer(bay,bay.P+Up*1.35f);Offer(bay,q.P);
                continue;
            }
            void At(float x,float y,float z,int turn=0)
            {
                var p=q.Offset(Kind,x,y,z,turn);
                Offer(p,p.P);
            }
            float top=Height(q.Kind);
            if(Deck(q.Kind))
            {
                float half=Width(q.Kind)/2;
                for(int j=0;j<4;j++)
                {
                    var side=q with{Angle=PosMod(q.Angle+j*900,3600)};
                    float depth=j%2==0?1:half,span=j%2==0?half:1;
                    var edge=side.Offset(Kind,0,top,depth);
                    if(Deck(Kind))
                    {
                        if((Kind==Foundation)!=(q.Kind==Foundation))continue;
                        var next=side.Offset(Kind,0,top-Height(Kind),depth+(Turn%1800==0?1:Width(Kind)/2));
                        Offer(next,edge.P);Offer(next,next.P);
                    }
                    else if(Upright(Kind))
                    {
                        var post=side.Offset(Kind,span,top,depth);
                        Offer(post,post.P);
                    }
                    else if(Kind==Stairs)Offer(edge with{Angle=PosMod(edge.Angle+1800,3600)},edge.P);
                    else if(!socket&&Kind is not (Ridge or Gable))Offer(edge,edge.P);
                }
            }
            if(Upright(q.Kind))
            {
                if(Bar(Kind))
                {
                    for(int j=0;j<4;j++)
                    {
                        var side=q with{Angle=PosMod(q.Angle+j*900,3600)};
                        var beam=side.Offset(Kind,Width(Kind)/2,top,0);
                        Offer(beam,q.P+Up*top+side.Axis.X*.32f);Offer(beam,beam.P);
                    }
                }
                else if(Upright(Kind))At(0,top,0);
                else if(Direct(Kind))
                    for(int j=0;j<4;j++)
                    {
                        var side=q with{Angle=PosMod(q.Angle+j*900,3600)};
                        var wall=side.Offset(Kind,1,0,0);Offer(wall,wall.P+Up*1.2f);
                    }
            }
            if(Bar(q.Kind))
            {
                if(Bar(Kind))foreach(int side in new[]{-1,1})At(side*(Width(q.Kind)+Width(Kind))/2,0,0);
                if(Kind is Ceiling or FloorTile or HalfFloor or Roof)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        var upper=q.Offset(Kind,0,top,Kind==Roof?0:side,side>0?1800:0);
                        Offer(upper,q.P+q.Axis.Z*side*.18f);Offer(upper,upper.P+q.Axis.Z*side*.8f);
                    }
                }
                if(Kind==Gable){At(-1,top,0);At(1,top,0);}
                if(Upright(Kind)){At(-Width(q.Kind)/2,top,0);At(Width(q.Kind)/2,top,0);}
            }
            if(Infill(q.Kind)&&Direct(Kind)){At(-2,0,0);At(2,0,0);}
            if(q.Kind==Roof&&Kind==Ridge)At(0,1.16f,-2);
            if(q.Kind==Stairs&&Deck(Kind)&&Kind!=Foundation)At(0,2.6f,-4);
        }
        sites.Sort(static(a,b)=>a.Score!=b.Score?a.Score.CompareTo(b.Score):a.Part.Angle.CompareTo(b.Part.Angle));
        if(sites.Count>0)
        {
            int i=0;
            if(prior is {} old)
                for(int j=0;j<sites.Count;j++)if(sites[j].Part==old&&(locked||sites[j].Score<sites[0].Score+.16f)){i=j;break;}
            if(cycle){i=(i+1)%sites.Count;locked=true;}
            raw=sites[i].Part;prior=raw;
        }
        else {prior=null;locked=false;}
        cycle=false;Marker=raw.P;
        return Piece.At(Kind,raw.P+raw.Axis*Trim,raw.Angle,Material);
    }
}
