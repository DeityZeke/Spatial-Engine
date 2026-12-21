namespace IslandLab;

sealed partial class Atmosphere
{
    // Restart at an accepted step. Rebuild disposable factors and drop external probes and clocks.
    public Atmosphere Fork()
    {
        var a=new Atmosphere(S,new ColumnGeometry(n,n,S.Layers,dx,dz,Bottom),Vapour.Length==0);
        U.CopyTo(a.U,0);V.CopyTo(a.V,0);W.CopyTo(a.W,0);Theta.CopyTo(a.Theta,0);
        Pressure.CopyTo(a.Pressure,0);Vapour.CopyTo(a.Vapour,0);Cloud.CopyTo(a.Cloud,0);Tag.CopyTo(a.Tag,0);
        Ground.CopyTo(a.Ground,0);Store.CopyTo(a.Store,0);Sunlight.CopyTo(a.Sunlight,0);
        Evap.CopyTo(a.Evap,0);Rainfall.CopyTo(a.Rainfall,0);RainRate.CopyTo(a.RainRate,0);
        a.Time=Time;a.Steps=Steps;a.Solves=Solves;a.Shortest=Shortest;
        a.Solar=Solar;a.Reflected=Reflected;a.Loss=Loss;a.Sensible=Sensible;
        a.Evaporated=Evaporated;a.Condensed=Condensed;a.Recycled=Recycled;a.Deposited=Deposited;
        a.MaxCfl=MaxCfl;a.WorstResidual=WorstResidual;a.MaxSpeed=MaxSpeed;
        a.MaxEnergyError=MaxEnergyError;a.MaxWaterError=MaxWaterError;a.MaxLeak=MaxLeak;
        a.DragImpulse=DragImpulse;a.DragEnergy=DragEnergy;
        return a;
    }
}
