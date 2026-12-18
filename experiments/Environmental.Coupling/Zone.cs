namespace Rooms;

// Isolated EF.1 Block derivative. Retain the stencil and transfer arithmetic.
// Aperture masks in z permit multiple east and west neighbors and repeated cuts.

// Staggered velocities at positive faces. The padded x planes can hold the
// adjoining room's aperture samples. Index zero is a permanent zero sentinel.
sealed class Zone
{
    public readonly int X,Y,Z,Row,Plane;
    public readonly int[] Cells;
    public readonly double[] U,V,W,T,M,P,NextU,NextV,NextW,Heat,Mass;
    readonly double[] rhs;
    readonly record struct Node(int I,int West,int East,double Inverse);
    readonly record struct Link(int I,int D,bool Door,bool West,bool East);
    readonly Node[][] nodes;
    readonly Link[][] faces;
    readonly int[] counts=new int[3];
    readonly int[] lengths=new int[2];
    public int FaceCount=>counts[0]+counts[1]+counts[2];
    public long Payload=>12L*U.Length*8+Cells.Length*(4+24+3*12);
    readonly double h,dt;

    public Zone(int x,int y,int z,double spacing,double step)
    {
        X=x; Y=y; Z=z; Row=X+2; Plane=Row*(Y+2);
        h=spacing; dt=step;
        int n=Plane*(Z+2), count=X*Y*Z;
        Cells=new int[count];
        int j=0;
        for(int k=0;k<Z;k++)
        for(int b=0;b<Y;b++)
        for(int a=0;a<X;a++) Cells[j++]=At(a,b,k);
        U=new double[n]; V=new double[n]; W=new double[n];
        NextU=new double[n]; NextV=new double[n]; NextW=new double[n];
        T=new double[n]; M=new double[n]; P=new double[n]; rhs=new double[n];
        Heat=new double[n]; Mass=new double[n];
        nodes=[new Node[count/2],new Node[count/2]];
        faces=[new Link[count],new Link[count],new Link[count]];
    }

    public int At(int x,int y,int z)=>x+1+Row*(y+1)+Plane*(z+1);

    public void Configure(int[] westMask,int[] eastMask,int first)
    {
        static bool Open(int mask,int y,int z)=>y<8 && (mask&(1<<z))!=0;
        Array.Clear(counts);
        Array.Clear(lengths);
        for(int z=0;z<Z;z++)
        for(int y=0;y<Y;y++)
        for(int x=0;x<X;x++)
        {
            int i=At(x,y,z), color=(x+y+z)&1;
            bool left=x%12==0, right=x%12==11;
            int l=westMask[first+x/12],r=eastMask[first+x/12];
            bool west=!left||Open(l,y,z), east=!right||Open(r,y,z);
            int degree=(west?1:0)+(east?1:0)+(y>0?1:0)+(y<Y-1?1:0)+(z>0?1:0)+(z<Z-1?1:0);
            nodes[color][lengths[color]++]=new(i,west?i-1:0,east?i+1:0,1.0/degree);
            if(east) faces[0][counts[0]++]=new(i,1,right,true,true);
            else U[i]=NextU[i]=0;
            // Tangential momentum can cross only where both supporting cells are open.
            if(y<Y-1) faces[1][counts[1]++]=new(i,Row,false,west&&(!left||Open(l,y+1,z)),east&&(!right||Open(r,y+1,z)));
            if(z<Z-1) faces[2][counts[2]++]=new(i,Plane,false,west&&(!left||Open(l,y,z+1)),east&&(!right||Open(r,y,z+1)));
        }
    }

    public void Predict()
    {
        PredictAxis(0,U,NextU);
        PredictAxis(1,V,NextV);
        PredictAxis(2,W,NextW);
    }

    void PredictAxis(int axis,double[] f,double[] target)
    {
        foreach(var edge in faces[axis].AsSpan(0,counts[axis]))
        {
            int i=edge.I,d=edge.D;
            double u=(U[i]+U[i-1]+U[i+d]+U[i+d-1])*.25;
            double v=(V[i]+V[i-Row]+V[i+d]+V[i+d-Row])*.25;
            double w=(W[i]+W[i-Plane]+W[i+d]+W[i+d-Plane])*.25;
            if(!(dt/h*(Math.Abs(u)+Math.Abs(v)+Math.Abs(w)+6*.012/h)<1))
                throw new InvalidDataException("momentum stability");
            double c=f[i],west=edge.West?f[i-1]:0,east=edge.East?f[i+1]:0;
            double adv=u*(u>0?c-west:east-c)+v*(v>0?c-f[i-Row]:f[i+Row]-c)+w*(w>0?c-f[i-Plane]:f[i+Plane]-c);
            double lap=west+east+f[i-Row]+f[i+Row]+f[i-Plane]+f[i+Plane]-6*c;
            target[i]=c+dt/h*(.012/h*lap-adv);
            if(axis==1) target[i]+=dt*9.81/293.15*.5*(T[i]+T[i+d]);
        }
    }

    public void BeginPressure()
    {
        foreach(int i in Cells)
            rhs[i]=NextU[i]-NextU[i-1]+NextV[i]-NextV[i-Row]+NextW[i]-NextW[i-Plane];
    }

    public double Relax(int color)
    {
        double max=0;
        foreach(var n in nodes[color])
        {
            int i=n.I;
            double d=(P[n.West]+P[n.East]+P[i-Row]+P[i+Row]+P[i-Plane]+P[i+Plane]-rhs[i])*n.Inverse-P[i];
            P[i]+=1.65*d;
            max=Math.Max(max,Math.Abs(d));
        }
        return max;
    }

    public void Shift(int from,double amount)
    {
        for(int z=0;z<Z;z++)
        for(int y=0;y<Y;y++)
        {
            int start=At(from,y,z);
            for(int i=start;i<start+12;i++) P[i]+=amount;
        }
    }

    public void Correct()
    {
        for(int axis=0;axis<3;axis++)
        {
            var v=axis==0?U:axis==1?V:W;
            var next=axis==0?NextU:axis==1?NextV:NextW;
            foreach(var e in faces[axis].AsSpan(0,counts[axis]))
                v[e.I]=next[e.I]+P[e.I]-P[e.I+e.D];
        }
    }

    public double TransferInterior()
    {
        Array.Clear(Heat);
        Array.Clear(Mass);
        double div=0;
        foreach(int i in Cells)
        {
            double err=U[i]-U[i-1]+V[i]-V[i-Row]+W[i]-W[i-Plane];
            div=Math.Max(div,Math.Abs(err)/h);
            double outgoing=Math.Max(U[i],0)+Math.Max(0,-U[i-1])+Math.Max(V[i],0)+Math.Max(0,-V[i-Row])
                +Math.Max(W[i],0)+Math.Max(0,-W[i-Plane]);
            if(!(dt/h*(outgoing+6*.01/h)<1)) throw new InvalidDataException("scalar stability");
        }
        for(int axis=0;axis<3;axis++)
        {
            var v=axis==0?U:axis==1?V:W;
            foreach(var e in faces[axis].AsSpan(0,counts[axis]))
            {
                if(e.Door) continue;
                int i=e.I,j=i+e.D,k=v[i]>0?i:j;
                double temp=dt/h*(v[i]*T[k]+.01/h*(T[i]-T[j])),mass=dt/h*v[i]*M[k];
                Heat[i]-=temp; Heat[j]+=temp;
                Mass[i]-=mass; Mass[j]+=mass;
            }
        }
        return div;
    }

    public void Apply()
    {
        foreach(int i in Cells)
        {
            T[i]+=Heat[i];
            M[i]+=Mass[i];
            if(!(T[i]>=-1e-10 && M[i]>=-1e-10)) throw new InvalidDataException("inventory");
        }
    }
}
