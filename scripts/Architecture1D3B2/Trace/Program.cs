using System.Numerics;
using Dynamics.Energy;
#if BEFORE
using Windward;
#else
using Dynamics.Motion;
#endif

using var file=new BinaryWriter(File.Create(args[0]));
void Vector(Vector3 v){file.Write(v.X);file.Write(v.Y);file.Write(v.Z);}
void Frame(HeatBalance s,Vector3 v){
    file.Write(s.A);file.Write(s.B);file.Write(s.SuppliedJ);file.Write(s.ReservoirJ);file.Write(s.IntoAJ);
    Vector(v);
}

Vector3 mean=new(-1.25f,2,4.5f),amplitude=new(1,3,-2);
foreach(bool constant in new[]{true,false})
foreach(int seed in new[]{0,int.MinValue,113,-7}){
#if BEFORE
    var field=constant?Velocity.Constant(mean):Velocity.Procedural(new(mean,amplitude,.003,.125,seed));
#else
    var field=constant?PrescribedVelocity.Constant(mean):PrescribedVelocity.Procedural(mean,amplitude,.003,.125,seed);
#endif
    for(int i=-256;i<=256;i++){
        double x=i*16777216.5,z=Math.Sin(i)*112.5,time=i/8d;
#if BEFORE
        Vector(field.Sample(new(x,i,z),time));
#else
        Vector(field.Sample(x,i,z,time));
#endif
    }
}

#if BEFORE
var original=new EnvironmentRun(true,true,new(true,true));
Console.WriteLine(SourceReplay.History(original,observe:()=>
    Frame(original.State.Energy!.Value,original.SampleStation().World)));
#else
// Independent caller tape for the existing 50 accepted game intervals.
var pair=new HeatPair(282204,282204,160,105,135);
var changing=PrescribedVelocity.Procedural(new(3,0,-1),new(1,0,2.8f),.05,.09,43);
var steady=PrescribedVelocity.Constant(Axes.WorldVelocity(-4,0,0));
HeatBalance state=new(283.15,283.15);
for(int i=0;i<50;i++){
    double power=i<18?8000:i is >=28 and <42?3000:0;
    double exterior=i<12?283.15:i<32?268.15:303.15;
    var field=i is >=12 and <32?steady:changing;
    state=pair.Step(state,.1,.22*power,.78*power,exterior);
    Frame(state,field.Sample(-6.8,2.55,.5,(i+1)*100*.001));
}
if(state.SuppliedJ!=18600)throw new Exception("source");
#endif
