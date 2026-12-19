using Godot;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;

internal sealed partial class Landscape
{
    void Village()
    {
        House(-9,-3,6,12,true);
        House(10,-7,4,7,false);
        // The stairwell opens through the meadow. A continuous ramp carries the capsule.
        Box(new(-9,-3.15f,-10),new(10,.3f,8),Slate,true);
        Box(new(-7,-.15f,-10),new(6,.3f,8),Oak,true);
        foreach(int side in new[]{-1,1})
        {
            Box(new(-9+side*5,-1.5f,-10),new(.25f,3,8),Slate,true);
            Box(new(-9,-1.5f,-10+side*4),new(10,3,.25f),Slate,true);
        }
        for(int i=0;i<16;i++)
            Box(new(-12,-.1875f*(i+.5f)-.1f,-6-.3125f*(i+.5f)),new(3.9f,.2f,.3125f),Oak);
        Box(new(-12,-1.63f,-8.5f),new(3.82f,.22f,Sqrt(34)),Beam,true,pitch:-Atan(.6f));
        Box(new(-12,-1.65f,-8.5f),new(3.78f,.06f,Sqrt(34)),Beam,false,pitch:-Atan(.6f));
        Box(new(-10,.52f,-10),new(.14f,1.04f,8),Beam,true);
        Box(new(-10,1.05f,-10),new(.2f,.12f,8),Oak);
        Lamp(new(-9.7f,-.72f,-12.8f),5);
        Box(new(-9.7f,-.4f,-12.8f),new(.04f,.63f,.04f),Iron);
        Lamp(new(-5,-.87f,-7),4);
        Box(new(-5,-.44f,-7),new(.05f,.64f,.05f),Iron);
        for(int i=0;i<3;i++)Barrel(new(-9,-3,-10+i*1.15f));
        for(int i=0;i<5;i++)
        {
            Box(new(-9,-2.68f+i*.55f,-13.83f),new(9.9f,.49f,.16f),i%2==0?"77818a":"869098");
            Box(new(-13.84f,-2.68f+i*.55f,-10),new(.18f,.5f,7.85f),Slate);
        }
        for(int i=0;i<3;i++)Box(new(-13+i*3.75f,-1.52f,-13.65f),new(.27f,3,.25f),Beam);
        for(int i=0;i<10;i++)Box(new(-13.5f+i,-2.997f,-10),new(.98f,.01f,7.88f),i%2==0?"7f7572":"887a70");
        Box(new(-6.9f,-1.5f,-9.2f),new(.32f,3,5.6f),Beam,true);
        Box(new(-5.5f,-.87f,-9.2f),new(2.6f,1.14f,.4f),Oak,true);
        Box(new(1,.085f,11),new(2,.17f,1),Slate,true);
        Box(new(1,.16f,10),new(2,.32f,1),Slate,true);
        for(int j=0;j<2;j++)
        {
            float x=-9+(j==0?-1:1)*3;
            for(int i=0;i<9;i++)
            {
                float z=2+i*1.45f;
                Box(new(x,.55f,z),new(.2f,1.1f,.2f),Beam,true);
                Box(new(x,1.13f,z),new(.25f,.1f,.25f),Oak);
                if(i<8)foreach(float h in new[]{.45f,.88f})Box(new(x,h,z+.725f),new(.12f,.14f,1.45f),Oak,true);
            }
            Lantern(new(x,0,1.5f));
        }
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
        // East headland beacon.
        var foot=new Vector3(21,H(21,-20),-20);
        Round(foot-Up,3,2.55f,2,Slate,14);
        for(int i=0;i<5;i++)Round(foot+Up*(1+2*i),2.55f-.22f*i,2.33f-.22f*i,2,i%2==0?"fff2d4":Brick,14);
        Shape(new CylinderShape3D{Radius=2.5f,Height=12},foot+Up*5,Basis.Identity);
        Round(foot+Up*11,2.1f,2.1f,.38f,Iron,14);
        Round(foot+Up*11.38f,1.36f,1.36f,2,"ffd77c");
        for(int i=0;i<8;i++)Box(foot+new Vector3(1.35f*Cos(i*Pi/4),12.3f,1.35f*Sin(i*Pi/4)),new(.16f,2,.16f),Iron);
        Round(foot+Up*13.38f,2,0,1.7f,Brick,12);
        Box(foot+Up*15,new(.12f,3,.12f),Beam);
        Box(foot+new Vector3(1,16,0),new(2,.85f,.05f),Roof);
    }

    void House(float x,float front,float w,float depth,bool workshop)
    {
        float back=front-depth;
        float mid=(back+front)/2;
        float g=1.35f;
        string tile=workshop?Roof:Blue;
        Box(new(x,4.25f,mid),new(w*2+.2f,.25f,depth),Beam,true);
        Box(new(x,2.1f,back),new(2*w,4.2f,.3f),Wall,true);
        Box(new(x,3.52f,front),new(2*g,1.36f,.3f),Wall,true);
        for(int side=-1;side<=1;side+=2)
        {
            float u=x+side*(w+g)*.5f;
            Box(new(x+w*side,2.1f,mid),new(.32f,4.2f,depth),Wall,true);
            Box(new(u,2.1f,front),new(w-g,4.2f,.3f),Wall,true);
            Box(new(u,.35f,front+.11f),new(w-g,.7f,.25f),Slate);
            Box(new(u,2,front+.18f),new(1.63f,1.78f,.1f),Beam);
            for(int row=0;row<2;row++)
            for(int col=0;col<2;col++)
                Box(new(u-.35f+col*.7f,1.62f+row*.77f,front+.26f),new(.6f,.66f,.07f),"44838c");
            foreach(int edge in new[]{-1,1})
            {
                float shutter=u+edge*1.12f;
                Box(new(shutter,2,front+.19f),new(.54f,1.8f,.15f),Blue);
                for(int i=0;i<6;i++)Box(new(shutter,1.3f+i*.28f,front+.28f),new(.49f,.09f,.09f),"398683");
            }
            Box(new(u,1.05f,front+.39f),new(2,.22f,.72f),Oak);
            for(int i=-4;i<=4;i++)
            {
                Rock(new(u+i*.2f,1.28f,front+.52f),new(.22f,.19f,.21f),"41763b");
                Rock(new(u+i*.2f,1.46f,front+.52f),new(.1f,.11f,.1f),i%2==0?"ff6762":"ffe068");
            }
            foreach(float k in new[]{g,w})
                Box(new(x+k*side,2.12f,front),new(.24f,4.24f,.56f),Beam,true);
            Box(new(x+side*w,2.1f,back),new(.34f,4.2f,.4f),Beam);
            Box(new(x+side*(w-.21f),.32f,mid),new(.12f,.64f,depth),Beam);
            for(int i=0;i<4;i++)Box(new(x+side*(w-.2f),2.1f,front-.2f-i*(depth-.4f)/3),new(.22f,4.2f,.24f),Beam);
            // Overlapping courses and bargeboards.
            for(int i=0;i<10;i++)
            {
                float run=(w+.82f)/10,t=(i+.5f)*run;
                Box(new(x+side*t,4.34f+(w-t)*.5f,mid),new(1.26f*run,.23f,depth+1.5f),tile,roll:-side*.42f);
            }
            Box(new(x+side*(w+.8f)*.5f,4.18f+(w-.8f)*.25f,front+.75f),
                new((w+.9f)*1.12f,.28f,.21f),Beam,roll:-side*Atan(.5f));
            Box(new(x+side*(w+.65f),3.92f,mid),new(.22f,.25f,depth+1.65f),Beam);
        }
        for(int i=0;i<24;i++)Box(new(x,4.2f+w*(i+.5f)/48,front),new(2*w*(1-i/24f),w/48+.01f,.25f),Wall);
        Box(new(x,4.08f,front+.21f),new(w*2,.35f,.4f),Beam);
        Box(new(x,4+w*.25f,front+.21f),new(.28f,w*.5f,.29f),Beam);
        for(int i=-1;i<=1;i+=2)
            Box(new(x+i*w*.29f,4.17f+w*.115f,front+.235f),new(.165f,w*.54f,.205f),Beam,roll:i*1.09f);
        // A brass wind rose over each lintel.
        Box(new(x,4.47f,front+.48f),new(.86f,.86f,.13f),Blue,roll:Pi/4);
        for(int i=0;i<4;i++)
            Box(new(x,4.47f,front+.556f),new(.078f,i%2==0?.96f:.64f,.06f),Trim,roll:i*Pi/4);
        Box(new(x,4.47f,front+.63f),new(.22f,.22f,.08f),Brick,roll:Pi/4);
        Box(new(x,4.38f+w*.5f,mid),new(.44f,.36f,depth+1.7f),Brick);
        Box(new(x+w*.6f,5.65f,mid),new(1,2.9f,1),Brick);
        Box(new(x+w*.6f,7.1f,mid),new(1.24f,.36f,1.24f),Slate);
        Box(new(x,2.91f,front+.14f),new(3.26f,.26f,.62f),Beam);
        Box(new(x,3.43f,front+.65f),new(3.9f,.2f,1.6f),tile,pitch:.24f);
        Lamp(new(x+1.58f,2.54f,front+.43f),3);
        Lamp(new(x,3.21f,mid),7);
        Box(new(x,3.8f,mid),new(.056f,.96f,.056f),Iron);
        for(float z=front-.5f;z>back;z-=2)Box(new(x,3.88f,z),new(w*2,.32f,.31f),Beam);
        for(float z=front-.25f;z>back;z-=.5f)
        {
            float start=workshop&&z< -6&&z> -14?-10:x-w;
            if(start==-10)Box(new(-14.5f,-.04f,z),new(1,.1f,.49f),Oak);
            Box(new((start+x+w)*.5f,-.043f,z),new(x+w-start,.1f,.49f),Oak);
        }
        Box(new(x,.012f,front-1.6f),new(2.3f,.012f,3),Brick);
        for(int i=0;i<2;i++)Box(new(x,.019f,front-.36f-i*2.5f),new(2.25f,.01f,.09f),Trim);
        for(int i=0;i<3;i++)Barrel(new(x+w-.96f,0,front-1.2f-i*1.1f));
        Box(new(x+1,.55f,back+1),new(3,1.1f,1),Beam,true);
        Box(new(x+1,1.15f,back+1),new(3.4f,.16f,1.3f),Oak);
        for(int i=0;i<3;i++)
        {
            Box(new(x+1,1.7f+i*.68f,back+.35f),new(3.65f,.1f,.5f),Oak);
            for(int j=0;j<12;j++)Box(new(x-.5f+j*.25f,1.96f+i*.68f,back+.35f),new(.21f,R(.24f,.49f),.29f),j%3==0?Brick:j%2==0?Blue:Trim);
        }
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
