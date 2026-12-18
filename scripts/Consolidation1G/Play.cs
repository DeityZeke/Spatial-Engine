namespace Baseline;
static partial class Program
{
    static Writer Workshop(Policy m){
        var w=new Writer(m);
        for(int z=-2;z<3;z++)for(int x=-4;x<=8;x++){
            w.Set(new(x,-1,z),Occupied);
            if(x==0)for(int y=0;y<3;y++)w.Set(new(x,y,z),Occupied);
        }
        for(int i=0;i<4;i++)w.Replace(new(i*256,0,0),6,Empty);
        w.Replace(new(2048,0,0),8,Occupied);
        w.Publish();return w;
    }
    static void Material(){
        foreach(var m in All){
            var w=Workshop(m);
            Check(w.Acquire().ReadMask(default,4).Mixed%2==1,"opening lost");
            foreach(string label in new[]{"wall","obstruction","cavity","terrain"}){
                var p=label switch{"terrain"=>new GridPoint(-4096,-1024,0),"obstruction"=>new(2048,0,0),
                    "cavity"=>new(0,1024,0),_=>default};
                if(label=="cavity"){w.Replace(new(256,1280,256),6,Empty);w.Publish();}
                var v=w.Acquire();
                int d=label=="obstruction"?8:6;
                long Word()=> (long)v.ReadMask(p,d).Solid;
                long Sample(){
                    ulong bits=0;
                    for(int j=0;j<64;j++){
                        var q=Shift(Pos(j),d-6);
                        if(v.Point(Space.Add(p,q.X,q.Y,q.Z))==Occupied)bits|=1UL<<j;
                    }
                    return (long)bits;
                }
                Check(Sample()==Word(),label);
                Timed(label,m.ToString(),"direct",Word);
                Timed(label,m.ToString(),"points",Sample);
            }
        }
    }
    static void Play(){
        foreach(string scene in new[]{"workshop","construction","expanded"}){
            long? reference=null;
            foreach(var m in All){
                var w=scene=="workshop"?Workshop(m):new Writer(m);
                if(scene=="expanded"){
                    for(int i=0;i<256;i++)w.Set(new(i*16,5,0),Occupied);
                    for(int j=0;j<4;j++)w.Replace(new(j*16384L*1024,0,0),8+j,Occupied);
                    w.Publish();
                }
                long Run(){
                    long a=0;
                    if(scene=="construction"){
                        for(int i=0;i<32;i++){
                            w.Replace(Pos(i),6,Occupied);var v=w.Publish();
                            a+=v.Measure(default,4).Solid;
                        }
                        for(int i=31;i>=0;i--){
                            w.Replace(Pos(i),6,Empty);a+=w.Publish().Measure(default,4).Solid;
                        }
                        if(w.Acquire().Refined)throw new InvalidDataException("collapse");
                        return a;
                    }
                    for(int i=0;i<8;i++){
                        var before=w.Acquire();
                        var s=i%2==0?Occupied:Empty;
                        if(scene=="expanded"){
                            long x=(i/2)*16384;
                            w.Replace(new(x*1024+128,0,0),8,s);
                            var v=w.Publish();
                            a+=(int)v.Cast(World,new(new(x,.75,.75),new(1,0,0),4096)).Proof;
                            a+=(int)v.Point(new(x*1024+128,0,0));
                            for(int j=0;j<16;j++)a+=(int)v.Point(new(j*16384,5120,0));
                        }else{
                            w.Set(new(0,1,1),s);
                            w.Replace(new(0,0,0),6,s);
                            var v=w.Publish();
                            a+=(long)v.ReadMask(default,6).Solid;
                            a+=(int)v.Cast(World,new(new(-1,.03,.03),new(1,0,0),8)).Proof;
                            a+=(int)v.Cast(World,new(new(-1,.03,.03),new(1,.07,.04),8)).Proof;
                            a+=(int)before.Point(default);
                        }
                    }
                    return a;
                }
                Run();var result=Run();reference??=result;
                Check(result==reference&&result==Run(),"combined "+scene);
                var times=new long[128];long b=Bytes();
                for(int i=0;i<times.Length;i++){long t=Now();sink^=Run();times[i]=Now()-t;}
                Array.Sort(times);
                Log(new{kind="replay",scene,m=m.ToString(),result,traffic=Bytes()-b,p50=times[63],p95=times[121],p99=times[126],max=times[127],final=w.Acquire().Stats()});
                Timed(scene,m.ToString(),"replay",Run);
            }
        }
    }
}
