using Godot;
using static Godot.Vector3;
namespace Windward;

internal sealed class IronStove
{
    public static readonly Vector3 Foot=new(-7,.18f,-11);
    static Solid Box(Vector3 offset,Vector3 size)=>new(new(Basis.Identity,Foot+offset),size);
    // Body, hearth, riser and connector stop at the outside face of the existing flue.
    internal static readonly Solid[] Parts=[
        Box(new(0,.60f,0),new(.78f,1.08f,.69f)),Box(new(0,.03f,0),new(1.02f,.06f,1.04f)),
        Box(new(0,1.85f,-.16f),new(.18f,1.42f,.18f)),Box(new(.28f,2.5f,-.16f),new(.56f,.17f,.17f))];
    internal static bool Conflicts(Member m)=>m.Parts.Any(p=>Parts.Any(s=>s.Overlaps(p,-.001f)));
    internal readonly StaticBody3D Body=new(){Position=Foot,Name="Foundry01"};
    readonly OmniLight3D fire=new(){Position=new(0,.67f,.49f),LightColor=new("ff9c41"),OmniRange=4.3f};
    readonly Node3D coals=new();
    readonly List<MeshInstance3D> flames=[];
    double t;

    public IronStove(Node3D root)
    {
        root.AddChild(Body);
        foreach(var box in Parts)
            Body.AddChild(new CollisionShape3D{Position=box.Pose.Origin-Foot,Shape=new BoxShape3D{Size=box.Size}});
        StandardMaterial3D Finish(string rgb,float emission=0)=>new(){
            AlbedoColor=new(rgb),Metallic=.25f,Roughness=.74f,
            EmissionEnabled=emission>0,Emission=new(rgb),EmissionEnergyMultiplier=emission};
        var iron=Finish("29343b");var rim=Finish("586167");var brass=Finish("c68b49");var dark=Finish("121922");
        void Block(Vector3 p,Vector3 size,Material mat,Node3D? parent=null)=>
            (parent??Body).AddChild(new MeshInstance3D{Position=p,Mesh=new BoxMesh{Size=size},MaterialOverride=mat});
        void Pipe(Vector3 p,float radius,float height,bool horizontal=false)
        {
            Body.AddChild(new MeshInstance3D{Position=p,RotationDegrees=new(0,0,horizontal?90:0),
                Mesh=new CylinderMesh{TopRadius=radius,BottomRadius=radius,Height=height,RadialSegments=12},
                MaterialOverride=radius>.1f?rim:iron});
        }
        Block(new(0,.03f,0),Parts[1].Size,Finish("777878"));
        foreach(float x in new[]{-.28f,.28f})
        foreach(float z in new[]{-.22f,.22f})Block(new(x,.145f,z),new(.088f,.17f,.09f),iron);
        Block(new(0,.65f,0),new(.675f,.83f,.56f),iron);
        foreach(float y in new[]{.245f,1.06f,1.12f})Block(new(0,y,0),new(.77f,.045f,.66f),rim);
        Block(new(0,.69f,.30f),new(.604f,.54f,.042f),rim);
        Block(new(0,.69f,.325f),new(.497f,.405f,.018f),dark);
        Block(new(0,.37f,.292f),new(.55f,.118f,.045f),dark);
        for(int i=-3;i<=3;i++)Block(new(i*.067f,.37f,.32f),new(.036f,.048f,.013f),rim);
        foreach(float y in new[]{.51f,.86f})Block(new(-.309f,y,.32f),new(.064f,.124f,.064f),brass);
        Block(new(.303f,.73f,.35f),new(.15f,.043f,.068f),brass);
        Pipe(new(0,1.84f,-.16f),.09f,1.43f);
        Pipe(new(.275f,2.5f,-.16f),.09f,.55f,true);
        foreach(float y in new[]{1.17f,1.85f,2.44f})Pipe(new(0,y,-.16f),.108f,.062f);
        Body.AddChild(fire);Body.AddChild(coals);
        Block(new(0,.69f,.336f),new(.484f,.39f,.004f),Finish("8e290d",1.3f),coals);
        var ember=Finish("ff731c",2.5f);
        var amber=Finish("ffbf48",3);
        for(int i=0;i<7;i++)
        {
            var flame=new MeshInstance3D{Position=new((i-3)*.06f,.60f,.35f),
                Mesh=new PrismMesh{Size=new(.111f,.21f,.025f)},MaterialOverride=i%2==0?ember:amber};
            flames.Add(flame);coals.AddChild(flame);
        }
        for(int i=-2;i<=2;i++)Block(new(i*.083f,.69f,.37f),new(.013f,.409f,.018f),iron);
    }

    public void Show(bool installed,bool lit,double dt)
    {
        if(Body.Visible!=installed||Body.CollisionLayer!=(installed?1u:0u))
        {
            Body.Visible=installed;
            Body.CollisionLayer=installed?1u:0;
            Body.CollisionMask=installed?1u:0;
        }
        fire.Visible=coals.Visible=lit;
        if(!lit)return;
        t+=dt;
        fire.LightEnergy=2.7f+.21f*(float)Math.Sin(12*t);
        for(int i=0;i<flames.Count;i++)
        {
            float h=.96f+.28f*Mathf.Sin((float)t*(7+i)+i*5);
            flames[i].Scale=new(1,h,1);
            flames[i].Position=new((i-3)*.06f,.50f+.105f*h,.35f);
        }
    }
}
