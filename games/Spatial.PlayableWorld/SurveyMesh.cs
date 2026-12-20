using Godot;
using static Godot.Vector3;

namespace Windward;

// Two surfaces for an entire layer. The selection pass has its own inexpensive batch.
internal sealed class SurveyMesh
{
    readonly List<Vector3> points=[],lines=[];
    readonly List<Color> colors=[],ink=[];
    readonly StandardMaterial3D fill=Paint(2),stroke=Paint(3);
    public int Vertices=>points.Count+lines.Count;
    readonly ArrayMesh mesh=new();
    public SurveyMesh(Node root):this()=>root.AddChild(new MeshInstance3D{Mesh=mesh,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    SurveyMesh(){}
    // The grid reuses the same 60 vertices for every cell. Each instance contributes
    // three rows of a transform followed by RGBA in Godot's 3D MultiMesh layout.
    internal sealed class GridBatch
    {
        readonly MultiMesh instances;
        readonly float[] buffer=new float[Survey.CellBudget*16];
        readonly SurveyMesh cube=new();
        public GridBatch(Node root)
        {
            cube.Box(new Aabb(-One*.482f,One*.964f),Colors.White,1,1);
            cube.Submit(false);
            instances=new(){TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
                Mesh=cube.mesh,InstanceCount=Survey.CellBudget,VisibleInstanceCount=0};
            root.AddChild(new MultiMeshInstance3D{Multimesh=instances,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        public void Set(int index,Vector3 origin,float size,Color color)
        {
            int i=index*16;
            buffer[i]=buffer[i+5]=buffer[i+10]=size;
            buffer[i+3]=origin.X+size*.5f;buffer[i+7]=origin.Y+size*.5f;buffer[i+11]=origin.Z+size*.5f;
            buffer[i+12]=color.R;buffer[i+13]=color.G;buffer[i+14]=color.B;buffer[i+15]=1;
        }
        public void Show(int count,float opacity,float edge,bool through)
        {
            if(count>0)
            {
                cube.fill.NoDepthTest=cube.stroke.NoDepthTest=through;
                cube.fill.AlbedoColor=new(Colors.White,opacity*.24f);
                cube.stroke.AlbedoColor=new(Colors.White,edge*.65f);
                instances.Buffer=buffer;
            }
            instances.VisibleInstanceCount=count;
        }
    }
    static StandardMaterial3D Paint(int priority)=>new(){
        VertexColorUseAsAlbedo=true,VertexColorIsSrgb=true,RenderPriority=priority,
        ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
        DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled};
    internal int LineVertices=>lines.Count;
    internal Color SubmittedLine(int i)
    {
        using var arrays=mesh.SurfaceGetArrays(mesh.GetSurfaceCount()-1);
        return arrays[(int)Mesh.ArrayType.Color].AsColorArray()[i];
    }
    public void Clear()
    {
        points.Clear();colors.Clear();lines.Clear();ink.Clear();
    }
    public void Submit(bool through)
    {
        mesh.ClearSurfaces();
        if(Vertices==0)return;
        void Add(List<Vector3> p,List<Color> c,Mesh.PrimitiveType type,StandardMaterial3D material)
        {
            if(p.Count==0)return;
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=p.ToArray();
            data[(int)Mesh.ArrayType.Color]=c.ToArray();
            mesh.AddSurfaceFromArrays(type,data);
            material.NoDepthTest=through;
            mesh.SurfaceSetMaterial(mesh.GetSurfaceCount()-1,material);
        }
        Add(points,colors,Mesh.PrimitiveType.Triangles,fill);
        Add(lines,ink,Mesh.PrimitiveType.Lines,stroke);
    }
    public void Line(Vector3 a,Vector3 b,Color c)
    {
        lines.Add(a);lines.Add(b);ink.Add(c);ink.Add(c);
    }
    void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
    {
        if(color.A<=0)return;
        points.Add(a);points.Add(b);points.Add(c);points.Add(a);points.Add(c);points.Add(d);
        for(int i=0;i<6;i++)colors.Add(color);
    }
    public void Box(Aabb b,Color color,float alpha,float border)=>Box(new Transform3D(Basis.Identity,b.GetCenter()),b.Size,color,alpha,border);
    public void Box(Transform3D t,Vector3 size,Color color,float alpha,float border)
    {
        var o=t.Origin;var a=t.Basis.X*size.X*.5f;var b=t.Basis.Y*size.Y*.5f;var c=t.Basis.Z*size.Z*.5f;
        Color edge=new(color,border),body=new(color,alpha);
        for(int i=0;i<3;i++)
        {
            for(int s=-1;s<=1;s+=2)
            {
                var p=o+a*s;
                Face(p-b-c,p-b+c,p+b+c,p+b-c,body);
                Line(p-b-c,p-b+c,edge);Line(p+b-c,p+b+c,edge);
            }
            (a,b,c)=(b,c,a);
        }
    }
    public void Collider(StaticBody3D body,Color color,float alpha)
    {
        for(int i=0;i<body.GetChildCount()-1;i++)
        {
            if(body.GetChild(i) is not CollisionShape3D shape)continue;
            if(shape.Shape is BoxShape3D b)Box(shape.GlobalTransform,b.Size,color,alpha*.35f,.86f);
            else if(shape.Shape is ConvexPolygonShape3D ramp)
            {
                // Read the two rings of the actual extruded stair hull from Yard.StairRamp.
                var p=ramp.Points;
                int count=p.Length/2;
                for(int j=0;j<p.Length;j++)p[j]=shape.GlobalTransform*p[j];
                for(int n=1;n<6;n++)Line(p[0].Lerp(p[count],n/6f),p[count-1].Lerp(p[^1],n/6f),color);
                for(int j=0;j<count;j++)
                {
                    int k=(j+1)%count;
                    Face(p[j],p[k],p[k+count],p[j+count],new(color,alpha*.9f));
                    Line(p[j],p[k],color);Line(p[j+count],p[k+count],color);
                    Line(p[j],p[j+count],color);
                }
            }
        }
    }
}
