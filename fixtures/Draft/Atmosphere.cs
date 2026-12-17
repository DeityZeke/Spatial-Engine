using SpatialLab.Smoke;
using Site=SpatialLab.Smoke.Site;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Numerics;

namespace SpatialLab.Draft;

// Consumer fixtures, never referenced by the smoke library.
internal static class Atmosphere
{
    internal static Aperture[] Ports(string shape,int mask=3)
    {
        int bottom=shape switch{"high"=>24,"near"=>14,"gap"=>13,_=>0};
        return new Aperture[]{new(0,Surface.West,bottom,-4,8),new(1,Surface.East,bottom==0?4:bottom,-4,8)}
            .Where(a=>(mask&(1<<a.Id))!=0).ToArray();
    }
    internal static OccupancyView Obstacle(string shape)
    {
        var world=new OccupancyWorld(new(4,4,4,4));
        for(int x=-4;x<4;x++)for(int y=0;y<8;y++)for(int z=-4;z<4;z++)
        {
            bool solid=shape switch{
                "shaft"=>y<5&&(x is < -1 or >=1||z is < -1 or >=1),
                "barrier"=>y==4,
                _=>x==-2&&y<5&&z is >=-2 and <2};
            if(solid)world.StageCell(new(x,y,z),true);
        }
        return world.Publish();
    }
    internal static WebCase Shell(Aperture[] ports)
    {
        var scene=new WindScene(new(-8,-4,16,16,16){Inlet=-8});
        if(ports.Any(p=>p.Face==Surface.Ceiling||p.U%4!=0))throw new ArgumentException("Meter-aligned wall ports only");
        for(int x=-5;x<=4;x++)for(int y=-1;y<=8;y++)for(int z=-5;z<=4;z++)
        {
            if(x is >-5 and <4&&y is >=0 and <8&&z is >-5 and <4)continue;
            if((x==-5||x==4)&&ports.Any(p=>(x<0)==(p.Face==Surface.West)&&y*4>=p.U&&y*4<p.U+p.Size&&z*4>=p.V&&z*4<p.V+p.Size))continue;
            scene.World.StageCell(new(x,y,z),true);
        }
        scene.Publish();
        return WebCase.Scene("draft",scene);
    }

    internal static readonly double[] Bands=[.25,.5,1,2,4,6];
    internal static double Profile(double y,bool smooth)
    {
        int i=y<1?0:y<2?1:y<4?2:y<8?3:y<16?4:5;
        if(!smooth||i==5)return Bands[i];
        double start=i==0?0:1<<(i-1);
        return Bands[i]+(Bands[i+1]-Bands[i])*(y-start)/((1<<i)-start);
    }

    internal sealed class Local(object support,string kind,double speed,double degrees=0,int mask=3,
        double inlet=0,double[]? dense=null,int shelter=0)
        :SmokeDrift(support,Math.Abs(speed)*(kind switch{
            "arch"=>4,"converge" or "diverge"=>2,"smooth" or "shear"=>6,"bands" or "table"=>3,
            _=>Math.Abs(Math.Cos(degrees*Math.PI/180))+Math.Abs(Math.Sin(degrees*Math.PI/180))}),inlet)
    {
        readonly double dx=Math.Cos(degrees*Math.PI/180)*speed,dz=Math.Sin(degrees*Math.PI/180)*speed;
        public override double Normal(Site p,int axis,int w,int h)
        {
            if(kind is "low" or "near" or "gap" or "high" or "arch")
            {
                if(mask!=3||axis==2)return 0;
                // A discrete streamfunction. Differencing across the whole
                // support cancels shared corners, including the raised arch.
                double Psi(int x,int y)
                {
                    double lo=kind switch{"high"=>24,"near"=>14,"gap"=>13,"arch"=>4+1.5*(16-Math.Abs(x)),_=>4};
                    return Math.Clamp(y-lo,0,kind is "low" or "arch"?4:8);
                }
                int depth=axis==0?w:h;
                double z=Math.Max(0,Math.Min(4,p.Z+depth)-Math.Max(-4,p.Z))/(double)depth;
                return dx*z*(axis==0?(Psi(p.X,p.Y+h)-Psi(p.X,p.Y))/h:
                    (Psi(p.X,p.Y)-Psi(p.X+w,p.Y))/w);
            }
            if(axis==1||p.Y<shelter)return 0;
            if(kind=="roof"&&p.Y<32)return 0;
            if(kind is "converge" or "diverge")
                return axis==0?dx*(kind=="diverge"?1:-1)*Math.Sin(p.X*Math.PI/16):0;
            if(kind=="lee"&&p.Y<20&&p.X>=-4&&p.Z is >=-8 and <8)return 0;
            if(kind is "bands" or "smooth" or "shear" or "table")
            {
                double y=(p.Y+.5*h)*.25;
                double scale=dense==null?Profile(y,kind=="smooth"):dense[Math.Clamp(p.X+16,0,31)+32*(p.Y+h/2+32*Math.Clamp(p.Z+16,0,31))];
                if(kind=="shear"&&y>=4)return scale*(axis==0?-dz:dx);
                return scale*(axis==0?dx:dz);
            }
            return axis==0?dx:dz;
        }
    }

    // Unit normal rates on a one-meter staggered grid, 9^3 slots per component.
    // Use positive-axis orientation on both sides. Face averages are lifted
    // lazily, without materializing a smoke-resolution graph.
    internal sealed class Grid
    {
        readonly double[] rates=new double[3*729];
        internal PortSolve Solve;
        internal double Bound {get;private set;}
        internal long Payload=>rates.LongLength*8;
        static int Index(int x,int y,int z,int axis)=>x+9*y+81*z+729*axis;
        internal Grid(Aperture[] ports,bool balanced,DirectionView? observation=null,int pitch=1)
        {
            if(ports.Any(p=>p.U%4!=0||p.Face==Surface.Ceiling))throw new ArgumentException("Wall support");
            var u=new Vector3[512];
            int Cell(int x,int y,int z)=>x+8*y+64*z;
            for(int z=0;z<8;z+=pitch)for(int y=0;y<8;y+=pitch)for(int x=0;x<8;x+=pitch)
            {
                Vector3 v=balanced?default:Vector3.UnitX;
                if(observation is {} view)
                {
                    var a=view.Sample(new(x-3.5f,y+.5f,z-3.5f));
                    if(a.State<=AirState.Solid)throw new InvalidOperationException("Missing wind");
                    v=a.Velocity;
                }
                for(int k=0;k<pitch;k++)for(int j=0;j<pitch;j++)for(int i=0;i<pitch;i++)
                    u[Cell(x+i,y+j,z+k)]=v;
            }
            List<PortLink> links=[];List<(int key,int sign)> keys=[];
            for(int z=0;z<8;z++)for(int y=0;y<8;y++)for(int x=0;x<8;x++)
            for(int axis=0;axis<3;axis++)
            {
                int a=Cell(x,y,z),step=1<<(3*axis),key=Index(x,y,z,axis);
                if(axis==0?x<7:axis==1?y<7:z<7)
                {
                    links.Add(new(a,a+step,1,(u[a][axis]+u[a+step][axis])*.5));
                    keys.Add((key+(axis==0?1:axis==1?9:81),1));
                }
                if(axis!=0||x is not(0 or 7))continue;
                int sign=x==0?-1:1;
                foreach(var port in ports)
                {
                    if((sign<0)!=(port.Face==Surface.West)||y*4<port.U||y*4>=port.U+port.Size||
                        z*4<port.V+16||z*4>=port.V+16+port.Size)continue;
                    double q=balanced?(ports.Length==2?1:0):u[a].X;
                    links.Add(new(a,-1,0,q*sign));keys.Add((key+(x==0?0:1),sign));
                }
            }
            var data=links.ToArray();
            if(balanced)Solve=PortProjection.Balance(512,data);
            for(int i=0;i<data.Length;i++)rates[keys[i].key]=data[i].Q*keys[i].sign;
            for(int k=0;k<3;k++)
            {
                var slice=rates.Skip(729*k).Take(729);
                Bound+=Math.Max(0,slice.Max())-Math.Min(0,slice.Min());
            }
        }
        internal double Normal(Site p,int axis,int w,int h)
        {
            int x=p.X+16,y=p.Y,z=p.Z+16;
            int pos=axis==0?x:axis==1?y:z;
            int stride=axis==0?1:axis==1?9:81;
            double sum=0;
            for(int a=0;a<w;a+=4)for(int b=0;b<h;b+=4)
            {
                int i=Index((x+(axis==0?0:a))/4,(y+(axis==1?0:b))/4,(z+(axis==0?a:axis==1?b:0))/4,axis);
                double q=rates[i];
                if(pos%4!=0)q+=(rates[i+stride]-q)*(pos%4)*.25;
                sum+=q;
            }
            return sum/(((w+3)/4)*((h+3)/4));
        }
    }
    internal sealed class Lift(object support,Grid field,double scale,double inlet=0)
        :SmokeDrift(support,field.Bound*Math.Abs(scale),inlet)
    {
        public override double Normal(Site p,int axis,int width,int height)=>scale*field.Normal(p,axis,width,height);
    }
}
