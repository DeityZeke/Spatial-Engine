using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly int[] Distances=[16,64,256,1024,4096,16384,65536,262144,1048576];
    static Dictionary<GridPoint,PointOccupancy> Scene(int r,int d,int n,out VoxelRay ray)
    {
        ray=new(new(r==1?-d:0,.5,.5),new(1,0,0),d+1);
        var map=new Dictionary<GridPoint,PointOccupancy>();
        void Put(int x,int y=0,int z=0)=>map[new(x,y,z)]=Occupied;
        switch(r)
        {
            case 0:break;
            case 1:Put(0);break;
            case 2:Put(0,1);Put(2);Put(d);break;
            case 3:Put(d);break;
            case 4:Put(0,1);Put(d);break;
            case 5:for(int i=0;i<n;i++){int x=i*d/(n-1);Put(x,16);Put(x,-16);}break;
            case 6:for(int i=0;i<5;i++)Put(i*d/5,1);Put(d);break;
            case 7:for(int x=0;x<=d;x++)Put(x);break;
            case 8:for(int x=0;x<=d;x++)for(int y=-2;y<=2;y++)for(int z=-2;z<=2;z++)
                    if(y!=0||z!=0)Put(x,y,z);break;
            case 9:for(int i=0;i<64;i++)map[new(4+i%4,i/4%4,i/16)]=Nonresident;
                Put(d);break;
            case 10:for(int i=0;i<n;i++)Put(i*d/(n-1),i%2==0?2048:-2048,i%2==0?-2048:2048);break;
            case 11:case 12:case 13:Put(d);Put(0,1);break;
        }
        return map;
    }
    static void Distance(bool structural)
    {
        foreach(int r in structural?Enumerable.Range(0,14):new[]{1,4,5,10})
        foreach(int d in structural?(r is 7 or 8?new[]{64}:new[]{4096,1048576}):Distances)
            RayCase(r,d,16,structural,"R"+r+"-"+d);
        foreach(int n in new[]{2,16,256,4096})
            RayCase(10,65536,n,structural,"islands"+n);
    }
    static void RayCase(int r,int d,int n,bool structural,string name)
    {
        var map=Scene(r,d,n,out var ray);
        var truth=Oracle(map,ray);
        var clip=new Owner("T1");
        foreach(var pair in map)clip.Set(pair.Key,pair.Value);
        var tight=clip.Read(true).Chunks!.Envelope;
        foreach(string m in new[]{"A0","A1","A2","A3","A3clip","T0","T1","T2","W2"})
        {
            var s=new Owner(m=="A3clip"?"A3":m);
            foreach(var (p,x) in map)s.Set(p,x);
            var v=s.Read(true);
            BrickRayResult Query()=>m=="A3clip"?
                (tight is {} box?SandboxChunks.Cast(v.Existing.Chunks!,box,ray):default):v.Cast(ray);
            var result=Query();
            Match(result,truth,m+name);
            if(structural)
            {
                var t=new PathTrace();
                if(v.Chunks!=null)Match(v.Chunks.Cast(Bounds,ray,trace:t),truth,m);
                if(v.Existing.Chunks!=null&&tight!=null)
                {
                    var c=new SandboxChunks.Counters();
                    Match(SandboxChunks.Cast(v.Existing.Chunks,m=="A3"?Bounds:tight.Value,ray,c),truth,m);
                    t.Probes=c.Probes;t.Fine=c.Fine;t.Missing=c.Missing;t.Resident=c.Probes-c.Missing;
                }
                Log(new{kind="ray",name,m,d,n,physical=m.StartsWith("T")||m.StartsWith("A3"),t.Probes,t.Fine,t.Missing,
                    t.Resident,t.Summary,t.Skipped,potential=d+1,coveredChunks=1+d/16,result});
                if(r>=11)
                {
                    var q=new GridPoint(r==11?1024:r==12?d/2:2,0,0);
                    for(int i=0;i<(r==11?16:2);i++)
                    {
                        if(r==11)q=new(1024*(1+(i/2)%3),0,0);
                        s.Set(q,i%2==0?Occupied:Empty);
                        var live=s.Read(true);
                        map[q]=i%2==0?Occupied:Empty;
                        Match(live.Cast(ray),Oracle(map,ray),m+" edit");
                        Match(v.Cast(ray),truth,m+" held");
                        if(i%2==1)map.Remove(q);
                    }
                }
            }
            else Timed(name,m,"closest",1,()=>{
                var a=Query();return a.Candidate?.Cell.X??(long)a.Proof;
            },m=="T1"||m=="T0"&&d is 4096 or 1048576||m=="A3"&&r==1);
        }
    }
    static void Mixed(bool sparse=false)
    {
        foreach(string m in new[]{"T0","T1","T2","A0","A3"})
        foreach(string flavor in new[]{"short","long","alternating"})
        foreach(bool membership in new[]{false,true})
        foreach(int count in new[]{1,8,64,512,4096})
        {
            var s=new Owner(m);
            for(int i=0;i<255;i++)s.Set(new(i*16,sparse&&i!=0?2048:16,0),Occupied);
            s.Set(new(4096,0,0),Occupied);
            s.Read(true);
            var q=membership?new GridPoint(4112,16,0):new(1,16,0);
            bool bit=false;
            VoxelRay near=new(new(4094,.5,.5),new(1,0,0),3);
            VoxelRay far=new(new(0,.5,.5),new(1,0,0),4097);
            long Cycle()
            {
                s.Set(q,(bit=!bit)?Occupied:Empty);
                var v=s.Read(true);
                long sum=0;
                for(int j=0;j<count;j++)
                {
                    bool close=flavor=="short"||flavor=="alternating"&&j%2==0;
                    var h=v.Cast(close?near:far);
                    sum+=h.Proof==RayProof.Hit?h.Candidate!.Value.Cell.X:-1;
                }
                return sum;
            }
            Check(Cycle()==4096L*count&&Cycle()==4096L*count,"mixed "+m);
            Timed((membership?"edge":"local")+"-"+flavor+"-"+count,m,"complete",1,Cycle,m=="T0"||m=="T1");
        }
    }
}
