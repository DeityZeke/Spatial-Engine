using Godot;
using static Godot.Vector3;
using static Godot.Mathf;
using static Windward.Part;

namespace Windward;

internal enum Part
{
    Foundation, FloorTile, HalfFloor, Stud, Post, ShortPost, Beam, ShortBeam, LongBeam, Brace,
    Wall, Doorway, WindowBay, InfillPanel, DoorFrame, WindowFrame, Door, Shutter, HalfWall, NarrowWall,
    Ceiling, Roof, Ridge, Gable, Stairs, Fence, Rail,
    Casement, UpperBay, GreatGable, LoftGable, FlueRoof, Chimney, Retaining, CellarFlight, Steps,
    TowerFoot, TowerGate, TowerRing, TowerBand, Beacon, TowerCap, Sill
}
internal enum Stock { Timber, Stone, Iron }
internal enum Framing { Optional, Required, Direct }
internal readonly record struct StockSpec(string Name,string Base,string Trim,float Density,int Strength,
    float Ignition,float Cost,string Thermal,string Structural);

// Local island coordinates, millimetres and tenths of a degree. P is the lower
// centre except for foundation tops and the low edge of pitched sections.
internal readonly record struct Piece(int Id,Part Kind,int X,int Y,int Z,int Angle,Stock Stock,int Wear=0,bool Open=false)
{
    public Vector3 P=>new(X/1000f,Y/1000f,Z/1000f);
    public Basis Axis=>new(Up,DegToRad(Angle*.1f));
    public Transform3D Pose=>new(Axis,P);
    public int Life=>Kit.Life(Kind,Stock);
    public bool Leaf=>Kind is Door or Shutter or Casement;
    public static Piece At(Part k,Vector3 p,int a=0,Stock s=Stock.Timber)=>
        new(0,k,RoundToInt(p.X*1000),RoundToInt(p.Y*1000),RoundToInt(p.Z*1000),PosMod(a,3600),s);
    public Piece Offset(Part k,float x,float y,float z,int turn=0)=>At(k,Pose*new Vector3(x,y,z),Angle+turn,Stock);
}

internal readonly record struct Solid(Transform3D Pose,Vector3 Size)
{
    public Aabb Bounds=>Pose*new Aabb(-Size*.5f,Size);
    public Solid World(Transform3D t)=>new(t*Pose,Size);
    public bool Overlaps(Solid b,float margin=0)
    {
        // Negative margin accepts small touches. Include edge cross products for inclined members.
        var a=Pose.Basis;var c=b.Pose.Basis;var offset=b.Pose.Origin-Pose.Origin;
        var u=Size*.5f;var v=b.Size*.5f;
        static float Radius(Vector3 n,Basis basis,Vector3 half)=>Abs(n.Dot(basis.X))*half.X+
            Abs(n.Dot(basis.Y))*half.Y+Abs(n.Dot(basis.Z))*half.Z;
        bool Away(Vector3 n)=>Abs(n.Dot(offset))>=Radius(n,a,u)+Radius(n,c,v)+margin;
        for(int i=0;i<3;i++)
        {
            if(Away(a[i])||Away(c[i]))return false;
            for(int j=0;j<3;j++)
            {
                var n=a[i].Cross(c[j]);
                if(n.LengthSquared()>1e-8f&&Away(n.Normalized()))return false;
            }
        }
        return true;
    }
}
internal static class Kit
{
    public const float StairRun=3f,StairRise=2.78f,StairWidth=1.18f;
    public static readonly StockSpec[] Materials=[
        new("Timber","c88548","734129",.6f,50,1,1,"Insulating","Light"),
        new("Stone","a2a5a4","545d68",2.3f,130,0,3,"High thermal mass","Compression"),
        new("Iron","607e92","324455",7.8f,175,0,6,"Conductive","Reinforcement")];
    public static string Title(Part k)=>k switch {
        Stud=>"Frame post · 2.4 m",Post=>"Post · 2 m",ShortPost=>"Post · 1 m",Beam=>"Header · 2 m",
        LongBeam=>"Beam · 4 m",ShortBeam=>"Beam · 1 m",Wall=>"Complete wall",Doorway=>"Doorway wall",
        WindowBay=>"Window wall",DoorFrame=>"Door frame",WindowFrame=>"Window frame",InfillPanel=>"Wall infill",
        HalfFloor=>"Half floor",HalfWall=>"Low wall",NarrowWall=>"Narrow wall",Roof=>"Roof slope",
        Rail=>"Railing",FloorTile=>"Floor",Casement=>"Glass sash",UpperBay=>"Upper bay",
        GreatGable=>"Gable 10 m",LoftGable=>"Gable 6 m",FlueRoof=>"Flue slope",
        Retaining=>"Cellar wall",CellarFlight=>"Cellar stairs",TowerFoot=>"Tower base",
        TowerGate=>"Tower entry",TowerRing=>"Tower wall",TowerBand=>"Red band",TowerCap=>"Beacon cap",
        _=>k.ToString()};
    public static bool Slope(Part k)=>k is Roof or FlueRoof;
    public static bool Tower(Part k)=>k is TowerGate or TowerRing or TowerBand or Beacon or TowerCap;
    public static bool Plinth(Part k)=>k is Foundation or TowerFoot;
    public static bool Direct(Part k)=>k is Wall or Doorway or WindowBay;
    public static bool Infill(Part k)=>k is InfillPanel or DoorFrame or WindowFrame;
    public static bool Upright(Part k)=>k is Stud or Post or ShortPost;
    public static bool Bar(Part k)=>k is Beam or LongBeam or ShortBeam or Sill;
    public static bool FloorPanel(Part k)=>k is FloorTile or HalfFloor;
    public static bool Deck(Part k)=>k is Foundation or Ceiling||FloorPanel(k);
    public static float Width(Part k)=>k switch{ShortBeam or NarrowWall or HalfFloor=>1,LongBeam=>4,
        GreatGable=>10,LoftGable=>6,TowerFoot=>5.6f,_=>2};
    public static float Height(Part k)=>k switch{Stud=>2.4f,Post=>2,ShortPost or Roof=>1,Beam or LongBeam or ShortBeam=>.2f,
        Foundation or TowerFoot=>0,FloorTile or Ceiling or HalfFloor or Sill=>.18f,Stairs=>StairRise,NarrowWall=>2.6f,
        HalfWall or UpperBay=>1.3f,Chimney or FlueRoof=>1,Retaining=>3,CellarFlight=>3.18f,
        TowerRing or TowerGate or TowerBand=>2,Beacon=>2.4f,_=>2.4f};
    public static Transform3D Hinge(Part k,float fraction)
    {
        float x=k==Door?-.52f:-.6f;
        var pivot=Right*x;
        var basis=new Basis(Up,-Pi*.5f*fraction);
        return new(basis,pivot-basis*pivot);
    }
    static readonly Dictionary<(Part,bool),Solid[]> shapes=[];
    public static Solid[] Boxes(Part k,bool open=false)
    {
        if(shapes.TryGetValue((k,open),out var cached))return cached;
        List<Solid> list=[];
        void Box(float x,float y,float z,float w,float h,float d,float pitch=0,float roll=0)=>
            list.Add(new(new(Basis.FromEuler(new(pitch,0,roll)),new(x,y,z)),new(w,h,d)));
        switch(k)
        {
            case Foundation:Box(0,-.27f,0,2,.54f,2);break;
            case FloorTile:case Ceiling:case HalfFloor:Box(0,.09f,0,Width(k),.18f,2);break;
            case Stud:case Post:case ShortPost:Box(0,Height(k)/2,0,.18f,Height(k),.18f);break;
            case Beam:case ShortBeam:case LongBeam:Box(0,.1f,0,Width(k),.2f,.18f);break;
            case Sill:Box(0,.09f,0,2,.18f,.18f);break;
            case Brace:Box(0,1.2f,.122f,2.91f,.13f,.085f,roll:Atan2(2.28f,1.84f));break;
            case Wall:case InfillPanel:Box(0,1.2f,0,1.816f,2.4f,.12f);break;
            case HalfWall:case NarrowWall:Box(0,Height(k)/2,0,Width(k),Height(k),.15f);break;
            case Doorway:case DoorFrame:
                foreach(int sign in new[]{-1,1})Box(sign*.714f,1.08f,0,.388f,2.16f,.15f);
                Box(0,2.28f,0,1.816f,.24f,.15f);break;
            case WindowBay:case WindowFrame:
                foreach(int sign in new[]{-1,1})Box(sign*.754f,1.5f,0,.308f,1.1f,.15f);
                Box(0,.475f,0,1.816f,.95f,.15f);Box(0,2.225f,0,1.816f,.35f,.15f);break;
            case Door:Box(0,1.08f,0,1.022f,2.14f,.074f);break;
            case Casement:case Shutter:Box(0,1.5f,0,1.18f,1.08f,.068f);break;
            case Roof:Box(0,.58f,-1,2,.16f,Sqrt(5),Atan(.5f));break;
            case FlueRoof:
                foreach(int sign in new[]{-1,1})
                {
                    Box(.72f*sign,.58f,-1,.56f,.16f,Sqrt(5),Atan(.5f));
                    Box(0,.58f+.375f*sign,-1-.75f*sign,.88f,.16f,Sqrt(5)/4,Atan(.5f));
                    // Vertical flashing meets the stack without projecting into the bore.
                    Box(0,.58f+.23f*sign,-1-.49f*sign,.88f,.2f,.10f);
                }
                break;
            case Chimney:
                foreach(int sign in new[]{-1,1})
                {
                    Box(.36f*sign,.5f,0,.16f,1,.88f);
                    Box(0,.5f,.36f*sign,.56f,1,.16f);
                }
                break;
            case UpperBay:Box(0,.65f,0,2,1.3f,.15f);break;
            case Retaining:Box(0,1.5f,0,2,3,.16f);break;
            case GreatGable:case LoftGable:
                // Lap each step into the matching rafter, up to its top skin.
                for(int i=0;i<Width(k)*2.5f;i++)
                    Box(0,i==0?.109f:i*.1f+.168f,0,i==0?Width(k):Width(k)-i*.4f-.26f,i==0?.218f:.1f,.14f);
                break;
            case CellarFlight:
                for(int i=0;i<16;i++)Box(0,(i+.5f)*3.18f/16,-(i+.5f)*5/16,3.6f,3.18f/16,5f/16);
                break;
            case Steps:
                Box(0,.085f,.5f,2,.17f,1);Box(0,.16f,-.5f,2,.32f,1);break;
            case TowerFoot:Box(0,-2,0,5.4f,4,5.4f);break;
            case TowerGate:case TowerRing:case TowerBand:
                for(int i=k==TowerGate?1:0;i<8;i++)
                {
                    var basis=new Basis(Up,i*Pi/4);
                    list.Add(new(new(basis,basis*Back*2.1f+Up),new(1.86f,2,.32f)));
                }
                break;
            case Beacon:
                Box(0,.12f,0,5,.24f,5);
                for(int i=0;i<8;i++)
                {
                    var basis=new Basis(Up,i*Pi/4);
                    list.Add(new(new(basis,basis*Back*1.5f+Up*1.32f),new(1.26f,2.16f,.09f)));
                }
                break;
            case TowerCap:
                for(int i=0;i<10;i++)Box(0,.09f+i*.18f,0,4.6f-.44f*i,.18f,4.6f-.44f*i);
                Box(0,2.6f,0,.12f,1.6f,.12f);break;
            case Ridge:Box(0,.085f,0,2,.17f,.24f);break;
            case Gable:
                for(int i=0;i<10;i++)Box(0,.05f+i*.1f,0,3.8f-i*.4f,.1f,.12f);
                break;
            case Stairs:
                for(int i=0;i<15;i++)Box(0,(i+1)*StairRise/15-.095f,-(i+.5f)*(StairRun/15),StairWidth,.19f,StairRun/15);
                break;
            case Fence:case Rail:
                float height=k==Rail?.92f:1.28f;
                foreach(int sign in new[]{-1,1})Box(sign*.93f,height/2,0,.13f,height,.13f);
                for(int i=1;i<=2;i++)Box(0,height*i*.46f,0,1.73f,.12f,.09f);break;
        }
        if(open)for(int i=0;i<list.Count;i++)list[i]=list[i].World(Hinge(k,1));
        return shapes[(k,open)]=list.ToArray();
    }
    static readonly Dictionary<Part,float> volumes=[];
    public static int Life(Part k,Stock s)
    {
        if(!volumes.TryGetValue(k,out float volume))
            volumes[k]=volume=Boxes(k).Sum(b=>b.Size.X*b.Size.Y*b.Size.Z);
        return RoundToInt(Materials[(int)s].Strength*(.6f+Sqrt(volume)));
    }
}
