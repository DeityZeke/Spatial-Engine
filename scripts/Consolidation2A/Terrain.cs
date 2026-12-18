namespace Baseline;
static partial class Program
{
    static void Integration()
    {
        foreach(bool expanded in new[]{false,true})
        {
            string scene=expanded?"resident":"ordinary";
            var bounds=expanded?SandboxExpanded.Bounds(1000):new SandboxSize(64,32,64).Bounds;
            var seed=expanded?SandboxExpanded.Generate(false,4096):SandboxCells(bounds).ToArray();

            List<SandboxFace>? reference=null;

            foreach(string m in Orders)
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
            }
        }
    }
    static readonly Dictionary<string,SandboxFace[]> ExpectedFaces=[];
}
