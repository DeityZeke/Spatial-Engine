using Godot;
using static Godot.Mathf;

namespace Windward;

internal sealed partial class Outfitter
{
    // Sample the supplied locomotion once per render. Always restore the affected
    // bones before advancing it, including tracks that are constant or absent.
    readonly (int Bone,Quaternion Base)[] saved=new (int,Quaternion)[48];
    int changed,hips,spine,chest,neck;
    struct Contact
    {
        public Vector3? Anchor;
        public float Correction;
    }
    Contact leftPlant,rightPlant;
    sealed record Arm(int Shoulder,int Upper,int Lower,int Hand,int[] Fingers,int Side);
    Arm left=null!,right=null!;
    float clock=-1,entryWeight;
    bool queued;
    int side=1;
    public bool Striking=>clock>=0;
    public bool Impact{get;private set;}
    public int StrikeSide=>Striking?side:0;
    public float Reach=>Striking?Pose((side>0?left:right).Hand).Origin.Z:0;
    public Vector3 Foot=>Model.ToGlobal(Pose(leftFoot).Origin);

    void PrepareLayer()
    {
        int Bone(string name)
        {
            int index=rig.FindBone("mixamorig_"+name);
            return index>=0?index:throw new InvalidDataException(name);
        }
        Arm Bind(string name,int sign)
        {
            List<int> fingers=[];
            foreach(string digit in new[]{"Index","Middle","Ring","Pinky"})
                for(int i=1;i<=3;i++)fingers.Add(Bone(name+"Hand"+digit+i));
            return new(Bone(name+"Shoulder"),Bone(name+"Arm"),Bone(name+"ForeArm"),
                Bone(name+"Hand"),fingers.ToArray(),sign);
        }
        left=Bind("Left",1);right=Bind("Right",-1);
        hips=Bone("Hips");spine=Bone("Spine1");chest=Bone("Spine2");neck=Bone("Neck");
    }
    Transform3D Pose(int bone)
    {
        var pose=Transform3D.Identity;
        for(int i=bone;i>=0;i=rig.GetBoneParent(i))pose=rig.GetBonePose(i)*pose;
        return pose;
    }
    void Write(int bone,Quaternion rotation)
    {
        saved[changed++]=(bone,rig.GetBonePoseRotation(bone));
        rig.SetBonePoseRotation(bone,rotation.Normalized());
    }
    void RestoreLayer()
    {
        while(changed>0)
        {
            var (bone,q)=saved[--changed];
            rig.SetBonePoseRotation(bone,q);
        }
    }
    public void Punch()
    {
        if(Striking){queued=true;return;}
        clock=0;side=-side;entryWeight=0;
    }
    public void CancelAction()
    {
        RestoreLayer();
        leftPlant=rightPlant=default;
        clock=-1;queued=false;side=1;
    }
    void ApplyLayer(float dt)
    {
        Impact=false;
        // Shorten the sagittal swing when playing the same gait more quickly.
        // Limit this correction so the knee and ankle still follow the clip.
        if(State is "Walk" or "Run"&&!IsEqualApprox(cadence,1))
        {
            var hip=rig.GetBonePoseRotation(hips);
            var axis=hip.Inverse()*Vector3.Right;
            void Shorten(int foot,ref Contact contact)
            {
                int thigh=rig.GetBoneParent(rig.GetBoneParent(foot));
                Vector3 ankle=Pose(foot).Origin,joint=Pose(thigh).Origin;
                float angle=Clamp((1-1/cadence)*(ankle.Z-joint.Z)/.8f,-.105f,.105f);
                var point=joint+(ankle-joint).Rotated(Vector3.Right,angle);
                // Retain only the fore/aft contact while low. Release on lift or
                // abrupt direction changes. Never displace the player or pelvis.
                if(point.Y<.132f)
                {
                    contact.Anchor??=Model.ToGlobal(point);
                    float drift=point.Z-Model.ToLocal(contact.Anchor.Value).Z;
                    if(Abs(drift)>.09f)contact.Anchor=null;
                    else contact.Correction=Clamp(drift/Max(.55f,joint.Y-point.Y),-.065f,.065f);
                }
                else contact.Anchor=null;
                if(contact.Anchor==null)contact.Correction=MoveToward(contact.Correction,0,dt*.8f);
                Write(thigh,new Quaternion(axis,angle+contact.Correction)*rig.GetBonePoseRotation(thigh));
            }
            Shorten(leftFoot,ref leftPlant);Shorten(rightFoot,ref rightPlant);
        }
        else leftPlant=rightPlant=default;
        if(!Striking)return;
        Impact=clock<.196f&&clock+dt>=.196f;
        clock+=dt;
        if(queued&&clock>=.36f)
        {
            // A late click joins the visible recovery pose. Do not skip
            // straight to extension or bring both hands down between hits.
            entryWeight=1-SmoothStep(.36f,.49f,clock-dt);
            side=-side;clock=Min(dt,clock-.36f);queued=false;
        }
        if(clock>=.49f){clock=-1;return;}
        float weight=Lerp(entryWeight,1,SmoothStep(0,.115f,clock))*(1-SmoothStep(.36f,.49f,clock));
        float extension=SmoothStep(.092f,.196f,clock)*(1-SmoothStep(.218f,.344f,clock));
        float twist=side*(.12f*SmoothStep(0,.08f,clock)*(1-SmoothStep(.29f,.36f,clock))-.66f*extension)*weight;
        void Twist(int bone,float amount)=>Write(bone,rig.GetBonePoseRotation(bone)*new Quaternion(Vector3.Up,amount));
        Twist(spine,twist*.42f);Twist(chest,twist*.58f);Twist(neck,-twist*.72f);
        Bend(left,side==1?extension:0,weight);
        Bend(right,side==-1?extension:0,weight);
    }
    void Bend(Arm arm,float reach,float weight)
    {
        int s=arm.Side;
        void Blend(int bone,Quaternion q)=>Write(bone,rig.GetBonePoseRotation(bone).Slerp(q.Normalized(),weight));
        void Aim(int bone,Vector3 direction)
        {
            var rest=rig.GetBoneGlobalRest(bone).Basis.GetRotationQuaternion();
            var aim=new Quaternion(rest*Vector3.Up,direction.Normalized())*rest;
            var parent=Pose(rig.GetBoneParent(bone)).Basis.GetRotationQuaternion();
            Blend(bone,parent.Inverse()*aim);
        }
        Write(arm.Shoulder,rig.GetBonePoseRotation(arm.Shoulder)*
            new Quaternion(Vector3.Right,-.18f*weight*reach));
        Aim(arm.Upper,new Vector3(s*.28f,-.88f,.37f).Lerp(new(s*.03f,-.11f,1),reach));
        Aim(arm.Lower,new Vector3(-s*.53f,.74f,.54f).Lerp(new(-s*.2f,.12f,1),reach));
        Blend(arm.Hand,Quaternion.Identity);
        foreach(int bone in arm.Fingers)Blend(bone,new Quaternion(Vector3.Right,1.33f));
    }
}
