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

    static void TransferShop()
    {
        var cached=AdaptiveGate(Enumerable.Range(0,3).Select(d=>Channel(32,d)).ToArray(),true);
        var shops=Enumerable.Range(0,3).Select(_=>new HeatWorkshop()).ToArray();
        List<object> rows=[];
        for(int stage=0;stage<4;stage++)
        {
            PortAir reference=null!;
            for(int d=0;d<3;d++)
            {
                var shop=shops[d];var e=shop.E;var f=e.Field;
                long cpu=Host.TotalProcessorTime.Ticks,alloc=GC.GetAllocatedBytesForCurrentThread(),start=Stamp();
                if(stage==0) f.RegisterSource(1,HeatWorkshop.Heater,5000);
                if(stage==1) shop.SetDoor(1);
                if(stage==3){f.RemoveSource(1);shop.SetDoor(0);}
                int axis=stage<2?1:-1;
                double speed=stage is 0 or 3?0:1;
                long edit=Stamp()-start;
                var air=new PortAir(e.Scene,e.Grid,axis,true,adjustable:true,transfer:d);
                var reader=new PortConsumer(air);
                var flux=reader.Dense(e);
                long valid=Stamp()-start;
                var view=f.Acquire();
                double check=0;
                long advance=0,publish=0,read=0;
                double limit=f.Limit(flux,1);
                int n=Math.Max(4,(int)Math.Ceiling(.2/limit));
                for(int i=0;i<10;i++)
                {
                    long t=Stamp();
                    for(int j=0;j<n;j++) Check(f.Transport(flux,speed,.2/n,20)==1,"workshop CFL");
                    long p=Stamp();
                    view=f.Publish();
                    long r=Stamp();
                    check+=view.Sample(HeatWorkshop.Heater);
                    long end=Stamp();
                    advance+=p-t;publish+=r-p;read+=end-r;
                }
                long elapsed=Stamp()-start;
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                cpu=Host.TotalProcessorTime.Ticks-cpu;
                if(d==0) reference=air;
                CheckDense(reference,flux);
                double aperture=0,delta=0;
                foreach(var face in flux.Faces)
                {
                    if(face.Axis!=1) continue;
                    var pos=e.Center(face.A);
                    if(pos.X==-13.5&&pos.Y is >1 and <4&&pos.Z is >-2 and <0) aperture+=face.Q;
                }
                for(int j=0;j<e.Grid.Count;j++)
                    delta=Math.Max(delta,Math.Abs(f.Celsius(j)-shops[0].E.Field.Celsius(j)));
                Check(delta<=1e-9 && (shop.Door!=0||aperture==0),"workshop equivalence");
                rows.Add(new{stage,d,axis,speed,aperture,delta,check,elapsed,valid,edit,advance,publish,read,cpu,alloc,
                    steps=n*10,limit,flux.MaxOut,flux.Used,capacity=flux.Active.Length,balance=view.Measure(),
                    error=AuditHeat(e,view),air=Producer(air),reader.Work,reader.OrderTicks,reader.BindTicks});
                TransferBudget();
                Save("transferShop",new{cached,rows,checks,Host.PeakWorkingSet64,Stopwatch.Frequency});
            }
        }
        Console.WriteLine($"WORKSHOP PASS {checks}");
    }
}
