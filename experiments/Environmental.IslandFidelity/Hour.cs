using static System.Math;
using static IslandLab.Atmosphere;
namespace IslandLab;

sealed class Hour
{
    public int H,Steps,PeakX,PeakY,Depleted,MaxStoreX,MaxStoreY;
    public double Land,Ocean,Lake,Air,MinT,MaxT,Stored,Error,WaterError,SolarIn,Cooling,Evap,Deposit,Vapour,Surface,
        PeakRain,ExportLake,PeakGain,PeakLoss,Speed,MeanSpeed,Shore,Return,Upper,SeaT,BeachT,AirLand,AirSea,
        PressureDifference,Head,TopWind,Wall,MaxRH;
    public double[] Probe=[];
    public bool HasLake;
    public Profiles P=null!;

    public Hour(Atmosphere a,int h,double ms,StreamWriter layers,StreamWriter covers,StreamWriter stations)
    {
        var s=a.S;
        int m=s.Area,n=s.N;
        H=h;Steps=(int)a.Steps;Wall=ms;
        var trace=a.Trace!;
        P=new(a,layers);
        P.Measure(h);
        PeakX=P.PeakCell%n;PeakY=P.PeakCell%m/n;
        TopWind=(P.PeakCell/m+1)*s.Dz;
        MinT=a.Ground.Min()-273.15;MaxT=a.Ground.Max()-273.15;
        var b=a.Balance();
        Stored=b.DeltaJ;Error=b.EnergyError;WaterError=b.WaterError;
        SolarIn=a.Solar-a.Reflected;Cooling=a.Loss;Evap=a.Evaporated;Deposit=a.Deposited;
        PeakRain=a.Rainfall.Max();Surface=a.Store.Average();
        Vapour=a.Vapour.Sum()*a.AirMass/m;
        for(int i=0;i<s.Count;i++)
        {
            if(i/m<a.Bottom[i%m])continue;
            Air+=(a.Air(i)-273.15)/a.Active;
            MaxRH=Max(MaxRH,100*a.Vapour[i]/Saturation(a.Air(i),a.Height(i/m)));
            double speed=Sqrt(a.X(i)*a.X(i)+a.Y(i)*a.Y(i)+a.Z(i)*a.Z(i));
            Speed=Max(Speed,speed);MeanSpeed+=speed/a.Active;
            if(a.Type[i%m]!=Cover.Lake)ExportLake+=a.Tag[i]*a.AirMass/m;
        }
        int land=0;
        double budget=0,water=0;
        foreach(var type in Enum.GetValues<Cover>())
        {
            int count=0,dry=0;
            double degrees=0,mm=0,incoming=0,outgoing=0,sensible=0,evap=0,rain=0;
            double low=double.MaxValue,high=0;
            var slab=Terrain.Surface[(int)type];
            for(int j=0;j<m;j++)
            {
                if(a.Type[j]!=type)continue;
                count++;degrees+=a.Ground[j]-273.15;
                ref var f=ref trace.Surface[j];
                mm+=a.Store[j];incoming+=f.Sun;outgoing+=f.Loss;
                sensible+=f.Sensible;evap+=f.Evap;rain+=f.Rain;
                low=Min(low,a.Store[j]);high=Max(high,a.Store[j]);
                if(a.Store[j]<=1e-10)dry++;
                double gain=a.Store[j]-slab.Store;
                if(gain>PeakGain){PeakGain=gain;MaxStoreX=j%n;MaxStoreY=j/n;}
                PeakLoss=Min(PeakLoss,gain);
            }
            if(count==0)continue;
            if(type==Cover.Lake){HasLake=true;Lake=degrees/count;}
            else if(type==Cover.Ocean)Ocean=degrees/count;
            else {Land+=degrees;land+=count;}
            Depleted+=dry;
            double e=(degrees-20*count)*slab.Capacity/m;
            budget+=e;water+=mm/m;
            covers.WriteLine($"{h},{type},{count},{degrees/count},{e},{mm/count},{low},{high},{dry},{incoming/m},{outgoing/m},{sensible/m},{evap/m},{rain/m}");
        }
        Land/=land;
        Checks.Need(Abs(water-Surface)<1e-7 && double.IsFinite(budget),"partition");
        int shore=m/2;
        while(a.Type[shore+1]==Cover.Ocean)shore++;
        int ground=Max(a.Bottom[shore],a.Bottom[shore+1]);
        SeaT=a.Ground[shore]-273.15;BeachT=a.Ground[shore+1]-273.15;
        int depth=(int)(300/s.Dz);
        for(int k=0;k<depth;k++)
        {
            int i=shore+(k+ground)*m;
            Shore+=a.U[i]/depth;AirSea+=(a.Air(i)-273.15)/depth;
            AirLand+=(a.Air(i+1)-273.15)/depth;PressureDifference+=(a.Pressure[i]-a.Pressure[i+1])/depth;
        }
        for(int k=ground;k<s.Layers;k++)
        {
            int i=shore+k*m;
            Head+=(a.Theta[i+1]-a.Theta[i])*s.Dz;
            if(k>=ground+depth)Return=Min(Return,a.U[i]);
            if(k>=s.Layers-depth)Upper+=a.U[i]/depth;
        }
        Probe=new double[Terrain.Sites.Length];
        var frame=new Frame(a);
        int station=0;
        foreach(var site in Terrain.Sites)
        {
            int j=s.Index(site.X,site.Y);
            double baseZ=a.Bottom[j]*s.Dz;
            var r=frame.Sample(site.X,site.Y,baseZ+2,a.Time)!.Value;
            for(int k=0;k<depth;k++) Probe[station]+=a.Air(j+(a.Bottom[j]+k)*m)/depth;
            stations.WriteLine($"{h},{site.Name},{site.X},{site.Y},{r.Material},{baseZ},{baseZ+2},{r.LayerCentre},{r.LayerCentre-baseZ},{r.SurfaceC},{r.AirC},{Probe[station++]-273.15},{r.U},{r.V},{r.W},{r.Humidity},{r.Cloud},{r.Lake},{r.Accumulation}");
        }
    }
    public static readonly string Header="h,steps,landC,oceanC,lakeC,airC,minC,maxC,storedJ,energyError,waterError,inJ,lossJ,evap,rain,vapour,surface,peakRain,lakeExport,maxGain,minGain,wetX,wetY,depleted,peakSpeed,meanSpeed,shore,return,upper,seaC,beachC,seaAir,landAir,pressurePa,contrastKm,peakX,peakY,peakASL,wallMs,rh,cloud,top,band,decile,below1500,cloudMoment,cloudAGL,form,formMoment,formAGL,recycled,fall,coldWater,coldCloud,coldFall,wetKm3,cloudBase,cloudTop,peakW,minW,rise,sink,vapourFlux,heatFlux,cloudFlux,upKm2,downKm2,widthM,p50,p95";
    public string Row(bool lake)=>string.Join(",",new object?[]{H,Steps,Land,Ocean,lake?Lake:null,Air,MinT,MaxT,Stored,Error,WaterError,SolarIn,Cooling,Evap,Deposit,Vapour,Surface,PeakRain,ExportLake,PeakGain,PeakLoss,MaxStoreX,MaxStoreY,Depleted,Speed,MeanSpeed,Shore,Return,Upper,SeaT,BeachT,AirSea,AirLand,PressureDifference,Head,PeakX,PeakY,TopWind,Wall,MaxRH,P.Mass,P.Top,P.Band,P.Decile,P.Low,P.Moment,P.AboveGround,P.Form,P.FormMoment,P.FormGround,P.Reverse,P.Fall,P.ColdAll,P.ColdCloud,P.ColdFall,P.WetKm3,P.Base,P.Roof,P.TopSpeed,P.DownSpeed,P.PlaneUp,P.PlaneDown,P.PlaneVapour,P.PlaneHeat,P.PlaneCloud,P.UpArea,P.DownArea,P.UpWidth,P.Active50,P.Active95});
}
