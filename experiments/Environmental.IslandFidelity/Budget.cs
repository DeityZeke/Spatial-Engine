using static System.Math;
using static IslandLab.Atmosphere;
namespace IslandLab;

// Independent layer inventories against the integrated face transfers, including
// surface sources at each column's actual elevation and any split surface coupling.
sealed class Budget(Scene s)
{
    struct Layer {public double Energy,Water,Cloud;}
    readonly Layer[] prior=new Layer[s.Layers];
    readonly double[] oldT=new double[s.Area],oldStore=new double[s.Area];
    public double MaxLayerJ,MaxLayerMm,MaxCloudMm,MaxSlabJ,MaxStoreMm;
    public double Form,Reverse,FromBelow,Rain,Final;
    public void Check(Atmosphere a,int h)
    {
        int m=s.Area,depth=s.Spread?(int)(300/s.Dz):1;
        double belowE=0,belowV=0,belowC=0;
        for(int k=0;k<s.Layers;k++)
        {
            Layer current=default;
            double topE=0,topC=0,topV=0,sensible=0,evap=0,rain=0,form=0,reverse=0;
            for(int j=0;j<m;j++)
            {
                if(k<a.Bottom[j])continue;
                int i=j+k*m;
                double fac=a.AirMass/m;
                current.Energy+=fac*(Cp*a.Theta[i]+Latent*a.Vapour[i]);
                current.Water+=fac*(a.Vapour[i]+a.Cloud[i]);current.Cloud+=fac*a.Cloud[i];
                ref var f=ref a.Trace!.Air[i];
                topC+=f.Cloud*Rho/m;topV+=f.Vapour*Rho/m;
                topE+=(f.Heat*Cp+f.Vapour*Latent)*Rho/m;
                rain+=f.Rain*fac;form+=f.Form*fac;reverse+=f.Reverse*fac;
                ref var g=ref a.Trace.Surface[j];
                if(k-a.Bottom[j]<depth)
                {
                    sensible+=g.Sensible/(m*depth);
                    evap+=g.Evap/(m*depth);
                }
                if(k!=a.Bottom[j])continue;
                if(h>0)
                {
                    var slab=Terrain.Surface[(int)a.Type[j]];
                    MaxSlabJ=Max(MaxSlabJ,Abs((a.Ground[j]-oldT[j])*slab.Capacity-
                        (g.Sun-g.Loss-g.Sensible-g.Evap*Latent)));
                    MaxStoreMm=Max(MaxStoreMm,Abs(a.Store[j]-oldStore[j]-g.Rain+g.Evap));
                }
                oldT[j]=a.Ground[j];oldStore[j]=a.Store[j];
            }
            if(h>0)
            {
                var old=prior[k];
                MaxLayerJ=Max(MaxLayerJ,Abs(current.Energy-old.Energy-sensible-evap*Latent+topE-belowE));
                MaxLayerMm=Max(MaxLayerMm,Abs(current.Water-old.Water-evap+rain+topV+topC-belowV-belowC));
                MaxCloudMm=Max(MaxCloudMm,Abs(current.Cloud-old.Cloud-form+reverse+rain+topC-belowC));
            }
            if(k==s.Layers-1)
            {
                Form+=form;Reverse+=reverse;Rain+=rain;FromBelow+=belowC;Final=current.Cloud;
            }
            prior[k]=current;
            belowE=topE;belowV=topV;belowC=topC;
        }
        Checks.Need(belowE==0 && belowV==0 && belowC==0,"lid");
    }
    public void Output(StreamWriter file,int h)
        =>file.WriteLine($"{s.Name},{h},{MaxLayerJ},{MaxLayerMm},{MaxCloudMm},{MaxSlabJ},{MaxStoreMm},{Form},{Reverse},{FromBelow},{Rain},{Final}");
}
