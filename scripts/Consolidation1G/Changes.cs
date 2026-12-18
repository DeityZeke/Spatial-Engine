using System.Runtime.CompilerServices;
namespace Baseline;
static partial class Program
{
    static Writer Seed(Policy model,int n,bool invert=false){
        var w=new Writer(model);
        if(invert)w.Set(default,Occupied);
        for(int i=0;i<n;i++)w.Replace(n<=64?Pos(i):Plane(i),6,invert?Empty:Occupied);
        w.Publish();
        return w;
    }
    static void Edits(){
        foreach(var m in All){
            foreach(int n in new[]{1,4,5,16,64,256,4096}){
                var w=Seed(m,n);
                var p=n<=64?Pos(n-1):Plane(n-1);
                bool present=true;
                long Stage(){w.Replace(p,6,(present=!present)?Occupied:Empty);return 1;}
                long Publish()=>w.Publish().Revision;
                long Edit(){Stage();return Publish();}
                var old=w.Acquire();Edit();
                Check(w.Acquire().Point(p)==Empty&&old.Point(p)==Occupied,"visible");
                Log(new{kind="edit",m=m.ToString(),n,w.Last});
                Edit();
                Timed("count"+n,m.ToString(),"visible",Edit);
                if(n==5||n==4096)Timed("count"+n,m.ToString(),"publish",Publish,1,()=>Stage());
            }
            foreach(bool inverted in new[]{false,true}){
                var w=Seed(m,4,inverted);
                long Pair(){
                    w.Replace(Pos(4),6,inverted?Empty:Occupied);var a=w.Publish();
                    w.Replace(Pos(4),6,inverted?Occupied:Empty);var b=w.Publish();
                    return a.Revision+b.Revision;
                }
                Pair();
                Timed(inverted?"holes":"positive",m.ToString(),"oscillate",Pair);
            }
        }
    }
    static GridPoint[] Points(string order,int n){
        var ps=Enumerable.Range(0,n).Select(Plane).ToArray();
        if(order=="group")ps=ps.OrderBy(p=>p.Z/1024).ThenBy(p=>p.X/1024).ToArray();
        if(order=="reverse")Array.Reverse(ps);
        if(order=="shuffle")new Random(71623).Shuffle(ps);
        return ps;
    }
    static void StagePlane(Writer w,GridPoint[] ps,string mode){
        if(mode=="word"){
            for(int z=0;z<16;z++)for(int x=0;x<16;x++)w.Word(new(x,0,z),Empty,0x000f000f000f000fUL);
        }else foreach(var p in ps)w.Replace(p,6,Occupied);
    }
    static void Build(){
        foreach(var m in All){
            foreach(string order in new[]{"staged","group","word","individual"}){
                int n=order=="individual"?64:4096;
                var ps=Points(order,n);
                long Run(){
                    var w=new Writer(m);
                    if(order=="individual")foreach(var p in ps){w.Replace(p,6,Occupied);w.Publish();}
                    else StagePlane(w,ps,order);
                    return w.Publish().Measure(default,0).Solid;
                }
                Check(Run()==(long)n<<24,"build");
                Timed(order+n,m.ToString(),"construct",Run);
            }
        }
    }
    static long Live(){GC.Collect();GC.WaitForPendingFinalizers();return GC.GetTotalMemory(true);}
    static IEnumerable<Policy> Order=>worker==1?All:All.Reverse();
    static void Ownership(){
        foreach(var m in Order){
            Size(m,"warm",4,false);
            foreach(bool inv in new[]{false,true})foreach(int n in Sweep)Size(m,"brick",n,inv);
            foreach(string scene in new[]{"plane","mm","roots","cells","isolated"})
                foreach(int n in scene=="isolated"?new[]{1}:new[]{1,4,16,64,256,1024,4096})Size(m,scene,n,false);
        }
    }
    static GridPoint Where(string scene,int i)=>scene switch{
        "plane"=>Plane(i),"mm"=>new(i%64,0,i/64),"roots"=>new(i*16384,0,0),
        "cells"=>new(i%16*1024,i/16%16*1024,i/256*1024),"isolated"=>new(1,2,3),_=>Pos(i)};
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Fill(Writer w,string scene,int n,bool inv){
        for(int i=0;i<n;i++)w.Replace(Where(scene,i),scene is "mm" or "isolated"?14:6,inv?Empty:Occupied);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Drop(Writer w)=>w.Publish();
    [MethodImpl(MethodImplOptions.NoInlining)]
    static View Sized(Policy m,string scene,int n,bool inv,long baseline,out long init,out long stage,out long live,out long traffic){
        var w=new Writer(m);
        w.Set(default,inv?Occupied:Empty);Drop(w);
        init=Live()-baseline;
        long b=Bytes();Fill(w,scene,n,inv);stage=Live()-baseline;Drop(w);traffic=Bytes()-b;
        live=Live()-baseline;return w.Acquire();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Size(Policy m,string scene,int n,bool inv){
        var baseline=Live();
        var v=Sized(m,scene,n,inv,baseline,out var init,out var stage,out var live,out var traffic);
        long reader=Live()-baseline;
        Log(new{kind="size",scene,n,inv,m=m.ToString(),init,stage,live,reader,increment=live-init,traffic,storage=v.Stats()});
        GC.KeepAlive(v);
    }
    static void Lifetime(){
        foreach(var m in Order)foreach(int h in new[]{0,1,2,4,8})History(m,h);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void History(Policy m,int h){
        var w=Seed(m,4096);
        var ring=new View[h];var gold=new (Volume local,PointOccupancy far,PointOccupancy ordinary)[h];
        long begin=Live(),b=Bytes();
        Versions(w,ring,gold);
        long traffic=Bytes()-b,live=Live();
        Array.Clear(ring);long released=Live();
        Log(new{kind="held",m=m.ToString(),h,traffic,added=live-begin,reclaimed=live-released});
        GC.KeepAlive(w);GC.KeepAlive(ring);GC.KeepAlive(gold);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Versions(Writer w,View[] ring,(Volume local,PointOccupancy far,PointOccupancy ordinary)[] gold){
        GridPoint remote=new(-1,0,0);
        (Volume,PointOccupancy,PointOccupancy) Read(View v)=>(v.Measure(default,0),v.Point(remote),v.Point(new(0,16384,0)));
        for(int i=0;i<32;i++){
            if(ring.Length>0){int r=i%ring.Length;ring[r]=w.Acquire();gold[r]=Read(w.Acquire());}
            var s=i%2==0?Occupied:Empty;
            w.Set(new(0,16,0),s);w.Replace(remote,14,s);
            if(i%8==0)w.Set(default,Empty);
            else if(i%8==7)w.Replace(default,5,Nonresident);
            else w.Replace(Pos(i%8),6,Occupied);
            var latest=Read(w.Publish());Check(latest.Item2==s&&latest.Item3==s,"coherence");
            for(int j=0;j<Math.Min(i+1,ring.Length);j++)Check(Read(ring[j])==gold[j],"retained");
        }
    }
    static void Construction(){
        foreach(var m in Order){
            foreach(string order in new[]{"staged","individual","group","word"}){
                var ps=Points(order,4096);var w=new Writer(m);
                long b=Bytes(),t=Now(),copied=0,arrays=0,unchanged=0;
                if(order=="individual"){
                    foreach(var p in ps){
                        w.Replace(p,6,Occupied);w.Publish();
                        copied+=w.Last.Copied;arrays+=w.Last.Arrays;unchanged+=w.Last.Rewritten;
                    }
                }else StagePlane(w,ps,order);
                long stage=Now()-t;t=Now();
                var v=w.Publish();
                long publish=Now()-t,traffic=Bytes()-b;
                if(order!="individual"){copied=w.Last.Copied;arrays=w.Last.Arrays;unchanged=w.Last.Rewritten;}
                Check(v.Measure(default,0).Solid==1L<<36,"construction");
                Log(new{kind="construct",m=m.ToString(),order,stage,publish,traffic,copied,arrays,unchanged,stats=v.Stats(),loh=Loh()});
                var mode=order switch{"group"=>"shuffle","word"=>"reverse",_=>"forward"};
                var remove=Points(mode,4096);
                b=Bytes();t=Now();
                if(order=="individual")w.Replace(default,0,Empty);
                else foreach(var p in remove)w.Replace(p,6,Empty);
                var empty=w.Publish();long ticks=Now()-t,bytes=Bytes()-b;
                Check(!empty.Refined&&v.Refined,"retire");
                Log(new{kind="remove",m=m.ToString(),mode=order=="individual"?"parent":mode,ticks,bytes,w.Last});
            }
        }
        var old=new Tuned.Writer();var start=Bytes();var time=Now();
        for(int i=0;i<4096;i++)old.Replace(Grid.ResolveFinest(Plane(i),6),Occupied);
        var view=old.Publish();
        Log(new{kind="historical",ticks=Now()-time,allocation=Bytes()-start,stats=view.Measure()});
    }
}
