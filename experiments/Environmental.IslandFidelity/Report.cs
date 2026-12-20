using System.IO.Compression;
using System.Text.Json;
using static System.Math;
namespace IslandLab;

static class Report
{
    public static List<Hour> Rows(string dir,string id,StreamWriter budgets)
    {
        string dest=Path.Combine(dir,"profiles");
        Directory.CreateDirectory(dest);
        StreamWriter Zip(string name)=>new(new GZipStream(File.Create($"{dest}/{id}-{name}.csv.gz"),CompressionLevel.Fastest));
        using var layers=Zip("altitude");
        using var covers=Zip("material");
        using var stations=Zip("stations");
        using var hourly=new StreamWriter($"{dest}/{id}-hourly.csv");
        layers.WriteLine(Profiles.Header);
        covers.WriteLine("hour,material,count,meanC,storedJm2,meanStore,minStore,maxStore,depleted,inputJ,lossJ,transferJ,evapMm,rainMm");
        stations.WriteLine("hour,station,x,y,type,ground,requestASL,actualASL,actualAGL,groundC,airC,air300C,u,v,w,rh,cloudGkg,tagGkg,rainMm");
        hourly.WriteLine(Hour.Header);
        var s=Run.Case(id);
        var a=new Atmosphere(s){Trace=new(s)};
        var ledger=new Budget(s);
        bool lake=a.Type.Contains(Cover.Lake);
        List<Hour> rows=[];
        double rain=0,form=0,reverse=0;
        foreach(var line in File.ReadLines($"{dir}/{id}.csv").Skip(1))
        {
            int h=rows.Count;
            Run.Load(a,h);
            ledger.Check(a,h);
            if(h>0 && (h%24==0 || id=="E" && h==12 || (id is "Positive" or "Negative") && h==6))
                ledger.Output(budgets,h);
            var row=new Hour(a,h,double.Parse(line.Split(',')[4]),layers,covers,stations);
            form+=row.P.Form;rain+=row.P.Fall;reverse+=row.P.Reverse;
            Checks.Need(Abs(form-a.Condensed)<1e-6 && Abs(rain-a.Deposited)<1e-6 &&
                Abs(reverse-a.Recycled)<1e-6 && Abs(a.Rainfall.Average()-rain)<1e-6,"phase reconciliation");
            hourly.WriteLine(row.Row(lake));
            rows.Add(row);
        }
        return rows;
    }

    internal const string DailyHeader="id,day,land,ocean,lake,air,dayHigh,nightLow,inputMJ,lossMJ,storedMJ,netW,vapour,cloud,waterGain,evap,rain,formed,recycled,peakRain,speed,meanSpeed,dayMax,nightMin,offHours,offKm,shoreContrast,solveSec";
    static void Daily(string id,List<Hour> rows,StreamWriter file)
    {
        for(int day=1;day*24<rows.Count;day++)
        {
            var window=rows.GetRange(24*(day-1)+1,24);
            var light=window.Take(12);var dark=window.Skip(12);
            Hour e=window[^1],b=rows[24*(day-1)];
            string? lake=e.HasLake?window.Average(x=>x.Lake).ToString():null;
            object?[] values=[id,day,window.Average(x=>x.Land),window.Average(x=>x.Ocean),lake,window.Average(x=>x.Air),
                light.Max(x=>x.MaxT),dark.Min(x=>x.MinT),(e.SolarIn-b.SolarIn)/1e6,(e.Cooling-b.Cooling)/1e6,
                (e.Stored-b.Stored)/1e6,(e.Stored-b.Stored)/86400,e.Vapour,e.P.Mass,e.Vapour+e.P.Mass-b.Vapour-b.P.Mass,
                e.Evap-b.Evap,e.Deposit-b.Deposit,window.Sum(x=>x.P.Form),window.Sum(x=>x.P.Reverse),
                e.PeakRain,window.Max(x=>x.Speed),window.Average(x=>x.MeanSpeed),light.Max(x=>x.Shore),dark.Min(x=>x.Shore),
                dark.Count(x=>x.Shore<-.05),dark.Sum(x=>Max(0,-x.Shore))*3.6,window.Average(x=>x.BeachT-x.SeaT),window.Sum(x=>x.Wall)/1000];
            file.WriteLine(string.Join(",",values));
        }
    }

    const string SummaryHeader="id,hours,massHours,topPct,top300Pct,top10Pct,below1500Pct,cloudZ,cloudAGL,formZ,formAGL,peakFormLayer,wetHours,wetPeakKm3,coldWaterPct,coldCloudPct,coldRainPct,evap,formed,recycled,rain,peakRain,vapour,cloud,airGain,lakeExport,grossUp,grossDown,netVapour,heat,peakW,downW,peakHour,x,y,z,peakWidth,meanUpArea,meanDownArea,nearAirRMS,peakShore,absWaterError,absEnergyError,solveSec";
    static void Summary(string id,List<Hour> rows,List<Hour> reference,StreamWriter file,int length)
    {
        int n=Min(length,rows.Count-1);
        var w=rows.GetRange(1,n);
        double Sum(Func<Profiles,double> select)=>w.Sum(x=>select(x.P));
        double mass=Sum(p=>p.Mass),form=Sum(p=>p.Form);
        double? Ratio(double a,double b)=>b>0?a/b:null;
        double? Share(Func<Profiles,double> f)=>Ratio(100*Sum(f),mass);
        Hour last=w[^1],peak=w.MaxBy(x=>x.P.TopSpeed)!;
        int common=Min(n,reference.Count-1);
        double rms=Sqrt(w.Take(common).Average(x=>x.Probe.Zip(reference[x.H].Probe,(a,b)=>(a-b)*(a-b)).Average()));
        var s=Run.Case(id);
        double[] formed=new double[s.Layers];
        var state=new Atmosphere(s){Trace=new(s)};
        for(int h=1;h<=n;h++)
        {
            Run.Load(state,h);
            for(int i=0;i<s.Count;i++)formed[i/s.Area]+=state.Trace.Air[i].Form;
        }
        object?[] values=[id,n,mass,Share(p=>p.Top),Share(p=>p.Band),Share(p=>p.Decile),Share(p=>p.Low),
            Ratio(Sum(p=>p.Moment),mass),Ratio(Sum(p=>p.AboveGround),mass),Ratio(Sum(p=>p.FormMoment),form),
            Ratio(Sum(p=>p.FormGround),form),form>0?state.Height(Array.IndexOf(formed,formed.Max())):null,
            w.Count(x=>x.P.WetKm3>0),w.Max(x=>x.P.WetKm3),Ratio(100*Sum(p=>p.ColdAll),mass+w.Sum(x=>x.Vapour)),
            Share(p=>p.ColdCloud),Ratio(100*Sum(p=>p.ColdFall),last.Deposit),
            last.Evap,form,Sum(p=>p.Reverse),last.Deposit,last.PeakRain,last.Vapour,last.P.Mass,
            last.Vapour+last.P.Mass-rows[0].Vapour,last.ExportLake,Sum(p=>p.PlaneUp)/n,Sum(p=>p.PlaneDown)/n,
            Sum(p=>p.PlaneVapour),Sum(p=>p.PlaneHeat)/n,peak.P.TopSpeed,w.Min(x=>x.P.DownSpeed),peak.H,peak.PeakX,peak.PeakY,
            peak.TopWind,w.Max(x=>x.P.UpWidth),Sum(p=>p.UpArea)/n,Sum(p=>p.DownArea)/n,rms,w.Max(x=>x.Shore),
            w.Max(x=>Abs(x.WaterError)),w.Max(x=>Abs(x.Error)),w.Sum(x=>x.Wall)/1000];
        file.WriteLine(string.Join(",",values));
    }
    public static void Build(string dir,string[] ids)
    {
        using var days=new StreamWriter($"{dir}/daily.csv");
        using var windows=new StreamWriter($"{dir}/rolling.csv");
        using var coast=new StreamWriter($"{dir}/reversal.csv");
        windows.WriteLine("id,endDay,maxAbsDailyK,maxAbsDailyMm,maxAbsDailyW,absWeekK,weekMm,passes");
        coast.WriteLine("id,day,peakOnshore,firstSurface,firstLowAir,firstColumn,firstPressure,firstOffshore,firstThreshold,longestHours,qualifies,minHour,minWind,upperAtMin,columnAtMin,pressureAtMin");
        using var budgets=new StreamWriter($"{dir}/budget.csv");
        budgets.WriteLine("id,hour,maxLayerJm2,maxLayerMm,maxCloudMm,maxSlabJm2,maxStoreMm,topFormMm,topReverseMm,cloudFromBelowMm,topRainMm,topRemainingMm");
        using var summary=new StreamWriter($"{dir}/summary.csv");
        days.WriteLine(DailyHeader);summary.WriteLine(SummaryHeader);
        List<Hour>? reference=null;
        foreach(string id in ids)
        {
            var rows=Rows(dir,id,budgets);
            reference??=rows;
            Daily(id,rows,days);
            Trend.Check(id,rows,windows,coast);
            foreach(int n in new[]{24,48,72,168,336,720,rows.Count-1}.Distinct().Where(n=>n<rows.Count))
                Summary(id,rows,reference,summary,n);
            Console.WriteLine($"{id} {rows.Count} frames reconciled");
        }
    }
}
