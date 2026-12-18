using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using HeatRoom;
using static HeatRoom.Room;
using static System.Diagnostics.Stopwatch;

CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
string dir=args[0];
int worker=int.Parse(args[1]);
using var output=File.CreateText(Path.Combine(dir,$"room{worker}.jsonl"));
void Write(object row)=>output.WriteLine(JsonSerializer.Serialize(row));
using var process=Process.GetCurrentProcess();
long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
double Cpu()=>process.TotalProcessorTime.TotalMilliseconds;
double Us(long ticks)=>ticks*1e6/Frequency;

var warm=new Room();
var hot=new Flow(warm,.2);
for(int i=0;i<300;i++){hot.Step(1800);Reading.Observe(warm,hot);Probe.Take(hot);}
var oracle=new List<(double power,double mean,double max,double energy)>();
using(var csv=new StreamReader(new GZipStream(File.OpenRead(Path.Combine(dir,"../reference/ticks-5Hz.csv.gz")),CompressionMode.Decompress)))
{
    csv.ReadLine();
    while(csv.ReadLine() is string line)
    {
        var t=line.Split(',');
        oracle.Add((double.Parse(t[3]),double.Parse(t[5]),double.Parse(t[6]),double.Parse(t[17])));
    }
}
if(oracle.Count!=72571)throw new InvalidDataException("reference length");
var data=new Tick[oracle.Count+100];

int start=0,consecutive=0,onset=0,slot=0;
double cpu=0;
string phase="";
void Finish()
{
    double elapsed=Cpu()-cpu;
    if(start==slot)return;
    var a=data[start..slot];
    long[] sorted=a.Select(x=>x.Ticks).Order().ToArray();
    double Q(double q)=>Us(sorted[(int)Math.Ceiling(q*a.Length)-1]);
    Write(new{kind="phase",worker,phase,n=a.Length,end=a[^1].TickNumber/5d,
        mean=Us(sorted.Sum())/a.Length,p50=Q(.5),p95=Q(.95),p99=Q(.99),max=Q(1),
        cpuMs=elapsed,cpuPerSecond=elapsed*5/a.Length,alloc=a.Sum(t=>t.Allocation),
        meanSweeps=a.Average(t=>t.Sweeps),maxSweeps=a.Max(t=>t.Sweeps),
        projection=Us(a.Sum(t=>t.Pressure))/a.Length,component=a.Max(t=>t.Section.Speed),
        div=a.Max(t=>t.Divergence),min=20+a.Min(t=>t.Stats.Min),high=20+a.Max(t=>t.Stats.Max),
        error=a.Max(t=>t.Stats.ErrorJ),gradient=a.Max(t=>t.Stats.Ceiling-t.Stats.Floor),
        up=a.Average(t=>t.Section.Up),outflow=a.Average(t=>t.Section.Out),
        down=a.Average(t=>t.Section.Down),floor=a.Average(t=>t.Section.Back),
        xNet=a.Max(t=>Math.Abs(t.Section.Xplus-t.Section.Xminus)),
        yNet=a.Max(t=>Math.Abs(t.Section.Yplus-t.Section.Yminus))});
    start=slot;
}
long alloc=Bytes(),begin=GetTimestamp();
var r=new Room();
var f=new Flow(r,.2);
var previous=Reading.Observe(r,f);
long setup=GetTimestamp()-begin,traffic=Bytes()-alloc;
Write(new{kind="init",worker,us=Us(setup),traffic,Frequency});
for(int i=-99;i<=oracle.Count;i++)
{
    string next=i switch{
        <=0=>"ambient",1=>"activate",<=49=>"rise",<=116=>"spread",<=348=>"circulation",
        <=4854=>"regulated",<=5500=>"trim",<=5510=>"hold",5511=>"shutdown",
        <=17306=>"early",<=30084=>"later",_=>previous.Mean>.2?"tail":"near"};
    if(next!=phase){Finish();phase=next;cpu=Cpu();}
    long b=Bytes(),t=GetTimestamp();
    double power=i<=0||i>5510?0:i>4854?12:Math.Clamp(f.ToWallW+600*(Flow.TargetRise+.3-previous.Mean),12,Flow.MaximumPower);
    f.Step(power);
    previous=Reading.Observe(r,f);
    long ticks=GetTimestamp()-t,bytes=Bytes()-b;
    var p=Probe.Take(f);
    if(i>0)
    {
        var target=oracle[i-1];
        if(Math.Abs(target.power-power)>.000051||Math.Abs(target.mean-20-previous.Mean)>5.1e-7||
            Math.Abs(target.max-20-previous.Max)>5.1e-7||Math.Abs(target.energy-f.InputJ)>5.1e-7)
            throw new InvalidDataException("thermal mismatch "+i);
        if(Math.Max(Math.Abs(p.Xplus-p.Xminus),Math.Abs(p.Yplus-p.Yminus))>15*f.MaxDivergence+1e-12)
            throw new InvalidDataException("plane imbalance "+i);
        consecutive=p.Up>.001&&p.Out>.001&&p.Down>.001&&p.Back>.001?consecutive+1:0;
        if(onset==0&&consecutive==5)onset=i;
    }
    data[slot++]=new(i,ticks,bytes,f.Sweeps,f.MaxDivergence,f.ProjectionTime,previous,p);
}
Finish();
Write(new{kind="onset",onset,seconds=onset*.2,peakUp=data.Max(t=>t.Section.Up),
    peakOut=data.Max(t=>t.Section.Out),peakDown=data.Max(t=>t.Section.Down),peakBack=data.Max(t=>t.Section.Back)});
using(var file=new StreamWriter(new GZipStream(File.Create(Path.Combine(dir,$"trace{worker}.csv.gz")),CompressionLevel.Fastest)))
{
    file.WriteLine("tick,ticks,allocation,sweeps,pressureTicks,divergence,up,out,down,back,xPlus,xMinus,yPlus,yMinus,maxComponent,contrastK,errorJ");
    foreach(var t in data)
    {
        var p=t.Section;
        file.WriteLine($"{t.TickNumber},{t.Ticks},{t.Allocation},{t.Sweeps},{t.Pressure},{t.Divergence},{p.Up:G9},{p.Out:G9},{p.Down:G9},{p.Back:G9},{p.Xplus:G9},{p.Xminus:G9},{p.Yplus:G9},{p.Yminus:G9},{p.Speed:G9},{t.Stats.Ceiling-t.Stats.Floor:G9},{t.Stats.ErrorJ:G6}");
    }
}

// Separate history and traversal diagnostics. Room objects share no flow state.
foreach(int n in worker==2?new[]{64,16,4,1}:new[]{1,4,16,64})
{
    long before=GC.GetTotalMemory(true);
    var fields=new (Room r, Flow f)[n];
    var init=new long[n];
    long initBytes=Bytes();
    for(int j=0;j<n;j++){
        long t=GetTimestamp();
        var room=new Room();fields[j]=(room,new Flow(room,.2));init[j]=GetTimestamp()-t;
    }
    long built=Bytes()-initBytes;
    long live=GC.GetTotalMemory(true)-before;
    Write(new{kind="rooms",worker,n,live,built,setupUs=init.Select(Us)});
    foreach(int active in new[]{1,n}.Distinct())
    foreach(bool keep in new[]{worker==2,worker!=2})
    {
        // Freeze the initial state. Keep all n live across each measurement.
        for(int j=0;j<active;j++)fields[j].f=new Flow(fields[j].r,.2);
        const int steps=32;
        var history=keep?new Reading[active*steps]:Array.Empty<Reading>();
        double sum=0;
        double first=Cpu();long b=Bytes(),t=GetTimestamp();
        for(int k=0;k<steps;k++)
        for(int j=0;j<active;j++)
        {
            var (room,flow)=fields[j];flow.Step(1800);
            var stats=Reading.Observe(room,flow);sum+=stats.Mean;
            if(keep)history[k*active+j]=stats;
        }
        double us=Us(GetTimestamp()-t);
        long bytes=Bytes()-b;
        Write(new{kind="scale",worker,n,active,keep,steps,us,cpu=Cpu()-first,bytes,sum,
            historyBytes=history.Length*15*8});
        GC.KeepAlive(history);
    }
    GC.KeepAlive(fields);
}
record struct Tick(int TickNumber,long Ticks,long Allocation,int Sweeps,double Divergence,long Pressure,Reading Stats,Probe Section);
record struct Probe(double Up,double Out,double Down,double Back,double Xplus,double Xminus,double Yplus,double Yminus,double Speed)
{
    public static Probe Take(Flow f)
    {
        double up=0,across=0,down=0,back=0,xp=0,xm=0,yp=0,ym=0,speed=0;
        for(int z=0;z<Z;z++)
        {
            for(int x=0;x<X;x++)
            {
                double v=f.V[At(x,3,z)];
                if(x>=3&&x<7&&z>=4&&z<8)up+=v;
                if(x>=14)down-=v;
                yp+=Math.Max(0,v);ym+=Math.Max(0,-v);
            }
            for(int y=0;y<Y;y++)
            {
                double u=f.U[At(7,y,z)];
                if(y>=8)across+=u;
                if(y<2)back-=u;
                xp+=Math.Max(0,u);xm+=Math.Max(0,-u);
            }
        }
        for(int i=0;i<Size;i++)
            speed=Math.Max(speed,Math.Max(Math.Abs(f.U[i]),Math.Max(Math.Abs(f.V[i]),Math.Abs(f.W[i]))));
        return new(up/16,across/24,down/24,back/24,xp*H*H,xm*H*H,yp*H*H,ym*H*H,speed);
    }
}
