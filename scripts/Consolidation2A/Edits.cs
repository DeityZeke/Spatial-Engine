using N=Spatial.Next;
namespace Baseline;
static partial class Program
{
    static void Edits(){
        foreach(string m in Orders){
            foreach(int n in new[]{1,8,256}){
                var owner=Roots(m,4096);
                bool set=false;
                void Stage(){
                    var state=(set=!set)?Occupied:Empty;
                    for(int i=0;i<n;i++)owner.Set(new(i*16,2,3),state);
                }
                long Publish()=>owner.Read(true).Revision;
                Timed("batch"+n,m,"visible",1,()=>{Stage();return Publish();},true);
                Timed("batch"+n,m,"publish",1,Publish,true,Stage);
            }
            var w=Roots(m,256);
            Timed("identity",m,"none",1,()=>w.Read(true).Revision,true);
            Timed("identity",m,"cancel",1,()=>{
                w.Set(default,Empty);w.Set(default,Occupied);return w.Read(true).Revision;
            },true);
            Timed("identity",m,"same",1,()=>{w.Set(default,Occupied);return w.Read(true).Revision;},true);
            Timed("stream",m,"pair",1,()=>{
                for(int i=0;i<2;i++){
                    for(int j=0;j<64;j++)w.Set(new(160000+j*16,0,0),i==0?Occupied:Empty);
                    w.Read(true);
                }
                return w.Read().Revision;
            },true);
            foreach(int n in new[]{4,8,16}){
                foreach(bool cross in new[]{false,true}){
                    var region=cross?new GridPoint(-1,-1,-1):new GridPoint(0,0,0);
                    var points=Cube(region,n).ToArray();
                    var model=new Owner(m);
                    bool full=false;
                    long Write(bool direct){
                        var state=(full=!full)?Occupied:Empty;
                        if(direct&&model.Native!=null)model.Native.Replace(new(region.X,region.Y,region.Z),n,(N.PointOccupancy)state);
                        else if(direct)model.Core!.StageRegion(Grid.ResolveFinest(region,2),full?OccupancyAuthority.Occupied:OccupancyAuthority.Empty);
                        else foreach(var p in points)model.Set(p,state);
                        return model.Read(true).Revision;
                    }
                    var s=(cross?"offset":"aligned")+n;
                    Timed(s,m,"fill",1,()=>Write(false),true);
                    if(m=="Next"||m=="F0"&&!cross&&n==4){
                        Write(true);Check(points.All(q=>model.Read().GetCell(q)==Occupied),"regional fill");
                        Write(true);Check(points.All(q=>model.Read().GetCell(q)==Empty),"regional clear");
                        Timed(s,m+"Direct","fill",1,()=>Write(true),true);
                    }
                }
            }
        }
    }
    static void Construct(){
        foreach(var m in Orders.Concat(new[]{"Lean"})){
            foreach(int n in new[]{1,256,4096}){
                Timed("sites"+n,m,"load",1,()=>Roots(m,n).Read().Revision,true);
            }
            Timed("init",m,"owner",1,()=>new Owner(m).Read().Revision,true);
        }
    }
}
