namespace Baseline;
static partial class Program
{
    static void Verify()
    {
        long checkedGroups=0;
        foreach(string m in MainModels){
            var w=new Owner(m);
            var map=new Dictionary<GridPoint,PointOccupancy>();
            var rng=new Random(71623);
            var cells=Cube(new(-16,0,0),16).ToArray();
            foreach(int n in new[]{0,1,64,255,256,2048,3840,3841,4095,4096,0,1024}){
                var old=w.Read();var before=cells.ToDictionary(p=>p,old.GetCell);
                rng.Shuffle(cells);
                for(int i=0;i<4096;i++)w.Set(cells[i],map[cells[i]]=i<n?Occupied:Empty);
                if(n==1024)for(int i=0;i<128;i++)w.Set(cells[i],map[cells[i]]=Nonresident);
                Check(old.Revision==w.Read().Revision,"invisible");
                var v=w.Read(true);
                Check(v.Revision==old.Revision+1&&w.Read(true).Revision==v.Revision,"revision");
                Check(cells.All(p=>v.GetCell(p)==map[p]&&old.GetCell(p)==before[p]),"state");
                foreach(int size in new[]{4,8,16})
                foreach(var p in cells.Where(p=>((p.X|p.Y|p.Z)&(size-1))==0)){
                    var a=Grid.ResolveFinest(p,size==4?2:size==8?1:0);
                    var positions=Cube(p,size).ToArray();
                    var hits=positions.Where(q=>map[q]==Occupied).ToArray();
                    bool gap=positions.Any(q=>map[q]==Nonresident);
                    var expected=gap?RegionOccupancy.Unresolved:hits.Length==0?RegionOccupancy.Empty:
                        hits.Length==positions.Length?RegionOccupancy.Full:RegionOccupancy.Mixed;
                    var cls=v.Classify(a);
                    Check(cls.Occupancy==expected&&cls.Stop==(gap?QueryStop.Nonresident:QueryStop.Complete),"class "+m);
                    if(size==4)Check(v.Mask(p)==PointMask(v,p),"aligned");
                    if(size==8)Check(v.Count8(p,false)==(hits.Length,gap)&&v.Count8(p,true).Count==Math.Min(1,hits.Length),"count");
                    if(v.View!=null){
                        Check(v.View.Count(p,size)==(hits.Length,gap)&&v.View.Presence(p,size)==(hits.Length>0?Occupied:gap?Nonresident:Empty),"evidence");
                        var physical=new GridPoint[positions.Length];
                        Check(v.View.Physical(p,physical,size)==hits.Length&&physical.Take(hits.Length).ToHashSet().SetEquals(hits),"physical");
                    }
                    if(size==8||v.View!=null)
                    foreach(int cap in new[]{0,1,16,4096}){
                        var dst=new GridPoint[cap];var r=v.CopyOccupied(a,dst);
                        Check(r.Written==Math.Min(hits.Length,cap)&&dst.Take(r.Written).SequenceEqual(hits.Take(cap))&&
                            (r.Stop==OccupancyRegionStop.Complete)==(hits.Length<=cap),"order");
                        int width=v.View==null?64:size;
                        int examined=cap>=hits.Length?positions.Length:(Array.IndexOf(positions,hits[cap])/width+1)*width;
                        Check(r.SawUnavailable==positions.Take(examined).Any(q=>map[q]==Nonresident),"gap prefix");
                    }
                    checkedGroups++;
                }
                for(int i=0;i<128;i++){
                    GridPoint p=new(rng.Next(-20,2),rng.Next(-3,18),rng.Next(-3,18));
                    Check(v.Mask(p)==PointMask(v,p),"offset");
                }
                if(w.Writer!=null){
                    w.Set(default,Occupied);w.Set(default,Empty);w.Writer.Discard();
                    Check(w.Writer.Publish()==v.View,"discard");
                }
            }
        }
        foreach(bool sorted in new[]{false,true}){
            var w=new Ordinary.Writer(sorted);
            foreach(long x in new[]{-(1L<<51),(1L<<51)-1}){
                var p=new GridPoint(x,x,x);w.Set(p,Occupied);Check(w.Publish().GetCell(p)==Occupied,"limit");
            }
            try{w.Set(new(1L<<51,0,0),Occupied);throw new Exception("limit");}catch(ArgumentOutOfRangeException){}
        }
        Log(new{kind="ordinary",checkedGroups});
    }
}
