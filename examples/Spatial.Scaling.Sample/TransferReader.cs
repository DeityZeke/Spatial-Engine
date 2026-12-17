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

    // A passive, single-step scalar ledger. No thermal adapter, temperature,
    // publication API or persistent constituent state is involved.
    static void TransferReader()
    {
        var air=Enumerable.Range(0,3).Select(d=>Channel(32,d)).ToArray();
        List<object> rows=[];
        foreach(int detail in new[]{0,1,2})
        {
            var g=air[0].Domain;
            RoomPoint Owner(int i)
            {
                var p=At(g,i);
                return p.Block(detail==2 || detail==1 && p.X is >=-32 and <0?4:16);
            }
            Dictionary<RoomPoint,double>? reference=null;
            foreach(var a in air)
            {
                Dictionary<RoomPoint,double> delta=[],net=[];
                double external=0,aperture=0;
                int moved=0;
                var work=new MovementWork();
                a.Supply(i=>detail==2 || detail==1 && At(g,i).X is >=-32 and <0,f=>
                {
                    if(a.Owner[f.A]<0 || f.B>=0 && a.Owner[f.B]<0) throw new InvalidOperationException("Blocked");
                    var u=Owner(f.A);
                    if(f.B>=0 && u==Owner(f.B)) return;
                    moved++;
                    int donor=f.Q>0?f.A:f.B;
                    double concentration=donor<0?.25:1+((Owner(donor).X+3*Owner(donor).Z)&31)/32d;
                    double carried=.001*concentration*f.Q;
                    delta[u]=delta.GetValueOrDefault(u)-carried;
                    net[u]=net.GetValueOrDefault(u)+f.Q;
                    if(f.B<0) external+=carried;
                    else
                    {
                        var v=Owner(f.B);
                        delta[v]=delta.GetValueOrDefault(v)+carried;
                        net[v]=net.GetValueOrDefault(v)-f.Q;
                        if(At(g,f.A).X==-4 && f.Axis==1) aperture+=f.Q;
                    }
                },work);
                reference??=delta;
                Check(reference.Count==delta.Count && reference.Keys.All(delta.ContainsKey),"reader owners");
                double diff=reference.Max(pair=>Math.Abs(pair.Value-delta[pair.Key]));
                double imbalance=net.Values.Max(Math.Abs),residual=Math.Abs(external+delta.Values.Sum());
                Check(diff<=1e-11 && imbalance<=1e-9 && residual<1e-11,"scalar balance");
                Check(Math.Abs(aperture-1)<=1e-9,"independent opening");
                rows.Add(new{detail,a.Method,owners=delta.Count,external,residual,diff,imbalance,moved,work});
            }
        }
        var session=new Opening("Mixed");
        var e=session.Heat;
        PortAir Make(int sign,bool stop=false)=>new(e.Scene,e.Grid,sign,true,stop:stop,transfer:2);
        var original=Make(1);
        var cached=new PortConsumer(original).Room(true);
        var h=ChannelHeat(original);var b=ChannelHeat(original);
        h.Bind(cached,1);b.Bind(new PortConsumer(original).Room(),1);
        var held=h.Publish();
        var change=new RoomPoint(-22,2,2);
        for(int i=0;i<4;i++)
        {
            h.Refine(change,4);b.Refine(change,4);
            Check(RateError(h,b)==0,"split");
            h.Advance(3);b.Advance(3);
            Check(h.Merges==i+1 && RateError(h,b)==0,"merge");
        }
        var reverse=Make(-1);
        h.Bind(new PortConsumer(reverse).Room(true),1);
        b.Bind(new PortConsumer(reverse).Room(),1);
        Check(RateError(h,b)==0,"reverse");
        session.Edit(true);
        var closed=Make(-1,true);
        h.Replace(closed.Geometry);
        Check(h.Remembered==0 && h.Streams==0,"withdraw");
        bool rejected=false;
        try{h.Bind(cached,1);}catch(InvalidOperationException){rejected=true;}
        h.Bind(new PortConsumer(closed).Room(true),1);
        Check(rejected && h.Streams==0 && held.Sample(change)==20,"geometry identity");
        var old=ChannelHeat(original);
        old.Bind(cached,1);
        Check(old.Streams>0,"retained observation");
        TransferBudget();
        Save("transferReader",new{rows,checks,h.EndpointHits,h.EndpointMisses,h.Merges,rejected,
            faceBytes=System.Runtime.CompilerServices.Unsafe.SizeOf<AirFace>(),
            leafBytes=System.Runtime.CompilerServices.Unsafe.SizeOf<PortAir.Leaf>(),
            routeBytes=System.Runtime.CompilerServices.Unsafe.SizeOf<RoomRoute>(),
            connectionBytes=System.Runtime.CompilerServices.Unsafe.SizeOf<PortAir.Connection>(),Host.PeakWorkingSet64});
        Console.WriteLine($"INDEPENDENT MOVEMENT PASS {checks}");
    }
}
