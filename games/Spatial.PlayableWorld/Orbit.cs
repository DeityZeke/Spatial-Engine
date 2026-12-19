using Godot;
using static Godot.Vector3;
using static Godot.Mathf;

namespace Windward;

internal sealed class Orbit
{
    public readonly Camera3D Camera=new(){Near=.045f,Far=480};
    readonly PhysicsShapeQueryParameters3D sweep=new()
    {
        Shape=new SphereShape3D{Radius=.17f}, CollisionMask=1, Margin=.015f
    };
    public float Yaw,Pitch,Length;
    public bool Blocked,Free;
    float extra,sinceMouse,lowBlend,tilt,heading;
    bool steering;
    Vector2 held;

    // While the camera recentres, keep the held direction fixed in the world.
    // The next input change or manual orbit immediately restores camera-relative steering.
    public float MovementYaw(Vector2 axis)
    {
        if(axis!=held){held=axis;steering=false;sinceMouse=0;}
        return steering?heading:Yaw;
    }
    float Sweep(Vector3 start,Vector3 arm)
    {
        sweep.Transform=new(Basis.Identity,start);
        sweep.Motion=arm;
        return Camera.GetWorld3D().DirectSpaceState.CastMotion(sweep)[0];
    }
    Vector3 follow;
    public void Reset(Motor m,Tune t)
    {
        tilt=lowBlend=0;Pitch=t.Pitch;Yaw=m.Facing;extra=0;Length=t.Distance;
        sinceMouse=0;steering=false;Free=false;follow=m.Position+Up*t.Pivot;
    }
    public void Look(Vector2 motion,Tune t)
    {
        Yaw-=DegToRad(motion.X*t.X);
        Pitch=Clamp(Pitch+motion.Y*t.Y*(t.Invert?-1:1),-58,72);
        sinceMouse=0;steering=false;
    }
    float buildOffset;
    public void Update(Motor m,Tune t,float dt,Vector3 flight,bool building=false)
    {
        sinceMouse+=dt;
        Camera.Fov=t.Fov;
        if(!Free&&t.Recenter&&sinceMouse>2&&m.Pace>1)
        {
            if(!steering){steering=true;heading=Yaw;}
            Yaw=LerpAngle(Yaw,m.PresentedYaw,1-Exp(-dt*1.3f));
        }
        else steering=false;
        Basis basis=Basis.FromEuler(new(-DegToRad(Pitch),Yaw,0));
        if(Free)
        {
            Camera.GlobalTransform=new(basis,Camera.GlobalPosition+basis*flight*dt);
            m.Scout.Fade(0);return;
        }
        // Keep the camera low until its path out of a crawlspace clears the lintel.
        if(m.Low)lowBlend=1;
        else if(lowBlend>0&&Sweep(m.Presented+Up*1.46f,basis.Z*t.Distance+basis.X*t.Shoulder)>.96f)
            lowBlend=MoveToward(lowBlend,0,dt*3);
        float bias=lowBlend*.62f;
        var target=m.Presented+Up*(t.Pivot-bias);
        follow=new(Lerp(follow.X,target.X,1-Exp(-t.Follow*dt)),
            Lerp(follow.Y,target.Y,1-Exp(-t.Lift*dt)),Lerp(follow.Z,target.Z,1-Exp(-t.Follow*dt)));
        // Start inside the capsule. Sweep the entire arm including any follow lag.
        var origin=m.Presented+Up*Clamp(t.Pivot-bias,.65f,m.Low?1.16f:1.55f);
        extra=Lerp(extra,t.Dynamic?.15f*t.Distance*Clamp((m.Pace-1)/6.5f,0,1):0,1-Exp(-dt*3));
        buildOffset=MoveToward(buildOffset,building?.29f:0,dt*1.8f);
        var arm=follow-origin+basis.Z*(t.Distance+extra)+basis.X*(t.Shoulder+buildOffset);
        float hit=Sweep(origin,arm);
        Blocked=hit<1;
        float allowed=Max(.015f,arm.Length()*hit-(Blocked?.025f:0));
        float request=allowed;
        // Anticipate lateral motion across a jamb. Never soften the hard collision limit.
        var lateral=basis.X*m.Body.GetRealVelocity().Dot(basis.X);
        if(t.Anticipate&&lateral.LengthSquared()>.1f)
            request=Min(request,Sweep(origin+lateral.LimitLength(4)*.23f,arm)*arm.Length());
        Length=Min(allowed,request<Length?MoveToward(Length,request,dt*9):Lerp(Length,request,1-Exp(-dt*t.Recover)));
        tilt=Lerp(tilt,t.Dynamic?SmoothStep(0,1.35f,m.Pace)*DegToRad(2.75f):0,1-Exp(-dt*5));
        Camera.GlobalTransform=new(basis*new Basis(Right,-tilt),origin+arm.Normalized()*Length);
        m.Scout.Fade(1-SmoothStep(.72f,1.52f,Length));
    }
}
