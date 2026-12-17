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
            foreach(string m in Orders.Concat(["A0","A3"]))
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
                bool dup=m is "A3" or "L0" or "L2";
                Timed(scene,m,"doorsMesh",1,()=>Replay(owner),dup);

                var snapshot=owner.Read();
                var keys=MaterialKeys();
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
                },m=="A0"||m=="L0");
                Materials(scene,m,owner,known,keys);
                if(!expanded)SurfaceEdits(m,bounds,mesh,known);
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

    static GridPoint[] MaterialKeys()=>Enumerable.Range(0,256)
        .Select(i=>new GridPoint((i%8-4)*4,i/64*4,(i/8%8-4)*4)).ToArray();

    // Keep the writer out of all replay jobs. A changed revision invalidates this trial.
    static void Reuse()
    {
        var keys=MaterialKeys();
        var seed=Ordinary(new SandboxSize(64,32,64).Bounds).ToArray();
        foreach(string m in Orders)
        {
            var owner=new Owner(m);
            foreach(var p in seed)owner.Set(p,Occupied);
            var snapshot=owner.Read(true);
            var masks=new ulong[keys.Length];
            for(int i=0;i<keys.Length;i++)
            {
                var a=Direct(snapshot,keys[i]);
                Check(a.gaps==0&&a==PointMask(snapshot,keys[i]),"cached material");
                masks[i]=a.bits;
            }
            Timed("ordinary",m,"cacheHit",1,()=>{
                if(owner.Read().Revision!=snapshot.Revision)throw new InvalidOperationException("cache miss");
                return (long)masks[0];
            },m=="L0");
        }
    }

    static void Materials(string scene,string m,Owner s,HashSet<GridPoint> known,GridPoint[] keys)
    {
        var snapshot=s.Read();
        if(m=="A3")return;
        foreach(var path in m=="A0"?new[]{"copy"}:new[]{"direct","copy"})
        {
            ulong[] masks=new ulong[keys.Length];
            long Bind(Observation v,bool check=false)
            {
                long result=0;
                for(int i=0;i<keys.Length;i++)
                {
                    var a=path=="direct"?Direct(v,keys[i]):ViaCopy(v,keys[i]);
                    if(a.gaps!=0)throw new InvalidDataException();
                    if(check&&a!=PointMask(v,keys[i]))throw new InvalidDataException("conversion");
                    masks[i]=a.bits;
                    result+=(long)a.bits;
                }
                return result;
            }
            Bind(snapshot,true);
            Timed(scene,m,"materials-"+path,1,()=>Bind(snapshot),m is "L0" or "L2");
        }
        if(scene!="ordinary")return;
        foreach(string edit in new[]{"cell","brick","spread"})
        {
            var ps=edit switch{"cell"=>new[]{keys[8]},"brick"=>Cube(keys[8],4).ToArray(),_=>keys.Where((_,i)=>i%17==0).ToArray()};
            foreach(var path in m=="A0"?new[]{"class"}:new[]{"class","direct"})
            {
                var world=new Owner(m);
                foreach(var p in known)world.Set(p,Occupied);
                world.Read(true);
                bool changed=false;
                long Change(bool check)
                {
                    changed=!changed;
                    foreach(var p in ps)world.Set(p,known.Contains(p)^changed?Occupied:Empty);
                    var v=world.Read(true);
                    long sum=0;
                    foreach(var key in keys)
                    {
                        var a=path=="class"?Classified(v,key):Direct(v,key);
                        if(check&&a!=PointMask(v,key))throw new InvalidDataException("remap");
                        sum+=(long)a.bits;
                    }
                    return sum;
                }
                Change(true);Change(true);
                Timed(edit+"-"+path,m,"remap",1,()=>Change(false),m=="L0");
            }
        }
    }

    static readonly Dictionary<string,SandboxFace[]> ExpectedFaces=[];
    static void SurfaceEdits(string m,GridBounds bounds,SandboxSurface mesh,HashSet<GridPoint> known)
    {
        foreach(string label in new[]{"interior","seam","neighbors","dense"})
        {
            var shape=label=="dense"?Cube(default,16).ToHashSet():known;
            var owner=new Owner(m);
            foreach(var p in shape)owner.Set(p,Occupied);
            owner.Read(true);
            GridPoint[] ps=label switch{
                "seam"=>[SandboxWorld.RenderSeamEdit],
                "neighbors"=>Cube(new(7,1,9),2).ToArray(),
                _=>[SandboxWorld.LocalEdit]};
            bool changed=false;
            long Cycle(bool check)
            {
                changed=!changed;
                var old=owner.Read();
                foreach(var p in ps)owner.Set(p,shape.Contains(p)^changed?Occupied:Empty);
                var v=owner.Read(true);
                long n=0;
                SandboxSurfaceWork work=default;
                foreach(int x in new[]{0,8})
                {
                    mesh.Extract(v,bounds,new(x,0,8),ref work);
                    n+=mesh.Faces.Count;
                    if(check)
                    {
                        string id=label+changed+x;
                        ExpectedFaces.TryAdd(id,mesh.Faces.ToArray());
                        Check(mesh.Faces.SequenceEqual(ExpectedFaces[id]),"faces "+m+id);
                    }
                }
                if(check)
                {
                    foreach(var p in ps)Check(old.GetCell(p)!=v.GetCell(p),"edit history");
                    Log(new{kind="surface",label,m,changed,n,work});
                }
                return n;
            }
            Cycle(true);Cycle(true);
            Timed(label,m,"surface",1,()=>Cycle(false),m=="L0");
        }
    }
}
