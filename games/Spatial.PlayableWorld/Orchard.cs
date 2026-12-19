using Godot;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;
internal sealed partial class Landscape
{
    void Wilds()
    {
        foreach(var p in new Vector2[]{new(-15,7),new(-3,7),new(-16,-3),new(1,-11),new(-1,-1),new(16,1),new(-4,16),new(15,14),new(-17,17)})
            Tree(p.X,p.Y,R(.93f,1.19f),false);
        for(int i=0;i<220;i++)
        {
            float x=R(-39,39),z=R(-39,39);
            float d=Coast(x,z);
            if((x> -18&&x< -1&&z> -18&&z<0)||(x>4&&x<16&&z> -17&&z< -4)||(x>2&&x<15&&z>7&&z<19)||d<18||d>38||PathDistance(x,z)<2.7f||AtProp(x,z)||Abs(x-21)+Abs(z+20)<6)continue;
            if(i%4==0)
            {
                float r=R(.6f,2.35f);
                Vector3 o=new(x,H(x,z),z);
                Rock(o,new(r,r*1.28f,r),"808786");
                Shape(new SphereShape3D{Radius=r*.92f},o+Up*(r*.21f),Basis.Identity);
            }
            else Tree(x,z,R(.56f,1.27f),i%3!=0);
        }
        Flush("Windbreak");
        for(int i=0;i<12000;i++)
        {
            float x=R(-38,38),z=R(-38,38);
            if(Coast(x,z)>36||AtProp(x,z)||Abs(x-21)+Abs(z+20)<5||x>=-15&&x<=-3&&z>=-16.5f&&z<=-3||x>=6&&x<=14&&z>=-14&&z<=-7)continue;
            var p=new Vector3(x,H(x,z)-.03f,z);
            if(x>2&&x<14&&z>7&&z<18||x>1&&x<11&&z> -5&&z<1)continue;
            if(PathDistance(x,z)<1.69f)
            {
                if(i%4==0)Rock(p,new(.105f,.07f,.09f),"af956d",4);
                continue;
            }
            if(i%18==0)
            {
                Rock(p,new(.35f,.3f,.28f),"648c38",5);
                for(int j=0;j<4;j++)Rock(p+new Vector3(R(-.23f,.23f),R(.19f,.35f),R(-.21f,.21f)),
                    new(.062f,.08f,.07f),i%5==0?"ff8951":i%4==0?"fff7df":"ffcf43",4);
            }
            else
            {
                float h=R(.11f,.34f);
                for(int j=0;j<3;j++)
                {
                    var u=new Vector3(Cos(j*2),0,Sin(j*2));
                    var q=p+u*.16f;
                    var col=C(i%4==0?"c4d653":"6d9b35",R(.9f,1.07f));
                    Tri(q,p,q+Up*h,col);Tri(p,q,q+Up*h,col);
                }
            }
        }
    }
    void Tree(float x,float z,float scale,bool fir)
    {
        var p=new Vector3(x,H(x,z),z);
        void Cone(float y,float r,float h,string color)=>Round(p+Up*y*scale,r*scale,0,h*scale,color);
        Round(p-Up*.55f,.44f*scale,.2f*scale,5.2f*scale,Beam);
        Shape(new CylinderShape3D{Radius=.35f*scale,Height=4.8f*scale},p+Up*2.2f*scale,Basis.Identity);
        if(fir)
        {
            Cone(2,2.2f,3.3f,"306451");Cone(3.5f,1.82f,3.1f,"387d58");Cone(5,1.2f,2.7f,"609441");
        }
        else
        {
            bool gold=rng.Next(5)==0;
            for(int j=0;j<6;j++)
            {
                var dir=new Vector3(Cos(j*Pi/3),0,Sin(j*Pi/3));
                Box(p+(Up*3.35f+dir*.7f)*scale,new Vector3(.27f,2.55f,.29f)*scale,Beam,roll:-.72f,yaw:-j*Pi/3);
                Rock(p+(dir*1.56f+Up*R(4.1f,5.5f))*scale,new Vector3(1.94f,1.58f,1.76f)*scale,
                    gold?"da8c33":j%2==0?"548732":"659a32");
            }
            Rock(p+Up*6.3f*scale,new Vector3(2.55f,1.8f,2.42f)*scale,gold?"ffbc34":"88ae33");
        }
    }
}
