using System.IO.Compression;
static partial class Program
{
    static readonly JsonSerializerOptions Fields=new(){IncludeFields=true};
    static IEnumerable<(Case s,bool c)> Campaign()
    {
        static Case Make(string name,int level,int t,int mode,string extra="",double k=25)
        {
            double f=Pow(2,1-level);
            string key=$"{name}{level}-T{t}M{mode}"+extra;
            return new(key,name=="Sea"?"coast":"pulse",375*f,150*f,name=="Tall"?3600:1800,
                Slope:name is "N" or "Tall"?0:name=="S"?9:3,Hours:name=="Sea"?4:2,
                Flux:name=="Sea"?80:200,Mode:mode,Method:t,Coefficient:k);
        }
        foreach(int t in new[]{0,1,2})
        {
            foreach(int l in new[]{1,2,3})
            foreach(int m in new[]{3,1,0})yield return(Make("O",l,t,m),true);
            yield return(Make("O",0,t,3),true);
            yield return(Make("O",1,t,2),true);
            foreach(string id in new[]{"X","Z","Half","Quarter","Dt"})
            {
                var p=Make("O",1,t,3,id);
                yield return(id switch{
                    "X"=>p with{Dx=187.5},"Z"=>p with{Dz=75},"Half"=>p with{Offset=187.5},
                    "Quarter"=>p with{Offset=93.75},_=>p with{Dt=3}},true);
            }
            yield return(Make("O",3,t,3,"Dt") with{Dt=3},true);
        }
        foreach(int m in new[]{0,3})yield return(Make("O",1,0,m,"B"),false);
        foreach(string id in new[]{"N","Tall","S"})
        foreach(int t in new[]{0,1,2})
        foreach(int l in new[]{1,2,3})yield return(Make(id,l,t,3),true);
        foreach(int m in new[]{0,1,2})yield return(Make("N",1,0,m),true);
        foreach(int m in new[]{0,1,2,3})
        {
            yield return(Make("Sea",1,0,m),true);
            if(m is 1 or 2)continue;
            yield return(Make("Sea",2,0,m),true);
            yield return(Make("Sea",1,0,m,"Mirror") with{Mirror=true},true);
            yield return(Make("Sea",1,0,m,"Seed") with{Seed=1e-5},true);
            foreach(bool fix in new[]{false,true})
                yield return(Make("Sea",1,0,m,fix?"Fixed":"Wide") with{Width=48000,Extent=48000,FixedLand=fix},true);
            foreach(int t in new[]{1,2})
            foreach(int l in new[]{1,2})yield return(Make("Sea",l,t,m),true);
        }
        foreach(string name in new[]{"O","N","Sea"})
        foreach(double k in new[]{6.25,50,100})
        foreach(int m in new[]{1,2,3})yield return(Make(name,1,0,m,"K"+k,k),true);
    }

    static string Encode(Slice a,double[]? tag=null)
    {
        using var bytes=new MemoryStream();
        using(var w=new BinaryWriter(new GZipStream(bytes,CompressionLevel.Fastest,true)))
        {
            for(int i=0;i<a.N;i++)w.Write((float)(a.T[i]-a.Base(i%a.Z)));
            foreach(var f in new[]{a.U,a.W,a.P,tag})if(f!=null)foreach(double value in f)w.Write((float)value);
        }
        return Convert.ToBase64String(bytes.ToArray());
    }
    sealed class Output(string dir):IDisposable
    {
        public readonly StreamWriter Results=File.CreateText(dir+"/results.csv"),Planes=File.CreateText(dir+"/planes.csv"),
            Regions=File.CreateText(dir+"/regions.csv"),Tracks=File.CreateText(dir+"/tracks.csv"),
            Work=File.CreateText(dir+"/ledgers.jsonl"),Frames=File.CreateText(dir+"/frames.tmp"),
            Samples=File.CreateText(dir+"/restricted.csv");
        public void Dispose(){foreach(var f in new[]{Results,Planes,Regions,Tracks,Work,Frames,Samples})f.Dispose();}
    }
    static void Run(string dir)
    {
        var cases=Campaign().ToArray();
        Require(cases.Length<=150&&cases.Select(v=>v.s.Id).Distinct().Count()==cases.Length,"matrix");
        using var o=new Output(dir);
        o.Results.WriteLine("key,model,dx,dz,lid,width,slope,method,mode,k,dt,steps,retries,seconds,input,peak,at,x,z,reach,after,afterT,meanW,pressureAt,approachAt,tagAt,tagSeconds,pre,post,maxTopTag,peakReturn,ke,wall,stop,"+Widths.Header);
        o.Planes.WriteLine("key,t,h,rise,sink,net,bg,anomaly,correction,diffusion,total,grossDonor,above,below,errAbove,errBelow,intervalW,tagAbove,"+Widths.Header);
        o.Regions.WriteLine("key,t,zone,lowU,upperU,converge,maxW,p50W,p95W,minW,peakX,peakZ,wallDistance,thetaMin,thetaMax,minGradient,q600,down600,runs600,widths600,spacing600");
        o.Tracks.WriteLine("key,t,maxW,minW,x,z,ke,pressureRange,topW,topHeat,topTag,topSpread,topU,returnU,lowU,tagMass,tagMax,tagMeanZ,tagRmsX,tagTopSeconds,heatResidual,workResidual,cumulativeInput,tagInSource,tagUp600,tagDown600");
        o.Samples.WriteLine("key,x,z,theta");
        long start=GetTimestamp();
        foreach(var (s,c) in cases)
        {
            Require(GetElapsedTime(start).TotalSeconds<3150,"campaign limit");
            RunOne(s,c,o);
            o.Results.Flush();o.Work.Flush();
        }
        Console.WriteLine($"cases={cases.Length} wall={GetElapsedTime(start).TotalSeconds}");
    }
    static void RunOne(Case s,bool vertical,Output o)
    {
        long start=GetTimestamp();
        var a=new Slice(s,vertical,true);
        var tag=new Marker(a);
        var frames=new List<object>();
        var old=new double[3];
        double area=a.Dx*a.Dz,unit=Slice.Rho*Slice.Cp*area;
        double Inventory(int h,bool upper)
        {
            double v=0;
            for(int i=0;i<a.N;i++)if(((i%a.Z)*a.Dz>=h)==upper)v+=a.T[i]-a.Base(i%a.Z);
            return v*unit;
        }
        int[] heights=[300,600,1200];
        var up=heights.Select(h=>Inventory(h,true)).ToArray();
        var down=heights.Select(h=>Inventory(h,false)).ToArray();
        double pressure=-1,pre=0,post=0,integral=0,peakTop=0;
        Widths? peak=null;
        string stop="";
        bool show=s.Id is "O1-T0M3" or "O1-T1M3" or "O1-T2M3" or "O2-T0M3" or "O2-T2M3" or "O1-T0M0"
            or "S1-T2M3" or "S1-T0M3" or "N1-T0M3" or "Tall1-T0M3" or "N2-T0M3" or "Tall2-T0M3"
            or "Sea1-T0M0" or "Sea1-T0M3" or "Sea1-T2M0" or "Sea1-T0M0Fixed" or "Sea1-T0M3K6.25"
            or "O1-T0M3K6.25" or "O1-T0M3K100";
        void Record()
        {
            int m=Array.IndexOf(a.W,a.W.Max());
            double topU=0,lowU=0,ret=0;
            for(int i=0;i<a.N;i++)
            {
                double u=Abs(a.U[i]),h=(i%a.Z)*a.Dz;
                if(h>=s.Lid-300)topU=Max(topU,u);
                if(h<300)lowU=Max(lowU,u);
                if(h>=300&&i/a.Z==a.X/2+(int)(750/a.Dx)-1)ret=Max(ret,a.U[i]);
            }
            o.Tracks.WriteLine($"{s.Id},{a.Time},{a.W[m]},{a.W.Min()},{a.Local(m/a.Z)},{(m%a.Z+1)*a.Dz},{a.KE},{a.P.Max()-a.P.Min()},{tag.TopW},{Inventory(s.Lid-300,true)},{tag.Top},{tag.Spread(s.Lid-300)},{topU},{ret},{lowU},{tag.Total},{tag.Values.Max()},{tag.MeanZ},{tag.Spread(0)},{tag.Seconds},{a.HeatError},{a.EnergyError},{a.External*s.Width},{tag.Inside},{tag.Up},{tag.Down}");
            Require(Abs(tag.Total-tag.Initial)<.001&&Abs(tag.Above(600)-tag.Up+tag.Down)<.001&&tag.Values.Min()>=-1e-10&&tag.Values.Max()<=1+1e-9,"tag "+s.Id);
            for(int j=0;j<3;j++)
            {
                int h=heights[j];
                Plane p=j==0?a.LowPlane:j==1?a.Lower:a.Upper;
                double diff=j==0?a.Diff300:j==1?a.Diff600:a.Diff1200,cor=j==0?a.C300:j==1?a.C600:a.C1200;
                double total=p.NetHeat+diff+cor,above=Inventory(h,true)-up[j],below=Inventory(h,false)-down[j];
                double err1=above-total,err2=below+total-a.External*s.Width;
                o.Planes.WriteLine($"{s.Id},{a.Time},{h},{p.Rise},{p.Sink},{p.Net},{p.NetHeat-p.NetAnomaly},{p.NetAnomaly},{cor},{diff},{total},{p.GrossHeat},{above},{below},{err1},{err2},{(total-old[j])/300},{tag.Above(h)},{Widths.At(a,(int)(h/a.Dz)-1).Csv()}");
                old[j]=total;
                if(!(Max(Abs(err1),Abs(err2))<=s.Width*(.001+1e-8*a.GrossInput)))throw new ArithmeticException($"slab {err1} {err2}");
            }
            if(s.Coast)Coast(a,o.Regions);
            if(a.Time==1800&&s.Id.StartsWith("O"))
            {
                int nx=(int)(750/a.Dx),nz=(int)(300/a.Dz);
                for(int x=0;x<a.X;x+=nx)for(int z=0;z<a.Z;z+=nz)
                {
                    double sum=0;
                    for(int i=x;i<x+nx;i++)for(int j=z;j<z+nz;j++)sum+=a.T[i*a.Z+j]-a.Base(j);
                    o.Samples.WriteLine($"{s.Id},{x/nx},{z/nz},{sum/(nx*nz)}");
                }
            }
            if(show)frames.Add(new{t=a.Time,fields=Encode(a,tag.Values)});
        }
        try
        {
            Record();
            for(int t=300;t<=3600*s.Hours;t+=300)
            {
                while(a.Time<t)
                {
                    double last=a.Time;
                    a.Step(t-last);double dt=a.Time-last;
                    a.PeakCheck(dt);tag.Move(dt);
                    if(pressure<0&&a.P.Max()-a.P.Min()>1e-9)pressure=a.Time;
                    if(a.PeakAt==a.Time)peak=Widths.At(a,(int)(a.PeakZ/a.Dz)-1);
                    if(tag.Contact<0)pre=Max(pre,a.PriorMax);else post=Max(post,a.PriorMax);
                    peakTop=Max(peakTop,tag.Top);integral+=a.PriorMax*dt;
                }
                Record();
                if(GetElapsedTime(start).TotalSeconds>890)throw new ArithmeticException("time");
            }
            double expected=s.Coast?80d*7200*(s.FixedLand?12000:s.Width/2):540e6;
            Require(Abs(a.External*s.Width-expected)<1,"forcing");
        }
        catch(ArithmeticException ex){stop=ex.Message.Replace(',',' ');}
        double wall=GetElapsedTime(start).TotalSeconds;
        o.Results.WriteLine($"{s.Id},{(vertical?"C":"B")},{s.Dx},{s.Dz},{s.Lid},{s.Width},{s.Slope},{s.Method},{s.Mode},{s.Coefficient},{s.Dt},{a.Steps},{a.Retries},{a.Time},{a.External*s.Width},{a.Peak},{a.PeakAt},{a.PeakX},{a.PeakZ},{a.Reach},{a.AfterPeak},{a.AfterTime},{integral/a.Time},{pressure},{tag.Approach},{tag.Contact},{tag.Seconds},{pre},{post},{peakTop},{a.PeakReturn},{a.KE},{wall},{stop},{peak?.Csv()}");
        o.Work.WriteLine(JsonSerializer.Serialize(new{s,vertical,a.Work,a.GrossWork,a.External,a.InternalHeat,a.InternalMix,a.GrossCorrection,a.C300,a.C600,a.C1200,a.Diff300,a.Diff600,a.Diff1200,a.LowPlane,a.Lower,a.Upper,a.PeakHeatError,a.PeakEnergyError,a.MaxImpulseError,a.WorstDiv,a.WorstPressure,a.MaxCfl,a.Proposals,a.Limited,a.Blocked,a.Active,a.Logical,a.ExtraBytes,a.FactorBytes,Frequency,a.PredictTicks,a.SolveTicks,a.CorrectTicks,a.BoundaryTicks,a.TransportTicks,a.BuildTicks,a.ApplyTicks,a.SurfaceTicks,a.AuditTicks,a.ViscousTicks,a.ThermalTicks,a.RetryTicks,stop},Fields));
        if(show&&stop=="")o.Frames.WriteLine(JsonSerializer.Serialize(new{s,a.X,a.Z,a.Input,frames}));
        Console.WriteLine($"{s.Id} {a.Time} {wall:F3} {stop}");
    }
}
