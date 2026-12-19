using Godot;
using Spatial.Next;
using static Godot.Mathf;
using static Godot.Vector3;

namespace Windward;

// Group vertex colours by finish within each district. Only nominated solids enter physics.
internal sealed partial class Landscape
{
    readonly Node3D root;
    readonly StaticBody3D solids = new() { Name="TerrainAndProps" };
    Random rng = new(7707);
    readonly OccupancyWorld propFootprints = new();
    OccupancyView plan = null!;
    readonly List<Vector3> terrain = [];
    enum Finish { Meadow, Timber, Paint, Stone, Steel, Pane, Water, Glints }
    MeshInstance3D glints=null!;
    float seaTime;
    bool detailed;
    public void Tide(float dt)
    {
        if(!detailed)return;
        seaTime+=dt;
        glints.Position=new(.28f*Sin(seaTime*.81f),.006f*Sin(seaTime*1.17f),.14f*Cos(seaTime*.67f));
    }
    sealed class Batch
    {
        public readonly List<Vector3> Points=[], Normals=[];
        public readonly List<Color> Colors=[];
    }
    readonly Batch[] batches=Enum.GetValues<Finish>().Select(_=>new Batch()).ToArray();
    readonly List<(MeshInstance3D Node,Material Finish)> surfaces=[];
    Finish current;
    public readonly Godot.Environment SkyLight=new();
    public readonly DirectionalLight3D Sun=new(){ShadowEnabled=true};
    public void Finishes(bool enabled)
    {
        detailed=enabled;
        if(enabled)Tide(0);
        else glints.Position=Zero;
        foreach(var (node,material) in surfaces)node.MaterialOverride=enabled?material:paint;
    }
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
        // PW.0B consumed 7,443 colour/mesh draws and 78 path choices here.
        // Preserve the saved island's tree and rock positions independently of props.
        var islandRandom=rng;
        for(int i=0;i<7521;i++)islandRandom.NextSingle();
        rng=new(813);
        Village();
        rng=islandRandom;
        Flush("Harbour");
        plan=propFootprints.Publish();
        Wilds();
        Flush("Orchard");
    }

    void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,bool solid=false)
    {
        var batch=batches[(int)current];
        var points=batch.Points;var normals=batch.Normals;var colors=batch.Colors;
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
        foreach(var finish in Enum.GetValues<Finish>())
        {
            var batch=batches[(int)finish];
            if(batch.Points.Count==0)continue;
            Build(name+finish,batch.Points,batch.Normals,batch.Colors,finish);
        }
    }
    void Build(string name,List<Vector3> points,List<Vector3> normals,List<Color> colors,Finish finish)
    {
        var mesh=new ArrayMesh();
        using var data=new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex]=points.ToArray();
        data[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        data[(int)Mesh.ArrayType.Color]=colors.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
        var node=new MeshInstance3D{Name=name,Mesh=mesh,MaterialOverride=paint};
        var material=(StandardMaterial3D)paint.Duplicate();
        material.Roughness=finish switch
        {
            Finish.Meadow=>.96f,Finish.Timber=>.74f,Finish.Paint=>.52f,
            Finish.Steel=>.29f,Finish.Pane=>.14f,Finish.Water=>.23f,Finish.Glints=>.36f,_=>.85f
        };
        if(finish==Finish.Glints)glints=node;
        if(finish==Finish.Steel)material.Metallic=.72f;
        if(finish==Finish.Pane)
        {
            material.ClearcoatEnabled=true;
            material.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;
            material.AlbedoColor=new(1,1,1,.81f);
        }
        surfaces.Add((node,material));
        root.AddChild(node);
        points.Clear();normals.Clear();colors.Clear();
    }
    static Finish Surface(string color)=>color switch
    {
        Iron=>Finish.Steel, "44838c"=>Finish.Pane,Blue or "398683" or Trim=>Finish.Paint,
        Slate or Brick or Roof or "77818a" or "869098" or "7f7572" or "887a70"=>Finish.Stone,
        "228fa2"=>Finish.Water,"90d8cc" or "51b8ba"=>Finish.Glints,
        _=>Finish.Timber
    };
    public readonly List<Solid> Obstacles=[];
    void Shape(Shape3D shape,Vector3 p,Basis basis)
    {
        solids.AddChild(new CollisionShape3D{Shape=shape,Transform=new(basis,p)});
        var size=shape switch{
            BoxShape3D b=>b.Size,CylinderShape3D c=>new Vector3(c.Radius*2,c.Height,c.Radius*2),
            SphereShape3D s=>One*s.Radius*2,_=>Zero};
        if(size!=Zero)Obstacles.Add(new(new(basis,p),size));
    }

    // Centre and full dimensions. Keep observation cells separate from collision.
    void Box(Vector3 p,Vector3 size,string color,bool solid=false,float roll=0,float pitch=0,float yaw=0)
    {
        Basis basis=Basis.FromEuler(new(pitch,yaw,roll));
        current=Surface(color);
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
            propFootprints.Set(new(i,j,k),PointOccupancy.Occupied);
    }
    bool AtProp(float x,float z)=>plan.GetCell(new(FloorToInt(x*2),1,FloorToInt(z*2)))==PointOccupancy.Occupied;
    void Round(Vector3 p,float radius,float top,float h,string color,int sides=9)
    {
        float angle=R(0,1);
        current=Surface(color);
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
        current=color is "808786" or "c7ac85" or "af956d" or "537e8d"?Finish.Stone:Finish.Meadow;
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
        SkyLight.BackgroundMode=Godot.Environment.BGMode.Sky;
        SkyLight.Sky=new Sky{SkyMaterial=new ProceduralSkyMaterial{
                SkyTopColor=new("2778bc"),SkyHorizonColor=new("bee7f1"),SkyCurve=.22f,
                GroundHorizonColor=new("c2e6ee"),GroundBottomColor=new("6e928d")}};
        SkyLight.FogSkyAffect=.12f;
        root.AddChild(new WorldEnvironment{Environment=SkyLight});
        root.AddChild(Sun);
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
    // Same two triangles as Ground, including the cellar cutout.
    public static float SurfaceY(Vector3 p)
    {
        int x=FloorToInt(p.X),z=FloorToInt(p.Z);
        if(Abs(x)>40||Abs(z)>40||Coast(p.X,p.Z)>35)
            return float.NaN;
        if(x is >=-14 and <-4&&z is >=-14 and <-6)return -3.18f;
        float u=p.X-x,v=p.Z-z;
        return H(x,z)*(1-Max(u,v))+H(x+1,z+1)*Min(u,v)+
            (u>v?H(x+1,z)*(u-v):H(x,z+1)*(v-u));
    }
    static float PathDistance(float x,float z)=>Min(Abs(x+9-.9f*Sin(Max(0,z)*.39f)),
        Min(Abs(z-5-1.1f*Sin(x*.32f)),Abs(x-10)*.9f+Max(0,z-6)));
    void Ground()
    {
        Vector3 P(int x,int z)=>new(x,H(x,z),z);
        for(int x=-46;x<46;x++)
        for(int z=-46;z<46;z++)
        {
            if(x is >=-14 and <-4&&z is >=-14 and <-6)
            {
                // Keep the original terrain colour stream when exposing the full excavation.
                if(x>=-10)for(int i=0;i<4;i++)rng.NextSingle();
                var soil=new Color("805949");
                var p=new Vector3(x,-3.18f,z);
                Tri(p,p+Right,p+Right+Back,soil,true);Tri(p,p+Right+Back,p+Back,soil,true);
                void Bank(Vector3 u,Vector3 v)
                {
                    Tri(u,v,v+Up*3.18f,soil,true);Tri(u,v+Up*3.18f,u+Up*3.18f,soil,true);
                }
                if(x==-14)Bank(p,p+Back);
                if(x==-5)Bank(p+Right+Back,p+Right);
                if(z==-14)Bank(p+Right,p);
                if(z==-7)Bank(p+Back,p+Right+Back);
                continue;
            }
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
