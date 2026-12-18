namespace Baseline;
static partial class Program
{
    static void Integration(bool original=false)
    {
        foreach(bool expanded in new[]{false,true})
        {
            string scene=expanded?"resident":"ordinary";
            var bounds=expanded?SandboxExpanded.Bounds(1000):new SandboxSize(64,32,64).Bounds;
            var seed=expanded?SandboxExpanded.Generate(false,4096):SandboxCells(bounds).ToArray();
            var known=seed.ToHashSet();
            List<SandboxFace>? reference=null;
            long? expected=null;
            foreach(string m in original?Original:Orders)
            {
                Owner Build(){
                    var s=new Owner(m);
                    foreach(var p in seed)s.Set(p,Occupied);
                    s.Read(true);return s;
                }
                var owner=Build();
                Timed(scene,m,"populate",1,()=>Build().Read().Revision,true);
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
                            Log(new{kind="doorWork",scene,m,i,work});
                            Check(v.Cast(door).Proof==(i==0?RayProof.Miss:RayProof.Hit),m+" door");
                            Check(before.GetCell(new(-14,1,-1))==(i==0?Occupied:Empty),"held door");
                        }
                    }
                    return n;
                }
                var faces=new List<SandboxFace>();
                long sum=Replay(owner,faces);
                reference??=faces;
                Check(sum==1086&&faces.SequenceEqual(reference),scene+m+" faces "+sum);
                bool dup=true;
                Timed(scene,m,"doorsMesh",1,()=>Replay(owner),dup);

                var snapshot=owner.Read();
                var initial=new SandboxDemand();
                initial.Reconcile(SandboxDemand.Around(new(0,4,0),bounds),[]);
                long Surface(bool check){
                    SandboxSurfaceWork work=default;
                    long faces=0;
                    foreach(var p in initial.Prepare){
                        mesh.Extract(snapshot,bounds,p,ref work);
                        faces+=mesh.Faces.Count;
                        if(check){
                            var id=scene+p;
                            ExpectedFaces.TryAdd(id,mesh.Faces.ToArray());
                            Check(mesh.Faces.SequenceEqual(ExpectedFaces[id]),"initial geometry");
                        }
                    }
                    if(check)Log(new{kind="initial",scene,m,work,faces,initial.Count});
                    return faces;
                }
                Surface(true);
                Timed(scene,m,"initialMesh",1,()=>Surface(false),true);
                if(original){
                    if(!expanded)SurfaceEdits(m,bounds,mesh,known);
                    continue;
                }
                var keys=MaterialKeys();
                ulong Material(Observation v,GridPoint p)=>Classified(v,p).bits;
                foreach(var q in keys){
                    ulong bits=0;
                    for(int j=0;j<64;j++)if(known.Contains(new(q.X+j%4,q.Y+j/4%4,q.Z+j/16)))bits|=1UL<<j;
                    Check(Material(snapshot,q)==bits,"material "+m);
                }
                Timed(scene,m,"materials256",1,()=>{
                    long answer=0;foreach(var q in keys)answer+=(long)Material(snapshot,q);return answer;
                },true);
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
                    var dirty=Dirty(changes);
                    var windows=new[]{SandboxDemand.Around(new(0,4,0),bounds),SandboxDemand.Around(new(SandboxExpanded.Far,4,0),bounds)};
                    long Discover(bool validate=false)
                    {
                        long result=0;
                        demand.Reconcile(windows[0],[]);
                        for(int i=0;i<2;i++)
                        {
                            var prior=discovery.Read();
                            foreach(var p in changes)discovery.Set(p,known.Contains(p)==(i==1)?Occupied:Empty);
                            var v=discovery.Read(true);
                            if(i==0){
                                demand.Reconcile(windows[0],dirty);
                                foreach(var key in demand.Prepare)result+=(int)v.Classify(Grid.ResolveFinest(key,1)).Occupancy;
                                if(validate)Check(dirty.SetEquals(demand.Prepare),"local invalidation");
                            }
                            if(validate)Check(changes.All(p=>v.GetCell(p)!=prior.GetCell(p)),"expanded history");
                            demand.Reconcile(windows[1-i],Array.Empty<GridPoint>());
                            if(validate)Log(new{kind="demand",m,i,demand.Entered,demand.Count,dirty=dirty.Count});
                            foreach(var p in demand.Prepare)result+=(int)v.Classify(Grid.ResolveFinest(p,1)).Occupancy;
                            result+=(long)v.Cast(door).Proof;
                        }
                        return result;
                    }
                    long score=Discover(true);
                    expected??=score;
                    Check(score==expected&&Discover()==score,"discovery "+m);
                    Timed(scene,m,"complete",1,()=>Discover(),dup);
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
        var seed=SandboxCells(new SandboxSize(64,32,64).Bounds).ToArray();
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
            },true);
        }
    }

    static void Materials(string scene,string m,Owner s,HashSet<GridPoint> known,GridPoint[] keys)
    {
        var snapshot=s.Read();

        foreach(var path in m=="F3"?new[]{"direct"}:m=="F0"?new[]{"copy"}:new[]{"direct","copy"})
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
            Timed(scene,m,"materials-"+path,1,()=>Bind(snapshot),true);
        }
        if(scene!="ordinary")return;
        foreach(string edit in new[]{"cell","brick","spread"})
        {
            var ps=edit switch{"cell"=>new[]{keys[8]},"brick"=>Cube(keys[8],4).ToArray(),_=>keys.Where((_,i)=>i%17==0).ToArray()};
            foreach(var path in m=="F0"?new[]{"class"}:new[]{"class","direct"})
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
                Timed(edit+"-"+path,m,"remap",1,()=>Change(false),true);
            }
        }
    }

    static HashSet<GridPoint> Dirty(GridPoint[] ps){
        var keys=new HashSet<GridPoint>();
        foreach(var p in ps){
            keys.Add(SandboxWorld.RegionOf(p));
            foreach(int d in new[]{1,-1}){
                keys.Add(SandboxWorld.RegionOf(p with {X=p.X+d}));
                keys.Add(SandboxWorld.RegionOf(p with {Y=p.Y+d}));
                keys.Add(SandboxWorld.RegionOf(p with {Z=p.Z+d}));
            }
        }
        return keys;
    }
    static readonly Dictionary<string,SandboxFace[]> ExpectedFaces=[];
    static void SurfaceEdits(string m,GridBounds bounds,SandboxSurface mesh,HashSet<GridPoint> known)
    {
        foreach(string label in new[]{"interior","seam","adjacent","neighbors","dense"})
        {
            var shape=label=="dense"?Cube(default,16).ToHashSet():known;
            var owner=new Owner(m);
            foreach(var p in shape)owner.Set(p,Occupied);
            owner.Read(true);
            GridPoint[] ps=label switch{
                "seam"=>[SandboxWorld.RenderSeamEdit],
                "adjacent"=>[SandboxWorld.LocalEdit,new(SandboxWorld.LocalEdit.X+1,SandboxWorld.LocalEdit.Y,SandboxWorld.LocalEdit.Z)],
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
                foreach(var x in Dirty(ps))
                {
                    mesh.Extract(v,bounds,x,ref work);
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
            Timed(label,m,"surface",1,()=>Cycle(false),true);
        }
    }
    static (ulong bits,ulong gaps) Classified(Observation v,GridPoint p)
    {
        var r=v.Classify(Grid.ResolveFinest(p,2));
        return r.Occupancy switch{RegionOccupancy.Full=>(ulong.MaxValue,0UL),RegionOccupancy.Empty=>(0UL,0UL),_=>PointMask(v,p)};
    }
    static (ulong bits,ulong gaps) ViaCopy(Observation v,GridPoint p)
    {
        Span<GridPoint> cells=stackalloc GridPoint[64];
        var a=v.CopyOccupied(Grid.ResolveFinest(p,2),cells);
        if(!a.IsExact)return PointMask(v,p);
        ulong mask=0;
        foreach(var q in cells[..a.Written])mask|=1UL<<(int)(q.X-p.X+4*(q.Y-p.Y)+16*(q.Z-p.Z));
        return(mask,0);
    }
    static (ulong bits,ulong gaps) Direct(Observation v,GridPoint p)
    {
        return v.Mask(p);
    }
}
