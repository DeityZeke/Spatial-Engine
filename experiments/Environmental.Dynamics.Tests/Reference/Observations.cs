sealed class Marker
{
    readonly Slice a;
    readonly double[] delta;
    public readonly double[] Values;
    public readonly double Initial;
    public double Approach=-1,Contact=-1,Seconds,Top,TopW,Up,Down;
    double Area=>a.Dx*a.Dz;
    public Marker(Slice section)
    {
        a=section;Values=new double[a.N];delta=new double[a.N];
        for(int i=0;i<a.N;i++)if(i%a.Z<a.Layers)Values[i]=a.Input[i/a.Z]/a.S.Flux;
        Initial=Total;
    }
    public double Above(int h)=>Values.Where((_,i)=>i%a.Z*a.Dz>=h).Sum()*Area;
    public double Total=>Values.Sum()*Area;
    public double Inside=>Values.Where((_,i)=>i%a.Z<a.Layers&&a.Input[i/a.Z]>0).Sum()*Area;
    public double MeanZ=>Values.Select((v,i)=>v*(i%a.Z+.5)*a.Dz).Sum()*Area/Total;
    public double? Spread(int h)
    {
        double m=0,s=0,q=0;
        for(int i=0;i<a.N;i++)if(i%a.Z*a.Dz>=h)
        {
            double x=a.Local(i/a.Z);
            m+=Values[i];s+=x*Values[i];q+=x*x*Values[i];
        }
        return m<1e-10?null:Sqrt(Max(0,q/m-Pow(s/m,2)));
    }
    public void Move(double dt)
    {
        Array.Clear(delta);
        TopW=Top=0;
        for(int i=0;i<a.N;i++)
        {
            if(a.U[i]!=0)Slice.Move(Values,delta,i,i+a.Z,a.U[i]*dt/a.Dx);
            if(a.W[i]==0)continue;
            Slice.Move(Values,delta,i,i+1,a.W[i]*dt/a.Dz);
            if((i%a.Z+1)*a.Dz==600)
            {
                if(a.W[i]>0)Up+=a.W[i]*Values[i]*a.Dx*dt;
                else Down-=a.W[i]*Values[i+1]*a.Dx*dt;
            }
        }
        for(int i=0;i<a.N;i++)
        {
            Values[i]+=delta[i];
            if(i%a.Z*a.Dz<a.S.Lid-300)continue;
            Top+=Values[i]*Area;
            TopW=Max(TopW,a.W[i]);
        }
        if(TopW>.01&&Approach<0)Approach=a.Time;
        if(Top>=Initial*.01&&Contact<0)Contact=a.Time;
        Seconds+=Top/Initial*dt;
    }
}
static partial class Program
{
    static void Coast(Slice a,TextWriter log)
    {
        int sign=a.S.Mirror?-1:1;
        double half=a.S.Width*.5;
        double[] cuts=[-half,-half+1500,-1500,1500,half-1500,half];
        string[] names=["seaWall","sea","shore","land","landWall","whole"];
        for(int j=0;j<6;j++)
        {
            double left=j==5?-half:cuts[j],right=j==5?half:cuts[j+1];
            var w=new List<double>();var spans=new List<double>();var centers=new List<double>();
            double max=-1e8,min=1e8,xm=0,zm=0,high=0,low=0,conv=0,gradient=1e8,up=0,down=0;
            double lo=1e8,hi=-1e8;int cells=0,run=0;
            void Finish(int k)
            {
                if(run==0)return;
                spans.Add(run*a.Dx);centers.Add((k-run*.5)*a.Dx-half);run=0;
            }
            for(int k=0;k<a.X;k++)
            {
                int x=sign>0?k:a.X-1-k;
                double r=sign*a.Local(x);
                if(r<left||r>=right){Finish(k);continue;}
                cells++;
                for(int z=0;z<a.Z;z++)
                {
                    int i=x*a.Z+z;
                    double v=a.W[i],u=sign*.5*(a.U[i]+a.Left(a.U,i)),q=a.T[i]-a.Base(z);
                    if(z<a.Layers){low+=u;conv-=(a.U[i]-a.Left(a.U,i))/a.Dx;}
                    else high+=u;
                    if(a.Up(i))
                    {
                        w.Add(v);min=Min(min,v);
                        if(v>max){max=v;xm=r;zm=(z+1)*a.Dz;}
                        gradient=Min(gradient,(a.T[i+1]-a.T[i])/a.Dz);
                    }
                    lo=Min(lo,q);hi=Max(hi,q);
                    if((z+1)*a.Dz==600)
                    {
                        up+=Max(0,v)*a.Dx;down+=Max(0,-v)*a.Dx;
                        if(v>.01)run++;else Finish(k);
                    }
                }
            }
            Finish(a.X);w.Sort();
            double? spacing=centers.Count<2?null:(centers[^1]-centers[0])/(centers.Count-1);
            log.WriteLine($"{a.S.Id},{a.Time},{names[j]},{low/cells/a.Layers},{high/cells/(a.Z-a.Layers)},{conv/cells/a.Layers},{max},{w[w.Count/2]},{w[(int)(.95*w.Count)]},{min},{xm},{zm},{half-Abs(xm)},{lo},{hi},{gradient},{up},{down},{spans.Count},{string.Join('|',spans)},{spacing}");
        }
    }
}
