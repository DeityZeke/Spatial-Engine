using Tuned;
namespace Baseline;

static partial class Program
{
    static void Play()
    {
        foreach(string scene in new[]{"build","explore","dense","detail"}){
            long? reference=null;
            string[] models=scene switch{
                "detail"=>["C","Fast"],"explore"=>["L2","T2","C","C2","Indexed"],
                _=>["A0","A3","L2","E1","C","Fast"]};
            foreach(string m in models){
                var owner=scene=="explore"?Roots(m,256):Load(m,Pattern(scene=="dense"?"checker":"door"));
                var history=new Observation[4];
                var mesh=new SandboxSurface();
                var key=Grid.ResolveFinest(default,1);
                if(scene=="explore"){owner.Set(new(4096,6,6),Occupied);owner.Read(true);}
                var fine=At(new(7744,7424,7552),10);
                long Replay(){
                    long n=0;
                    for(int i=0;i<16;i++){
                        history[i%4]=owner.Read();
                        bool active=i%2==0;
                        var state=active?Occupied:Empty;
                        switch(scene){
                            case "detail":
                                owner.Path!.Replace(fine,state);
                                break;
                            case "explore":
                                for(int j=0;j<4;j++)owner.Set(new(16*(300+j),3,5),state);
                                break;
                            case "dense":
                                for(int j=0;j<16;j++)owner.Set(new(1+j%4,1+j/4,1),state);
                                break;
                            default:
                                for(int j=1;j<=4;j++)owner.Set(new(0,j,7),state);
                                owner.Set(new(0,5,4),state);
                                owner.Set(new(6,2,3),state);
                                break;
                        }
                        var v=owner.Read(true);
                        var held=history[Math.Max(0,i-3)%4];
                        if(scene=="detail"){
                            for(int j=0;j<32;j++)n+=(int)v.Path!.At(new(7744+j,7424,7552)).Value;
                            n+=(int)v.Path!.Logical(At(new(7744,7424,7552),4)).Occupancy;
                            n+=(int)held.Path!.At(new(7744,7424,7552)).Value;
                            continue;
                        }
                        for(int j=0;j<64;j++)n+=(int)v.GetCell(new(scene=="explore"?16*i+j:j%8,j/8,1));
                        n+=(int)held.GetCell(new(0,2,7));
                        if(scene=="explore"){
                            if(i%4==0)n+=v.Cast(new(new(i*16,6.5,6.5),new(1,0,0),4097)).Candidate!.Value.Cell.X;
                            continue;
                        }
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
                Replay();long score=Replay();reference??=score;
                Check(score==reference&&score==Replay(),"mixed "+scene+m);
                Log(new{kind="mixed",m,scene,score,steps=16});
                Timed(scene,m,"game",1,Replay,true);
            }
        }
    }
}
