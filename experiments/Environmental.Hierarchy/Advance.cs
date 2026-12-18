using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

enum Pathway { Previous, Tuned, Warm, Cold }

// Extends the linked EF.2C partial model. Both controls retain their original
// Step on the five historical traces. Diagnostics time equivalent stages.
sealed partial class Model
{
    public Level? Grid;
    public bool Cold;
    public long Geometry,InitialGeometry,Build,Rebuild,PredictTime,Transport,Init,Reuse,EditedPressure;
    public int Changes,Reuses;
    public long Backing=>a.Payload+12L*ports.Length+24L*rows.Length+8L*rhs.Length+(Grid?.Total??0);
    public void Advance(Forcing f)
    {
        if(!audit && Grid==null && Run.Name!="reversal"){ Step(f); return; }
        bool initial=previous==-1,edit=previous!=f.Width(0);
        long t=audit?GetTimestamp():0;
        if(edit)
        {
            Change(f.Width(0));
            if(audit)
            {
                long now=GetTimestamp();
                if(initial) InitialGeometry+=now-t; else Geometry+=now-t;
                t=now;
            }
            Grid?.Configure(previous switch {0=>Shape.Closed,1=>Shape.Half,_=>Shape.Full});
            if(audit)
            {
                long now=GetTimestamp();
                if(initial) Build+=now-t; else {Rebuild+=now-t;Changes++;}
                t=now;
            }
        }
        else if(audit)
        {
            long now=GetTimestamp(); Reuse+=now-t; Reuses++; t=now;
        }
        a.Predict();
        if(f.Impulse!=0)
            for(int z=2;z<6;z++)
            for(int y=0;y<4;y++) a.NextU[a.At(10,y,z)]+=f.Impulse;
        long start=GetTimestamp();
        if(audit) PredictTime+=start-t;
        if(Grid is {} l)
        {
            if(Cold) Array.Clear(l.P);
            foreach(int i in a.Cells) l.B[i]=-Rhs(i);
            if(audit)
            {
                Init+=GetTimestamp()-start;
                Start=l.Residual(false);
            }
            Iterations=l.Solve(2);
            Tests=Iterations;
            Array.Copy(l.P,a.P,l.P.Length);
            if(audit) End=Measure(out _);
            a.Correct();
        }
        else Project();
        long end=GetTimestamp();
        PressureTicks+=end-start;
        if(edit && !initial) EditedPressure+=end-start;
        Divergence=a.TransferInterior();
        if(!(Divergence<=1e-5)) throw new InvalidDataException("Divergence");
        if(audit)
        {
            Gap=Max(Gap,Abs(End-Divergence));
            if(Grid!=null) Gap=Max(Gap,Abs(Grid.Final-Divergence));
            if(!(Gap<1e-11)) throw new InvalidDataException("Residual mismatch");
        }
        Flux=Transfer();
        for(int z=scale/2;z<scale*3/2;z++)
        for(int x=scale/2;x<scale*3/2;x++)
        {
            int i=a.At(f.Source==0?x:2*n-1-x,0,z);
            a.Heat[i]+=f.Heat*dt/(scale*scale*capacity);
            a.Mass[i]+=f.Smoke*dt/(scale*scale);
        }
        a.Apply();
        if(audit) Transport+=GetTimestamp()-end;
    }
}
