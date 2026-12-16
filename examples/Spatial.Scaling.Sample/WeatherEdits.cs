using System.Numerics;
using SpatialLab.Scaling;
using SpatialLab.Flow;
internal static partial class Program
{
    static void WeatherEdits()
    {
        var tape=WeatherRun.Tape();
        List<object> rows=[];
        foreach(int d in new[]{16,3})
        foreach(int kind in new[]{2,5})
        {
            var normalized=new WeatherCache(4);
            var history=normalized.Bind(tape[0],d,1,out _);
            var held=WeatherRun.Points(512);
            var saved=held.Select(history.Sample).ToArray();
            for(int frame=1;frame<tape.Length;frame+=2)
            {
                var scene=tape[kind==5?frame:0];
                var speed=WeatherRun.Strength(kind,(frame/6)/10d);
                var v=normalized.Bind(scene,d,speed,out var change);
                if(change==null && frame%6!=1) continue;
                var r=new WeatherResponse(scene,d,0,speed,out var w,out _,out var writer);
                var field=writer!.Data;
                double peak=0,sum=0;
                int differing=0,state=0;
                for(int i=0;i<field.Length;i++)
                {
                    var b=v.Sample(CenterOf(scene.Box,i));var a=field[i];
                    Check((a.State<=AirState.Solid)==(b.State<=AirState.Solid),"weather coverage");
                    if(!WebField.Equal(a,b)) differing++;
                    if(a.State!=b.State) state++;
                    double e=Vector3.Distance(a.Velocity,b.Velocity);
                    sum+=e*e;peak=Math.Max(peak,e);
                }
                for(int i=0;i<held.Length;i++) Check(WebField.Equal(saved[i],history.Sample(held[i])),"weather snapshot");
                rows.Add(new{d,kind,frame,speed,edit=change!=null,differing,state,local=peak/speed,rms=Math.Sqrt(sum/field.Length)/speed,
                    w.Recovery,w.Adjusted,w.Exchanges,w.Merges});
            }
            Save("edited-errors",rows);
            Console.WriteLine($"PASS W{kind} E{d} {checks}");
        }
    }
}
