// EF.2C audit with heat permitted in either room for the EF.2B reversal.
using static System.Math;
namespace Rooms;

sealed class Audit(Model model)
{
    public readonly Model M=model;
    public int Iter,Tests,Products,Reductions,Peak,Edited,Above,Above4,Cells4;
    public double Net,Div,MaxK,MaxMass,MaxRate,MaxU,MaxGradient,CellK,CellM,LedgerJ,LedgerM,Decades;
    public readonly int[] Events=new int[5];
    public int Reversals;
    int direction;
    double energy,tracer,eastHeat;
    public Exchange Total=>cumulative;
    Exchange cumulative;
    readonly double[] inventory=new double[8];

    public int Delay(Audit reference)
    {
        int worst=0;
        for(int k=0;k<Events.Length;k++)
            if(Events[k]!=reference.Events[k])
                worst=Max(worst,Events[k]==0||reference.Events[k]==0?int.MaxValue:Abs(Events[k]-reference.Events[k]));
        return worst;
    }
    public bool Pass(Audit reference)=>MaxK<=1e-4 && MaxMass<=1e-4 && MaxRate<=1e-5
        && Delay(reference)<=1 && Reversals==reference.Reversals;

    public void Observe(Audit reference,int tick,Forcing input,bool edit)
    {
        var a=M.a; var b=reference.M.a;
        double dt=M.Run.Dt,h=1.0/M.Run.Scale;
        var f=M.Flux; var g=reference.M.Flux;
        cumulative.Accumulate(f);
        Net=Max(Net,Abs(f.Forward-f.Back)/dt);
        MaxRate=Max(MaxRate,Max(Abs(f.Forward-g.Forward),Abs(f.Back-g.Back))/dt);
        if(input.Doors==0 && !f.Equals(default(Exchange))) throw new InvalidDataException("Closed flux");
        if(Abs(f.High)>.001*dt)
        {
            if(direction*Sign(f.High)<0 && ++Reversals==1) Events[4]=tick;
            direction=Sign(f.High);
        }
        energy+=input.Heat*dt;
        if(input.Source==1) eastHeat+=input.Heat*dt;
        tracer+=input.Smoke*dt;
        Div=Max(Div,M.Divergence);
        Iter+=M.Iterations; Tests+=M.Tests; Products+=M.Products; Reductions+=M.Reductions;
        Peak=Max(Peak,M.Iterations);
        if(edit) Edited+=M.Iterations;
        Above+=M.Active;
        if(M.Active4>=0) { Above4+=M.Active4; Cells4+=M.Run.Cells; }
        if(M.Start>0) Decades+=Log10(M.Start/Max(1e-15,M.End));

        int n=a.X/2;
        double totalJ=0,totalM=0;
        for(int part=0;part<2;part++)
        {
            double heat=0,contrast=0,mass=0,low=0;
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            for(int x=part*n;x<(part+1)*n;x++)
            {
                int i=a.At(x,y,z);
                double w=Clamp(a.Y*.5-y,0,1);
                heat+=a.T[i]; contrast+=(1-2*w)*a.T[i];
                mass+=a.M[i]; low+=w*a.M[i];
                CellK=Max(CellK,Abs(a.T[i]-b.T[i]));
                CellM=Max(CellM,Abs(a.M[i]-b.M[i]));
                MaxU=Max(MaxU,Max(Abs(a.U[i]-b.U[i]),Max(Abs(a.V[i]-b.V[i]),Abs(a.W[i]-b.W[i]))));
                bool open=y<2*M.Run.Scale && z>=M.Run.Scale/2 && z<M.Run.Scale/2+input.Width(0)*M.Run.Scale/2;
                if(x==n-1 && !open && a.U[i]!=0) throw new InvalidDataException("Stale normal");
                if(x<a.X-1 && (x!=n-1||open)) Gradient(i,1);
                if(y<a.Y-1) Gradient(i,a.Row);
                if(z<a.Z-1) Gradient(i,a.Plane);
            }
            int j=4*part;
            inventory[j]=heat/(M.Run.Cells/2);
            inventory[j+1]=4*contrast/M.Run.Cells;
            inventory[j+2]=mass;
            inventory[j+3]=low;
            for(int k=j;k<j+4;k++)
            {
                double error=Abs(inventory[k]-reference.inventory[k]);
                if(k<j+2) MaxK=Max(MaxK,error);
                else MaxMass=Max(MaxMass,error);
            }
            if(mass>=.1 && Events[2*part]==0) Events[2*part]=tick;
            if(low>=.1 && Events[2*part+1]==0) Events[2*part+1]=tick;
            double joules=heat*1206*h*h*h;
            totalJ+=joules; totalM+=mass;
            LedgerJ=Max(LedgerJ,Abs(joules-(part==0?energy-eastHeat-cumulative.Energy:eastHeat+cumulative.Energy)));
            LedgerM=Max(LedgerM,Abs(mass-(part==0?tracer-cumulative.Mass:cumulative.Mass)));
        }
        LedgerJ=Max(LedgerJ,Abs(totalJ-energy));
        LedgerM=Max(LedgerM,Abs(totalM-tracer));
        if(!(LedgerJ<=1e-8*Max(1,energy) && LedgerM<=1e-8*Max(1,tracer) && Net<=1e-6
            && double.IsFinite(MaxU+MaxGradient+CellK+CellM+M.Start+M.End)))
            throw new InvalidDataException("Invalid field or inventory");

        void Gradient(int i,int d)=>MaxGradient=Max(MaxGradient,1.2/dt*Abs((a.P[i]-a.P[i+d])-(b.P[i]-b.P[i+d])));
    }
}
