using Godot;
using static Godot.Mathf;

namespace Windward;

internal sealed class Outfitter
{
    readonly AnimationPlayer player;
    readonly Skeleton3D rig;
    readonly List<MeshInstance3D> parts=[];
    readonly AnimationLibrary clips=new();
    public readonly Node3D Model;
    public string State {get;private set;}="";
    float landing;
    float fade;
    const string Boots="172c41", Shell="316379", Leather="934428", Brass="f6bc54", Scarf="e44723";
    static StandardMaterial3D Fabric(string hex)=>new()
    {
        AlbedoColor=new(hex),Roughness=.68f,Metallic=hex==Shell?.34f:.05f
    };
    public Outfitter(Node3D parent)
    {
        Model=GD.Load<PackedScene>("res://Scout/Y Bot.fbx").Instantiate<Node3D>();
        parent.AddChild(Model);
        rig=Model.GetNode<Skeleton3D>("Skeleton3D");
        player=Model.GetNode<AnimationPlayer>("AnimationPlayer");
        player.Stop();
        foreach(var n in Model.FindChildren("*","MeshInstance3D"))
        {
            var mesh=(MeshInstance3D)n;
            mesh.MaterialOverride=Fabric(n.Name.ToString().Contains("Joints")?Boots:Shell);
            parts.Add(mesh);
        }
        Load("idle","Idle");Load("walking","Walk");Load("standard run","Run");Load("jump","Jump");
        Load("idle","Low",true);Load("walking","Sneak",true);
        player.AddAnimationLibrary("travel",clips);
        Dress();
        Animate(0,0,true,false,.01f);
        player.Advance(0);
    }
    void Load(string file,string label,bool low=false)
    {
        var node=GD.Load<PackedScene>($"res://Scout/{file}.fbx").Instantiate<Node3D>();
        var lib=node.GetNode<AnimationPlayer>("AnimationPlayer");
        var anim=(Animation)lib.GetAnimation("mixamo_com").Duplicate();
        bool jump=label=="Jump";
        anim.LoopMode=jump?Animation.LoopModeEnum.None:Animation.LoopModeEnum.Linear;
        for(int i=0;i<anim.GetTrackCount();i++)
        {
            var path=anim.TrackGetPath(i).ToString();
            bool hips=path.EndsWith("_Hips");
            if(hips&&anim.TrackGetType(i)==Animation.TrackType.Position3D)
            {
                int end=anim.TrackGetKeyCount(i)-1;
                var delta=anim.TrackGetKeyValue(i,end).AsVector3()-anim.TrackGetKeyValue(i,0).AsVector3();
                for(int j=0;j<=end;j++)
                {
                    var v=anim.TrackGetKeyValue(i,j).AsVector3();
                    v.Z-=delta.Z*(float)(anim.TrackGetKeyTime(i,j)/anim.Length);
                    if(jump)v.Y=Clamp(v.Y,.89f,.99f);
                    if(low)v.Y-=.37f;
                    anim.TrackSetKeyValue(i,j,v);
                }
            }
            if(!low||anim.TrackGetType(i)!=Animation.TrackType.Rotation3D)continue;
            float angle=path.EndsWith("UpLeg")?-.88f:path.EndsWith("Leg")?1.72f:
                path.EndsWith("Foot")?-.84f:path.EndsWith("_Spine")?.55f:path.EndsWith("_Neck")?-.4f:0;
            if(angle==0)continue;
            for(int j=0;j<anim.TrackGetKeyCount(i);j++)
                anim.TrackSetKeyValue(i,j,anim.TrackGetKeyValue(i,j).AsQuaternion()*new Quaternion(Vector3.Right,angle));
        }
        node.Free();
        clips.AddAnimation(label,anim);
    }
    public void Animate(float speed,float rise,bool floor,bool crouch,float dt)
    {
        if(floor&&State=="Jump")landing=.14f;
        landing-=dt;
        string next=!floor?"Jump":crouch?speed>.15f?"Sneak":"Low":speed<.16f?"Idle":speed<2.45f?"Walk":"Run";
        if(next!=State)
        {
            player.Play("travel/"+next,next=="Jump"?.08:landing>0?.14:.16);
            if(next=="Jump")player.Seek(rise>0?.61:1.04,true);
            State=next;
        }
        player.SpeedScale=next switch
        {
            "Walk" or "Sneak"=>Clamp(speed/1.6f,.45f,1.45f),
            "Run"=>Clamp(speed/4.24f,.66f,1.68f),
            "Jump"=>player.CurrentAnimationPosition>1.22?0:.86f,
            _=>1
        };
    }
    public void Fade(float fraction)
    {
        if(IsEqualApprox(fraction,fade))return;
        fade=fraction;
        foreach(var part in parts)part.Transparency=fade;
    }
    Node3D Anchor(string name)
    {
        var bone=new BoneAttachment3D{BoneName="mixamorig_"+name};
        rig.AddChild(bone);return bone;
    }
    void Detail(Node3D anchor,Mesh mesh,Vector3 offset,string color,float roll=0)
    {
        var part=new MeshInstance3D{Mesh=mesh,Position=offset,MaterialOverride=Fabric(color),Rotation=new(0,0,roll)};
        anchor.AddChild(part);parts.Add(part);
    }
    void Dress()
    {
        var torso=Anchor("Spine2");var head=Anchor("Head");
        void Box(Vector3 p,Vector3 size,string color,float roll=0)=>Detail(torso,new BoxMesh{Size=size},p,color,roll);
        void Band(float y,float radius,string color)=>Detail(torso,new CylinderMesh{
            Height=.076f,TopRadius=radius-.016f,BottomRadius=radius,RadialSegments=16},new(0,y,.01f),color);
        Band(.138f,.165f,Scarf);Band(.185f,.146f,"ff7428");
        Box(new(.127f,.02f,-.149f),new(.097f,.32f,.035f),Scarf,.31f);
        Box(new(0,-.083f,-.18f),new(.343f,.363f,.15f),Leather);
        Box(new(0,-.06f,-.26f),new(.357f,.181f,.067f),"c16a32");
        Box(new(0,-.148f,-.294f),new(.058f,.124f,.022f),Boots);
        Box(new(0,-.118f,-.308f),new(.064f,.052f,.019f),Brass);
        for(int i=-1;i<=1;i+=2)
        {
            Box(new(.114f*i,-.07f,.035f),new(.038f,.338f,.34f),Leather,-i*.19f);
            Box(new(.101f*i,.053f,-.211f),new(.044f,.147f,.151f),Boots);
        }
        Detail(torso,new CylinderMesh{TopRadius=.072f,BottomRadius=.072f,Height=.422f,RadialSegments=14},
            new(0,.056f,-.211f),"e6b160",Pi/2);
        Detail(head,new SphereMesh{Radius=.15f,Height=.25f},new(0,.102f,.015f),Boots);
        Detail(head,new CylinderMesh{TopRadius=.165f,BottomRadius=.183f,Height=.057f},new(0,.098f,.017f),Scarf);
        Detail(head,new CylinderMesh{TopRadius=.15f,BottomRadius=.286f,Height=.045f,RadialSegments=24},new(0,.063f,.018f),Brass);
        Detail(head,new CylinderMesh{TopRadius=.123f,BottomRadius=.165f,Height=.107f,RadialSegments=18},new(0,.159f,.016f),"edab43");
    }
}
