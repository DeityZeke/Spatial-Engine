sealed partial class Slice
{
    readonly Diffusion? mixing;
    public long ViscousTicks,ThermalTicks,RetryTicks;
    public double InternalHeat;
    public double Diff300=>mixing?.Diff300??0;
    public double Diff600=>mixing?.Diff600??0;
    public double Diff1200=>mixing?.Diff1200??0;
    public double InternalMix=>mixing?.InternalMix??0;
    public double Weight(double dt)=>mixing?.Weight(dt)??0;
    void Diffuse(double[] values,Field field,double dt,ref Ledger ledger)=>mixing!.Apply(values,field,dt,ref ledger);
}
