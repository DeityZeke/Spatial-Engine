namespace Dynamics.Energy;

// Intensive state in K. Cumulative transfers in J, positive into the pair (or A).
public readonly record struct HeatBalance(double A,double B,double SuppliedJ=0,double ReservoirJ=0,double IntoAJ=0)
{
    internal bool Valid=>A>=0&&B>=0&&double.IsFinite(A)&&double.IsFinite(B)&&
        double.IsFinite(SuppliedJ)&&double.IsFinite(ReservoirJ)&&double.IsFinite(IntoAJ);
}

public sealed class HeatPair
{
    readonly double ca,cb,link,ka,kb;
    public HeatPair(double capacityA,double capacityB,double between,double exteriorA,double exteriorB)
    {
        (ca,cb,link,ka,kb)=(capacityA,capacityB,between,exteriorA,exteriorB);
        if(!(ca>0&&cb>0&&link>=0&&ka>=0&&kb>=0&&double.IsFinite(ca+cb+link+ka+kb)))
            throw new ArgumentOutOfRangeException(nameof(capacityA));
    }
    public double StoredJ(HeatBalance s)=>ca*s.A+cb*s.B;

    /// <summary>Checks only interval stability. State, powers and representability are checked by Step.</summary>
    public bool SupportsStep(double seconds) =>
        seconds > 0 && double.IsFinite(seconds) && Stable(seconds);

    private bool Stable(double seconds) =>
        seconds*(link+ka)<=ca*.2&&seconds*(link+kb)<=cb*.2;

    // Explicit midpoint exchange adapted from 0e1dac0. One accepted interval,
    // independent source powers, time-varying reservoir, no clock or publisher.
    public HeatBalance Step(HeatBalance s,double seconds,double wattsA,double wattsB,double reservoirK)
    {
        if(!s.Valid||!(seconds>0&&double.IsFinite(seconds)&&reservoirK>=0&&double.IsFinite(reservoirK)&&
            wattsA>=0&&wattsB>=0&&double.IsFinite(wattsA+wattsB)&&
            Stable(seconds)))
            throw new ArgumentOutOfRangeException(nameof(seconds));
        double q=link*(s.B-s.A);
        double a=s.A+.5*seconds*(wattsA+q+ka*(reservoirK-s.A))/ca;
        double b=s.B+.5*seconds*(wattsB-q+kb*(reservoirK-s.B))/cb;
        double transfer=seconds*link*(b-a);
        double ra=seconds*ka*(reservoirK-a),rb=seconds*kb*(reservoirK-b);
        HeatBalance next=new(s.A+(seconds*wattsA+transfer+ra)/ca,s.B+(seconds*wattsB-transfer+rb)/cb,
            s.SuppliedJ+seconds*(wattsA+wattsB),s.ReservoirJ+ra+rb,s.IntoAJ+transfer);
        if(!next.Valid||!double.IsFinite(StoredJ(next)))throw new ArithmeticException();
        return next;
    }
}
