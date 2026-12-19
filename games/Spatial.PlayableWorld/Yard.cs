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
    static ConvexPolygonShape3D StairRamp()
    {
        List<Vector3> points=[];
        foreach(float x in new[]{-StairWidth/2,StairWidth/2})
        {
            points.Add(new(x,0,0));
            points.Add(new(x,0,-StairRun/15));
            points.Add(new(x,StairRise-.19f,-StairRun));
            points.Add(new(x,StairRise,-StairRun));
            // Finish on the final tread before the adjoining floor's vertical lip.
            points.Add(new(x,StairRise,-StairRun+.14f));
        }
        return new(){Points=points.ToArray()};
    }
    ConvexPolygonShape3D? ramp;
    readonly Dictionary<ulong,int> targets=[];
    readonly StandardMaterial3D paint=new(){VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.78f};
    readonly StandardMaterial3D metal=new(){VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,Roughness=.34f,Metallic=.65f};
    public long CollisionTicks,VisualTicks;
    public int Built;
    public int Identify(GodotObject collider)=>targets.GetValueOrDefault(collider.GetInstanceId());
    public ArrayMesh Model(Part k,Stock s)
    {
        if(meshes.TryGetValue((k,s),out var existing))return existing;
        var mat=Materials[(int)s];
        Color main=new(mat.Base),dark=new(mat.Trim),iron=new("303841"),brass=new("ffc763");
        if(Upright(k)||Bar(k)||k==Brace)main=dark.Lightened(.08f);
        if(k==Roof||k==Ridge)main=new(s switch{Stock.Timber=>"c04e31",Stock.Stone=>"536477",_=>"428489"});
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
        var boxes=Boxes(k);
        foreach(var box in boxes)
        {
            var size=box.Size;
            bool deck=Deck(k)||k==Roof;
            bool boards=Infill(k)||deck||k is Door or Shutter or HalfWall or NarrowWall;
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
        if(k==Roof)Trim(0,.06f,0,1.996f,.16f,.115f,dark);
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
            if(p.Kind==Stairs)body.AddChild(new CollisionShape3D{Shape=ramp??=StairRamp()});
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
