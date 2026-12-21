record Widths(double MaxW,double P99,int Cells,double Whole,double? Half,double? Center,double? Rms,
    double? W50,double? W90,double? Equivalent,double Q,double Down,int Regions,string Runs,double Above01,double Above10)
{
    public const string Header="maxW,p99,cells,whole,half,center,rms,w50,w90,equivalent,q,down,regions,runs,above01,above10";
    public string Csv()=>$"{MaxW},{P99},{Cells},{Whole},{Half},{Center},{Rms},{W50},{W90},{Equivalent},{Q},{Down},{Regions},{Runs},{Above01},{Above10}";
    public static Widths Read(double[] w,double dx)
    {
        int n=w.Length,m=Array.IndexOf(w,w.Max());
        double peak=Max(w[m],0),sum=0,moment=0,down=0;
        double X(int i)=>(i+.5-n*.5)*dx;
        var runs=new List<double>();
        int count=0;
        for(int i=0;i<n;i++)
        {
            double f=Max(w[i],0);
            sum+=f;moment+=f*X(i);down+=Max(-w[i],0);
            if(w[i]>.01)count++;
            else if(count>0){runs.Add(count*dx);count=0;}
        }
        if(count>0)runs.Add(count*dx);
        if(sum==0)return new(0,0,0,0,null,null,null,null,null,null,0,down*dx,0,"",0,0);
        double Percent(double fraction)
        {
            double target=sum*fraction;
            for(int i=0;i<n;i++)if(w[i]>0)
            {
                if(target<=w[i])return X(i)+dx*(target/w[i]-.5);
                target-=w[i];
            }
            throw new ArithmeticException("quantile");
        }
        double center=moment/sum,var=0,half=peak*.5;
        for(int i=0;i<n;i++)var+=Max(w[i],0)*Pow(X(i)-center,2);
        int l=m,r=m;
        while(l>0&&w[l-1]>=half)l--;
        while(r+1<n&&w[r+1]>=half)r++;
        double? crossing=l==0||r==n-1?null:dx*(r-l+(w[l]-half)/(w[l]-w[l-1])+(w[r]-half)/(w[r]-w[r+1]));
        double p99=Max(0,w.Order().ElementAt((int)Ceiling(.99*n)-1));
        return new(peak,p99,r-l+1,(r-l+1)*dx,crossing,center,Sqrt(var/sum),
            Percent(.75)-Percent(.25),Percent(.95)-Percent(.05),sum*dx/peak,sum*dx,down*dx,
            runs.Count,string.Join('|',runs),runs.Sum(),w.Count(q=>q>.1)*dx);
    }
    public static Widths At(Slice a,int z)=>Read(Enumerable.Range(0,a.X).Select(x=>a.W[x*a.Z+z]).ToArray(),a.Dx);

    public static void Check(TextWriter file)
    {
        static void CheckRow(double[] w,int cells,double half,double x,double rms,double w50,double w90,double eq,int runs)
        {
            var a=Read(w,1);
            if(a.Cells!=cells||a.Regions!=runs||a.Half==null||a.P99!=a.MaxW||
                Abs(a.Half.Value-half)>1e-10||Abs(a.Center!.Value-x)>1e-10||Abs(a.Rms!.Value-rms)>1e-10||
                Abs(a.W50!.Value-w50)>1e-10||Abs(a.W90!.Value-w90)>1e-10||Abs(a.Equivalent!.Value-eq)>1e-10)
                throw new InvalidDataException(a.ToString());
        }
        CheckRow([0,1,0],1,1,0,0,.5,.9,1,1);
        CheckRow([0,1,1,0],2,2,0,.5,1,1.8,2,1);
        CheckRow([0,1,1,1,0],3,3,0,Sqrt(2d/3),1.5,2.7,3,1);
        CheckRow([0,2,1,0],2,1.5,-1d/6,Sqrt(2d/9),.875,1.775,1.5,1);
        CheckRow([0,1,-2,1,0],1,2d/3,0,1,2,2.8,2,2);
        CheckRow([0,0,0,1,0],1,1,1,0,.5,.9,1,1);
        if(Read([1,0],1).Half!=null||Read([0,-1],1).Rms!=null||
           Read([.01,.1,.11],1) is not {Above01:2,Above10:1})throw new InvalidDataException();
        file.WriteLine("dx,offset,exact,"+Header);
        foreach(double dx in new[]{750,375,187.5,93.75,46.875})
        foreach(double shift in new[]{0,.25,.5})
        {
            var a=Read(Enumerable.Range(0,(int)(12000/dx)).Select(i=>Exp(-.5*Pow(((i+.5-shift)*dx-6000)/300,2))).ToArray(),dx);
            double exact=600*Sqrt(2*Log(2));
            file.WriteLine($"{dx},{shift*dx},{exact},{a.Csv()}");
            if(dx<50&&(!(Abs(a.Half!.Value-exact)<3)||Abs(a.Rms!.Value-300)>1e-6))
                throw new InvalidDataException(a.ToString());
        }
    }
}
