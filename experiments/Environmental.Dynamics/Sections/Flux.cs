sealed partial class Slice
{
    readonly ScalarFlux? correction;
    public long ExtraBytes=>correction?.ExtraBytes??0;
    public long Proposals=>correction?.Proposals??0;
    public long Limited=>correction?.Limited??0;
    public long Blocked=>correction?.Blocked??0;
    public long BuildTicks=>correction?.BuildTicks??0;
    public long ApplyTicks=>correction?.ApplyTicks??0;
    public double C300=>correction?.C300??0;
    public double C600=>correction?.C600??0;
    public double C1200=>correction?.C1200??0;
    public double GrossCorrection=>correction?.GrossCorrection??0;
    public Plane LowPlane;
    void ObserveLower(int i,double dt)
    {
        if(tw[i]==0||(i%Z+1)*Dz!=300)return;
        int j=tw[i]>0?i:i+1;
        LowPlane.Add(tw[i]*Dx*dt,T[j],T[j]-Base(j%Z));
    }

    internal void Prescribed(double dt)
    {
        Ledger ledger=new();
        RequireSolenoidal(dt);
        Transport(dt,ref ledger);
    }
    void RequireSolenoidal(double dt)
    {
        U.CopyTo(tu,0);W.CopyTo(tw,0);
        if(Boundary(dt)>.85||WorstDiv>1e-10)throw new ArithmeticException("prescribed velocity");
    }
}
