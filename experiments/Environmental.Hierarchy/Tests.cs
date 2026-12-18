using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

static partial class Lab
{
    static void Projections()
    {
        using var geometry=Csv("geometry","shape,rooms,level,edge,fineArea,binaryArea,weightedArea,maxDivergence,faceDifference,isolatedPeak,cycles");
        // Test a majority aperture first, then retain fractional open area.
        foreach(var shape in Enum.GetValues<Shape>())
        {
            int rooms=shape==Shape.Thin?4:2;
            var l=new Level(8,rooms);
            var naive=new Level(8,rooms);
            var sor=new Level(8,rooms,false);
            l.Configure(shape); naive.Configure(shape,true); sor.Configure(shape);
            foreach(var p in new[]{l,sor})
            {
                int i=p.At(p.N-2,p.S,p.S);
                p.B[i]=.3; p.B[i-p.D]=-.3;
                p.Solve(2,p==sor);
            }
            double err=0,div=0,idle=0;
            for(int z=0;z<l.Z;z++)
            for(int y=0;y<l.Y;y++)
            for(int x=0;x<l.X;x++)
            {
                div=Max(div,Abs(l.Signed(x,y,z)));
                int i=l.At(x,y,z);
                if(x>=l.N && l.Open(0)==0) idle=Max(idle,Abs(l.P[i]));
                if(x<l.X-1 && ((x+1)%l.N!=0 || l.Aperture(x/l.N,y,z)>0)) Compare(1);
                if(y<l.Y-1) Compare(l.D);
                if(z<l.Z-1) Compare(l.F);
                void Compare(int d)=>err=Max(err,Abs((l.P[i]-l.P[i+d])-(sor.P[i]-sor.P[i+d])));
            }
            if(!(div<=2.01e-7 && idle==0 && err<1e-5)) throw new InvalidDataException($"Geometry {shape} {div} {idle} {err}");
            for(Level? g=l,b=naive;g!=null && b!=null;g=g.Coarse,b=b.Coarse)
            for(int k=0;k<rooms-1;k++)
            {
                double area=l.Open(k)/64,coarse=g.Open(k)/(g.S*g.S);
                if(coarse!=area) throw new InvalidDataException("Lost aperture");
                geometry.WriteLine($"{shape},{rooms},{g.S},{k},{area},{b.Open(k)/(b.S*b.S)},{coarse},{div},{err},{idle},{l.Cycles}");
            }
            if(shape==Shape.Closed)
            {
                l.B[l.At(0,0,0)]+=1;
                l.B[l.At(l.N,0,0)]-=1;
                try { l.Prepare();throw new Exception("Unbalanced components accepted"); }
                catch(InvalidDataException){ }
            }
        }

        using var history=Csv("convergence","wave,mode,iteration,residual,elapsedUs,equivalentPasses");
        using var time=Csv("projection","wave,mode,scale,rooms,shape,cells,trial,iterations,us,passes,final,bytes");
        foreach(var (s,rooms,shape,wave) in new[]{
            (8,2,Shape.Full,"broad"),(8,2,Shape.Full,"rapid"),(8,2,Shape.Twin,"mixed"),
            (8,4,Shape.Twin,"mixed"),(16,2,Shape.Full,"mixed"),(8,2,Shape.Full,"mixed")})
        foreach(bool conventional in new[]{true,false})
        {
            var l=new Level(s,rooms,!conventional);
            l.Configure(shape);
            string name=conventional?"SOR":"V";
            for(int trial=-2;trial<5;trial++)
            {
                Seed(l,wave);
                long before=l.Work,t=GetTimestamp();
                int iterations=l.Solve(2,conventional);
                double us=Us(GetTimestamp()-t);
                if(trial>=0) time.WriteLine($"{wave},{name},{s},{rooms},{shape},{l.Cells},{trial},{iterations},{us},{(l.Work-before)/(double)l.Cells},{l.Final},{l.Total}");
            }
            if(s==8 && shape==Shape.Full)
            {
                Seed(l,wave);
                var capture=new (double error,long ticks,long work)[1201];
                l.Observe=(k,e,t,w)=>capture[k]=(e,t,w);
                l.Solve(2,conventional);
                for(int i=0;i<=l.Cycles;i++)
                    history.WriteLine($"{wave},{name},{i},{capture[i].error},{Us(capture[i].ticks)},{capture[i].work/(double)l.Cells}");
            }
        }
        // Additional direct native pressure comparison using the linked
        // EF.2C Tuned loop and its own stopping rule on the same mixed error.
        foreach(int scale in new[]{8,16})
        {
            var m=Create(new Case("native",scale,1,.01),Pathway.Tuned);
            var seed=new Level(scale,2,false);
            Seed(seed,"mixed");
            for(int trial=-2;trial<5;trial++)
            {
                Array.Copy(seed.P,m.a.P,seed.P.Length);
                double us=m.NativeProbe();
                if(trial>=0) time.WriteLine($"mixed,Native,{scale},2,Full,{seed.Cells},{trial},{m.Iterations},{us},{1.5*m.Iterations},{m.End},{m.Backing}");
            }
        }
        Maintenance();
        Attribution();
    }

    static void Maintenance()
    {
        using var costs=Csv("maintenance","scale,action,repeats,totalUs,allocation,backing");
        foreach(int s in new[]{2,4,8})
        {
            var l=new Level(s);
            l.Configure(Shape.Full);
            foreach(string name in new[]{"rebuild","reuse","baffle"})
            {
                const int n=200;
                Shape last=Shape.Full;
                long bytes=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
                for(int i=0;i<n;i++)
                {
                    Shape next=name=="baffle" && i%2==0?Shape.Baffle:Shape.Full;
                    if(next!=last || name=="rebuild") l.Configure(next);
                    last=next;
                }
                double us=Us(GetTimestamp()-t);
                long allocation=GC.GetAllocatedBytesForCurrentThread()-bytes;
                costs.WriteLine($"{s},{name},{n},{us},{allocation},{l.Total}");
            }
        }

        using var edits=Csv("baffle","step,shape,reconstructed,us,cycles,residual,difference");
        var reused=new Level(8);
        for(int i=0;i<10;i++)
        {
            Shape shape=i is >=3 and <7?Shape.Baffle:Shape.Free;
            if(i is 0 or 3 or 7) reused.Configure(shape);
            var fresh=new Level(8);
            fresh.Configure(shape);
            int j=reused.At(reused.N-1,3,6);
            reused.B[j]=fresh.B[j]=.2;
            reused.B[j-1]=fresh.B[j-1]=-.2;
            Array.Copy(reused.P,fresh.P,fresh.P.Length);
            long t=GetTimestamp();
            reused.Solve(2);
            double us=Us(GetTimestamp()-t);
            fresh.Solve(2);
            if(!reused.P.AsSpan().SequenceEqual(fresh.P)) throw new InvalidDataException("Stale baffle");
            edits.WriteLine($"{i},{shape},{(i is 0 or 3 or 7?1:0)},{us},{reused.Cycles},{reused.Final},0");
        }
    }

    // Attribute fused transport with matched standalone face loops. These
    // replays are diagnostics only and cannot be added to the canonical timer.
    static void Attribution()
    {
        using var result=Csv("fixed","scale,dt,steps,iterations,totalUs,pressureUs,workUs,thermalUs,smokeUs,faces");
        foreach(int scale in new[]{4,8})
        {
            var run=new Case("fixed",scale,240,.05);
            var inputs=new Case("grid8",8,240,.05);
            var warm=Create(run,Pathway.Tuned);
            for(int i=0;i<120;i++) warm.Advance(inputs.Input(i));
            var m=Create(run,Pathway.Tuned);
            int iters=0;
            long t=GetTimestamp();
            for(int i=0;i<240;i++){m.Advance(inputs.Input(i));iters+=m.Iterations;}
            double total=Us(GetTimestamp()-t);
            var a=m.a;
            t=GetTimestamp();
            for(int i=0;i<256;i++){a.Relax(0);a.Relax(1);}
            double work=Us(GetTimestamp()-t);
            var faces=new List<(int i,int d,int axis)>();
            int half=a.X/2;
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            for(int x=0;x<a.X;x++)
            {
                int i=a.At(x,y,z);
                if(x<a.X-1 && x!=half-1) faces.Add((i,1,0));
                if(y<a.Y-1) faces.Add((i,a.Row,1));
                if(z<a.Z-1) faces.Add((i,a.Plane,2));
            }
            var edges=faces.ToArray();
            double Loop(bool heat)
            {
                var field=heat?a.T:a.M;
                var dest=heat?a.Heat:a.Mass;
                long start=GetTimestamp();
                for(int k=0;k<128;k++)
                {
                    Array.Clear(dest);
                    foreach(var (i,d,axis) in edges)
                    {
                        double v=axis==0?a.U[i]:axis==1?a.V[i]:a.W[i];
                        double change=v*field[v>0?i:i+d];
                        if(heat) change+=.01*scale*(field[i]-field[i+d]);
                        change*=run.Dt*scale;
                        dest[i]-=change;dest[i+d]+=change;
                    }
                }
                return Us(GetTimestamp()-start);
            }
            Loop(true); Loop(false);
            result.WriteLine($"{scale},0.05,240,{iters},{total},{Us(m.PressureTicks)},{work},{Loop(true)},{Loop(false)},{edges.Length}");
        }
    }
}

sealed partial class Model
{
    public double NativeProbe()
    {
        Change(2);
        long t=GetTimestamp();
        Project();
        double us=(GetTimestamp()-t)*1e6/Frequency;
        End=Measure(out _);
        if(!(End<=1e-5)) throw new InvalidDataException("Native projection");
        return us;
    }
}
