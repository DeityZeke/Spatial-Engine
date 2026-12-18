using System.Numerics;
namespace Rooms;

static partial class Lab
{
    // Count native offset passes outside the measurement workers. Compare
    // independent grid interpolation with the published observation.
    static void Supplement()
    {
        // Check whether the historical half-step was necessary on this
        // particular trace. Stop on the original stability guards.
        using var stability=Csv("stability","dt,completed,limit");
        var fine=Create(new Case("longStep",8,120,.1),Pathway.Tuned);
        int completed=0;
        string limit="none";
        try
        {
            var forcing=new Case("grid4",4,120,.1);
            for(;completed<120;completed++) fine.Advance(forcing.Input(completed));
        }
        catch(InvalidDataException e) when(e.Message is "momentum stability" or "scalar stability")
        {
            limit=e.Message;
        }
        stability.WriteLine($"0.1,{completed},{limit}");
        using var w=Csv("open","scene,mode,open,iterations,hash");
        foreach(var run in Cases)
        foreach(var mode in new[]{Pathway.Previous,Pathway.Tuned})
        {
            int open=0,total=0;
            var m=Create(run,mode);
            for(int i=0;i<run.Steps;i++)
            {
                var f=Input(run,i);
                m.Advance(f);
                if(f.Doors!=0) open+=m.Iterations;
                total+=m.Iterations;
            }
            w.WriteLine($"{run.Name},{mode},{open},{total},{m.Hash():X16}");
        }

        using var errors=Csv("agreement","source,points,velocityError,pressureError");
        foreach(var kind in new[]{Pathway.Tuned,Pathway.Warm})
        {
            var run=Case.All[0];
            var m=Create(run,kind);
            for(int i=0;i<500;i++) m.Advance(run.Input(i));
            var view=new Field(m);
            double worst=0,dp=0;
            var a=m.a;
            var rng=new Random(352);
            for(int test=0;test<1024;test++)
            {
                var p=Field.Origin+new Vector3(5.99f*rng.NextSingle(),2.49f*rng.NextSingle(),1.99f*rng.NextSingle());
                var q=(p-Field.Origin)*4-new Vector3(.5f);
                int left=q.X<11.5f?0:12;
                int x=(int)Math.Floor(q.X),y=(int)Math.Floor(q.Y),z=(int)Math.Floor(q.Z);
                Vector3 sum=default;
                for(int k=0;k<8;k++)
                {
                    int dx=k&1,dy=(k>>1)&1,dz=k>>2;
                    int i=a.At(Math.Clamp(x+dx,left,left+11),Math.Clamp(y+dy,0,9),Math.Clamp(z+dz,0,7));
                    float weight=(1-Math.Abs(q.X-x-dx))*(1-Math.Abs(q.Y-y-dy))*(1-Math.Abs(q.Z-z-dz));
                    sum+=weight*.5f*new Vector3((float)(a.U[i]+a.U[i-1]),(float)(a.V[i]+a.V[i-a.Row]),(float)(a.W[i]+a.W[i-a.Plane]));
                }
                worst=Math.Max(worst,Vector3.Distance(sum,view.Read(p)));
                var origin=Field.Origin+new Vector3(left/4f,0,0);
                if(!view.Difference(origin,p,out double value)) throw new InvalidDataException("Missing pressure");
                dp=Math.Max(dp,Math.Abs(value-3*(a.P[a.Cells[view.NativeIndex(p)]]-a.P[a.At(left,0,0)])));
            }
            if(!(worst<1e-5 && dp<1e-12)) throw new InvalidDataException("Interpolation");
            errors.WriteLine($"{kind},1024,{worst},{dp}");
        }
    }
}
