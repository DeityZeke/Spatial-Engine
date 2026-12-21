using System.IO.Compression;
static partial class Program
{
    internal static readonly JsonSerializerOptions Options=new(){IncludeFields=true};
    static Case[] Cases()
    {
        Case p=new("Pulse"),c=new("Coast","coast",Flux:80,Hours:4);
        return [
            c,c with{Id="Inverted",Mirror=true},
            p,p with{Id="Wide",Patch=3000,Flux=100},p with{Id="Double",Patch=3000},
            p with{Id="Half",Flux=100},p with{Id="Stable",Slope=9},p with{Id="Neutral",Slope=0},
            p with{Id="Unstable",Slope=-1},p with{Id="StableHigh",Slope=9,Lid=3600},
            c with{Id="Ridge",Kind="ridge"},c with{Id="RidgeFine",Kind="ridge",Dx=187.5},
            p with{Id="X750",Dx=750},p with{Id="X187",Dx=187.5},p with{Id="X93",Dx=93.75},
            p with{Id="Z300",Dz=300},p with{Id="Z75",Dz=75},p with{Id="Z37",Dz=37.5},
            p with{Id="Both",Dx=187.5,Dz=75},p with{Id="Step3",Dt=3},p with{Id="Step1",Dt=1.5},
            p with{Id="High",Lid=3600},p with{Id="Stress",Lid=6000},p with{Id="Drag",Lid=3600,Sponge=true},
            p with{Id="Outer",Width=48000,Extent=48000},
            c with{Id="CoastX",Dx=187.5},c with{Id="CoastZ",Dz=75},c with{Id="CoastStep",Dt=3},
            c with{Id="CoastHigh",Lid=3600},c with{Id="CoastOuter",Width=48000,Extent=48000},
            c with{Id="Solar",Kind="solar",Hours=24},
            c with{Id="Original",Kind="solar",Hours=16,Single=true,Dt=12,Dx=750,Dz=300},
            c with{Id="Shallow",Kind="solar",Hours=16,Single=true,Dt=12,Dx=750,Dz=150}
        ];
    }
    static void Campaign(string dir)
    {
        var start=GetTimestamp();
        Directory.CreateDirectory(dir);
        using var summary=new StreamWriter(dir+"/summary.csv");
        using var sections=new StreamWriter(dir+"/profiles.csv");
        using var tracks=new StreamWriter(dir+"/tracks.csv");
        tracks.WriteLine("id,model,t,xCentre,positiveRmsWidth,positiveQ300,positiveQ600,positiveQ900,nearGroundAnomaly,pressureEastMinusWest,peakW,uAxisLow,upperMin,upFraction600");
        using var intervals=new StreamWriter(dir+"/series.jsonl");
        using var work=new StreamWriter(dir+"/ledgers.jsonl");
        using var frames=File.Create(dir+"/frames.gz");
        using var writer=new BinaryWriter(new GZipStream(frames,CompressionLevel.Fastest));
        summary.WriteLine("id,model,time,steps,retries,peak,when,x,z,cells,width,centre,down,onset,reach,after,afterTime,low,lowMin,return,inflow,ascent,descent,maxLow,accel,q600,q1200,net600,net1200,grossHeat600,netHeat600,anomaly600,KE,heatError,mechanicalError,div,pressure,cfl,wall,stop");
        sections.WriteLine("id,model,s,top,air,minU,maxU,axisU,minW,maxW,p50,p95,p99,rise,sink,net,risingFraction,sinkingFraction,spansCells,thetaAnomaly");
        foreach(var s in Cases())foreach(bool c in new[]{false,true})
        {
            string model=c?"C":"B",failure="";
            var clock=GetTimestamp();
            var a=new Slice(s,c,true);
            List<object> series=[];
            int cadence=s.Solar?900:300;
            void Record()
            {
                a.Profiles(sections);
                a.Track(tracks);
                series.Add(a.Snapshot());
                foreach(var field in new[]{a.U,a.W,a.T,a.P})
                    foreach(double f in field)writer.Write((float)f);
            }
            try
            {
                Record();
                for(int t=cadence;t<=s.Hours*3600;t+=cadence)
                {
                    while(a.Time<t)
                    {
                        double prior=a.Time;
                        a.Step(t-prior);
                        a.PeakCheck(a.Time-prior);
                    }
                    Record();
                    Require(GetElapsedTime(clock).TotalSeconds<898&&GetElapsedTime(start).TotalSeconds<3000,"resource");
                }
            }
            catch(ArithmeticException ex){failure=ex.Message;}
            double elapsed=GetElapsedTime(clock).TotalSeconds;
            summary.WriteLine($"{s.Id},{model},{a.Time},{a.Steps},{a.Retries},{a.Peak},{a.PeakAt},{a.PeakX},{a.PeakZ},{a.PeakCells},{a.PeakCells*a.Dx},{a.PeakCentre},{a.MinW},{a.Onset},{a.Reach},{a.AfterPeak},{a.AfterTime},{a.LowMax},{a.LowMin},{a.PeakReturn},{a.MostInflow},{a.Windward},{a.Lee},{a.MaxLow},{a.PeakAcceleration},{a.Lower.Rise/a.Time},{a.Upper.Rise/a.Time},{a.Lower.Net/a.Time},{a.Upper.Net/a.Time},{a.Lower.GrossHeat/a.Time},{a.Lower.NetHeat/a.Time},{a.Lower.NetAnomaly/a.Time},{a.KE},{a.PeakHeatError},{a.PeakEnergyError},{a.WorstDiv},{a.WorstPressure},{a.MaxCfl},{elapsed},{failure}");
            summary.Flush();
            intervals.WriteLine(JsonSerializer.Serialize(new{s,model,a.X,a.Z,a.Floor,a.Input,series,failure},Options));
            work.WriteLine(JsonSerializer.Serialize(new{s.Id,model,a.Work,a.External,a.GrossWork,a.GrossInput,a.KE,a.MaxImpulseError,a.EnergyError,a.HeatError,a.PeakHeatError,a.PeakEnergyError,a.Lower,a.Upper,a.Active,a.Logical,a.FactorBytes,a.Steps,a.Retries,Frequency,a.Setup,a.PredictTicks,a.SolveTicks,a.CorrectTicks,a.BoundaryTicks,a.TransportTicks,a.SurfaceTicks,a.AuditTicks},Options));
            Console.WriteLine($"{s.Id} {model} {a.Time} {elapsed:F3}s {failure}");
        }
    }
}
