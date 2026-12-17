namespace Baseline;
static partial class Program
{
    static IEnumerable<GridPoint> Ordinary(GridBounds b)
    {
        for(long z=b.Min.Z;z<b.Max.Z;z++)
        for(long y=b.Min.Y;y<b.Max.Y;y++)
        for(long x=b.Min.X;x<b.Max.X;x++)
            if(SandboxWorld.Seed(new(x,y,z)))yield return new(x,y,z);
    }
    static void Integration()
    {
        foreach(bool expanded in new[]{false,true})
        {
            string scene=expanded?"resident":"ordinary";
            var bounds=expanded?SandboxExpanded.Bounds(1000):new SandboxSize(64,32,64).Bounds;
            var seed=expanded?SandboxExpanded.Generate(false,4096):Ordinary(bounds).ToArray();
            var known=seed.ToHashSet();
            List<SandboxFace>? reference=null;
            long? expected=null;
            foreach(string m in All.Except(["A1"]).Concat(["T1","T2","W2"]))
            {
                Owner Build(){
                    var s=new Owner(m);
                    foreach(var p in seed)s.Set(p,Occupied);
                    s.Read(true);return s;
                }
                var owner=Build();
                var mesh=new SandboxSurface();
                GridPoint[] regions=[new(-16,0,-8),new(-16,0,0),new(0,0,0),new(0,0,8)];
                var door=new VoxelRay(SandboxWorld.DoorProbe,new(-1,0,0),4);
                long Replay(Owner world,List<SandboxFace>? capture=null)
                {
                    long n=0;
                    for(int i=0;i<2;i++)
                    {
                        var before=world.Read();
                        for(int z=-2;z<=-1;z++)for(int y=1;y<=3;y++)world.Set(new(-14,y,z),i==0?Empty:Occupied);
                        var v=world.Read(true);
                        SandboxSurfaceWork work=default;
                        foreach(var key in regions){
                            mesh.Extract(v,bounds,key,ref work);
                            n+=mesh.Faces.Count;
                            capture?.AddRange(mesh.Faces);
                        }
                        if(capture!=null){
                            Check(v.Cast(door).Proof==(i==0?RayProof.Miss:RayProof.Hit),m+" door");
                            if(m!="A4")Check(before.GetCell(new(-14,1,-1))==(i==0?Occupied:Empty),"held door");
                        }
                    }
                    return n;
                }
                var faces=new List<SandboxFace>();
                long sum=Replay(owner,faces);
                reference??=faces;
                Check(sum==1086&&faces.SequenceEqual(reference),scene+m+" faces "+sum);
                bool dup=m is "A3" or "C0" or "C2";
                Timed(scene,m,"doorsMesh",1,()=>Replay(owner),dup);
                Timed(scene,m,"buildReplay",1,()=>Replay(Build()),m=="A3");
                var snapshot=owner.Read();
                var keys=Enumerable.Range(0,256).Select(i=>new GridPoint((i%8-4)*4,i/64*4,(i/8%8-4)*4)).ToArray();
                // RoomHeat uses classification with a point fallback. Fixed planes expose only 8-cube
                // classification, so keep their 64-point acquisition as a separate control.
                ulong Material(Observation v,GridPoint p)=>m is "A3" or "A4"?PointMask(v,p).bits:Classified(v,p).bits;
                foreach(var q in keys){
                    ulong bits=0;
                    for(int j=0;j<64;j++)if(known.Contains(new(q.X+j%4,q.Y+j/4%4,q.Z+j/16)))bits|=1UL<<j;
                    Check(Material(snapshot,q)==bits,"material "+m);
                }
                Timed(scene,m,"materials256",1,()=>{
                    long answer=0;foreach(var q in keys)answer+=(long)Material(snapshot,q);return answer;
                },m=="A0"||m=="C0");
                if(expanded)
                {
                    var discovery=new Owner(m);
                    foreach(var cell in SandboxExpanded.Generate(true,4096))discovery.Set(cell,Occupied);
                    var distant=discovery.Read(true);
                    foreach(var lane in SandboxExpanded.Lanes())
                        Check(distant.Cast(lane.Ray).Candidate?.Cell==lane.Expected,"expanded "+lane.Name+m);
                    var demand=new SandboxDemand();
                    var changes=new[]{SandboxWorld.LocalEdit,SandboxWorld.SeamEdit,SandboxWorld.RenderSeamEdit};
                    var windows=new[]{SandboxDemand.Around(new(0,4,0),bounds),SandboxDemand.Around(new(SandboxExpanded.Far,4,0),bounds)};
                    long Discover()
                    {
                        long result=0;
                        for(int i=0;i<2;i++)
                        {
                            foreach(var p in changes)discovery.Set(p,known.Contains(p)==(i==1)?Occupied:Empty);
                            var v=discovery.Read(true);
                            demand.Reconcile(windows[i],Array.Empty<GridPoint>());
                            foreach(var p in demand.Prepare)result+=(int)v.Classify(Grid.ResolveFinest(p,1)).Occupancy;
                            result+=(long)v.Cast(door).Proof;
                        }
                        return result;
                    }
                    long score=Discover();
                    expected??=score;
                    Check(score==expected&&Discover()==score,"discovery "+m);
                    Timed(scene,m,"complete",1,Discover,dup);
                }
                Log(new{kind="terrain",scene,m,count=seed.Length,sum,expected});
            }
        }
    }
}
