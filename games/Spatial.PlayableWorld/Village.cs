using Godot;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;

internal sealed partial class Landscape
{
    void Village()
    {
        // Only independent furnishings, light fixtures and path dressing live here.
        Furnish(-9,-4,5,12);
        Furnish(10,-7,3,6);
        for(int i=0;i<3;i++)Barrel(new(-9,-3,-10+i*1.15f));
        // Low freestanding cellar rack. The opening under it is crouch-height.
        Box(new(-5.5f,-1.27f,-9.2f),new(2.6f,.4f,.4f),Oak,true);
        foreach(int sign in new[]{-1,1})
            Box(new(-5.5f+sign*1.1f,-2.23f,-9.2f),new(.18f,1.54f,.4f),Beam,true);
        WallLampStand(new(-8,-3,-12.6f),5);
        WallLampStand(new(-5,-3,-7),4);
        Lantern(new(-12,0,1.5f));
        Lantern(new(-6,0,1.5f));
        for(int i=0;i<26;i++)
        {
            float z=-2.5f+i*.7f;
            float x=-9+.64f*Sin(Max(0,z)*.39f);
            for(int j=-1;j<=1;j++)
                if(rng.Next(4)!=0)Rock(new(x+j*.84f,.001f,z+R(-.14f,.14f)),new(.51f,.042f,.39f),"c7ac85",6);
        }
        for(int i=0;i<3;i++)
        {
            Box(new(2+i*2,.28f,2),new(1.6f,.56f,.65f),Oak,true);
            Box(new(2+i*2,.58f,2),new(1.72f,.07f,.73f),Beam);
        }
    }

    void WallLampStand(Vector3 foot,float range)
    {
        Box(foot+Up*.97f,new(.09f,1.94f,.09f),Iron,true);
        Lamp(foot+Up*2.16f,range);
    }

    void Furnish(float x,float front,float w,float depth)
    {
        float back=front-depth;
        for(int i=0;i<3;i++)Barrel(new(x+w-.96f,.18f,front-1.2f-i*1.1f));
        Box(new(x+1,.73f,back+1),new(3,1.1f,1),Beam,true);
        Box(new(x+1,1.33f,back+1),new(3.4f,.16f,1.3f),Oak);
        foreach(int edge in new[]{-1,1})
            Box(new(x+1+edge*1.72f,1.74f,back+.34f),new(.14f,3.12f,.14f),Beam,true);
        for(int i=0;i<3;i++)
        {
            Box(new(x+1,1.7f+i*.68f,back+.35f),new(3.65f,.1f,.5f),Oak);
            for(int j=0;j<12;j++)Box(new(x-.5f+j*.25f,1.96f+i*.68f,back+.35f),new(.21f,R(.24f,.49f),.29f),j%3==0?Brick:j%2==0?Blue:Trim);
        }
        Lamp(new(x,3.35f,back+.35f),7);
    }

    void Barrel(Vector3 p)
    {
        Round(p,.44f,.47f,1.12f,Oak,12);
        for(int i=0;i<3;i++)Round(p+Up*(.1f+.45f*i),.48f,.48f,.08f,Iron,12);
        Shape(new CylinderShape3D{Height=1.12f,Radius=.48f},p+Up*.56f,Basis.Identity);
    }
    void Lantern(Vector3 p)
    {
        Box(p+Up*1.6f,new(.22f,3.2f,.22f),Beam,true);
        Box(p+Up*3+Back*.5f,new(.26f,.18f,1.45f),Oak);
        Box(p+Up*2.8f+Back,new(.06f,.4f,.06f),Iron);
        Lamp(p+Up*2.42f+Back,2);
    }
    void Lamp(Vector3 p,float range)
    {
        Box(p,new(.28f,.44f,.28f),"ffdc70");
        for(int i=-1;i<=1;i+=2)Box(p+Up*(.23f*i),new(.42f,.075f,.42f),Iron);
        root.AddChild(new OmniLight3D{Position=p,LightColor=new("ffba66"),LightEnergy=3,OmniRange=range});
    }
}
