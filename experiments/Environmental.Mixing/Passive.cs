sealed partial class Slice
{
    // Prescribed transverse velocity is constant in its own direction, so
    // both face averages reduce to identity. Use the real incoming tendency.
    internal void Line(bool east,double courant,int steps,bool momentum,bool mix)
    {
        Ledger l=new();
        int stride=east?Z:1;
        double dt=courant*(east?Dx:Dz);
        for(int j=0;j<steps;j++)
        {
            Array.Clear(delta);Array.Clear(du);Array.Clear(dw);
            if(momentum)T.CopyTo(u,0);
            for(int i=0;i<N;i++)if(east?East(i):Up(i))
            {
                if(momentum)Momentum(i,i+stride,courant);
                else Move(T,delta,i,i+stride,courant);
            }
            for(int i=0;i<N;i++)T[i]+=momentum?du[i]:delta[i];
            if(mix)Diffuse(T,Field.Thermal,dt,ref l);
        }
    }
}
static partial class Program
{
    static void Passive(string dir)
    {
        using var line=File.CreateText(dir+"/line.csv");
        line.WriteLine("axis,field,pitch,courant,K,travel,expected,measured");
        foreach(int h in new[]{150,75})
        foreach(bool east in new[]{true,false})
        foreach(bool momentum in new[]{true,false})
        foreach(double c in new[]{.1,.4})
        foreach(int k in new[]{0,25})
        {
            var a=new Slice(new("line",Dx:h,Dz:h,Width:east?128*h:4*h,Lid:east?4*h:128*h,Slope:0),false);
            int Index(int i)=>east?i/a.Z:i%a.Z;
            for(int i=0;i<a.N;i++)if(Index(i)==40)a.T[i]=1;
            double travel=30*h*c;
            a.Line(east,c,30,momentum,k>0);
            double variance=0,first=0;
            for(int i=0;i<a.N;i++)
            {
                double x=(Index(i)-40)*h-travel;
                variance+=a.T[i]*x*x;first+=a.T[i]*x;
            }
            double measured=variance/4/(2*travel),expected=k+h*(1-c)/2;
            Require(Abs(a.T.Sum()-4)<1e-10&&Abs(first)<1e-8&&Abs(measured-expected)<1e-7,"translation");
            line.WriteLine($"{(east?"x":"z")},{(momentum?"momentum":"scalar")},{h},{c},{k},{travel},{expected},{measured}");
        }
        using var tagFrames=File.CreateText(dir+"/marker.tmp");
        using var marker=File.CreateText(dir+"/marker.csv");
        marker.WriteLine("mode,slope,dx,t,inventory,inside,above600,above1200,peak,meanZ,rmsX,risingAir,markedRising,up600,down600,insideSeconds");
        foreach(int mode in new[]{0,1,2,3})
        foreach(int slope in new[]{0,3,9})
        foreach(bool fine in new[]{false,true})
        {
            var s=new Case("tag",Mode:mode,Slope:slope,Dx:fine?187.5:375,Dz:fine?75:150);
            var a=new Slice(s,true);
            var b=new Slice(s,true);
            var tag=new double[a.N];
            var delta=new double[a.N];
            double up=0,down=0,residence=0,area=a.Dx*a.Dz;
            bool Inside(int i)=>i%a.Z<a.Layers&&a.Input[i/a.Z]>0;
            for(int i=0;i<a.N;i++)if(Inside(i))tag[i]=a.Input[i/a.Z]/s.Flux;
            for(int t=0;t<=7200;t+=300)
            {
                while(a.Time<t)
                {
                    double prior=a.Time;
                    a.Step(t-prior);double dt=a.Time-prior;
                    Array.Clear(delta);
                    for(int i=0;i<a.N;i++)
                    {
                        if(Inside(i))residence+=dt*tag[i]*area/450000;
                        if(a.U[i]!=0)Slice.Move(tag,delta,i,i+a.Z,a.U[i]*dt/a.Dx);
                        if(a.W[i]==0)continue;
                        Slice.Move(tag,delta,i,i+1,a.W[i]*dt/a.Dz);
                        if((i%a.Z+1)*a.Dz==600)
                        {
                            if(a.W[i]>0)up+=a.W[i]*tag[i]*a.Dx*dt;
                            else down-=a.W[i]*tag[i+1]*a.Dx*dt;
                        }
                    }
                    for(int i=0;i<a.N;i++)tag[i]+=delta[i];
                }
                b.Advance(t);
                Require(Gap(a.Publish(),b.Publish())==0,"passive");
                double inside=0,z6=0,z12=0,mean=0,xx=0,rise=0,marked=0;
                for(int i=0;i<a.N;i++)
                {
                    double q=area*tag[i],z=(i%a.Z+.5)*a.Dz;
                    if(Inside(i))inside+=q;
                    if(z>=600)z6+=q;
                    if(z>=1200)z12+=q;
                    if(a.W[i]>.01){rise+=area;marked+=q;}
                    mean+=z*q;xx+=Pow(a.Local(i/a.Z),2)*q;
                }
                Require(Abs(tag.Sum()*area-450000)<1e-5&&Abs(z6-up+down)<1e-5&&tag.Min()>=-1e-12&&tag.Max()<=1+1e-10,"marker");
                if(t<=3600||t is 5400 or 7200)
                {
                    var id=(slope==3?(fine?"Both":"Pulse"):(slope==0?"Neutral":"Stable")+(fine?"Both":""));
                    using var bytes=new MemoryStream();
                    using(var writer=new BinaryWriter(new System.IO.Compression.GZipStream(bytes,System.IO.Compression.CompressionLevel.Fastest,true)))
                        foreach(double value in tag)writer.Write((float)value);
                    tagFrames.WriteLine($"C{mode}-{id}/{t},{Convert.ToBase64String(bytes.ToArray())}");
                }
                marker.WriteLine($"{mode},{slope},{s.Dx},{t},{tag.Sum()*area},{inside},{z6},{z12},{tag.Max()},{mean/450000},{Sqrt(xx/450000)},{rise},{marked},{up},{down},{residence}");
            }
        }
        Console.WriteLine("PASS prescribed shifts and 24 passive continuations");
    }
}
