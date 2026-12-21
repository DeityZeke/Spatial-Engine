// Passive prescribed motion on a closed X,Z rectangle. No pressure, heat source or moisture owner.
// Positive-face Courant numbers must refer to one common interval. Replacement is atomic to this owner.
enum Pass { Independent, Shared, Prepared, Grouped }
sealed class Passive
{
    readonly record struct Face(int I,int J,double Fraction);
    readonly int x,z;
    double[] east=[],up=[];
    readonly double[][] values,delta;
    Face[]? faces;
    public long StateBytes=>8L*x*z*(2+values.Length);
    public long ScratchBytes=>8L*x*z*values.Length;
    public long PreparedBytes=>16L*(faces?.Length??0);
    public int Preparations { get; private set; }
    public ReadOnlySpan<double> Field(int k)=>values[k];
    public (double East,double Up) Read(int i)=> (east[i],up[i]);

    public Passive(int width,int height,double[][] initial,double[] u,double[] w)
    {
        if(width<=0||height<=0||initial.Length is <1 or >8)throw new ArgumentException();
        x=width;z=height;
        values=new double[initial.Length][];delta=new double[initial.Length][];
        for(int k=0;k<values.Length;k++)
        {
            if(initial[k].Length!=checked(x*z)||!initial[k].All(double.IsFinite))throw new ArgumentException();
            values[k]=[..initial[k]];delta[k]=new double[x*z];
        }
        Supply(u,w);
    }
    public void Supply(ReadOnlySpan<double> u,ReadOnlySpan<double> w)
    {
        if(u.Length!=x*z||w.Length!=x*z)throw new ArgumentException();
        for(int i=0;i<u.Length;i++)
        {
            double r=u[i],t=w[i],l=i<z?0:u[i-z],b=i%z==0?0:w[i-1];
            if(i>=u.Length-z&&r!=0||i%z==z-1&&t!=0||!double.IsFinite(r+t)
                ||Abs(r-l+t-b)>1e-12||Max(0,r)+Max(0,-l)+Max(0,t)+Max(0,-b)>.85)
                throw new ArgumentException("Invalid boundary, divergence or CFL");
        }
        east=u.ToArray();up=w.ToArray();faces=null;
    }
    public void Prepare()
    {
        if(faces!=null)return;
        int count=0;
        for(int i=0;i<east.Length;i++){if(east[i]!=0)count++;if(up[i]!=0)count++;}
        faces=new Face[count];int index=0;
        for(int i=0;i<east.Length;i++)
        {
            if(east[i]!=0)faces[index++]=new(i,i+z,east[i]);
            if(up[i]!=0)faces[index++]=new(i,i+1,up[i]);
        }
        Preparations++;
    }
    void All(int i,int j,double f)
    {
        for(int k=0;k<values.Length;k++)PairFlux.Move(values[k],delta[k],i,j,f);
    }
    public void Advance(Pass pass)
    {
        foreach(var d in delta)Array.Clear(d);
        switch(pass)
        {
            case Pass.Independent:
                for(int k=0;k<values.Length;k++)
                {
                    var v=values[k];var d=delta[k];
                    for(int i=0;i<east.Length;i++)
                    {
                        if(east[i]!=0)PairFlux.Move(v,d,i,i+z,east[i]);
                        if(up[i]!=0)PairFlux.Move(v,d,i,i+1,up[i]);
                    }
                }
                break;
            case Pass.Shared:
                for(int i=0;i<east.Length;i++)
                {
                    if(east[i]!=0)All(i,i+z,east[i]);
                    if(up[i]!=0)All(i,i+1,up[i]);
                }
                break;
            case Pass.Prepared:
                Prepare();
                for(int k=0;k<values.Length;k++)
                    foreach(var f in faces!)PairFlux.Move(values[k],delta[k],f.I,f.J,f.Fraction);
                break;
            case Pass.Grouped:
                Prepare();
                foreach(var f in faces!)All(f.I,f.J,f.Fraction);
                break;
            default:throw new ArgumentException();
        }
        for(int k=0;k<values.Length;k++)
        {
            var v=values[k];var d=delta[k];
            for(int i=0;i<v.Length;i++)v[i]+=d[i];
        }
    }
}
