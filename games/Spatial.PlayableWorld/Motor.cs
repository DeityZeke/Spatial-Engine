using Godot;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;

internal sealed class Motor
{
    public static readonly Vector3 Spawn=new(-9,.02f,14);
    public readonly CharacterBody3D Body=new()
    {
        FloorConstantSpeed=true, FloorSnapLength=.32f, SafeMargin=.003f,CollisionLayer=2,CollisionMask=1
    };
    readonly CapsuleShape3D capsule=new(){Radius=.32f,Height=1.82f};
    readonly CollisionShape3D collider;
    readonly PhysicsShapeQueryParameters3D headroom=new()
    {
        Shape=new CapsuleShape3D{Radius=.316f,Height=1.81f},CollisionMask=1
    };
    public readonly Outfitter Scout;
    public bool Low {get;private set;}
    public float Pace {get;private set;}
    public string Gait {get;private set;}="Normal";
    public float Facing {get;private set;}
    public Vector3 Position=>Body.GlobalPosition;
    float coyote,queue,ungrounded,previousYaw;
    readonly KinematicCollision3D lip=new();
    Vector3 previous;
    readonly Node3D visual=new(){Name="PresentedScout"};
    public Vector3 Presented=>visual.GlobalPosition;
    public float PresentedYaw {get;private set;}

    public Motor(Node owner)
    {
        owner.AddChild(Body);
        collider=new(){Shape=capsule,Position=Up*.91f};
        Body.AddChild(collider);
        owner.AddChild(visual);
        Scout=new(visual);
        Place(Spawn);
    }
    public void Place(Vector3 p,float angle=0)
    {
        Body.GlobalPosition=p;Body.Velocity=Zero;
        previous=p;
        previousYaw=Facing=angle;
        Scout.ResetPose();
        Pose(1);
        coyote=queue=ungrounded=Pace=0;
    }
    void Pose(float fraction)
    {
        PresentedYaw=LerpAngle(previousYaw,Facing,fraction);
        visual.GlobalTransform=new(new Basis(Up,PresentedYaw+Pi),previous.Lerp(Position,fraction));
    }
    public void Present(Tune tune,float dt)
    {
        Pose(tune.Interpolate?Clamp((float)Engine.GetPhysicsInterpolationFraction(),0,1):1);
        Scout.Present(dt);
    }
    public void Hold()
    {
        previous=Position;previousYaw=Facing;Pace=0;
        Scout.Animate(0,0,true,Low);
    }
    public void Step(Drive action,float yaw,Tune t,float dt)
    {
        previous=Position;previousYaw=Facing;
        bool grounded=Body.IsOnFloor();
        if(Low&&!action.Crouch)
        {
            headroom.Transform=new(Basis.Identity,Position+Up*.918f);
            Low=Body.GetWorld3D().DirectSpaceState.IntersectShape(headroom,1).Count>0;
        }
        else Low=action.Crouch;
        capsule.Height=Low?1.43f:1.82f;
        collider.Position=Up*capsule.Height*.5f;
        Body.FloorMaxAngle=DegToRad(t.Slope);
        Body.FloorSnapLength=t.Snap;
        var direction=new Vector3(action.Axis.X,0,action.Axis.Y).Rotated(Up,yaw);
        var (gait,limit,cadence)=Low?("Crouch",1.5f,t.SneakRate):
            action.Walk?("Slow walk",t.Walk,t.WalkRate):
            action.Sprint?("Sprint",t.Sprint,t.SprintRate):
            action.Run?("Run",t.Run,t.RunRate):("Normal",t.Normal,t.NormalRate);
        Gait=gait;
        var v=Body.Velocity;
        var planar=new Vector3(v.X,0,v.Z);
        planar=planar.MoveToward(direction*limit,(direction.IsZeroApprox()?t.Brake:t.Accel)*dt*(grounded?1:.44f));
        if(!direction.IsZeroApprox())
            Facing=LerpAngle(Facing,Atan2(-direction.X,-direction.Z),1-Exp(-dt*t.Turn));
        coyote=grounded?.105f:coyote-dt;
        queue=action.Jump?.14f:queue-dt;
        bool leap=queue>0&&coyote>0&&!Low;
        float rise=leap?t.Jump:grounded?0:Max(-38,v.Y-t.Gravity*dt);
        if(leap)queue=coyote=0;
        Body.Velocity=planar+Up*rise;
        // Test clearance above small lips only when a grounded forward sweep is blocked.
        if(grounded&&!leap&&planar.LengthSquared()>.1f)
        {
            var motion=planar*dt;
            var pose=Body.GlobalTransform;
            if(Body.TestMove(pose,motion,lip)&&lip.GetNormal().Y<Cos(Body.FloorMaxAngle)&&!Body.TestMove(pose,Up*t.Step)
                &&!Body.TestMove(pose.Translated(Up*t.Step),motion))
            {
                Body.GlobalPosition+=Up*t.Step;
                Body.FloorSnapLength=Max(t.Step+.04f,t.Snap);
            }
        }
        Body.MoveAndSlide();
        if(Body.IsOnFloor())ungrounded=0;else ungrounded+=dt;
        var actual=Body.GetRealVelocity();
        Pace=new Vector2(actual.X,actual.Z).Length();
        // Ignore short downward ground gaps, never interrupt takeoff with a run pose.
        Scout.Animate(Pace,rise,Body.IsOnFloor()||rise<=0&&ungrounded<.055f,Low,cadence);
    }
}

internal readonly record struct Drive(Vector2 Axis,bool Walk=false,bool Run=false,bool Sprint=false,bool Jump=false,bool Crouch=false);

internal sealed class Tune
{
    public float Distance=3.05f,Pivot=1.53f,Shoulder=.215f,Fov=55,Pitch=7.5f,X=.135f,Y=.115f;
    public float Follow=32,Lift=15,Recover=6,Walk=1.3f,Normal=2f,Run=5.5f,Sprint=7.5f;
    public float Accel=29,Brake=37,Turn=17,Jump=6.1f,Gravity=18,Step=.22f,Slope=46,Snap=.32f;
    public bool Invert=false,Recenter=false,Dynamic=true;
    public bool Interpolate=true,Anticipate=true;
    public float WalkRate=1.055f,NormalRate=1,RunRate=1,SprintRate=1,SneakRate=1;
}
