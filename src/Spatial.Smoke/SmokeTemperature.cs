namespace SpatialLab.Smoke;

// Independent, immutable Celsius observations in local metres.
// Null means unavailable. The supplied maximum must bound every valid sample.
public abstract class SmokeTemperature(double maximumCelsius)
{
    public double MaximumCelsius {get;}=maximumCelsius;
    public abstract double? Sample(double x,double y,double z);
}

public sealed partial class SmokeField
{
    public SmokeTemperature? Temperature {get;private set;}
    public long TemperatureReads {get;private set;}
    public long MissingTemperatures {get;private set;}
    public bool ShearMixing {get;set;}
    public long ShearReads {get;private set;}
    public static double Influence(double celsius)=>Math.Clamp(1+(celsius-20)/80,.25,2);
    public void ObserveTemperature(SmokeTemperature? observation)
    {
        if(observation!=null&&!double.IsFinite(observation.MaximumCelsius))
            throw new ArgumentException("Expected a finite Celsius bound");
        Temperature=observation;
    }
    double LocalRise(Site p,int w=1,int h=1)
    {
        if(Temperature==null)return Rise;
        TemperatureReads++;
        double? c=Temperature.Sample((p.X+w*.5)*.25,(p.Y+h*.5)*.25,(p.Z+w*.5)*.25);
        if(c==null){MissingTemperatures++;return Rise;}
        if(!(c<=Temperature.MaximumCelsius+1e-9&&double.IsFinite(c.Value)))
            throw new ArithmeticException("Temperature outside declared support");
        return Rise*Influence(c.Value);
    }

    // Tangential speed averaged on each side of a shared horizontal contact.
    double Mixing(Site face,int width)
    {
        if(!ShearMixing||Drift==null)return 0;
        ShearReads+=2;
        double du=Drift.Normal(face,0,width,1)-Drift.Normal(face.Shift(1,-1),0,width,1);
        return Math.Min(.18,.08*.25*Math.Abs(du));
    }
}
