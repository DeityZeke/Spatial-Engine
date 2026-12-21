using Godot;
namespace Windward;

// Decorative survey instrument. Brass tip points downwind, fixed white mark north.
internal sealed class CourtyardVane
{
    readonly Node3D arrow=new();
    public VaneReading Reading {get;private set;}
    public CourtyardVane(Node3D root)
    {
        var p=EnvironmentRun.Station;
        var mast=new Node3D{Position=new((float)p.X,(float)p.Y,(float)p.Z)};
        root.AddChild(mast);mast.AddChild(arrow);
        void Bar(Node3D parent,Vector3 size,Vector3 pos,string color,float angle=0)
        {
            var c=new Color(color);
            parent.AddChild(new MeshInstance3D{Mesh=new BoxMesh{Size=size},Position=pos,
                Rotation=new(0,angle,0),MaterialOverride=new StandardMaterial3D{
                    AlbedoColor=c,EmissionEnabled=true,Emission=c,EmissionEnergyMultiplier=.22f}});
        }
        Bar(mast,new(.09f,2.65f,.09f),new(0,-1.32f,0),"49342c");
        Bar(mast,new(.3f,.22f,.3f),new(0,-2.44f,0),"546476");
        Bar(mast,new(.16f,.26f,.16f),new(0,-.1f,0),"eda548");
        Bar(mast,new(.06f,.055f,1.18f),new(0,-.31f,0),"523629");
        Bar(mast,new(.12f,.22f,.09f),new(0,-.26f,-.59f),"fff1c5");
        Bar(arrow,new(1.84f,.085f,.075f),default,"ffbc46");
        foreach(int sign in new[]{-1,1})
            Bar(arrow,new(.48f,.16f,.07f),new(.74f,0,.13f*sign),"ffbd3e",sign*.65f);
        Bar(arrow,new(.52f,.42f,.065f),new(-.65f,0,0),"c43726");
        Bar(arrow,new(.09f,.425f,.07f),new(-.6f,0,0),"ffecc4");
    }
    public void Display(VaneReading reading)
    {
        Reading=reading;
        arrow.Rotation=new(0,Mathf.Atan2(-reading.World.Z,reading.World.X),0);
    }
}
