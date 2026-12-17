namespace Baseline;
static partial class Program
{
    static readonly int[] Holds=[0,1,2,4,8];
    static Store Roots(string m,int count)
    {
        var s=new Store(m);
        for(int i=0;i<count;i++)s.Set(new(i*16,0,0),true);
        s.Read(true);return s;
    }
    static void Edits()
    {
        foreach(var m in new[]{"Compact","Lean","Uniform","published","mutable","octree","w2"})
        {
            Add("roots256",m,"build",1,()=>Roots(m,256).Read().Revision);
            var s=Roots(m,256);
            var p=new GridPoint(1,0,0);
            Add("roots256",m,"acquire",1,()=>s.Read().Revision);
            bool toggle=false;
            void Stage(){toggle=!toggle;s.Set(p,toggle);}
            Add("roots256",m,"publish",1,()=>s.Read(true).Revision,Stage);
            Add("roots256",m,"stage",1,()=>{Stage();return toggle?1:0;},()=>s.Read(true));
            foreach(int hold in Holds)
            {
                if(m=="mutable"&&hold>0)continue;
                var writer=Roots(m,256);
                var ring=new SandboxRead[hold];
                int head=0;bool bit=false;
                long Cycle(){
                    if(hold!=0)ring[head++%hold]=writer.Read();
                    writer.Set(p,bit=!bit);return writer.Read(true).Revision;
                }
                var old=writer.Read();Cycle();
                Check(writer.Read().GetCell(p)==PointOccupancy.Occupied&&(m=="mutable"||old.GetCell(p)==PointOccupancy.Empty),"edit");
                Add("held"+hold,m,"single",1,Cycle);
                if(hold==0)Add("held0",m+"-dup","single",1,Cycle);
            }
            foreach(var op in new[]{"brick","repeat","cancel","root","spread","random","createDestroy"})
            {
                var owner=Roots(m,256);bool state=false;
                var rng=new Random(71623);
                var list=Enumerable.Range(0,op=="createDestroy"?1024:64).Select(i=>op switch{
                    "brick"=>new GridPoint(i%4,i/4%4,i/16+4),
                    "repeat" or "cancel"=>p,
                    "root"=>Cell(i*61+1),
                    "random"=>new(16*rng.Next(256)+rng.Next(1,16),0,0),
                    "createDestroy"=>new(8192+i*16,1,1),
                    _=>new(i*16,2,1)}).ToArray();
                Add("roots256",m,op,1,()=>{
                    state=!state;
                    for(int i=0;i<list.Length;i++)
                        owner.Set(list[i],op=="cancel"?(i&1)==0:op=="repeat"?((i&1)==1)==state:state);
                    return owner.Read(true).Revision;
                });
            }
            if(s.world!=null)foreach(int depth in m=="Uniform"?new[]{0,2}:new[]{2}){
                var address=Grid.ResolveFinest(default,depth);bool full=false;
                Add("replace"+depth,m,"region",1,()=>{
                    s.world.StageRegion(address,(full=!full)?OccupancyAuthority.Occupied:OccupancyAuthority.Empty);
                    return s.Read(true).Revision;});
            }
        }
    }
    static void Objects()
    {
        var rng=new Random(71623);
        var initial=Enumerable.Range(0,1024).Select(i=>new WorkloadItem(new(rng.Next(-128,128),rng.Next(-48,48),rng.Next(-128,128)),1+i%6)).ToArray();
        initial[1]=initial[0];
        foreach(var m in new[]{"loose","Hash","Terminals","Coordinates"})
        {
            var items=initial.ToArray();
            IWorkloadItemIndex Build(){
                IWorkloadItemIndex result=m=="loose"?new LooseWorkloadOctree(items):new AssociationItemIndex(items,Enum.Parse<AssociationLayout>(m));
                for(int i=0;i<items.Length;i++)result.Add(i);
                result.Finish();return result;
            }
            var index=Build();
            Add("ids1024",m,"insert",1,()=>{var t=Build();GC.KeepAlive(t);return 1024;});
            foreach(var op in new[]{"jitter","cross","teleport","group","removeAdd"})
            {
                long Edit(){
                    int n=op=="group"?32:1;
                    for(int phase=0;phase<2;phase++){
                        for(int i=0;i<n;i++){
                            var it=initial[i];long x=it.Center.X;
                            var dest=it with{Center=it.Center with{X=op switch{"jitter"=>x^1,"cross" or "group"=>x+8,_=>x+1024}}};
                            if(op=="removeAdd"){if(phase==0)index.Remove(i);else index.Add(i);continue;}
                            var next=phase==0?dest:it;
                            if(index is AssociationItemIndex a)a.Move(i,next);
                            else{index.Remove(i);items[i]=next;index.Add(i);}
                        }
                        index.Finish();
                    }
                    return n;
                }
                Edit();
                Add("ids1024",m,op,1,Edit);
            }
            var center=new GridPoint(-10,5,7);
            var cone=new WorkloadFrustum(center,2,48);
            var list=new List<int>(1024);
            foreach(var op in new[]{"aabb","radius","frustum","nearest8"}){
                var box=op=="frustum"?cone.Envelope:WorkloadGeometry.Around(center,24);
                bool Accept(int i)=>op switch{
                    "frustum"=>cone.Intersects(items[i].Bounds),
                    "radius"=>WorkloadGeometry.Distance(items[i].Bounds,center)<=24*24,
                    _=>WorkloadGeometry.Intersects(items[i].Bounds,box)};
                ItemQueryWork work=default;
                long Query(){
                    list.Clear();work=default;
                    if(op=="nearest8")index.Nearest(center,8,list,ref work);
                    else index.Range(WorkloadGeometry.Expand(box,6),list,ref work);
                    long n=0;foreach(int id in list)if(op=="nearest8"||Accept(id))n+=id+1;
                    return n;
                }
                Query();
                var all=Enumerable.Range(0,1024);
                Check(op=="nearest8"?list.SequenceEqual(all.OrderBy(i=>WorkloadGeometry.Distance(initial[i].Center,center)).ThenBy(i=>i).Take(8)):
                    list.Where(Accept).Order().SequenceEqual(all.Where(Accept)),m+op);
                Log(new{kind="object",m,op,work,backing=index.BackingBytes()});
                Add("ids1024",m,op,1,Query);
                if(op=="aabb")Add("ids1024",m+"-dup",op,1,Query);
            }
        }
    }
    static void Terrain()
    {
        foreach(var scene in new[]{"ordinary","near","far","resident"})
        {
            var seed=scene=="ordinary"?[]:SandboxExpanded.Generate(false,scene=="resident"?4096:0);
            long? expected=null;
            foreach(var m in scene=="ordinary"?new[]{"compact","w2-t2"}:new[]{"compact","published","mutable","w1-t0","w2-t0","w2-t2"})
            {
                SandboxWorld Build()=>scene=="ordinary"?new(new SandboxSize(64,32,64),m=="compact"?null:WsvtLayout.Paged):
                    new(scene=="near"?1:1000,m,seed);
                var world=Build();
                var mesh=new SandboxSurface();
                long Replay(SandboxWorld owner){
                    long result=0;
                    foreach(bool closed in new[]{false,true}){
                        owner.ClearDirty();owner.Door(closed);
                        SandboxSurfaceWork work=default;
                        foreach(var p in new[]{new GridPoint(-16,0,-8),new(-16,0,0),new(0,0,0),new(0,0,8)}){
                            mesh.Extract(owner.Read,owner.Bounds,p,ref work);
                            result+=mesh.Faces.Count;
                        }
                    }
                    return result;
                }
                long sum=Replay(world);expected??=sum;
                Check(sum>0&&sum==expected&&Replay(world)==sum,m+scene+" mesh");
                Log(new{kind="terrain",scene,m,world.Occupied,sum});
                Add(scene,m,"doorsMesh",1,()=>Replay(world));
                Add(scene,m,"buildReplay",1,()=>Replay(Build()));
                if(m=="compact")Add(scene,m+"-dup","doorsMesh",1,()=>Replay(world));
            }
        }
    }
}
