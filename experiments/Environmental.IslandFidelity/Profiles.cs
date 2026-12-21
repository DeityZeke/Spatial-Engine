using static System.Math;
using static IslandLab.Atmosphere;
namespace IslandLab;

// All inventories and cumulative sources are divided by total horizontal area.
// Transfer arrays contain the preceding hour's actual donor amounts on upper faces.
sealed class Profiles(Atmosphere a,StreamWriter output)
{
    readonly Scene s=a.S;
    public double Mass,Top,Band,Decile,Low,Moment,AboveGround,Form,FormMoment,FormGround,Reverse,Fall;
    public double ColdWater,ColdCloud,ColdFall,ColdAll,WetKm3,TopSpeed,DownSpeed,PlaneUp,PlaneDown,PlaneVapour,PlaneHeat;
    public double AbsoluteVapour,PlaneCloud,UpArea,DownArea,UpWidth,Active50,Active95,LayerEnergy;
    public int PeakLayer,PeakCell;
    public double? Base,Roof;
    internal const string Header="hour,baseASL,centre,airCells,meanC,meanTheta,meanRH,vapourMm,cloudMm,formedMm,recycledMm,rainMadeMm,coldCloudMm,wetKm3,maxUp,minDown,risingKm2,sinkingKm2,upM3s,downM3s,netM3s,dryStaticWm2,vapourMmHr,cloudMmHr,meanDiv,meanAbsDiv,energyJm2,topWAbsP50,topWAbsP95,donorSensibleWm2";
    public void Measure(int h)
    {
        double high=-1;
        int m=s.Area;
        double mass=a.AirMass/m;
        double area=s.Dx*s.Dx;
        for(int k=0;k<s.Layers;k++)
        {
            double z=a.Height(k),faces=(k+1)*s.Dz;
            int count=0,wet=0;
            double temp=0,theta=0,humid=0,q=0,c=0,pos=0,neg=0,fall=0,cold=0;
            double rise=0,sink=0,up=0,down=0,max=0,min=0,heat=0,vapour=0,cloud=0,div=0,absDiv=0;
            List<double> moving=[];
            int width=0,longest=0;
            for(int j=0;j<m;j++)
            {
                if(j%s.N==0)width=0;
                int i=k*m+j;
                if(a.Bottom[j]>k){width=0;continue;}
                count++;
                double t=a.Air(i),v=a.Vapour[i],l=a.Cloud[i],w=a.W[i];
                ref var f=ref a.Trace!.Air[i];
                temp+=t-273.15;theta+=a.Theta[i];humid+=100*v/Saturation(t,z);
                q+=v*mass;c+=l*mass;
                pos+=f.Form*mass;neg+=f.Reverse*mass;fall+=f.Rain*mass;
                double agl=z-a.Bottom[j]*s.Dz;
                AboveGround+=l*mass*agl;FormGround+=f.Form*mass*agl;
                if(t<273.15)
                {
                    ColdAll+=(v+l)*mass;ColdWater+=v*mass;cold+=l*mass;ColdFall+=f.Rain*mass;
                }
                if(l>=1e-5)wet++;
                rise+=f.Rise*area/3600;sink+=f.Sink*area/3600;
                heat+=f.Heat*Rho*Cp/m/3600;
                vapour+=f.Vapour*Rho/m;cloud+=f.Cloud*Rho/m;
                if(w>.01) {up+=area;longest=Max(longest,++width);}
                else width=0;
                if(w<-.01)down+=area;
                if(Abs(w)>.01)moving.Add(Abs(w));
                if(w>TopSpeed){PeakCell=i;TopSpeed=w;}
                DownSpeed=Min(DownSpeed,w);
                max=Max(max,w);min=Min(min,w);
                double d=(a.U[i]+a.V[i]-(j%s.N==0?0:a.U[i-1])-(j<s.N?0:a.V[i-s.N]))/s.Dx;
                div+=d;absDiv+=Abs(d);
            }
            moving.Sort();
            double Quantile(double p)=>moving.Count==0?0:moving[(int)Ceiling(p*moving.Count)-1];
            if(faces==1200)
            {
                PlaneUp=rise;PlaneDown=sink;PlaneVapour=vapour;PlaneHeat=heat;PlaneCloud=cloud;
                UpArea=up/1e6;DownArea=down/1e6;UpWidth=longest*s.Dx;
                Active50=Quantile(.5);Active95=Quantile(.95);
                for(int j=0;j<m;j++)AbsoluteVapour+=Abs(a.Trace!.Air[k*m+j].Vapour)*Rho/m;
            }
            double km3=wet*area*s.Dz/1e9;
            if(wet!=0){Base??=k*s.Dz;Roof=faces;}
            Mass+=c;Moment+=c*z;ColdCloud+=cold;WetKm3+=km3;
            if(k==s.Layers-1)Top=c;
            double Above(double level)=>Clamp((faces-level)/s.Dz,0,1);
            Band+=c*Above(s.Ceiling-300);
            Decile+=c*Above(.9*s.Ceiling);
            Low+=c*(1-Above(1500));
            Form+=pos;FormMoment+=pos*z;Reverse+=neg;Fall+=fall;
            if(pos>high){high=pos;PeakLayer=k;}
            double energy=theta*mass*Cp+Latent*q;
            LayerEnergy+=energy;
            // Reconstruct signed cp*(T - reference) from the two donor heights.
            double sensible=heat-Rho*Gravity*(z*rise-(z+s.Dz)*sink)/(m*area);
            output.WriteLine($"{h},{k*s.Dz},{z},{count},{temp/count},{theta/count},{humid/count},{q},{c},{pos},{neg},{fall},{cold},{km3},{max},{min},{up/1e6},{down/1e6},{rise},{sink},{rise-sink},{heat},{vapour},{cloud},{div/count},{absDiv/count},{energy},{Quantile(.5)},{Quantile(.95)},{sensible}");
        }
    }
}
