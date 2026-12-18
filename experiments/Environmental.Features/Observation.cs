using System.Numerics;
using static System.Math;
namespace Rooms;

readonly record struct Reading(Vector3 V,float T,float C)
{
    public static Reading Blend(Reading a,Reading b,float f)=>new(Vector3.Lerp(a.V,b.V,f),a.T+f*(b.T-a.T),a.C+f*(b.C-a.C));
    public double Value=>V.X+.375*V.Y+.125*V.Z+T+2*C;
}
readonly record struct Region(double Mean,double Contrast,double Mass,double Low,double FarLow,double Top);

// Local immutable observation. Physical coordinates in metres. Optional virtual
// knots evaluate the same trilinear function as the baked table.
sealed class View
{
    public readonly Scene S;
    readonly Reading[] data;
    readonly Motion field;
    readonly int nx,ny,nz;
    readonly bool knots;
    public readonly bool HasMotion;
    public int Width {get;}
    readonly Reading[]? patch;
    public int Records=>data.Length+(patch?.Length??0);
    public long Bytes=>20L*Records;
    public View(Trial owner,bool virtualKnots=false)
    {
        S=owner.S; Width=owner.Width;
        nx=(int)(4*S.W);ny=(int)(4*S.H);nz=(int)(4*S.D);
        HasMotion=owner.Kind is not (Kind.Floor or Kind.Layers);
        if(owner.Grid!=null || owner.Liner!=null)
        {
            data=new Reading[nx*ny*nz*S.Count];
            for(int z=0;z<nz;z++)
            for(int y=0;y<ny;y++)
            for(int x=0;x<nx*S.Count;x++) data[Index(x,y,z)]=owner.Native(x,y,z);
            knots=true;
        }
        else
        {
            field=owner.Small?.Field??default;
            data=new Reading[8*S.Count];
            for(int i=0;i<data.Length;i++) data[i]=owner.Band(i);
            knots=virtualKnots;
            if(owner.Local!=null)
            {
                patch=new Reading[nx*ny*nz];
                for(int z=0;z<nz;z++)
                for(int y=0;y<ny;y++)
                for(int x=0;x<nx;x++) patch[x+nx*(y+ny*z)]=owner.Native(x,y,z);
            }
        }
    }
    // Both full materialization and the separate sparse post-solve control.
    public View(View source,int stride)
    {
        S=source.S;Width=source.Width;HasMotion=source.HasMotion;
        nx=(int)(4*S.W)/stride;ny=(int)(4*S.H)/stride;nz=(int)(4*S.D)/stride;
        data=new Reading[nx*ny*nz*S.Count]; knots=true;
        for(int z=0;z<nz;z++)
        for(int y=0;y<ny;y++)
        for(int x=0;x<nx*S.Count;x++)
        {
            var p=Point(x,y,z);
            data[Index(x,y,z)]=stride==1?source.Analytic(p):source.Read(p);
        }
    }
    Vector3 Point(int x,int y,int z)=>new((float)((x+.5)*S.W/nx),(float)((y+.5)*S.H/ny),(float)((z+.5)*S.D/nz));
    int Index(int x,int y,int z)=>x+S.Count*nx*(y+ny*z);
    public Reading Direct(int i)=>i<data.Length?data[i]:patch![i-data.Length];
    Reading Analytic(Vector3 p)
    {
        int x=Min((int)(p.X*2/S.W),2*S.Count-1),y=Min((int)(4*p.Y/S.H),3);
        var r=data[x*4+y];
        return HasMotion?r with {V=field.At(p.X,p.Y,p.Z)}:r;
    }
    Reading Knot(int x,int y,int z)=>patch!=null?patch[x-nx+nx*(y+ny*z)]:
        data.Length==8*S.Count?Analytic(Point(x,y,z)):data[Index(x,y,z)];
    public Reading Read(Vector3 p)
    {
        if(!knots && (patch==null||p.X<S.W)) return Analytic(p);
        int first=p.X>=S.W && S.Count==2?nx:0;
        float x=Clamp((float)(p.X*nx/S.W-.5),first,first+nx-1);
        float y=Clamp((float)(p.Y*ny/S.H-.5),0,ny-1),z=Clamp((float)(p.Z*nz/S.D-.5),0,nz-1);
        int i=(int)x,j=(int)y,k=(int)z,a=Min(first+nx-1,i+1),b=Min(ny-1,j+1),c=Min(nz-1,k+1);
        return Reading.Blend(Reading.Blend(Reading.Blend(Knot(i,j,k),Knot(a,j,k),x-i),
            Reading.Blend(Knot(i,b,k),Knot(a,b,k),x-i),y-j),
            Reading.Blend(Reading.Blend(Knot(i,j,c),Knot(a,j,c),x-i),
            Reading.Blend(Knot(i,b,c),Knot(a,b,c),x-i),y-j),z-k);
    }
}

sealed partial class Trial
{
    public Reading Native(int x,int y,int z)
    {
        var a=Grid?.a??Local?.Air;var f=Liner?.Flow;
        int i=a?.At(x,y,z)??HeatRoom.Room.At(x,y,z);
        int row=a?.Row??HeatRoom.Room.Row,plane=a?.Plane??HeatRoom.Room.Plane;
        var u=a?.U??f!.U;var v=a?.V??f!.V;var w=a?.W??f!.W;
        return new(new((float)((u[i]+u[i-1])*.5),(float)((v[i]+v[i-row])*.5),(float)((w[i]+w[i-plane])*.5)),
            (float)(a?.T[i]??f!.T[i]),(float)((a?.M[i]??Liner!.Mass[i])*64));
    }
    public Reading Band(int i)
    {
        if(Small is {} s) return new(default,(float)s.Temp[i],(float)(s.Mass[i]/s.Volume));
        var r=Simple!.Read();
        int j=(i/8)*2+(i%4)/2;
        return new(default,(float)((i<8?r.A:r.B)+(j%2-.5)*(i<8?r.ContrastA:r.ContrastB)),(float)(Donors(Simple)[j]/7.5));
    }
    public Region Region(int side)
    {
        if(Simple!=null)
        {
            var r=Simple.Read();
            return new(side==0?r.A:r.B,side==0?r.ContrastA:r.ContrastB,side==0?r.MassA:r.MassB,
                Donors(Simple)[side*2],Donors(Simple)[side*2]/2,Donors(Simple)[side*2+1]*.4);
        }
        double sum=0,contrast=0,mass=0,low=0,far=0,top=0;
        var local=side==1?Local?.Air:null;
        bool small=Small!=null && local==null;
        int nx=small?2:(int)(S.W*4),ny=small?4:(int)(S.H*4),nz=small?1:(int)(S.D*4);
        var a=Grid?.a??local;
        for(int z=0;z<nz;z++)
        for(int y=0;y<ny;y++)
        for(int x=0;x<nx;x++)
        {
            int j=small?8*side+4*x+y:a?.At(local==null?x+side*nx:x,y,z)??HeatRoom.Room.At(x,y,z);
            double t=small?Small!.Temp[j]:a?.T[j]??Liner!.Flow.T[j];
            double m=small?Small!.Mass[j]:a?.M[j]??Liner!.Mass[j];
            if(!(t>=-1e-10 && m>=-1e-10 && double.IsFinite(t+m))) throw new InvalidDataException("Invalid inventory");
            sum+=t;mass+=m;
            double weight=Clamp(.5*ny-y,0,1);
            contrast+=t*(1-2*weight);low+=m*weight;
            if(x>=nx/2) far+=m*weight;
            top+=m*Clamp(y+1-ny*(1-.5/S.H),0,1);
        }
        return new(sum/(nx*ny*nz),2*contrast/(nx*ny*nz),mass,low,far,top);
    }
    public long Payload=>(Grid?.Backing??Small?.Bytes??Simple?.Payload??0)+(Local?.Air.Payload??0);
}
