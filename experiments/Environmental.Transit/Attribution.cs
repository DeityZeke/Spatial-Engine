using System.Globalization;
using System.Numerics;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

static partial class Transit
{
    static string root="";
    static StreamWriter Csv(string name,string header)
    {
        var log=File.CreateText(Path.Combine(root,name+".csv"));log.WriteLine(header);return log;
    }
    internal static void Require(bool ok,string message)
    {
        if(!ok)throw new InvalidDataException(message);
    }
    internal static void Close(double actual,double expected,string what,double epsilon=1e-8)
        =>Require(Abs(actual-expected)<=epsilon*Max(1,Abs(expected)),what);
    static double Us(long ticks)=>ticks*1e6/Frequency;
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        root=args[0];Directory.CreateDirectory(root);
        using var timer=new Timer(_=>Environment.FailFast("worker limit"),null,300000,Timeout.Infinite);
        switch(args[1])
        {
            case "time":Timings(int.Parse(args[2]));break;
            case "persistence":Bridge();Journey();History();Chain();break;
            case "canonical":EnvironmentCases(false);break;case "held":EnvironmentCases(true);break;case "duct":Duct();break;case "attribute":Attribute();break;
            default:throw new ArgumentException(args[1]);
        }
    }

    // Positive inflow into B by individual quarter-metre doorway faces split vertically.
    static double[] Incoming(Trial m,double[] previous)
    {
        double[] faces=new double[64];
        int span=2*m.Width;
        for(int z=0;z<span;z++)
        for(int y=0;y<8;y++)
        {
            if(m.Grid?.a is {} a)
            {
                int j=a.At(11,y,z+2);
                faces[z*16+2*y]=faces[z*16+2*y+1]=Max(a.U[j],0)*.2*previous[j];
            }
            else
            {
                double q=m.Small!.Field.Door;
                if((y>=4)==(q>0))
                {
                    // Two half-row samples exactly integrate the band crossing at 1.875 m.
                    for(int half=0;half<2;half++)
                    {
                        int band=(2*y+half)/5;
                        faces[z*16+2*y+half]+=Abs(q)*.1/8/span*previous[4+band]/m.Small.Volume;
                    }
                }
            }
        }
        Close(faces.Sum(),m.Flux.SmokeAB,"door reconstruction");
        return faces;
    }

    // Replay the detailed B velocity field with externally supplied passive inflow.
    // The other room of this diagnostic block remains empty.
    sealed class NumericalB
    {
        readonly Block block=new(24,10,8,.25,.1);
        int last=-1;
        public double LowReturn;
        public (double mass,double lower,double returned) Step(Trial m,double[] input)
        {
            var a=m.Grid!.a;
            if(last!=m.Width)block.Configure(0,12,2*(last=m.Width));
            a.U.CopyTo(block.U,0);a.V.CopyTo(block.V,0);a.W.CopyTo(block.W,0);
            block.TransferInterior();LowReturn=0;
            double returned=0;
            for(int z=0;z<4;z++)
            for(int y=0;y<8;y++)
            {
                int j=a.At(12,y,z+2);
                double back=Max(0,-a.U[j-1])*.4*block.M[j];
                if(y<5)LowReturn+=back;
                block.Mass[j]+=input[z*16+2*y]+input[z*16+2*y+1]-back;returned+=back;
            }
            block.Apply();
            double mass=0,lower=0;
            for(int z=0;z<8;z++)
            for(int y=0;y<10;y++)
            for(int x=12;x<24;x++)
            {
                double v=block.M[a.At(x,y,z)];
                mass+=v;if(y<5)lower+=v;
            }
            return (mass,lower,returned);
        }
    }

    // Replay B alone. Keep identical internal motion and outgoing coefficients.
    sealed class SectionB
    {
        readonly double[] mass=new double[8],delta=new double[8];
        public (double mass,double lower,double returned) Step(Sections s,double[] temp,double[] input,bool mix,bool advect)
        {
            Array.Clear(delta);
            var v=s.Field;
            double returned=0;
            void Link(int i,int j,double rate,double entrainment)
            {
                double q=.1/s.Volume*((advect?rate*mass[rate>=0?i:j]:0)+(mix?entrainment:0)*(mass[i]-mass[j]));
                delta[i]-=q;delta[j]+=q;
            }
            for(int x=0;x<2;x++)
            for(int y=0;y<4;y++)
            {
                int i=x*4+y;
                double hi=(y+1)*.625;
                if(y<3) Link(i,i+1,v.Corner(x+3,hi)-v.Corner(x+2,hi),
                    .42*Sqrt(2*9.81*.625*Max(0,temp[8+i]-temp[9+i])/293.15));
                if(x==0)Link(i,i+4,v.Corner(3,y*.625)-v.Corner(3,hi),0);
            }
            for(int h=0;h<16;h++)
            {
                int j=h/5;
                double back=Max(0,h<8?v.Door:-v.Door)*.1/8*mass[j]/s.Volume;
                returned+=back;delta[j]-=back;
                for(int z=0;z<4;z++)delta[j]+=input[z*16+h];
            }
            for(int i=0;i<8;i++)
            {
                mass[i]+=delta[i];Require(mass[i]>=-1e-10,"isolated mass");
            }
            return (mass.Sum(),mass[0]+mass[1]+mass[4]+mass[5],returned);
        }
    }

    static readonly string[] zones=["Source","Rise","UpperA","Approach","UpperB","FarB","Descent","LowerB","Return","AllB"];
    static readonly double[] volumes=[1.875,3.75,7.5,3.75,7.5,7.5,3.75,7.5,3.75,15];
    // Integrate the native piecewise densities over aligned boxes. No trilinear blur.
    static double[] Zones(Trial m)
    {
        var a=m.Grid?.a;
        var r=new double[10];
        for(int x=0;x<24;x++)
        for(int h=0;h<20;h++)
        {
            double v=0;
            if(a!=null)for(int z=0;z<8;z++)v+=.5*a.M[a.At(x,h/2,z)];
            else if(x>=12 && m.Local?.Air is {} patch)
                for(int z=0;z<8;z++)v+=.5*patch.M[patch.At(x-12,h/2,z)];
            else if(m.Small is {} small)v=small.Mass[4*(x/6)+h/5]/30;
            else v=m.Band(4*(x/6)+h/5).C*.25*.125*2;
            if(x<6&&h<5)r[0]+=v;
            if(x<6&&h>=5&&h<15)r[1]+=v;
            if(x<12&&h>=10)r[2]+=v;
            if(x>=6&&x<12&&h>=10)r[3]+=v;
            if(x>=12&&h>=10)r[4]+=v;
            if(x>=18)r[5]+=v;
            if(x>=18&&h>=5&&h<15)r[6]+=v;
            if(x>=12&&h<10)r[7]+=v;
            if(x>=12&&x<18&&h<10)r[8]+=v;
            if(x>=12)r[9]+=v;
        }
        return r;
    }
    static double First(double[] a,double value)
    {
        int index=Array.FindIndex(a,x=>x>=value);
        return index<0?0:(index+1)*.1;
    }
    static void Describe(StreamWriter log,string mode,string zone,double volume,double[] a)
    {
        double peak=a.Max();
        double At(double f)=>peak==0?0:First(a,peak*f);
        log.WriteLine($"{mode},{zone},{First(a,1e-8)},{First(a,.01)},{First(a,.1)},{First(a,.5)},{At(.1)},{At(.5)},{At(.9)},{peak},{peak/volume},{a.Sum()*.1/volume},{a[^1]}");
    }

    static void Attribute()
    {
        using var profile=Csv("regions","model,zone,detect,hundredth,tenth,half,p10,p50,p90,peak,peakC,dose,final");
        using var flux=Csv("door","time,receiver,input,width,total,lower,incoming,directLow,back,internal,volumeAB,volumeBA,heat,velocity");
        using var history=Csv("zones","model,time,"+string.Join(',',zones));
        using var paths=Csv("isolation","receiver,input,first,lower,low01,low05,entryAtLower,otherNet,entry70,other70,low70,inTotal,returned");
        var scene=new Scene("original");
        var models=Enum.GetValues<Kind>().Select(k=>new Trial(k,scene)).ToArray();
        Trial grid=models[0],feature=models[3];
        var all=models.Select(_=>zones.Select(_=>new double[scene.Steps]).ToArray()).ToArray();
        string[] modes=["Tuned","Feature","TunedTotal","FeatureTotal","UpperOnly","NoMix","NoRoll","UpperNoMix","UpperNoRoll"];
        var replay=new Dictionary<(string,string),List<(double total,double low,double entry,double incoming,double returned)>>();
        var numeric=Enumerable.Range(0,4).Select(_=>new NumericalB()).ToArray();
        var sections=Enumerable.Range(0,9).Select(_=>new SectionB()).ToArray();
        for(int i=0;i<scene.Steps;i++)
        {
            var old=grid.Grid!.a.M.ToArray();var prev=feature.Small!.Mass.ToArray();var temp=feature.Small.Temp.ToArray();
            for(int j=0;j<models.Length;j++)
            {
                var m=models[j];m.Advance(scene.At(i));
                var row=Zones(m);
                Close(row[7],m.Region(1).Low,"observed lower",1e-6);
                Close(row[9],m.Region(1).Mass,"observed B",1e-6);
                for(int k=0;k<row.Length;k++)all[j][k][i]=row[k];
                if(i%10==9)history.WriteLine($"{m.Kind},{(i+1)*.1},{string.Join(',',row)}");
            }
            var d=Incoming(grid,old);var f=Incoming(feature,prev);
            static double[] Scale(double[] p,double[] fallback)
            {
                double sum=p.Sum();
                return sum==0?fallback:p.Select(x=>x*fallback.Sum()/sum).ToArray();
            }
            var upper=f.ToArray();
            for(int j=0;j<64;j++)if(j%16<10){upper[j-j%16+10]+=upper[j];upper[j]=0;}
            double[][] inputs=[d,f,Scale(f,d),Scale(d,f),upper,f,f,upper,upper];
            foreach(bool detailed in new[]{true,false})
            for(int j=0;j<(detailed?4:9);j++)
            {
                var m=detailed?grid:feature;
                var key=(m.Kind.ToString(),modes[j]);
                if(!replay.TryGetValue(key,out var rows))replay[key]=rows=new();
                var input=inputs[j];
                var (mass,low,back)=detailed?numeric[j].Step(m,input):sections[j].Step(feature.Small,temp,input,j!=5&&j!=7,j!=6&&j!=8);
                double inc=input.Sum(),entry=input.Where((_,n)=>n%16<10).Sum();
                var prior=i>0?rows[^1]:default;
                Close(mass,prior.total+inc-back,"B balance");
                if(j==(detailed?0:1))
                {
                    Close(mass,m.Region(1).Mass,"B self");Close(low,m.Region(1).Low,"lower self");
                }
                double lowBack=back;
                if(detailed)
                {
                    // Full return may also include faces above H/2. Use native
                    // pre-step concentrations for the returning part of each replay.
                    lowBack=numeric[j].LowReturn;
                }
                else if(feature.Small.Field.Door<0)throw new InvalidDataException("unexpected reversal");
                rows.Add((mass,low,prior.entry+entry,prior.incoming+inc,prior.returned+back));
                flux.WriteLine($"{(i+1)*.1},{key.Item1},{key.Item2},{m.Width},{mass},{low},{inc},{entry},{back},{low-prior.low-entry+lowBack},{m.Flux.Forward},{m.Flux.Back},{m.Flux.Energy},{(m.Width>0?m.Flux.Forward*10/(m.Width*.5):0)}");
            }
        }
        for(int j=0;j<models.Length;j++)
        for(int k=0;k<zones.Length;k++)Describe(profile,models[j].Kind.ToString(),zones[k],volumes[k],all[j][k]);
        Require(grid.Grid!.Hash()==0x03E41BE7C5C4E807UL,"historical hash");
        foreach(var ((model,kind),rows) in replay)
        {
            var a=rows.Select(r=>r.total).ToArray();var b=rows.Select(r=>r.low).ToArray();
            double arrival=First(b,.1);
            var r=rows[arrival==0?^1:(int)Round(arrival*10)-1];
            paths.WriteLine($"{model},{kind},{First(a,.1)},{arrival},{First(b,.01)},{First(b,.5)},{r.entry},{r.low-r.entry},{rows[699].entry},{rows[699].low-rows[699].entry},{rows[699].low},{rows[^1].incoming},{rows[^1].returned}");
        }
    }
}
