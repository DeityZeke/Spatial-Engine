using Dynamics.Energy;
using Dynamics.Motion;
using System.Text.Json;

var field=PrescribedVelocity.Procedural(new(2,0,-1),new(1,0,2),.02,.1,7);
var histories=new List<List<double[]>>();
foreach(int watts in new[]{0,250,500})
{
    var series=new List<double[]>();
    var pair=new HeatPair(100,200,15,10,5);
    HeatBalance state=new(290,295);
    double start=pair.StoredJ(state);
    for(int t=0;t<=120;t++)
    {
        var v=field.Sample(3,2,-4,t);
        double outside=t<80?280:320;
        double change=pair.StoredJ(state)-start;
        if(Math.Abs(change-state.SuppliedJ-state.ReservoirJ)>1e-7)throw new Exception("ledger");
        series.Add([state.A,state.B,outside,state.SuppliedJ,state.ReservoirJ,state.IntoAJ,change,v.X,-v.Z]);
        for(int i=0;i<4 && t<120;i++)state=pair.Step(state,.25,t<40?watts:0,0,outside);
    }
    histories.Add(series);
}
File.WriteAllText(args[0],File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"../../../View.html"))
    .Replace("DATA_HERE",JsonSerializer.Serialize(histories)));
