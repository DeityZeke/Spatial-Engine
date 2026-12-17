using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Thermal;
using System.Numerics;
using System.Diagnostics;

namespace SpatialLab.Scaling;

internal static class HeaterRoom
{
    internal static readonly RoomPoint First=new(3,3,3),Second=new(20,4,4),End=new(32,32,32);
    internal static readonly OccupancyView Empty=new ThermalGeometry().Acquire();

    internal static RoomHeat Create(int mode,bool trace=false,ThermalMaterial? material=null,int locality=0)
    {
        var h=new RoomHeat(mode,default,End,Empty,trace:trace,empty:material,locality:locality);
        if(mode==2)
        {
            Halo(h,First);Halo(h,Second);
        }
        return h;
    }
    internal static void Halo(RoomHeat h,RoomPoint p)
    {
        for(int z=-4;z<=4;z+=4)
        for(int y=-4;y<=4;y+=4)
        for(int x=-4;x<=4;x+=4)
        {
            var q=p.Offset(x,y,z);
            if(q.Inside(default,End)) h.Refine(q,1,true);
        }
        h.Refine(p,1);
    }
    internal static RoomFlow Circuit()
    {
        List<RoomRoute> routes=[];
        for(int x=3;x<24;x++)
        {
            routes.Add(new(new(x,3,3),new(x+1,3,3),.025));
            routes.Add(new(new(x+1,3,8),new(x,3,8),.025));
        }
        for(int z=3;z<8;z++)
        {
            routes.Add(new(new(24,3,z),new(24,3,z+1),.025));
            routes.Add(new(new(3,3,z+1),new(3,3,z),.025));
        }
        return new(Empty,1,routes);
    }

    internal static PortAir Channel(int width,int method=0)
    {
        return new(ChannelScene(width),new(new(-width/2,-4,-4),width,8,8),1,true,transfer:method);
    }

    internal static WebCase ChannelScene(int width)
    {
        var world=new WindScene(new(-4,-4,8,8,width,1){Inlet=-width/2},1,4);
        for(int y=-4;y<4;y++)
        for(int z=-4;z<4;z++)
            if(y!=0 || z!=0) world.World.StageCell(new(0,y,z),true);
        world.Publish();
        return WebCase.Scene("port",world,true);
    }
    internal static RoomPoint At(ThermalGrid g,int i)=>new(
        checked((int)g.Origin.X+i%g.Width)*4,checked((int)g.Origin.Y+i/g.Width%g.Height)*4,
        checked((int)g.Origin.Z+i/g.Width/g.Height)*4);
    internal static RoomFlow Adapt(PortAir air)=>new(air.Geometry,4,air.Rates.Select(r=>
        new RoomRoute(At(air.Domain,r.A),r.B<0?default:At(air.Domain,r.B),r.Q,r.B<0)));
    internal static RoomHeat ChannelHeat(PortAir air,int mode=4,bool trace=true,double start=20,int locality=0)
    {
        int extent=air.Domain.Width*2;
        var heat=new RoomHeat(mode,new(-extent,-16,-16),new(extent,16,16),air.Geometry,4,
            trace:trace,start:start,locality:locality){Reservoir=start};
        if(mode==2)
            for(int x=-32;x<=16;x+=16) heat.Refine(new(x,0,0),4);
        return heat;
    }
}
