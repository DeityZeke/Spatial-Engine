using SpatialLab.Thermal;
using ModuleExample;
namespace Baseline;

static partial class Program
{
    static void Tail()
    {
        foreach(bool hatch in new[]{false,true})
        {
            var w=new N.OccupancyWorld();
            if(hatch)
                for(int y=0;y<16;y++)for(int x=0;x<16;x++)for(int z=0;z<16;z++)
                    if(x==8||z==8||y==8&&(x!=2||z!=0))w.Set(new(x,y,z),N.PointOccupancy.Occupied);
            var geometry=hatch?w.Publish():null;
            Plume Start()=>new(new(hatch?16:8,4,geometry)){Decay=.02,Access=Acquisition.Neighborhood};
            var fields=new[]{Start(),Start()};
            int[] arrival=[-1,-1];
            double[] net=new double[2],peak=new double[2];
            long[] ticks=new long[2],cpu=new long[2],bytes=new long[2];
            for(int t=1;t<=320;t++)
            {
                for(int j=0;j<2;j++)
                {
                    var f=fields[j];
                    if(t is 1 or 18)
                    {
                        f.Set(1,new(t==1?2:9,2,2),2);f.Set(2,new(7,2,2),1);
                    }
                    if(t==80){f.Remove(1);f.Remove(2);}
                    long a=Bytes(),c=Host.TotalProcessorTime.Ticks,start=Now();
                    f.Step();
                    if(j==1)f.Cull(1e-6);
                    var v=f.Publish();
                    ticks[j]+=Now()-start;cpu[j]+=Host.TotalProcessorTime.Ticks-c;bytes[j]+=Bytes()-a;
                    if(hatch&&arrival[j]<0&&v.Read(new(9,32,2))>0)arrival[j]=t;
                    if(t is not(8 or 32 or 79 or 112 or 160 or 240 or 320))continue;
                    var data=v.Inventory().ToArray();
                    double m=data.Sum(x=>x.Mass);
                    net[j]=data.Where(x=>x.P.Y>=32).Sum(x=>x.Mass);peak[j]=Math.Max(peak[j],net[j]);
                    BalanceCheck(f);
                    var bands=new[]{1e-12,1e-9,1e-6}.Select(e=>new{e,above=data.Count(x=>x.Mass>=e),
                        below=data.Where(x=>x.Mass<e).Sum(x=>x.Mass)}).ToArray();
                    Log(new{kind="tail",hatch,t,j,f.Active,f.Blocks,f.Payload,f.Discarded,f.Underflows,f.Issued,f.Dissipated,
                        m,x=data.Sum(x=>x.Mass*(x.P.X+.5)*.25)/m,y=data.Sum(x=>x.Mass*(x.P.Y+.5)*.25)/m,
                        probe=v.Read(new(9,31,2))*64,arrival=arrival[j],outside=net[j],sampledPeak=peak[j],
                        ticks=ticks[j],cpuMs=cpu[j]/10000d,bytes=bytes[j],bands});
                }
                if(t is 8 or 32 or 79 or 112 or 160 or 240 or 320)
                {
                    var a=fields[0].Publish();var b=fields[1].Publish();
                    double worst=0;
                    foreach(var (p,m) in a.Inventory().Concat(b.Inventory()))
                        worst=Math.Max(worst,Math.Abs(a.Read(p)!.Value-b.Read(p)!.Value));
                    Log(new{kind="error",hatch,t,worst});
                }
            }
        }
    }
    static void Secondary()
    {
        var room=new ThermalField(new ThermalGrid(default,8,8,8),_=>20);
        room.RegisterSource(1,new(.5,.5,.5),0);
        var initial=room.Acquire();
        foreach(int i in new[]{0,1,2})
        {
            if(i==1){room.RemoveSource(1);room.RegisterSource(1,new(.5,.5,.5),12000);}
            if(i==2)room.RemoveSource(1);
            room.Advance(.1);
            var v=room.Publish();var ledger=v.Measure();
            Check(ledger.AbsoluteErrorJ<1e-8&&Math.Abs(ledger.CurrentJ-(i==0?0:1200))<1e-8&&
                ReferenceEquals(v,room.Publish())&&initial.Measure().CurrentJ==0,"heat");
            int faces=0;
            for(int x=0;x<8;x++)for(int y=0;y<8;y++)for(int z=0;z<8;z++)
            {
                var p=new DomainPoint(x+.5,y+.5,z+.5);
                double c=v.Sample(p);
                if(x<7&&c!=v.Sample(new(x+1.5,y+.5,z+.5)))faces++;
                if(y<7&&c!=v.Sample(new(x+.5,y+1.5,z+.5)))faces++;
                if(z<7&&c!=v.Sample(new(x+.5,y+.5,z+1.5)))faces++;
            }
            Log(new{kind="heat",i,faces,v.Grid.Faces,ledger});
        }
        var (left,right,net)=Duct.Advance(Duct.Air(1),60,20,20,.025);
        Check(Math.Abs(left+right-80-net)<1e-10,"duct");
        foreach(bool move in new[]{false,true})
        {
            var a=Layer(false,move);var b=Layer(true,move);
            var held=b.Publish();
            for(int i=0;i<12;i++)
            {
                a.Decay=b.Decay=i==0?0:.5;
                if(i==7){a.Set(1,new(0,30,0),1);b.Set(1,new(0,30,0),1);}
                a.Step();b.Step();Match(a,b);
            }
            Check(held.Read(new(0,30,0))>0,"layer history");
            Log(new{kind="layers",move,b.NativeBlocks,b.Refinements,b.Applied});
        }
        foreach(string shape in new[]{"column","plane","cluster","scatter","full","disturbed"})
        {
            var fields=Enum.GetValues<Execution>().Select(o=>new Plume(new(8,4)){Application=o,Decay=.1,Diagnostics=new()}).ToArray();
            foreach(var f in fields)
            {
                for(int i=0;i<64;i++)
                {
                    if(shape switch{"column"=>i%16!=0,"plane"=>i>=16,"cluster"=>i%4>=2||i/4%4>=2||i>=32,
                        "scatter"=>i*37%64>7,_=>false})continue;
                    f.Seed(new(4+i%4,4+i/16,4+i/4%4),shape=="disturbed"&&i==3?.3:.01);
                }
                for(int j=0;j<4;j++)f.Step();
                Match(fields[0],f);
                var trace=f.Diagnostics!;
                Log(new{kind="shape",shape,f.Applied,f.Active,changed=trace.Modified.Count,transfer=trace.Endpoints.Count,
                    fading=trace.Fading.Count,receivers=trace.Arrivals.Distinct().Count(),f.Crossings});
            }
        }
        foreach(var policy in Enum.GetValues<Publication>())
        {
            var f=new Plume(new(64,4),adaptive:true){Publishing=policy,Transport=false,NativeLayers=true};
            var empty=f.Publish();
            for(int j=0;j<100000;j++)f.Step();
            Check(ReferenceEquals(f.Publish(),empty),"late");
            f.Set(1,default,2);f.Step();var held=f.Publish();f.Remove(1);
            var w=new N.OccupancyWorld();w.Set(default,N.PointOccupancy.Occupied);
            f.Replace(w.Publish());var gone=f.Publish();
            w.Set(default,N.PointOccupancy.Empty);f.Replace(w.Publish());
            f.Set(1,default,1);f.Step();
            Check(gone.Read(default)==null&&held.Read(default)==.05&&empty.Read(default)==0&&f.Publish().Read(default)==.025,"restart");
            BalanceCheck(f);
        }
    }
}
