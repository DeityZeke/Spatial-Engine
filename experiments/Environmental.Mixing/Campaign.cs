using System.IO.Compression;
static partial class Program
{
    static readonly JsonSerializerOptions Options=new(){IncludeFields=true};
    static IEnumerable<(Case s,bool c)> Matrix(int mode,bool c)
    {
        Case p=new("Pulse",Mode:mode);
        bool detailed=mode==0||c&&mode==3;
        bool paired=mode==0||c;
        yield return (p,c);
        if(paired)
        {
            yield return (p with{Id="Coarse",Dx=750,Dz=300},c);
            yield return (p with{Id="Both",Dx=187.5,Dz=75},c);
            yield return (p with{Id="Fine",Dx=93.75,Dz=37.5},c);
            yield return (p with{Id="Wide",Patch=3000,Flux=100},c);
            foreach(string id in new[]{"Stable","Neutral"})
            {
                var b=p with{Id=id,Slope=id=="Stable"?9:0};
                yield return (b,c);
                if(detailed&&c)
                {
                    yield return (b with{Id=id+"Coarse",Dx=750,Dz=300},c);
                    yield return (b with{Id=id+"Both",Dx=187.5,Dz=75},c);
                    yield return (b with{Id=id+"Fine",Dx=93.75,Dz=37.5},c);
                }
            }
        }
        if(!detailed)yield break;
        foreach(var s in new Case[]{
            p with{Id="X750",Dx=750},p with{Id="X187",Dx=187.5},p with{Id="X93",Dx=93.75},
            p with{Id="Z300",Dz=300},p with{Id="Z75",Dz=75},p with{Id="Z37",Dz=37.5},
            p with{Id="Cell",Offset=187.5},p with{Id="Quarter",Offset=93.75},p with{Id="Mirror",Offset=-93.75},
            p with{Id="Odd",Width=24375,Extent=24375},p with{Id="Outer",Width=48000,Extent=48000},
            p with{Id="Step3",Dt=3},p with{Id="Fine3",Dt=3,Dx=93.75,Dz=37.5},
            p with{Id="High",Lid=3600},p with{Id="StableHigh",Lid=3600,Slope=9},
            p with{Id="Coast",Kind="coast",Hours=4,Flux=80},p with{Id="Unstable",Slope=-1}})
            yield return(s,c);
        if(c)foreach(int sign in new[]{-1,1})
            yield return(p with{Id=sign<0?"SeedL":"SeedR",Seed=sign*1e-5},c);
    }

    static void Run(string dir,bool mixed)
    {
        Directory.CreateDirectory(dir);
        using(var f=File.CreateText(dir+"/gaussian.csv"))Widths.Check(f);
        using var summary=File.CreateText(dir+"/summary.csv");
        using var planes=File.CreateText(dir+"/planes.csv");
        using var tracks=File.CreateText(dir+"/tracks.csv");
        using var initial=File.CreateText(dir+"/initial.csv");
        using var work=File.CreateText(dir+"/ledgers.jsonl");
        using var compare=File.CreateText(dir+"/restricted.csv");
        using var display=File.CreateText(dir+"/frames.tmp");
        summary.WriteLine("key,id,model,mode,dx,dz,dt,slope,seconds,steps,retries,peak,t,x,z,onset,reach,after,afterT,meanPeak,return,ke,q600,net600,q1200,net1200,heat600,anomaly600,gross600,input,heatError,workError,impulseError,div,pressure,cfl,wall,stop,"+Widths.Header);
        planes.WriteLine("key,t,z,type,"+Widths.Header);
        tracks.WriteLine("key,t,z,peak,sectionRms,sectionCenter,ke,tempMax,tempMin,netImpulseX,netImpulseZ,anomalyRmsX,asymW,q600Integral,heat600Integral");
        initial.WriteLine("key,x,flux,thetaFirst,accelSecond");
        compare.WriteLine("key,x,z,thetaMean,wFace");
        long start=GetTimestamp();
        foreach(int mode in mixed?new[]{1,2,3}:new[]{0})
        foreach(bool vertical in new[]{false,true})
        foreach(var (s,c) in Matrix(mode,vertical))
        {
            string model=c?"C":"B",key=$"{model}{mode}-{s.Id}",stop="";
            long clock=GetTimestamp();
            var a=new Slice(s,c,true);
            double integral=0;
            Widths? peak=null;
            var frames=new List<object>();
            bool show=s.Hours==2&&s.Width==24000&&s.Lid==1800&&s.Dt==6&&s.Seed==0&&s.Slope>=0;
            double[] first=new double[a.X];
            void Record()
            {
                int z=Array.IndexOf(a.W,a.W.Max())%a.Z;
                var strongest=Widths.At(a,z);
                planes.WriteLine($"{key},{a.Time},{(z+1)*a.Dz},strong,{strongest.Csv()}");
                foreach(int h in new[]{150,300,600,900,1200})if(h%a.Dz==0)
                    planes.WriteLine($"{key},{a.Time},{h},fixed,{Widths.At(a,(int)(h/a.Dz)-1).Csv()}");
                double x=0,xx=0,f=0,hx=0,hxx=0,hf=0,hi=0,lo=0,gap=0;
                for(int i=0;i<a.N;i++)
                {
                    double r=a.Local(i/a.Z),w=a.W[i],v=a.T[i]-a.Base(i%a.Z);
                    if(w>.01){x+=w*r;xx+=w*r*r;f+=w;}
                    hi=Max(hi,v);lo=Min(lo,v);
                    if(v>0){hx+=v*r;hxx+=v*r*r;hf+=v;}
                    gap=Max(gap,Abs(w-a.W[(a.X-1-i/a.Z)*a.Z+i%a.Z]));
                }
                double? Spread(double n,double u,double v)=>n==0?null:Sqrt(Max(0,v/n-Pow(u/n,2)));
                double? rms=Spread(f,x,xx),cx=f==0?null:x/f;
                tracks.WriteLine($"{key},{a.Time},{(z+1)*a.Dz},{strongest.MaxW},{rms},{cx},{a.KE},{hi},{lo},{a.Work.HorizontalImpulse},{a.Work.VerticalImpulse},{Spread(hf,hx,hxx)},{gap},{a.Lower.Rise},{a.Lower.NetHeat}");
                if(a.Time==1800&&s.Width==24000&&s.Lid==1800)
                {
                    int nx=(int)(750/a.Dx),nz=(int)(300/a.Dz);
                    for(int i=0;i<32;i++)for(int j=0;j<6;j++)
                    {
                        double v=0,w=0;
                        for(int k=0;k<nx;k++)
                        {
                            int b=(i*nx+k)*a.Z+j*nz;
                            for(int l=0;l<nz;l++)v+=a.T[b+l]-a.Base(j*nz+l);
                            w+=a.W[b+nz-1];
                        }
                        compare.WriteLine($"{key},{i},{j},{v/(nx*nz)},{w/nx}");
                    }
                }
                if(show&&(a.Time<=3600||a.Time is 5400 or 7200))
                    frames.Add(new{a.Time,z,strongest.MaxW,rms,a.KE,fields=Encode(a)});
            }
            try
            {
                Record();
                for(int t=300;t<=3600*s.Hours;t+=300)
                {
                    while(a.Time<t)
                    {
                        double prior=a.Time;
                        a.Step(t-prior);
                        double dt=a.Time-prior;
                        a.PeakCheck(dt);
                        if(a.PeakAt==a.Time)peak=Widths.At(a,(int)(a.PeakZ/a.Dz)-1);
                        integral+=dt*a.PriorMax;
                        if(a.Steps==1)for(int i=0;i<a.X;i++)first[i]=a.T[i*a.Z]-a.Base(0);
                        if(a.Steps==2)for(int i=0;i<a.X;i++)
                            initial.WriteLine($"{key},{a.Local(i)},{a.Input[i]},{first[i]},{a.W[i*a.Z]/dt}");
                    }
                    Record();
                    Require(GetElapsedTime(clock).TotalSeconds<898&&GetElapsedTime(start).TotalSeconds<1100,"budget");
                }
                if(!s.Coast)Require(Abs(a.External*s.Width-540e6)<1,"source "+key);
            }
            catch(ArithmeticException e){stop=e.Message.Replace(',',' ');}
            double wall=GetElapsedTime(clock).TotalSeconds;
            summary.WriteLine($"{key},{s.Id},{model},{mode},{s.Dx},{s.Dz},{s.Dt},{s.Slope},{a.Time},{a.Steps},{a.Retries},{a.Peak},{a.PeakAt},{a.PeakX},{a.PeakZ},{a.Onset},{a.Reach},{a.AfterPeak},{a.AfterTime},{integral/a.Time},{a.PeakReturn},{a.KE},{a.Lower.Rise/a.Time},{a.Lower.Net/a.Time},{a.Upper.Rise/a.Time},{a.Upper.Net/a.Time},{a.Lower.NetHeat/a.Time},{a.Lower.NetAnomaly/a.Time},{a.Lower.GrossHeat/a.Time},{a.External*s.Width},{a.PeakHeatError},{a.PeakEnergyError},{a.MaxImpulseError},{a.WorstDiv},{a.WorstPressure},{a.MaxCfl},{wall},{stop},{peak?.Csv()}");
            work.WriteLine(JsonSerializer.Serialize(new{key,a.Work,a.External,a.Lower,a.Upper,a.GrossWork,a.InternalHeat,a.InternalMix,a.Diff600,a.Diff1200,a.ViscousTicks,a.ThermalTicks,a.RetryTicks,a.HeatError,a.EnergyError,a.Active,a.Logical,Frequency,a.PredictTicks,a.SolveTicks,a.CorrectTicks,a.BoundaryTicks,a.TransportTicks,a.SurfaceTicks,a.AuditTicks},Options));
            if(show&&stop=="")display.WriteLine(JsonSerializer.Serialize(new{key,s,model,a.X,a.Z,a.Peak,a.PeakAt,a.PeakZ,peak,frames},Options));
            Console.WriteLine($"{key} {wall:F3}s {stop}");
            summary.Flush();
        }
    }
    static string Encode(Slice a)
    {
        using var bytes=new MemoryStream();
        using(var writer=new BinaryWriter(new GZipStream(bytes,CompressionLevel.Fastest,true)))
        {
            foreach(var field in new[]{a.U,a.W,a.T,a.P})
                for(int i=0;i<a.N;i++)writer.Write((float)(field==a.T?field[i]-a.Base(i%a.Z):field[i]));
        }
        return Convert.ToBase64String(bytes.ToArray());
    }
}
