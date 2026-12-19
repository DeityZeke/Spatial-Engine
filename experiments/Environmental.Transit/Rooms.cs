using System.Numerics;
using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

enum Treatment { Tuned, Floor, Feature, Profile, Staged }

// The independent tracer inventories own their mass. EF.2E's Mass array is
// a projection for existing consumers. Its redundant baseline scalar step is
// included in both variants' timings and discarded before publication.
sealed class Experiment
{
    public readonly Trial Driver;
    public readonly Treatment Method;
    readonly int stages;
    readonly double[] stock=[],entrain=[],input=[],outflow=[];
    public long Payload=>Driver.Payload+8L*(stock.Length+entrain.Length+input.Length+outflow.Length);
    public double TransitMass,Available,PeakWeight;
    public Experiment(Scene scene,Treatment method)
    {
        Method=method;
        Driver=new(method switch {Treatment.Tuned=>Kind.Tuned,Treatment.Floor=>Kind.Floor,_=>Kind.Feature},scene);
        stages=method switch {Treatment.Staged=>4,Treatment.Profile=>1,_=>0};
        if(stages==0)return;
        int count=8*scene.Count;
        stock=new double[stages*count];entrain=new double[count];input=new double[count];outflow=new double[count];
    }
    public void Step(Forcing f)
    {
        if(stages==0){Driver.Advance(f);return;}
        var s=Driver.Small!;var scene=Driver.S;
        double dy=scene.H/4,dt=scene.Dt,volume=s.Volume/stages;
        for(int i=0;i<s.Count;i++)
            if(i%4!=3)entrain[i]=.14*scene.W*scene.D*.5*Sqrt(2*9.81*dy*Max(0,s.Temp[i]-s.Temp[i+1])/293.15);
        Driver.Advance(f);
        var field=s.Field;
        double neutral=Min(scene.H/2,1.5);
        double Corner(int x,double y)=>x==2&&!scene.Single?
            field.Door*Max(0,Min(y/neutral,(2-y)/(2-neutral))):field.Corner(x,y);
        Array.Clear(input);Array.Clear(outflow);
        double ab=0,ba=0;
        void Link(int i,int j,double rate,bool door=false)
        {
            if(rate<0){(i,j)=(j,i);rate=-rate;}
            double v=rate*dt;
            outflow[i]+=v;
            double marker=v/volume*stock[(i+1)*stages-1];
            input[j]+=marker;
            if(door){if(i<8)ab+=marker;else ba+=marker;}
        }
        for(int x=0;x<scene.Count*2;x++)
        for(int row=0;row<4;row++)
        {
            int i=x*4+row;
            double lo=dy*row,hi=lo+dy;
            if(row<3)
            {
                double rate=Corner(x+1,hi)-Corner(x,hi);
                Link(i,i+1,Max(0,rate)+entrain[i]);Link(i+1,i,Max(0,-rate)+entrain[i]);
            }
            if(x%2==0)Link(i,i+4,Corner(x+1,lo)-Corner(x+1,hi));
            else if(x==1&&Driver.Width>0&&lo<2)
            {
                double mid=Clamp(neutral,lo,hi);
                if(lo<mid)Link(i,i+4,-field.Door*(mid-lo)/neutral,true);
                if(hi>mid)Link(i,i+4,field.Door*(Min(hi,2)-mid)/(2-neutral),true);
            }
        }
        int source=8*f.Source+(f.Source==0?(scene.Source<scene.W*.5?0:4):4);
        input[source]+=dt*f.Smoke;
        Driver.Flux.SmokeAB=ab;Driver.Flux.SmokeBA=ba;
        TransitMass=Available=0;
        for(int i=0;i<s.Count;i++)
        {
            double fraction=outflow[i]/volume;
            if(!(fraction>=0&&fraction<=1))throw new InvalidDataException("section CFL");
            PeakWeight=Max(PeakWeight,fraction);
            double total=0;
            for(int j=stages-1;j>=0;j--)
            {
                int slot=i*stages+j;
                stock[slot]+=(j>0?fraction*stock[slot-1]:input[i])-fraction*stock[slot];
                if(!(stock[slot]>=-1e-10))throw new InvalidDataException("negative stage");
                total+=stock[slot];
                if(j==stages-1)Available+=stock[slot];else TransitMass+=stock[slot];
            }
            s.Mass[i]=total;
        }
    }
}

static partial class Transit
{
    static Forcing Input(Scene s,int step)
    {
        var f=s.At(step);
        return s.Name=="narrow"&&f.Doors>0?f with{Doors=100}:f;
    }
    static void EnvironmentCases(bool held)
    {
        using var summary=Csv(held?"held":"quality","scene,model,arrival,lower,error,recovery,ceiling,far,meanError,inventoryError,upperError,smokeMAE,tempMAE,airAB,airBA,energy,smokeAB,smokeBA,netMass,reverse,wrong,established,cutoff,onset,fp,fn,dose,pathDose,pathSmoke,pathRms,regional,npc,thermal,visual,transport,residualM,residualJ,netAir,weight,payload");
        using var traces=Csv(held?"heldTrace":"room","scene,model,time,width,allB,lower,farSide,descent,ready,transit,heatA,contrast,ab,ba,airAB,airBA,returnVelocity,npc,smokeDose,ledger");
        using var slices=Csv(held?"heldSlices":"slices","scene,model,time,x,y,t,c,u,v");
        foreach(string name in held?new[]{"weaker","moved","higher","narrow","reversal"}:new[]{"original","liner"})
        {
            Scene s=new(name);
            var models=Enum.GetValues<Treatment>().Where(k=>k!=Treatment.Floor||name is "original" or "weaker" or "narrow")
                .Select(k=>new Experiment(s,k)).ToArray();
            var scores=models.Select(_=>new Score()).ToArray();
            var baseIdx=Array.FindIndex(models,m=>m.Method==Treatment.Feature);
            for(int i=0;i<s.Steps;i++)
            {
                var f=Input(s,i);double t=(i+1)*s.Dt;
                View? reference=null;
                for(int j=0;j<models.Length;j++)
                {
                    var exp=models[j];var m=exp.Driver;var score=scores[j];
                    exp.Step(f);
                    var v=new View(m);reference??=v;
                    score.Observe(m,f,v,t,scores[0],reference);
                    if(j>baseIdx)
                    {
                        Close(exp.TransitMass+exp.Available,score.A.Mass+score.B.Mass,"stages");
                        Require(m.Small!.Temp.SequenceEqual(models[baseIdx].Driver.Small!.Temp)&&
                            m.Small.Field==models[baseIdx].Driver.Small!.Field,"driver changed");
                        Close(m.Flux.Forward,Abs(m.Small.Field.Door)*s.Dt,"branch");
                    }
                    if(i%10!=9)continue;
                    var zones=name=="original"?Zones(m):null;
                    traces.WriteLine($"{name},{exp.Method},{t:F1},{m.Width},{score.B.Mass},{score.B.Low},{zones?[5]},{zones?[6]},{(j>baseIdx?exp.Available:null)},{(j>baseIdx?exp.TransitMass:null)},{score.A.Mean},{score.A.Contrast},{score.Total.SmokeAB},{score.Total.SmokeBA},{m.Flux.Forward*10},{m.Flux.Back*10},{score.Return},{score.Avoid},{score.SmokeDose},{score.MassError}");
                    if((held&&(int)t is 50 or 90)||(!held&&(int)t is 20 or 25 or 30 or 35 or 38 or 41 or 43 or 50 or 56 or 65 or 70 or 77 or 85 or 90 or 101 or 108 or 120 or 180))
                        for(int y=0;y<s.H*4;y++)
                        for(int x=0;x<s.Count*s.W*4;x++)
                        {
                            var r=v.Read(new((x+.5f)/4,(y+.5f)/4,(float)s.D/2));
                            slices.WriteLine($"{name},{exp.Method},{t:F0},{x},{y},{r.T:G6},{r.C:G6},{r.V.X:G6},{r.V.Y:G6}");
                        }
                }
            }
            var ctrl=scores[0];
            if(name=="original")Require(models[0].Driver.Grid!.Hash()==0x03E41BE7C5C4E807UL,"original changed");
            for(int j=0;j<scores.Length;j++)
            {
                var q=scores[j];var exp=models[j];bool moving=exp.Method!=Treatment.Floor;
                double baseline=Score.Delay(scores[baseIdx].Lower,ctrl.Lower),error=Score.Delay(q.Lower,ctrl.Lower);
                double? recovery=baseline is >0 and <999&&error<999?100*(1-error/baseline):null;
                summary.WriteLine($"{name},{exp.Method},{q.Arrival},{q.Lower},{(error==999?null:error)},{recovery},{q.Ceiling},{q.Far},{q.Mean},{q.Inventory},{q.Upper},{q.SmokeError/q.Active},{q.TempError/q.Active},{q.Total.Forward},{q.Total.Back},{q.Total.Energy},{q.Total.SmokeAB},{q.Total.SmokeBA},{q.Total.Mass},{q.Reverse},{q.Wrong},{q.Established},{q.EndContrast},{q.Onset},{q.False},{q.Miss},{q.Dose},{q.PathDose},{q.SmokeDose},{Sqrt(q.PathError/Max(1,q.Walk))},{q.Aggregate},{q.NPC(ctrl)},{q.Object(ctrl)},{(moving?q.Visual(ctrl):null)},{(s.Single?null:q.Transport(ctrl))},{q.MassError},{q.EnergyError},{q.Net},{exp.PeakWeight},{exp.Payload}");
            }
        }
    }
}
