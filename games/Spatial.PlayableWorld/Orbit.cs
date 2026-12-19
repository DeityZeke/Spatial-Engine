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
    float extra,sinceMouse;
    Vector3 follow;
    public void Reset(Motor m,Tune t)
    {
        Pitch=t.Pitch;Yaw=m.Facing;extra=0;Length=t.Distance;
        sinceMouse=0;Free=false;follow=m.Position+Up*t.Pivot;
    }
    public void Look(Vector2 motion,Tune t)
    {
        Yaw-=DegToRad(motion.X*t.X);
        Pitch=Clamp(Pitch+motion.Y*t.Y*(t.Invert?-1:1),-58,72);
        sinceMouse=0;
    }
    public void Update(Motor m,Tune t,float dt,Vector3 flight)
    {
        sinceMouse+=dt;
        Camera.Fov=t.Fov;
        if(!Free&&t.Recenter&&sinceMouse>2&&m.Pace>1)
            Yaw=LerpAngle(Yaw,m.Facing,1-Exp(-dt*1.3f));
        Basis basis=Basis.FromEuler(new(-DegToRad(Pitch),Yaw,0));
        if(Free)
        {
            Camera.GlobalTransform=new(basis,Camera.GlobalPosition+basis*flight*dt);
            m.Scout.Fade(0);return;
        }
        float bias=m.Low?.44f:0;
        var target=m.Position+Up*(t.Pivot-bias);
        follow=new(Lerp(follow.X,target.X,1-Exp(-t.Follow*dt)),
            Lerp(follow.Y,target.Y,1-Exp(-t.Lift*dt)),Lerp(follow.Z,target.Z,1-Exp(-t.Follow*dt)));
        // Start inside the capsule. Sweep the entire arm including any follow lag.
        var origin=m.Position+Up*Clamp(t.Pivot-bias,.65f,m.Low?1.16f:1.55f);
        extra=Lerp(extra,t.Dynamic?.19f*t.Distance*Clamp((m.Pace-1)/6.5f,0,1):0,1-Exp(-dt*3));
        var arm=follow-origin+basis.Z*(t.Distance+extra)+basis.X*t.Shoulder;
        sweep.Transform=new(Basis.Identity,origin);sweep.Motion=arm;
        var hit=Camera.GetWorld3D().DirectSpaceState.CastMotion(sweep);
        Blocked=hit[0]<1;
        float allowed=Max(.015f,arm.Length()*hit[0]-(Blocked?.025f:0));
        Length=Min(allowed,Lerp(Length,allowed,1-Exp(-dt*t.Recover)));
        Camera.GlobalTransform=new(basis,origin+arm.Normalized()*Length);
        m.Scout.Fade(1-SmoothStep(.38f,1.18f,Length));
    }
}
