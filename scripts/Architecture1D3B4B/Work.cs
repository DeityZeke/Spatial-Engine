using Spatial.Next;
using static Spatial.Next.PointOccupancy;
using static Scene;

public sealed class Work
{
    readonly string op;
    readonly int n,reads;
    readonly Travel mode;
    readonly OccupancyWorld world;
    readonly GridPoint[] points;
    readonly GridPoint[] cut;
    readonly GridPoint p;
    readonly OccupancyView[] ring=new OccupancyView[32];
    readonly GridBounds area=new(new(-8192,-8192,-8192),new(32768,32768,32768));
    readonly VoxelRay exterior=new(new(16.5,.5,-4096),new(0,0,1),8192);
    readonly VoxelRay miss=new(new(16.5,32,-4096),new(0,0,1),8192);
    readonly VoxelRay near=new(new(16.5,.5,.5),new(0,0,1),8);
    readonly List<(GridPoint[] drop,GridPoint[] add)> moves=[];
    int cursor;
    public static Func<int,long> Make(string spec){
        var f=spec.Split('/');
        if(f[0]=="retire"||f[0]=="fixed"){
            string op=f[0]=="retire"?"retire":"point";
            return PriorWork.Make($"{op}/{f[1]}/sheet/0/{(op=="point"?0:1)}/0/random/{f[3]}");
        }
        return new Work(spec).Run;
    }

    public static IEnumerable<(GridPoint[],GridPoint[])> Motion(int side,bool both,int ticks){
        var old=Rect(side,1,side);
        for(int i=1;i<=ticks;i++){
            int x=-Math.Min(i,ticks-i);
            var next=Rect(side,1,side,x,0,both?x:0);
            GridPoint[] FaceFirst(GridPoint[] a,GridPoint[] b){
                var diff=a.Except(b).ToArray();
                long face=diff.GroupBy(k=>k.X).MaxBy(g=>g.Count())!.Key;
                return diff.OrderByDescending(k=>k.X==face).Select(Cell).ToArray();
            }
            yield return (FaceFirst(old,next),FaceFirst(next,old));
            old=next;
        }
    }

    Work(string spec){
        var parts=spec.Split('/');
        op=parts[0];n=int.Parse(parts[1]);reads=int.Parse(parts[2]);mode=Enum.Parse<Travel>(parts[3]);
        world=new(mode);
        int s=(int)Math.Sqrt(n);
        points=Layout(op switch{"tower" or "basement" or "outlier" or "cube" or "settlements"=>op,
            "swap"=>"tower","shrink"=>"line",_=>"sheet"},n).Select(Cell).ToArray();
        cut=op switch{
            "bulk"=>points.Where(k=>k.X>=128&&k.X<384&&k.Z>=128&&k.Z<384).ToArray(),
            "settlements"=>points[n..],
            "shrink"=>points[^32..],
            _=>[]
        };
        p=op switch{
            "tower" or "swap" or "basement" or "outlier"=>points[^1],
            "corner"=>default,"cube"=>new(128,128,128),
            _=>points[n/2+s/2]
        };
        if(op is "axis" or "diagonal" or "perRoot" or "perStrip" or "follow")
            moves.AddRange(Motion(s,op!="axis",16));
        if(op=="shuffle")new Random(19147).Shuffle(points);
        if(op is "build" or "voxel")return;
        world.SetCells(points,Occupied);
        Array.Fill(ring,world.Publish());
    }
    long Streaming(){
        long total=0;
        foreach(var (drop,add) in moves){
            for(int j=0;j<drop.Length;j++){
                world.Set(drop[j],Empty);
                if(op=="perRoot")world.Publish();
                world.Set(add[j],Occupied);
                if(op=="perRoot"||op=="perStrip"&&j==Math.Sqrt(n)-1)world.Publish();
            }
            if(op!="perRoot")world.Publish();
            var v=world.Acquire();
            total+=(int)v.GetCell(add[0])+(int)v.GetCell(drop[0]);
            if(op=="follow"){
                var a=add[0];
                total+=(int)v.Cast(area,new(new(a.X+.5,.5,a.Z-4096),new(0,0,1),8192)).Proof;
            }
        }
        return total;
    }
    long Run(int units){
        if(moves.Count>0)return Streaming();
        if(op=="build"){
            var w=new OccupancyWorld(mode);
            foreach(var a in points)w.Set(a,Occupied);
            w.Publish();
            return (int)w.Acquire().GetCell(p);
        }
        if(op=="voxel")return Tunnel.Run(0);
        long sum=0;
        if(op is "short" or "late" or "miss" or "budget" or "advance" or "sweep" or "shuffle" or "hot" or "acquire"){
            var view=world.Acquire();
            int start=cursor;
            for(int i=0;i<units;i++){
                switch(op){
                    case "short":sum+=(int)view.Cast(area,near).Proof;break;
                    case "late":sum+=(int)view.Cast(area,exterior).Proof;break;
                    case "miss":sum+=(int)view.Cast(area,miss).Proof;break;
                    case "budget":sum+=(int)view.Cast(area,exterior,budget:2).Stop;break;
                    case "acquire":sum+=world.Acquire().Revision;break;
                    default:
                        int k=op switch{
                            "hot"=>start+(i%4)*n/4+(i/4)%128,
                            "advance"=>start+i,_=>i};
                        sum+=(int)view.GetCell(points[k&(n-1)]);
                        break;
                }
            }
            cursor=(cursor+(op=="hot"?128:units))&(n-1);
            return sum;
        }
        for(int i=0;i<units;i++){
            bool off=op=="shrink"?i<32:(i&1)==0;
            var value=off?Empty:Occupied;
            switch(op){
                case "content":world.Set(p with {X=p.X+1},off?Occupied:Empty);break;
                case "noop":world.Set(p,Empty);world.Set(p,Occupied);break;
                case "gap":world.Set(p,off?Nonresident:Occupied);break;
                case "density":world.Replace(p,16,off?Occupied:Empty);if(!off)world.Set(p,Occupied);break;
                case "swap":world.Set(p,value);world.Set(p with {X=64},off?Occupied:Empty);break;
                case "bulk":case "settlements":world.SetCells(cut,value);break;
                case "shrink":world.Set(cut[off?31-i:i-32],value);break;
                default:world.Set(p,value);break;
            }
            world.Publish();
            var v=world.Acquire();
            sum+=(int)v.GetCell(p);
            if(op=="held"){
                ring[i&31]=v;
                sum+=(int)ring[(i+1)&31].GetCell(points[0]);
            }
            for(int j=0;j<reads;j++){
                var key=points[(j*7919+i*31)&(n-1)];
                sum+=op switch{
                    "material"=>(long)v.Mask(key).bits,
                    "mixed" when (j&3)!=0=>(int)v.GetCell(key),
                    _=>(int)v.Cast(area,exterior).Proof};
            }
        }
        return sum;
    }
}
