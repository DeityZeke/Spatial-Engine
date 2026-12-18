using System.Runtime.CompilerServices;
namespace Baseline;

static partial class Program
{
    static void Play(bool inspect=false,bool original=false){
        foreach(string scene in new[]{"build","explore","dense","history","static","burst","far"}){
            long? reference=null;
            foreach(var m in original?Original:Orders){
                long baseline=inspect?Live():0;
                var replay=MakeLoop(scene,m,out long score);
                reference??=score;
                Check(score==reference&&score==replay(),"mixed "+scene+m);
                if(inspect){
                    long owned=Live()-baseline;
                    Log(new{kind="mixedLive",m,scene,owned});
                }else{
                    Sample(scene,m,replay,128);
                    Timed(scene,m,"game",1,replay,true);
                }
                GC.KeepAlive(replay);
            }
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Func<long> MakeLoop(string scene,string m,out long score){
        bool explore=scene is "explore" or "far";
        int extent=scene=="far"?65536:4096;
        var owner=explore?Roots(m,256):Load(m,Pattern(scene=="dense"?"checker":"door"));
        var history=new Observation[scene=="history"?8:1];
        var mesh=new SandboxSurface();
        var key=Grid.ResolveFinest(default,1);
        if(explore){owner.Set(new(extent,6,6),Occupied);owner.Read(true);}
        long Replay(){
            long n=0;
            for(int i=0;i<16;i++){
                history[i%history.Length]=owner.Read();
                var state=i%2==0?Occupied:Empty;
                switch(scene){
                    case "explore":case "far":
                        for(int j=0;j<4;j++)owner.Set(new(16*(300+j),3,5),state);
                        if(i%4==0)owner.Set(new(1,1,1),i%8==0?Occupied:Empty);
                        break;
                    case "dense":
                        for(int j=0;j<16;j++)owner.Set(new(1+j%4,1+j/4,1),state);
                        owner.Set(new(3,6,3),state);
                        break;
                    case "build":
                        for(int j=1;j<=4;j++)owner.Set(new(0,j,7),state);
                        owner.Set(new(0,5,4),state);
                        owner.Set(new(6,2,3),state);
                        break;
                    case "static":
                        if(i%8==0)owner.Set(new(6,2,3),i==0?Occupied:Empty);
                        break;
                    case "burst":
                        if(i==0||i==15)for(int j=0;j<256;j++)owner.Set(new(16*(j+1),1,0),state);
                        if(i is >=9 and <15)owner.Set(new(6,2,3),state);
                        break;
                    default:owner.Set(new(0,2,7),state);break;
                }
                var v=owner.Read(true);
                for(int j=0;j<64;j++)n+=(int)v.GetCell(new(explore?16*i+j:j%8,j/8,1));
                foreach(var h in history.AsSpan(0,Math.Min(i+1,history.Length)))n+=(int)h.GetCell(new(0,2,7));
                if(explore){
                    n+=(int)v.Classify(Grid.ResolveFinest(new(i*16,0,0),1)).Occupancy;
                    if(i%4==0)n+=v.Cast(new(new(i*16,6.5,6.5),new(1,0,0),extent+1)).Candidate!.Value.Cell.X;
                    continue;
                }
                if(scene=="static")for(int j=0;j<128;j++)n+=(int)owner.Read().GetCell(Cell(j));
                for(int j=0;j<(scene=="dense"?32:1);j++){
                    n+=(int)v.Classify(key).Occupancy;
                    n+=(int)v.Cast(new(new(-1,2.5+j%4,7.5),new(1,0,0),18)).Proof;
                }
                if(scene=="build"){
                    SandboxSurfaceWork work=default;
                    mesh.Extract(v,Bounds,default,ref work);n+=mesh.Faces.Count;
                }
            }
            return n;
        }
        Replay();score=Replay();
        int stages=scene switch{"build"=>96,"dense"=>272,"static"=>2,"burst"=>518,"history"=>16,_=>68};
        Log(new{kind="mixed",m,scene,score,steps=16,stages,commits=scene=="static"?2:scene=="burst"?8:16,
            rays=explore?4:scene=="dense"?512:16,classes=scene=="dense"?512:16,points=1024+(scene=="static"?2048:0),
            held=history.Length,heldPoints=history.Length==8?100:16,meshes=scene=="build"?16:0});
        return Replay;
    }
}
