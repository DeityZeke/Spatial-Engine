static partial class Program
{
    static void OperatorChecks()
    {
        using(var output=new StringWriter())Widths.Check(output);
        foreach(int h in new[]{150,75,50})
        foreach(double dt in new[]{6,3})
        {
            var a=new Slice(new("mode",Dx:h,Dz:h,Slope:0,Flux:0),true,true);
            int n=a.X,m=a.Z;
            var f=a.T;
            Ledger l=new();
            for(int i=0;i<a.N;i++)f[i]=Cos(PI*(i/m+.5)/n);
            for(int i=0;i<600/dt;i++)a.Diffuse(f,Slice.Field.Thermal,dt,ref l);
            double amp=f[0]/Cos(PI*.5/n);
            double discrete=Pow(1-4*Slice.K*dt*Pow(Sin(PI/(2*n))/h,2),600/dt);
            double continuum=Exp(-Slice.K*600*Pow(PI/a.S.Width,2));
            Require(Abs(amp-discrete)<1e-10,"cosine");
            Console.WriteLine($"cosine h={h} dt={dt} amp={amp} discreteError={amp-discrete} continuumError={amp-continuum}");
            foreach(int dim in new[]{1,2})
            {
                double Moment(bool horizontal)
                {
                    double sum=0;
                    for(int i=0;i<a.N;i++)sum+=f[i]*Pow(horizontal?a.Local(i/m):((i%m+.5)*h-900),2);
                    return sum/f.Sum();
                }
                for(int i=0;i<a.N;i++)f[i]=Exp(-.5*(Pow(a.Local(i/m)/300,2)+(dim==2?Pow(((i%m+.5)*h-900)/150,2):0)));
                double total=f.Sum(),x=Moment(true),z=Moment(false);
                for(int j=0;j<120/dt;j++)a.Diffuse(f,Slice.Field.Thermal,dt,ref l);
                double kx=(Moment(true)-x)/240,kz=(Moment(false)-z)/240;
                Require(Abs(f.Sum()-total)<1e-9*total&&Abs(kx-25)<.25&&Abs(kz-(dim==2?25:0))<.25,"gaussian");
                Console.WriteLine($"Gaussian d={dim} h={h} dt={dt} Kx={kx} Kz={kz}");
            }
        }
        var wall=new Slice(new("ridge","ridge",Slope:0),true,true);
        foreach(var field in Enum.GetValues<Slice.Field>())
        {
            bool Open(int i)=>field switch{Slice.Field.Horizontal=>wall.East(i),Slice.Field.Vertical=>wall.Up(i),_=>wall.Air(i)};
            foreach(int count in new[]{1,5})foreach(int sign in new[]{1,-1})
            {
                var f=new double[wall.N];
                for(int i=0;i<count;i++)f[wall.Z*35+i+3]=sign;
                Ledger l=new();
                for(int j=0;j<120;j++)wall.Diffuse(f,field,6,ref l);
                double energy=f.Sum(x=>x*x);
                Require(energy<count&&Abs(f.Sum()-count*sign)<1e-9&&
                    !f.Where((x,i)=>!Open(i)&&x!=0).Any(),"wall or inventory");
                if(field!=Slice.Field.Thermal)Require(l.Viscous<0&&Abs((energy-count)*.5-l.Viscous)<1e-10,"viscosity");
            }
        }
        foreach(bool c in new[]{false,true})
        {
            foreach(double slope in new[]{0,3,9})
            {
                Slice still=new(new("rest",Slope:slope,Flux:0,Mode:3),c,true);
                still.Advance(1800);
                Require(still.KE==0&&still.HeatError==0,"background");
            }
            Case p=new("mixed",Mode:3);
            Slice a=new(p,c,true),b=new(p,c);
            a.Advance(900);var saved=a.Publish();var copy=a.Publish();
            var restored=new Slice(p,c,true);restored.Load(saved);
            a.Advance(2700);b.Advance(2700);restored.Advance(2700);
            Require(Gap(saved,copy)==0&&Gap(a.Publish(),restored.Publish())==0&&Gap(a.Publish(),b.Publish())==0,"history");
            foreach(long origin in new[]{1L<<32,-(1L<<32)})
            {
                var translated=new Slice(p with{Origin=origin},c);
                translated.Advance(2700);
                Require(Gap(a.Publish(),translated.Publish())==0,"translation");
            }
            var left=new Slice(p with{Offset=-93.75},c);
            var right=new Slice(p with{Offset=93.75},c);
            left.Advance(1800);right.Advance(1800);
            Require(Enumerable.Range(0,left.N).Max(i=>Abs(left.W[i]-right.W[(left.X-1-i/left.Z)*left.Z+i%left.Z]))<1e-9,"mirror");
            // A rejected prediction with nonzero viscous work must leave exactly the smaller accepted ledger.
            Slice Trial(double dt)
            {
                var s=new Slice(p with{Dt=dt},c,true);
                s.U[3*s.Z]=30;s.U[3*s.Z+1]=-30;s.ResetBudget();
                s.Step(dt);
                return s;
            }
            var retry=Trial(c?36:12);
            var direct=Trial(retry.Time);
            Console.WriteLine($"trial {retry.Time} fraction={retry.MaxCfl} retries={retry.Retries}");
            Require(retry.Retries>0&&retry.Work.Viscous<0&&retry.Work.Equals(direct.Work)&&
                retry.External==direct.External&&Gap(retry.Publish(),direct.Publish())==0,"retry");
            Console.WriteLine($"C={c} CFL retries={retry.Retries} accepted={retry.Time} identical work={retry.Work.Viscous}");
        }
        var small=new Slice(new("limit",Dx:3,Dz:3,Width:300,Lid:600,Mode:3),false);
        try{small.Step(6);throw new InvalidDataException("unstable step");}
        catch(ArithmeticException ex)when(ex.Message=="diffusion CFL"){Require(small.Time==0&&small.External==0,"rejection");}
        Console.WriteLine("PASS widths, signed pulses, solids, momentum, rest, reflection, translation, restart, passive, retry and rejection");
    }
}
