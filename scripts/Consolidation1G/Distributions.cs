namespace Baseline;
static partial class Program
{
    static void Distributions(){
        foreach(var m in Order)
        foreach(string scene in new[]{"column","shell","solid","slab","checker","random","mixed","repeated","cluster","tunnel"}){
            var w=new Writer(m);
            var rng=new Random(71623);
            int filled=0;
            long t=Now(),b=Bytes();
            for(int i=0;i<4096;i++){
                int x=i&15,y=i>>4&15,z=i>>8;
                bool put=scene switch{
                    "column"=>x==1&&z==3,"shell"=>x is 0 or 15||y is 0 or 15||z is 0 or 15,
                    "solid"=>true,"slab"=>y==3,"checker"=>(x+y+z)%2==0,"random"=>rng.Next(16)==0,
                    "mixed"=>i%3==0,"repeated"=>i%5==0,"cluster"=>x<7&&y<7&&z<7,
                    _=>y!=3||z!=3};
                if(!put)continue;
                filled++;
                w.Replace(new(x*256,y*256,z*256),scene=="mixed"?6+i%8:6,Occupied);
            }
            var v=w.Publish();long ticks=Now()-t,allocation=Bytes()-b;
            var work=new Work();
            var parent=v.Measure(default,0,work);
            if(scene!="mixed")Check(parent.Solid==(long)filled<<24,"aggregate "+scene);
            Log(new{kind="distribution",scene,m=m.ToString(),filled,ticks,allocation,work,parent,stats=v.Stats()});
        }
        foreach(var fixture in new[]{"plane","roots","mm","cells"}){
            var w=new Writer();
            Fill(w,fixture,4096,false);var v=w.Publish();
            var p=Where(fixture,4095);
            w.Replace(p,fixture=="mm"?14:6,Empty);
            var after=w.Publish();
            Check(v.Point(p)==Occupied&&after.Point(p)==Empty,"isolation");
            Log(new{kind="locality",fixture,w.Last});
        }
    }
}
