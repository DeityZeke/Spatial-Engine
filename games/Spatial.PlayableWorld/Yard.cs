using Godot;
using static Windward.Part;
using static Windward.Kit;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

namespace Windward;

// One cached vertex-colour mesh per stock and profile. No component runs a process callback.
internal sealed class Yard(Node3D root)
{
    readonly Dictionary<(Part,Stock),ArrayMesh> meshes=[];
    readonly Dictionary<int,StaticBody3D> bodies=[];
    readonly Dictionary<Vector3,BoxShape3D> shapes=[];
    // Treads stay in the visual mesh and spatial records. Give the capsule
    // one walkable face ending exactly at the landing, with open space below.
    static ConvexPolygonShape3D StairRamp(float width,float rise,float run,int count)
    {
        List<Vector3> points=[];
        foreach(float x in new[]{-width/2,width/2})
        {
            points.Add(new(x,0,0));
            points.Add(new(x,0,-run/count));
            points.Add(new(x,rise-.19f,-run));
            points.Add(new(x,rise,-run));
            // Finish on the final tread before the adjoining floor's vertical lip.
            points.Add(new(x,rise,-run+.14f));
        }
        return new(){Points=points.ToArray()};
    }
    ConvexPolygonShape3D? ramp,cellarRamp;
    readonly BoxMesh glass=new(){Size=new(1.08f,.98f,.046f),Material=new StandardMaterial3D{
        AlbedoColor=new Color(.13f,.57f,.65f,.52f),Roughness=.12f,Transparency=BaseMaterial3D.TransparencyEnum.Alpha}};
    readonly Dictionary<ulong,int> targets=[];
    readonly StandardMaterial3D paint=new(){VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.78f};
    readonly StandardMaterial3D metal=new(){VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.34f,Metallic=.65f};
    public long CollisionTicks,VisualTicks;
    public int Built;
    public int Identify(GodotObject collider)=>targets.GetValueOrDefault(collider.GetInstanceId());
    internal StaticBody3D Body(int id)=>bodies[id];
    internal static MeshInstance3D ModelOf(StaticBody3D body)=>
        body.GetChild<Node3D>(body.GetChild(-1) is OmniLight3D?-2:-1).GetChild<MeshInstance3D>(0);
    public ArrayMesh Model(Part k,Stock s)
    {
        if(meshes.TryGetValue((k,s),out var existing))return existing;
        var mat=Materials[(int)s];
        Color main=new(mat.Base),dark=new(mat.Trim),iron=new("303841"),brass=new("ffc763");
        if(Upright(k)||Bar(k)||k==Brace)main=dark.Lightened(.08f);
        if(Slope(k)||k==Ridge)main=new(s switch{Stock.Timber=>"c04e31",Stock.Stone=>"536477",_=>"287189"});
        if((Infill(k)||k is GreatGable or LoftGable or UpperBay)&&s==Stock.Timber)main=new("f6d69b");
        if(k is TowerGate or TowerRing)main=new("ffedca");
        if(k is TowerBand or TowerCap or Chimney)main=new("c44732");
        if(k==Beacon)main=new("ffbc4c");
        if(k==Door||k==Shutter)main=s==Stock.Timber?new("277679"):main;
        List<Vector3> points=[],normals=[];List<Color> colors=[];
        void Cube(Solid b,Color color)
        {
            var axes=b.Pose.Basis;
            var x=axes.X*b.Size.X*.5f;var y=axes.Y*b.Size.Y*.5f;var z=axes.Z*b.Size.Z*.5f;
            void Face(Vector3 n,Vector3 u,Vector3 v)
            {
                var c=b.Pose.Origin+n;
                points.AddRange([c-u-v,c-u+v,c+u+v,c-u-v,c+u+v,c+u-v]);
                var normal=n.Normalized();
                for(int i=0;i<6;i++){normals.Add(normal);colors.Add(color);}
            }
            Face(x,y,z);Face(-x,z,y);Face(y,z,x);Face(-y,x,z);Face(z,x,y);Face(-z,y,x);
        }
        void Trim(float x,float y,float z,float w,float h,float d,Color c)=>
            Cube(new(new(Basis.Identity,new(x,y,z)),new(w,h,d)),c);
        void Rake(float x,float y,float z,float length,float angle,float h,Color color)=>
            Cube(new(new(new Basis(Back,angle),new(x,y,z)),new(length,h,.16f)),color);
        var boxes=Boxes(k);
        foreach(var box in boxes)
        {
            var size=box.Size;
            if(k==Casement)continue;
            bool deck=Deck(k)||Slope(k);
            bool boards=Infill(k)||deck||k is Door or Shutter or HalfWall or NarrowWall or Retaining;
            if(!boards){Cube(box,main);continue;}
            bool horizontal=deck||s==Stock.Stone||k==Shutter;
            var axis=deck?Back:horizontal?Up:Right;
            int rows=Math.Max(1,Mathf.RoundToInt(axis.Dot(size)/(s==Stock.Stone?.34f:.22f)));
            for(int i=0;i<rows;i++)
            {
                int cols=s==Stock.Stone&&size.X>1?3:1;
                for(int j=0;j<cols;j++)
                {
                    var delta=axis*(axis.Dot(size)*((i+.5f)/rows-.5f))+Right*(size.X*((j+.5f)/cols-.5f));
                    var scaled=size-axis*(axis.Dot(size)*(1-1f/rows));
                    scaled.X/=cols;
                    float depth=((i*13+j*7)%5)*.0011f;
                    scaled+=(deck?Up:Back)*depth;
                    var tint=main.Lightened(((i*3+j*13)%7)*.017f);
                    Cube(new(box.Pose.TranslatedLocal(delta),scaled),tint);
                    if(i>0&&s!=Stock.Stone)
                    {
                        var seam=scaled-axis*(axis.Dot(scaled)-.009f)+(deck?Up:Back)*.004f;
                        Cube(new(box.Pose.TranslatedLocal(delta-axis*axis.Dot(scaled)*.5f),seam),main.Darkened(.27f));
                    }
                }
            }
        }
        if(Upright(k))
        {
            Trim(0,.12f,0,.201f,.085f,.201f,iron);
            Trim(0,Height(k)-.11f,0,.205f,.12f,.205f,dark.Darkened(.2f));
            Trim(0,Height(k)-.11f,0,.216f,.036f,.216f,brass);
        }
        if(k==DoorFrame||k==WindowFrame)
        {
            float side=k==DoorFrame?.574f:.653f;
            float bottom=k==DoorFrame?0:.95f,top=k==DoorFrame?2.16f:2.05f;
            foreach(int sign in new[]{-1,1})Trim(side*sign,(top+bottom)/2,0,.095f,top-bottom,.195f,dark);
            Trim(0,top+.054f,0,side*2+.23f,.108f,.21f,dark);
            if(k==WindowFrame)Trim(0,.904f,0,1.54f,.092f,.265f,dark);
        }
        if(k is Door or Shutter)
        {
            float mid=k==Door?1.08f:1.5f;
            foreach(int sign in new[]{-1,1})
            {
                Trim(0,mid+sign*(k==Door?.8f:.36f),0,k==Door?1.018f:1.174f,.102f,.09f,dark);
                Trim(-.34f,mid+sign*(k==Door?.8f:.36f),0,.31f,.052f,.102f,iron);
                Trim(.38f,mid,sign*.061f,.084f,.09f,.065f,brass);
            }
        }
        if(k==InfillPanel)foreach(float y in new[]{.078f,2.322f})Trim(0,y,0,1.815f,.13f,.148f,dark);
        if(Slope(k))Trim(0,.06f,0,1.996f,.16f,.115f,new("613923"));
        if(k==UpperBay)
        {
            foreach(int side in new[]{-1,1})Trim(.93f*side,.65f,0,.14f,1.3f,.2f,dark);
            Trim(0,1.19f,0,2,.22f,.27f,dark);
        }
        if(k is GreatGable or LoftGable)
        {
            float radius=Width(k)/2;
            Trim(0,radius*.25f,.08f,.22f,radius*.5f,.22f,dark);
            foreach(int sign in new[]{-1,1})
            {
                Rake(sign*radius*.5f,radius*.25f,.125f,radius*1.12f,-sign*Mathf.Atan(.5f),.19f,dark);
                Rake(sign*radius*.27f,radius*.12f,.092f,radius*.54f,-sign*Mathf.Atan(.5f),.14f,dark);
            }
            Rake(0,.4f,.27f,.76f,Mathf.Pi/4,.76f,new("216569"));
            for(int i=0;i<4;i++)Rake(0,.4f,.31f,i%2==0?.84f:.56f,i*Mathf.Pi/4,.063f,brass);
            Rake(0,.4f,.355f,.2f,Mathf.Pi/4,.2f,new("bc4632"));
        }
        if(k==Casement)
        {
            Color blue=new("26646a");
            foreach(int sign in new[]{-1,0,1})
            {
                Trim(.552f*sign,1.5f,0,.075f,1.08f,.085f,blue);
                Trim(0,1.5f+.502f*sign,0,1.18f,.075f,.085f,blue);
            }
            Trim(.46f,1.5f,.062f,.09f,.15f,.06f,brass);
        }
        if(k==WindowFrame)
        {
            Trim(0,.59f,.26f,1.74f,.23f,.46f,new("985029"));
            Trim(0,.68f,.27f,1.8f,.055f,.49f,new("c98048"));
            for(int i=-4;i<=4;i++)
            {
                float x=i*.18f;
                Trim(x,.74f,.3f,.22f,.14f,.25f,new(i%2==0?"508646":"346738"));
                Trim(x,.825f+i%3*.028f,.38f,.105f,.12f,.1f,new(i%2==0?"ff5951":"ffe271"));
            }
        }
        if(k==Chimney)
        {
            foreach(int sign in new[]{-1,1})
            {
                Trim(sign*.38f,.89f,0,.18f,.14f,.94f,dark);
                Trim(0,.89f,sign*.38f,.58f,.14f,.18f,dark);
            }
        }
        if(k==Beacon)
        {
            foreach(var panel in boxes.Skip(1))
                Cube(new(panel.Pose.TranslatedLocal(new(.61f,0,0)),new(.115f,2.16f,.18f)),iron);
            Trim(0,.14f,0,5.08f,.23f,5.08f,iron);
        }
        if(k==TowerCap)Trim(.94f,2.9f,0,1.86f,.86f,.08f,new("e74528"));
        if(k==TowerGate)Trim(0,1.88f,2.1f,2.1f,.24f,.42f,dark);
        if(k==Foundation)Trim(0,-.1f,0,2.005f,.07f,2.005f,dark);
        var mesh=new ArrayMesh();
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=colors.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        mesh.SurfaceSetMaterial(0,s==Stock.Iron?metal:paint);
        return meshes[(k,s)]=mesh;
    }
    public void Clear()
    {
        foreach(var body in bodies.Values){root.RemoveChild(body);body.QueueFree();}
        bodies.Clear();targets.Clear();
    }
    public void Refresh(Change c)
    {
        foreach(var old in c.Before)
        {
            var body=bodies[old.Id];targets.Remove(body.GetInstanceId());
            root.RemoveChild(body);body.QueueFree();bodies.Remove(old.Id);
        }
        foreach(var p in c.After)
        {
            long start=GetTimestamp();
            var body=new StaticBody3D{Transform=p.Pose};
            if(p.Kind==Stairs)body.AddChild(new CollisionShape3D{Shape=ramp??=StairRamp(StairWidth,StairRise,StairRun,15)});
            else if(p.Kind==CellarFlight)body.AddChild(new CollisionShape3D{Shape=cellarRamp??=StairRamp(3.6f,3.18f,5,16)});
            else foreach(var box in Boxes(p.Kind,p.Open))
            {
                if(!shapes.TryGetValue(box.Size,out var shape))shapes[box.Size]=shape=new(){Size=box.Size};
                body.AddChild(new CollisionShape3D{Transform=box.Pose,Shape=shape});
            }
            bodies.Add(p.Id,body);targets.Add(body.GetInstanceId(),p.Id);
            root.AddChild(body);
            long split=GetTimestamp();
            var hinge=new Node3D();
            body.AddChild(hinge);
            var model=new MeshInstance3D{Mesh=Model(p.Kind,p.Stock)};
            hinge.AddChild(model);
            if(p.Kind==Casement)model.AddChild(new MeshInstance3D{Mesh=glass,Position=Up*1.5f});
            if(p.Kind==Beacon)body.AddChild(new OmniLight3D{Position=Up*1.46f,LightColor=new("fff09c"),LightEnergy=3,OmniRange=6});
            if(p.Wear>0)
            {
                var worn=(StandardMaterial3D)paint.Duplicate();
                worn.AlbedoColor=Colors.White.Darkened(.55f*p.Wear/p.Life);
                model.MaterialOverride=worn;
            }
            if(p.Leaf)
            {
                float x=p.Kind==Door?-.52f:-.6f;
                hinge.Position=Right*x;model.Position=Left*x;
                float goal=p.Open?-Mathf.Pi/2:0;
                if(c.Before.Length==1&&c.Before[0].Open!=p.Open)
                {
                    hinge.Rotation=Up*(p.Open?0:-Mathf.Pi/2);
                    hinge.CreateTween().SetTrans(Tween.TransitionType.Sine).TweenProperty(hinge,"rotation",Up*goal,.24);
                }
                else hinge.Rotation=Up*goal;
            }
            Built++;CollisionTicks+=split-start;VisualTicks+=GetTimestamp()-split;
        }
    }
}
