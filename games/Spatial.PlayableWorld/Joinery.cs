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
        [FloorTile,HalfFloor,ShortBeam,HalfWall,NarrowWall,Ridge,Gable,Fence,Rail],
        [Casement,UpperBay,GreatGable,LoftGable,FlueRoof,Chimney,Retaining,CellarFlight,Steps],
        [TowerFoot,TowerGate,TowerRing,TowerBand,Beacon,TowerCap,Sill]];
    public int Page,Slot;
    public void Select(int page,int slot)
    {
        Page=page;Slot=slot;Kind=Pages[Page][Slot];Reset();
    }
    public void Reset(){Turn=0;Trim=Zero;prior=null;cycle=locked=false;}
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
    Vector3 lockedAt;
    public void Cycle()=>cycle=true;
    public bool Joined=>prior!=null;
    public int Candidates=>sites.Count;
    public int Local=>near.Count;
    public Vector3 Marker;
    public Piece Find(Building world,Vector3 point,Vector3 eye,Vector3 dir,Vector3 feet)
    {
        sites.Clear();
        if(locked&&lockedAt.DistanceTo(point)>.2f)locked=false;
        var grid=Align(point,Spacing[Grid],Origin);
        int angle=(Origin?.Angle??0)+Turn;
        var raw=Piece.At(Kind,grid,angle,Material);
        if(Plinth(Kind)||FloorPanel(Kind)&&Abs(point.Y-world.Ground(point))<.025f)
        {
            float y=world.BaseY(raw);
            raw=raw with{Y=float.IsFinite(y)?RoundToInt(y*1000):0};
        }
        float reach=eye.DistanceTo(point);
        bool socket=Kind is Door or Shutter or Casement||Infill(Kind)||Kind==Brace;
        void Offer(Piece slot,Vector3 focus,bool surface=false)
        {
            var d=focus-eye;
            float along=d.Dot(dir);
            if(along<0||along>reach+1.35f||slot.P.DistanceTo(feet)>8.1f)return;
            float miss=(d-dir*along).Length();
            // A deliberate hit on the walking surface beats a nearby edge
            // projected onto the same ray, especially at a shallow angle.
            float score=surface?point.DistanceTo(focus)-2:Min(miss+.085f*Abs(reach-along),point.DistanceTo(focus));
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
            if(Kind is Door or Shutter or Casement)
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
            if(Tower(Kind)&&(q.Kind==TowerFoot||Tower(q.Kind)))At(0,top,0);
            if(Kind==Chimney&&q.Kind==Chimney)At(0,1,0);
            if(Kind==UpperBay&&q.Kind==Beam)At(0,top,0);
            if(Kind==Sill&&q.Kind==Retaining)At(0,top,0);
            if(q.Kind==UpperBay)
            {
                if(Slope(Kind))At(0,top-.45f,1);
                if(Kind is GreatGable or LoftGable)At(0,top,0);
            }
            if(Slope(q.Kind)&&Slope(Kind))
            {
                At(0,1,-2);At(-2,0,0);At(2,0,0);
            }
            if(Kind==Retaining&&q.Kind==Retaining){At(-2,0,0);At(2,0,0);}
            if(Kind==Fence&&q.Kind==Fence){At(-2,0,0);At(2,0,0);}
            if(Deck(q.Kind))
            {
                float half=Width(q.Kind)/2;
                if(Kind is Chimney or CellarFlight)At(0,top,0);
                if((Direct(Kind)||Upright(Kind)||Kind is HalfWall or NarrowWall or Fence or Rail or Stairs)
                    &&SurfaceSite(q,point,top,half) is {} site)
                    Offer(site,site.P,true);
                for(int j=0;j<4;j++)
                {
                    var side=q with{Angle=PosMod(q.Angle+j*900,3600)};
                    float depth=j%2==0?1:half,span=j%2==0?half:1;
                    var edge=side.Offset(Kind,0,top,depth);
                    if(Kind==CellarFlight)
                    {
                        // Centre the wide flight on the seam of two tiles. Leave
                        // half a retaining wall at the top landing.
                        foreach(int sign in new[]{-1,1})
                        {
                            var basePoint=side.Offset(Kind,sign*span,top,.08f);
                            Offer(basePoint,basePoint.P);
                        }
                    }
                    if(Deck(Kind))
                    {
                        if((Kind==Foundation&&q.Kind!=Foundation&&!FloorPanel(q.Kind))||
                            (q.Kind==Foundation&&Kind==Ceiling))continue;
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
                if(Kind is Ceiling or FloorTile or HalfFloor or Roof or FlueRoof)
                {
                    foreach(int side in new[]{-1,1})
                    {
                        var upper=q.Offset(Kind,0,top,Slope(Kind)?0:side,side>0?1800:0);
                        Offer(upper,q.P+q.Axis.Z*side*.18f);Offer(upper,upper.P+q.Axis.Z*side*.8f);
                    }
                }
                if(Kind==Gable){At(-1,top,0);At(1,top,0);}
                if(Upright(Kind)){At(-Width(q.Kind)/2,top,0);At(Width(q.Kind)/2,top,0);}
            }
            if(Infill(q.Kind)&&Direct(Kind)){At(-2,0,0);At(2,0,0);}
            if(Slope(q.Kind)&&Kind==Ridge)At(0,1.16f,-2);
            if(q.Kind==Stairs&&Deck(Kind)&&Kind!=Foundation)At(0,StairRise-Height(Kind),-StairRun-1);
        }
        sites.Sort(static(a,b)=>a.Score!=b.Score?a.Score.CompareTo(b.Score):a.Part.Angle.CompareTo(b.Part.Angle));
        if(sites.Count>0)
        {
            int i=0;
            if(prior is {} old)
                for(int j=0;j<sites.Count;j++)if(sites[j].Part==old&&(locked||sites[j].Score<sites[0].Score+Min(.16f,Spacing[Grid]*.00035f))){i=j;break;}
            if(cycle){i=(i+1)%sites.Count;locked=true;lockedAt=point;}
            raw=sites[i].Part;prior=raw;
        }
        else {prior=null;locked=false;}
        cycle=false;Marker=raw.P;
        return Piece.At(Kind,raw.P+raw.Axis*Trim,raw.Angle,Material);
    }

    Piece? SurfaceSite(Piece tile,Vector3 point,float top,float half)
    {
        var hit=tile.Pose.AffineInverse()*point;
        if(Abs(hit.Y-top)>.022f||Abs(hit.X)>half+.002f||Abs(hit.Z)>1.002f)return null;
        float spacing=Spacing[Grid]/1000f;
        float SnapAxis(float v,float extent)
        {
            if(spacing==0)return v;
            // Retain both the centre and edges even for a grid wider than this tile.
            float line=Round(v/spacing)*spacing;
            return Abs(Abs(v)-extent)<Abs(v-line)?Sign(v)*extent:Clamp(line,-extent,extent);
        }
        if(Kind==Stairs)
        {
            // A tile can have been added from any of its four edges. Keep the
            // heading stable across adjacent tiles and rotate the lanes with R.
            int basis=Origin is {} seed&&seed.Angle%900==tile.Angle%900?seed.Angle:tile.Angle%900;
            var heading=tile with{Angle=PosMod(basis+Turn,3600)};
            var local=heading.Pose.AffineInverse()*point;
            bool cross=(heading.Angle-tile.Angle)%1800!=0;
            float width=cross?1:half;
            float lane=Max(0,width-StairWidth/2-.11f); // clear a stud and its trim
            float x=lane>0&&Abs(local.X)>lane/2?Sign(local.X)*lane:0;
            float z=SnapAxis(local.Z,cross?half:1);
            return heading.Offset(Stairs,x,top,z,-Turn);
        }
        float u=SnapAxis(hit.X,half),v=SnapAxis(hit.Z,1);
        int face=Abs(u)>Abs(v)?(u>0?900:2700):(v<0?1800:0);
        return tile.Offset(Kind,u,top,v,face);
    }
}
