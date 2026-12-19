using Godot;
using Spatial.Next;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;

// A single vertex-colour batch per district. Only nominated solids enter physics.
internal sealed partial class Landscape
{
    readonly Node3D root;
    readonly StaticBody3D solids = new() { Name="Structures" };
    readonly Random rng = new(7707);
    readonly OccupancyWorld structures = new();
    OccupancyView plan = null!;
    readonly List<Vector3> points = [], normals = [], terrain = [];
    readonly List<Color> colors = [];
    readonly StandardMaterial3D paint = new() { VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true, Roughness=.89f };
    readonly Dictionary<string,Color> palette = new();
    const string Beam="66412f", Oak="ac7041", Trim="f6d89a", Brick="994131", Roof="c95132",
        Iron="344450", Wall="f4ce90", Slate="667078", Blue="26646a";

    float R(float min,float max)=>Mathf.Lerp(min,max,rng.NextSingle());
    Color C(string hex,float amount=1)
    {
        if(!palette.TryGetValue(hex,out var c))palette.Add(hex,c=new Color(hex));
        return new(c.R*amount,c.G*amount,c.B*amount);
    }

    public Landscape(Node3D owner)
    {
        root=owner;
        root.AddChild(solids);
        Lighting();
        Ground();
        Village();
        Flush("Harbour");
        plan=structures.Publish();
        Wilds();
        Flush("Orchard");
    }

    void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,bool solid=false)
    {
        var n=(c-a).Cross(b-a).Normalized();
        points.Add(a);points.Add(b);points.Add(c);
        for(int i=0;i<3;i++){normals.Add(n);colors.Add(tint);}
        if(solid){terrain.Add(a);terrain.Add(b);terrain.Add(c);}
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        Tri(a,b,c,color);Tri(a,c,d,color);
    }
    void Flush(string name)
    {
        var mesh=new ArrayMesh();
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=points.ToArray();
        data[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        data[(int)Mesh.ArrayType.Color]=colors.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        root.AddChild(new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=paint});
        points.Clear();normals.Clear();colors.Clear();
    }
    void Shape(Shape3D shape,Vector3 p,Basis basis)
        =>solids.AddChild(new CollisionShape3D{Shape=shape,Transform=new(basis,p)});

    // Centre and full dimensions. Keep observation cells separate from collision.
    void Box(Vector3 p,Vector3 size,string color,bool solid=false,float roll=0,float pitch=0,float yaw=0)
    {
        Basis basis=Basis.FromEuler(new(pitch,yaw,roll));
        var x=basis.X*size.X*.5f;var y=basis.Y*size.Y*.5f;var z=basis.Z*size.Z*.5f;
        Color c=C(color,R(.94f,1.03f));
        void Face(Vector3 axis,Vector3 u,Vector3 v)
        {
            var o=p+axis;
            Quad(o-u-v,o-u+v,o+u+v,o+u-v,c);
        }
        Face(x,y,z);Face(-x,z,y);Face(y,z,x);Face(-y,x,z);Face(z,x,y);Face(-z,y,x);
        if(!solid)return;
        Shape(new BoxShape3D{Size=size},p,basis);
        if(roll!=0||pitch!=0||yaw!=0)return;
        var lo=(p-size*.5f)*2;var hi=(p+size*.5f)*2;
        for(int i=FloorToInt(lo.X);i<CeilToInt(hi.X);i++)
        for(int j=FloorToInt(lo.Y);j<CeilToInt(hi.Y);j++)
        for(int k=FloorToInt(lo.Z);k<CeilToInt(hi.Z);k++)
            structures.Set(new(i,j,k),PointOccupancy.Occupied);
    }
    bool Built(float x,float z)=>plan.GetCell(new(FloorToInt(x*2),1,FloorToInt(z*2)))==PointOccupancy.Occupied;
    void Round(Vector3 p,float radius,float top,float h,string color,int sides=9)
    {
        float angle=R(0,1);
        Vector3 Arm(int i)=>new(Cos(angle+i*Tau/sides),0,Sin(angle+i*Tau/sides));
        var end=p+Up*h;
        for(int i=0;i<sides;i++)
        {
            var u=Arm(i);var v=Arm(i+1);
            var a=p+u*radius;var b=p+v*radius;var c=end+v*top;var d=end+u*top;
            var tint=C(color,R(.91f,1.06f));
            Tri(a,b,d,tint);
            if(top>0){Tri(b,c,d,tint);Tri(end,d,c,tint);}
            Tri(p,b,a,tint);
        }
    }

    void Rock(Vector3 p,Vector3 r,string color,int sides=7)
    {
        Span<Vector3> ring=stackalloc Vector3[2*sides];
        float offset=R(0,3);
        for(int i=0;i<sides;i++)
        {
            float a=offset+i*Tau/sides;
            var edge=new Vector3(Cos(a),0,Sin(a))*r;
            ring[i]=p+edge*R(.82f,1.14f)-Up*r.Y*R(.15f,.53f);
            ring[i+sides]=p+edge*R(.59f,.94f)+Up*r.Y*R(.32f,.78f);
        }
        for(int i=0;i<sides;i++)
        {
            int j=(i+1)%sides;
            var a=ring[i];var b=ring[j];var c=ring[j+sides];var d=ring[i+sides];
            Tri(a,b,d,C(color,R(.85f,1.04f)));Tri(b,c,d,C(color,R(.9f,1.08f)));
            Tri(p+Up*r.Y,d,c,C(color,R(.98f,1.09f)));Tri(p-Up*r.Y,b,a,C(color,.83f));
        }
    }
    void Lighting()
    {
        var env=new Godot.Environment
        {
            BackgroundMode=Godot.Environment.BGMode.Sky,
            Sky=new Sky{SkyMaterial=new ProceduralSkyMaterial{
                SkyTopColor=new("2778bc"),SkyHorizonColor=new("bee7f1"),SkyCurve=.22f,
                GroundHorizonColor=new("c2e6ee"),GroundBottomColor=new("6e928d")}},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,
            AmbientLightColor=new("adc8ef"),AmbientLightEnergy=1.05f,
            TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapExposure=1.07f,TonemapWhite=4.5f,
            FogEnabled=true,FogLightColor=new("badfed"),FogDensity=.0028f,FogSkyAffect=.12f,
            SsaoEnabled=true,SsaoRadius=1.3f,SsaoIntensity=2.2f
        };
        root.AddChild(new WorldEnvironment{Environment=env});
        root.AddChild(new DirectionalLight3D{
            RotationDegrees=new(-40,-51,0),LightColor=new("ffe5ba"),LightEnergy=1.64f,
            ShadowEnabled=true,DirectionalShadowMaxDistance=85,ShadowBias=.08f,LightAngularDistance=0});
    }
    static float Coast(float x,float z)=>Sqrt(x*x+z*z)+2*Sin(z*.24f)+1.6f*Cos(x*.35f);
    static float H(float x,float z)
    {
        float d=Coast(x,z);
        float hills=SmoothStep(14,25,x)*3+SmoothStep(16,27,-z)*2+
            SmoothStep(15,27,-x)*2.5f+SmoothStep(19,32,z)*1.3f;
        float y=hills*(1+.12f*Sin(x*.42f)*Sin(z*.54f));
        return Lerp(y,-3,SmoothStep(35,44,d));
    }
    static float PathDistance(float x,float z)=>Min(Abs(x+9-.9f*Sin(Max(0,z)*.39f)),
        Min(Abs(z-5-1.1f*Sin(x*.32f)),Abs(x-10)*.9f+Max(0,z-6)));
    void Ground()
    {
        Vector3 P(int x,int z)=>new(x,H(x,z),z);
        for(int x=-46;x<46;x++)
        for(int z=-46;z<46;z++)
        {
            if(x>=-14&&x< -10&&z>=-14&&z< -6)continue;
            var a=P(x,z);var b=P(x+1,z);var c=P(x+1,z+1);var d=P(x,z+1);
            Color Tint(Vector3 p)
            {
                float u=p.X,v=p.Z;
                float light=R(.95f,1.04f)+.06f*Sin(u*.8f)*Cos(v*.54f);
                var col=C("88ae51").Lerp(C("c0c960"),.45f+.32f*Sin(u*.33f+v*.25f));
                float track=PathDistance(u,v);
                if(v< -3&&u<0)track=10;
                col=col.Lerp(C("dab37b"),1-SmoothStep(1.35f,2.45f,track+R(-.3f,.3f)));
                col=col.Lerp(C("edd29a"),SmoothStep(34,38,Coast(u,v)));
                return new Color(col.R*light,col.G*light,col.B*light);
            }
            Tri(a,b,c,Tint((a+b+c)/3),true);Tri(a,c,d,Tint((a+c+d)/3),true);
        }
        Shape(new ConcavePolygonShape3D{Data=terrain.ToArray()},Zero,Basis.Identity);
        Flush("Meadow");
        // Break the surface around the island so it cannot flood the basement.
        for(int i=-1;i<=1;i+=2)
        {
            Box(new(i*235,-1.64f,0),new(430,.1f,900),"228fa2");
            Box(new(0,-1.64f,i*235),new(40,.1f,430),"228fa2");
        }
        for(int i=0;i<2700;i++)
        {
            float x=R(-110,110),z=R(-110,110);
            if(Coast(x,z)>39)Box(new(x,-1.58f,z),new(R(.2f,4),.018f,R(.03f,.25f)),i%4==0?"90d8cc":"51b8ba");
        }
        for(int i=0;i<58;i++)
        {
            var dir=new Vector3(Sin(i*.77f),0,Cos(i*.77f));
            Rock(dir*R(103,195)-Up*7,new(R(15,42),R(13,54),R(16,42)),"537e8d");
        }
        for(int i=0;i<48;i++)
        {
            var p=new Vector3(R(-190,190),R(32,56),R(-190,190));
            for(int j=0;j<5;j++)Rock(p+Right*R(-17,17),new(R(6,17),R(2,6),7),"f9ffff");
        }
        Flush("Outer islands");
    }
}
