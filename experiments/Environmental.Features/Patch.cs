using static System.Diagnostics.Stopwatch;
using static System.Math;
using System.Numerics;
namespace Rooms;

// A one-way local distribution conditioned on the driver's existing B budget.
// Never add this mass to the driver's inventory. Original replay only.
sealed class Patch
{
    public readonly Block Air=new(12,10,8,.25,.1);
    public long Iterations,BoundaryTicks;
    public double BorrowedJ,BorrowedM;
    public bool Measure;
    const double Capacity=1206.0/64;
    public Patch()=>Air.Configure(0,12,0);

    double ExchangeScalar(double[] values,int zEnd,int inlet,double add,double take)
    {
        int outlet=4-inlet;
        double donors=0;
        for(int z=2;z<zEnd;z++)
        for(int y=outlet;y<outlet+4;y++) donors+=values[Air.At(0,y,z)];
        double keep=donors>0?Max(0,1-take/donors):1;
        for(int z=2;z<zEnd;z++)
        for(int y=outlet;y<outlet+4;y++) values[Air.At(0,y,z)]*=keep;
        double deficit=Max(0,take-donors);
        if(deficit>0)
        {
            double available=0;
            foreach(int i in Air.Cells) available+=values[i];
            if(deficit>available+1e-10) throw new InvalidDataException("Return supply");
            double factor=available>0?Max(0,1-deficit/available):0;
            foreach(int i in Air.Cells) values[i]*=factor;
        }
        for(int z=2;z<zEnd;z++)
        for(int y=inlet;y<inlet+4;y++) values[Air.At(0,y,z)]+=add/(4*(zEnd-2));
        return deficit;
    }

    public double Step(int width,Exchange f)
    {
        long start=Measure?GetTimestamp():0;
        var a=Air;
        int end=2+2*width;
        for(int z=2;z<6;z++)
        for(int y=0;y<8;y++)
        {
            int i=a.At(0,y,z)-1;
            a.U[i]=a.NextU[i]=z<end?(y<4?f.Low:f.High)/(.05*width):0;
        }
        if(Measure) BoundaryTicks+=GetTimestamp()-start;
        a.Predict();
        a.BeginPressure();
        for(int i=0;;i++)
        {
            if(i>=1200) throw new InvalidDataException("Patch convergence");
            Iterations++;
            if(Max(a.Relax(0),a.Relax(1))<2e-8) break;
        }
        a.Correct();
        double div=a.TransferInterior();
        if(!(div<=1e-5)) throw new InvalidDataException("Patch divergence");
        a.Apply();
        if(width>0)
        {
            if(Measure) start=GetTimestamp();
            int inlet=f.High>=0?4:0;
            BorrowedJ+=Capacity*ExchangeScalar(a.T,end,inlet,(f.HeatAB+Max(0,f.Conduct))/Capacity,(f.HeatBA+Max(0,-f.Conduct))/Capacity);
            BorrowedM+=ExchangeScalar(a.M,end,inlet,f.SmokeAB,f.SmokeBA);
            if(Measure) BoundaryTicks+=GetTimestamp()-start;
        }
        return div;
    }
}

static partial class Study
{
    static void Interface()
    {
        using var w=Csv("interface","mode,side,cells,records,tempMAE,smokeMAE,windMAE,jumpK,jumpSmoke,jumpNormal,setupUs,boundaryUs,remoteJ,remoteMass");
        var s=new Scene("original");
        var models=new[]{Kind.Tuned,Kind.Feature,Kind.Hybrid}.Select(k=>new Trial(k,s)).ToArray();
        var local=models[2].Local!;
        local.Measure=true;
        long start=GetTimestamp();
        var fresh=new Patch();
        double setup=Us(GetTimestamp()-start);
        GC.KeepAlive(fresh);
        double[,,] errors=new double[3,2,3];
        double[,] jumps=new double[3,3];
        int open=0;
        for(int i=0;i<s.Steps;i++)
        {
            View? reference=null;
            for(int k=0;k<3;k++)
            {
                var m=models[k];
                m.Advance(s.At(i));
                var v=new View(m); reference??=v;
                for(int side=0;side<2;side++)
                for(int z=0;z<8;z++)
                for(int y=0;y<10;y++)
                for(int x=0;x<12;x++)
                {
                    Vector3 p=new(3*side+(x+.5f)/4,(y+.5f)/4,(z+.5f)/4);
                    var b=v.Read(p);var r=reference.Read(p);
                    errors[k,side,0]+=Abs(b.T-r.T);
                    errors[k,side,1]+=Abs(b.C-r.C);
                    errors[k,side,2]+=Vector3.Distance(b.V,r.V);
                }
                for(int z=2;z<2+2*m.Width;z++)
                for(int y=0;y<8;y++)
                {
                    if(k==0) open++;
                    var b=v.Read(new(3.0001f,(y+.5f)/4,(z+.5f)/4));
                    var a=v.Read(new(2.9999f,(y+.5f)/4,(z+.5f)/4));
                    jumps[k,0]+=Abs(a.T-b.T);
                    jumps[k,1]+=Abs(a.C-b.C);
                    jumps[k,2]+=Abs(a.V.X-b.V.X);
                }
            }
        }
        for(int k=0;k<3;k++)
        for(int side=0;side<2;side++)
        {
            var m=models[k];double n=s.Steps*960;
            var patch=side==1?m.Local:null;
            w.WriteLine($"{m.Kind},{side},{(patch!=null||k==0?960:0)},{(k>0?8:0)},{errors[k,side,0]/n},{errors[k,side,1]/n},{errors[k,side,2]/n},{jumps[k,0]/open},{jumps[k,1]/open},{jumps[k,2]/open},{(patch!=null?setup:0)},{Us(patch?.BoundaryTicks??0)},{patch?.BorrowedJ??0},{patch?.BorrowedM??0}");
        }
    }
}
