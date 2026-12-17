using static SpatialLab.Scaling.HeaterRoom;
using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    sealed class SpreadAudit
    {
        internal readonly List<object> Splits=[];
        internal readonly double[] LeafSeconds=new double[3];
        internal long Fine,Tiny,Blocked,Diffuse,Half;
        internal RoomPoint Source;
        internal RoomView? Reference;
        readonly Dictionary<(RoomPoint,int),double> first=[];
        static double Distance(RoomPoint p,int h,RoomPoint s)
        {
            double x=p.X+.5*h-s.X-.5,y=p.Y+.5*h-s.Y-.5,z=p.Z+.5*h-s.Z-.5;
            return Math.Sqrt(x*x+y*y+z*z)/4;
        }
        internal void Inspect(RoomHeat h,double dt)
        {
            if(dt==0)
            {
                var census=h.Census();
                for(int d=0;d<3;d++) LeafSeconds[d]+=.1*census.retained[d];
                return;
            }
            if(dt<0) return;
            foreach(var e in h.Events)
                if(e.Kind=="source") Splits.Add(new{time=h.Seconds,e.P,e.H,e.Kind,distance=Distance(e.P,e.H,Source)});
            foreach(var (p,size,power,largest,estimate) in h.Influences(dt))
            {
                if(power==0) continue;
                if(size>1) first.TryAdd((p,size),h.Seconds);
                if(estimate<=.01) continue;
                if(size==1){Blocked++;continue;}
                double share=largest/power;
                if(share<=.5) Diffuse++;
                if(estimate*.5>.01) Half++;
                double error=0;
                var v=h.Publish();
                for(int z=0;z<size;z++)
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                {
                    var q=p.Offset(x,y,z);
                    error=Math.Max(error,Math.Abs(v.Sample(q)-Reference!.Sample(q)));
                }
                Splits.Add(new{time=h.Seconds,P=p,H=size,Kind="transfer",distance=Distance(p,size,Source),
                    estimate,share,delay=h.Seconds-first[(p,size)],priorError=error});
            }
        }
    }

    static void LocalPolicy()
    {
        List<object> rows=[],summaries=[];
        var spread=new SpreadAudit();
        for(int scenario=0;scenario<4;scenario++)
        {
            int[] modes=[-1,-2,0,3];
            var fields=modes.Select(m=>LocalRoom(m,scenario,true)).ToArray();
            int[] arrival=new int[4];
            var boxes=Destinations[scenario].Concat([First,Second]).Select(p=>p.Block(8)).Distinct().ToArray();
            if(scenario==1) fields[2].Audit=spread.Inspect;
            for(int step=0;step<3600;step++)
            {
                if(step%10==0)
                {
                    foreach(var h in fields) Stimulus(h,scenario,step/10);
                    if(step%100==0) LocalBudget();
                }
                if(scenario==1)
                {
                    spread.Source=step<60?First:Second;
                    if(step<240) spread.Reference=fields[0].Publish();
                }
                long previousMerges=fields[2].Merges;
                foreach(var h in fields) h.Advance(.1);
                if(scenario==1 && fields[2].Merges==previousMerges)
                {
                    var changes=fields[2].FineChange();
                    spread.Fine+=changes.Fine;spread.Tiny+=changes.Tiny;
                }
                if(step%10!=9) continue;
                int sec=step/10+1;
                if(sec>24 && sec is not (60 or 120 or 240 or 360)) continue;
                var reference=fields[0].Publish();
                double peakRef=0;
                Vector3 centerRef=default;
                for(int i=0;i<4;i++)
                {
                    var h=fields[i];
                    VerifyRoom(h);
                    var v=h.Publish();
                    var edge=h.Seam();
                    double peak=0,max=0,seam=0,sum=0,cx=0,cy=0,cz=0,front=0;
                    int j=0;
                    foreach(var c in v.Cells)
                    {
                        peak=Math.Max(peak,c.Temperature);
                        cx+=c.Energy*(c.P.X+.5*c.H)/4;
                        cy+=c.Energy*(c.P.Y+.5*c.H)/4;
                        cz+=c.Energy*(c.P.Z+.5*c.H)/4;
                        for(int z=0;z<c.H;z++)
                        for(int y=0;y<c.H;y++)
                        for(int x=0;x<c.H;x++)
                        {
                            var p=c.P.Offset(x,y,z);
                            double error=Math.Abs(c.Temperature-reference.Sample(p));
                            if(Array.IndexOf(boxes,p.Block(8))>=0) max=Math.Max(max,error);
                            if(edge[j]) seam=Math.Max(seam,error);
                            sum+=error*error;
                            if(p.Y==3 && p.Z==3 && c.Temperature>20.05) front=Math.Max(front,(p.X+.5)/4);
                        }
                        j++;
                    }
                    double total=h.Energy;
                    var center=new Vector3((float)(cx/total),(float)(cy/total),(float)(cz/total));
                    if(i==0){peakRef=peak;centerRef=center;}
                    double centroid=Vector3.Distance(center,centerRef);
                    bool energy=true;
                    double boxError=0;
                    foreach(var b in boxes)
                    {
                        double expected=reference.Joules(b,b.Offset(8,8,8));
                        double error=Math.Abs(v.Joules(b,b.Offset(8,8,8))-expected);
                        boxError=Math.Max(boxError,error);
                        energy&=error<=Math.Max(50,.1*expected);
                    }
                    double peakError=Math.Abs(peak-peakRef),cap=Math.Max(.15,.15*(peakRef-20));
                    if(arrival[i]==0 && v.Sample(new(6,3,3))>20.05) arrival[i]=sec;
                    rows.Add(new{scenario,sec,m=modes[i],peak,peakError,max,seam,centroid,boxError,front,
                        rms=Math.Sqrt(sum/32768),h.Count,h.Merges,h.SourceSplits,h.TransferSplits,h.MaxDisturbance,h.Residual,
                        pass=new{peak=peakError<=Math.Max(.1,.1*(peakRef-20)),local=max<=cap,seam=seam<=cap,
                            center=centroid<=Math.Max(.1,.05*centerRef.Length()),energy}});
                }
            }
            summaries.Add(new{scenario,arrival,arrivalGate=arrival.Select(s=>s>0 && Math.Abs(s-arrival[0])<=Math.Max(1,.2*arrival[0])).ToArray(),
                fields=fields.Select(Detail).ToArray()});
            LocalBudget();
            Save("localPolicy",new{rows,summaries,spread.Splits,spread.Blocked,spread.Diffuse,spread.Half,
                spread.LeafSeconds,spread.Fine,spread.Tiny,checks,Host.PeakWorkingSet64});
        }
        Console.WriteLine($"POLICY PASS {checks}");
    }
}
