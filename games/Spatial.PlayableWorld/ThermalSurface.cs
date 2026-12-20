using Godot;
using Spatial.Observations;
using static System.Diagnostics.Stopwatch;
namespace Windward;

// Two static surfaces. A mask is evaluated at patch centres only when coverage or section changes.
internal sealed class ThermalSurface
{
    readonly MeshInstance3D[] nodes=[new(),new()];
    readonly StandardMaterial3D[] paints=[Paint(),Paint()];
    readonly Vector3[] samples=new Vector3[2];
    (AirSpace? Shape,int Plane,int Mm) previous;
    (long Revision,int Min,int Max,int Opacity,bool Through,int Layer) style;
    public long Builds,ColorsChanged,PrepareTicks,SubmitTicks;
    public int Vertices;
    internal bool VerifyMask;
    static StandardMaterial3D Paint()=>new(){
        Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Disabled,
        ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,RenderPriority=1};
    public ThermalSurface(Node3D root)
    {
        for(int i=0;i<2;i++)
        {
            nodes[i].MaterialOverride=paints[i];
            nodes[i].CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            root.AddChild(nodes[i]);
        }
    }
    public void Hide(){foreach(var n in nodes)n.Visible=false;}
    static readonly Color[] palette=[new("6d48c6"),new("347eff"),new("36e1ff"),new("60e997"),new("ffe269"),new("ff9135"),new("ef3e42")];
    public static Color Ramp(double t,int min,int max)
    {
        float f=(float)Math.Clamp((t-min)/(max-min),0,1)*6;
        int i=Math.Min(5,(int)f);
        return palette[i].Lerp(palette[i+1],f-i);
    }
    public void Update(WorkshopHeat heat,Observation<double>? obs,int plane,int mm,int min,int max,int opacity,bool through,int layer)
    {
        if(obs?.Field is not AirField field){Hide();return;}
        bool changed=previous!=(field.Space,plane,mm);
        if(changed)
        {
            previous=(field.Space,plane,mm);Builds++;Vertices=0;
            for(int i=0;i<2;i++)Build(i,heat,obs,plane,mm);
        }
        var settings=(obs.Revision,min,max,opacity,through,layer);
        if(changed||style!=settings)
        {
            long start=GetTimestamp();
            for(int i=0;i<2;i++)
            {
                if(nodes[i].Mesh==null)continue;
                var value=heat.Sample(obs,samples[i],0);
                paints[i].NoDepthTest=through;
                paints[i].AlbedoColor=new(Ramp(value.Celsius,min,max),opacity*.01f*(plane==0?.55f:1));
            }
            style=settings;ColorsChanged++;SubmitTicks+=GetTimestamp()-start;
        }
        for(int i=0;i<2;i++)nodes[i].Visible=nodes[i].Mesh!=null&&(layer==0||layer==i+1);
    }
    void Build(int index,WorkshopHeat h,Observation<double> obs,int plane,int mm)
    {
        long t=GetTimestamp();
        var b=h.Bounds;
        int lo=(int)(index==0?b.Y:h.Split),hi=(int)(index==0?h.Split:b.EndY);
        List<Vector3> verts=[];
        void Face(int axis,int pos,int a0,int a1,int b0,int b1)
        {
            Vector3 V(int a,int c)=>axis switch{1=>new(a/1000f,pos/1000f,c/1000f),
                2=>new(a/1000f,c/1000f,pos/1000f),_=>new(pos/1000f,c/1000f,a/1000f)};
            int width=(a1-a0+124)/125;
            Span<bool> excluded=stackalloc bool[width*((b1-b0+124)/125)];
            ((AirField)obs.Field).Space.Mask(axis,pos,a0,a1,b0,b1,excluded);
            int slot=0;
            for(int j=b0;j<b1;j+=125)
            {
                int end=Math.Min(j+125,b1);
                int run=int.MinValue;
                for(int x=a0;x<a1;x+=125)
                {
                    int right=Math.Min(a1,x+125);
                    Vector3 centre=V((x+right)/2,(j+end)/2);
                    bool air=!excluded[slot++];
                    if(VerifyMask&&air!=(obs.Read(WorkshopHeat.Location(centre)).Status==Status.Available))
                        throw new InvalidDataException($"Air mask mismatch {centre}");
                    if(air&&run==int.MinValue){run=x;samples[index]=centre;}
                    if(run==int.MinValue||air&&right!=a1)continue;
                    int last=air?right:x;
                    var a=V(run,j);var c=V(last,end);
                    verts.Add(a);verts.Add(V(last,j));verts.Add(c);
                    verts.Add(a);verts.Add(c);verts.Add(V(run,end));run=int.MinValue;
                }
            }
        }
        int x0=(int)b.X,x1=(int)b.EndX,z0=(int)b.Z,z1=(int)b.EndZ;
        if(plane==0)
        {
            Face(1,index==0?lo+20:hi-20,x0,x1,z0,z1);
            Face(2,z0+120,x0,x1,lo,hi);Face(2,z1-120,x0,x1,lo,hi);
            Face(0,x0+120,z0,z1,lo,hi);Face(0,x1-120,z0,z1,lo,hi);
            if(index==0)Face(1,hi-1,x0,x1,z0,z1);
        }
        else if(plane==1&&mm>=lo&&mm<hi)Face(1,mm,x0,x1,z0,z1);
        else if(plane==2)Face(2,mm,x0,x1,lo,hi);
        Vertices+=verts.Count;
        PrepareTicks+=GetTimestamp()-t;t=GetTimestamp();
        if(verts.Count==0)nodes[index].Mesh=null;
        else
        {
            using var data=new Godot.Collections.Array();
            data.Resize((int)Mesh.ArrayType.Max);
            data[(int)Mesh.ArrayType.Vertex]=verts.ToArray();
            var mesh=new ArrayMesh();
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            nodes[index].Mesh=mesh;
        }
        SubmitTicks+=GetTimestamp()-t;
    }
}
