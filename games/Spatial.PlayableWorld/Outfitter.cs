using Godot;
using static Godot.Mathf;

namespace Windward;

internal sealed partial class Outfitter
{
    readonly AnimationPlayer player;
    readonly Skeleton3D rig;
    readonly List<MeshInstance3D> parts=[];
    readonly AnimationLibrary clips=new();
    public readonly Node3D Model;
    public string State {get;private set;}="";
    readonly int leftToe,rightToe,leftFoot,rightFoot;
    public float Playback=>player.SpeedScale;
    public void ResetPose()
    {
        CancelAction();
        State="";landing=0;Model.Position=Vector3.Zero;
        player.Stop();player.SpeedScale=1;
        Animate(0,0,true,false);
        player.Advance(0);
    }
    float cadence=1,targetRate=1;
    bool lowered;
    float landing;
    float fade;
    const string Boots="172c41", Shell="316379", Leather="934428", Brass="f6bc54", Scarf="e44723";
    readonly List<(StandardMaterial3D Item,string Color)> fabrics=[];
    StandardMaterial3D Fabric(string hex)
    {
        var item=new StandardMaterial3D{AlbedoColor=new(hex)};
        fabrics.Add((item,hex));
        return item;
    }
    public void Finishes(bool enabled)
    {
        foreach(var (item,color) in fabrics)
        {
            item.Roughness=enabled?color switch {Brass=>.31f,Leather or "522e24" or "c16a32"=>.51f,Shell=>.61f,_=>.83f}:.68f;
            item.Metallic=enabled?(color==Brass?.6f:color==Shell?.21f:0):color==Shell?.34f:.05f;
        }
    }
    public Outfitter(Node3D parent)
    {
        Model=GD.Load<PackedScene>("res://Scout/Y Bot.fbx").Instantiate<Node3D>();
        parent.AddChild(Model);
        rig=Model.GetNode<Skeleton3D>("Skeleton3D");
        leftToe=rig.FindBone("mixamorig_LeftToeBase");rightToe=rig.FindBone("mixamorig_RightToeBase");
        leftFoot=rig.FindBone("mixamorig_LeftFoot");rightFoot=rig.FindBone("mixamorig_RightFoot");
        player=Model.GetNode<AnimationPlayer>("AnimationPlayer");
        player.CallbackModeProcess=AnimationMixer.AnimationCallbackModeProcess.Manual;
        player.Stop();
        PrepareLayer();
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
        foreach(var part in parts)part.Layers=2;
        var shadow=new GradientTexture2D
        {
            Fill=GradientTexture2D.FillEnum.Radial,FillFrom=new(.5f,.5f),FillTo=new(1,.5f),
            Gradient=new Gradient{Colors=[new Color("241926cd"),new Color("261c2300")]}
        };
        parent.AddChild(new Decal{Size=new(1.06f,.75f,.9f),TextureAlbedo=shadow,CullMask=1,NormalFade=.6f});
        Animate(0,0,true,false);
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
                    if(low)v.Y-=.32f;
                    anim.TrackSetKeyValue(i,j,v);
                }
            }
            if(!low||anim.TrackGetType(i)!=Animation.TrackType.Rotation3D)continue;
            float angle=path.EndsWith("UpLeg")?.88f:path.EndsWith("Leg")?-1.72f:
                path.EndsWith("Foot")?.84f:path.EndsWith("_Spine")?.55f:path.EndsWith("_Neck")?-.4f:0;
            if(angle==0)continue;
            for(int j=0;j<anim.TrackGetKeyCount(i);j++)
                anim.TrackSetKeyValue(i,j,anim.TrackGetKeyValue(i,j).AsQuaternion()*new Quaternion(Vector3.Right,angle));
        }
        node.Free();
        clips.AddAnimation(label,anim);
    }
    public void Present(float dt)
    {
        RestoreLayer();
        player.SpeedScale=State=="Jump"&&player.CurrentAnimationPosition>=1.22?0:
            State is "Jump" or "Idle" or "Low"?targetRate:Lerp(player.SpeedScale,targetRate,1-Exp(-dt*22));
        player.Advance(dt);
        ApplyLayer(dt);
        // The supplied walk is upright. Compensate for the change in leg reach
        // in the derived crouch pose without changing the physics origin.
        float correction=0;
        if(lowered)
        {
            float toes=Min(Pose(leftToe).Origin.Y,Pose(rightToe).Origin.Y)-.033f;
            float heels=Min(Pose(leftFoot).Origin.Y,Pose(rightFoot).Origin.Y)-.105f;
            correction=Clamp(-Min(toes,heels),-.21f,.055f);
        }
        float height=Lerp(Model.Position.Y,correction,1-Exp(-dt*36));
        if(State is "Walk" or "Run"&&!IsEqualApprox(cadence,1))
        {
            // Pitching the thigh can lower the planted ankle slightly.
            float floor=.099f-Min(Pose(leftFoot).Origin.Y,Pose(rightFoot).Origin.Y);
            height=Max(height,Min(.025f,floor));
        }
        Model.Position=Vector3.Up*height;
        landing-=dt;
    }
    public void Animate(float speed,float rise,bool floor,bool crouch,float rate=1)
    {
        lowered=floor&&crouch;
        if(floor&&State=="Jump")landing=.14f;
        string next=!floor?"Jump":crouch?speed>.15f?"Sneak":"Low":speed<.16f?"Idle":
            speed<(State=="Run"?2.25f:2.55f)?"Walk":"Run";
        if(next!=State)
        {
            bool match=State is "Walk" or "Run"&&next is "Walk" or "Run";
            double phase=match?player.CurrentAnimationPosition/player.CurrentAnimationLength:0;
            player.Play("travel/"+next,next=="Jump"?.08:match?.13:landing>0?.14:.16);
            if(match)player.Seek(phase*player.CurrentAnimationLength);
            if(next=="Jump")player.Seek(rise>0?.61:1.04,true);
            State=next;
        }
        cadence=rate;
        targetRate=next switch
        {
            "Walk" or "Sneak"=>Clamp(speed/1.6f,.45f,1.45f)*rate,
            "Run"=>Clamp(speed/4.24f,.66f,1.68f)*rate,
            "Jump"=>.86f,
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
        foreach(string side in new[]{"Left","Right"})
        {
            var sleeve=Anchor(side+"ForeArm");
            Detail(sleeve,new CylinderMesh{TopRadius=.054f,BottomRadius=.072f,Height=.166f,RadialSegments=10},new(0,.165f,0),Leather);
            Detail(sleeve,new CylinderMesh{TopRadius=.063f,BottomRadius=.063f,Height=.035f},new(0,.226f,0),Brass);
            var boot=Anchor(side+"Foot");
            Detail(boot,new SphereMesh{Radius=.076f,Height=.255f,Rings=8,RadialSegments=14},new(0,.087f,-.018f),"522e24");
            var shin=Anchor(side+"Leg");
            Detail(shin,new CylinderMesh{TopRadius=.082f,BottomRadius=.067f,Height=.25f,RadialSegments=12},new(0,.282f,-.006f),Leather);
            Detail(shin,new CylinderMesh{TopRadius=.087f,BottomRadius=.093f,Height=.055f,RadialSegments=12},new(0,.158f,-.008f),"512e24");
            Detail(shin,new CylinderMesh{TopRadius=.082f,BottomRadius=.082f,Height=.029f},new(0,.33f,-.003f),Brass);
        }
        var torso=Anchor("Spine2");var head=Anchor("Head");
        void Box(Vector3 p,Vector3 size,string color,float roll=0)=>Detail(torso,new BoxMesh{Size=size},p,color,roll);
        void Band(float y,float radius,string color)=>Detail(torso,new CylinderMesh{
            Height=.076f,TopRadius=radius-.016f,BottomRadius=radius,RadialSegments=16},new(0,y,.01f),color);
        Band(.138f,.165f,Scarf);Band(.185f,.146f,"ff7428");
        Box(new(.127f,.02f,-.149f),new(.097f,.32f,.035f),Scarf,.31f);
        Box(new(0,-.083f,-.18f),new(.343f,.363f,.15f),Leather);
        Box(new(0,-.06f,-.26f),new(.357f,.181f,.067f),"c16a32");
        Box(new(0,-.034f,-.297f),new(.079f,.079f,.01f),Brass,Pi/4);
        Box(new(0,-.148f,-.294f),new(.058f,.124f,.022f),Boots);
        Box(new(0,-.118f,-.308f),new(.064f,.052f,.019f),Brass);
        for(int i=-1;i<=1;i+=2)
        {
            Box(new(.114f*i,-.07f,.035f),new(.038f,.338f,.34f),Leather,-i*.19f);
            Box(new(.101f*i,.053f,-.211f),new(.044f,.147f,.151f),Boots);
        }
        Detail(torso,new CylinderMesh{TopRadius=.072f,BottomRadius=.072f,Height=.422f,RadialSegments=14},
            new(0,.056f,-.211f),"e6b160",Pi/2);
        Detail(head,new SphereMesh{Radius=.143f,Height=.259f},new(0,.067f,.015f),Boots);
        Detail(head,new BoxMesh{Size=new(.15f,.039f,.025f)},new(0,.018f,.151f),"92ecdd");
        Detail(head,new CylinderMesh{TopRadius=.165f,BottomRadius=.183f,Height=.057f},new(0,.098f,.017f),Scarf);
        Detail(head,new CylinderMesh{TopRadius=.15f,BottomRadius=.286f,Height=.045f,RadialSegments=24},new(0,.063f,.018f),Brass);
        Detail(head,new CylinderMesh{TopRadius=.123f,BottomRadius=.165f,Height=.124f,RadialSegments=18},new(0,.167f,.016f),"edab43");
    }
}
