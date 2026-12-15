using SpatialLab;
using SpatialLab.Downstream;
using SpatialLab.Flow;
using System.Numerics;

static partial class Program
{
    private static WindScene Panel(bool ground, bool panel, int extra=-1)
    {
        WindScene s=new(new(0,0,64,16,40));
        if(ground) for(int k=0;k<40;k++) for(int x=0;x<64;x++) s.Put(x,0,k,true);
        if(panel) for(int x=8;x<=10;x++) for(int y=6;y<=10;y++) s.Put(x,y,8,true);
        if(extra>=0) for(int y=1;y<16;y++) for(int k=5;k<=12;k++) s.Put(extra,y,k,true);
        s.Publish();
        return s;
    }

    static void LocalChecks()
    {
        var local=Model() with { Local=true };
        var baseline=Panel(true,true);
        var current=baseline.Bind(local);
        var b=baseline.Last!;
        Require(b.Adjusted>0 && b.Supplied>0 && b.Exchanges>0,"terrain activation");
        var pairs=new List<object>();
        foreach(var (key,s) in new (string,WindScene)[]{
            ("empty",Panel(false,false)),("ground",Panel(true,false)),("panel",Panel(false,true)),
            ("terrain",baseline),("far40",Panel(true,true,40)),("far56",Panel(true,true,56)),("near",Panel(true,true,8)),
            ("duct",WindScene.Wall(3,length:48)),("wall",WindScene.Wall(length:48)),("posts",WindScene.Posts()),
            ("sparse",WindScene.Sparse())})
        {
            bool outside=key!="duct";
            foreach(bool useLocal in new[]{false,true})
            {
                var opt=local with {Local=useLocal,Exterior=outside};
                var id=key+(useLocal?"-local":"-plane");
                Save(id,Planes(s,id,opt));
                s.Bind(opt with {Audit=true});
                var w=s.Last!;
                Require(w.Edges==w.Equal+w.Tiny+w.Exchanges && w.Exchanges==w.Magnitudes.Sum() &&
                    w.Candidates==w.Edges+w.GeometryRejected+w.Inactive,"pair accounting");
                if(key=="duct"){ Near(w.Supplied+w.Damped,0,"duct supply"); Near(w.Outlet,4,"duct flux"); }
                if(key=="posts")
                {
                    Save(id+"-screen",PostScreen(s,2,0,8));
                    Near(s.At(13,0,8).Velocity.Z,s.At(17,0,8).Velocity.Z,"symmetric openings");
                    foreach(int x in new[]{11,15,19}) Require(s.At(x,4,12).Velocity.Z>0,"wake");
                }
                if(key is "empty" or "ground")
                {
                    Near(w.Supplied+w.Damped+w.Adjusted+w.Exchanges,0,"idle");
                    for(int k=0;k<40;k++) for(int y=key=="ground"?1:0;y<16;y++) for(int x=0;x<64;x++)
                        Require(s.At(x,y,k)==new AirSample(Vector3.UnitZ,AirState.Exposed),"prevailing");
                }
                int differences=0;
                if(useLocal && key is ("panel" or "far40" or "far56" or "near"))
                {
                    for(int k=3;k<(key=="panel"?13:24);k++) for(int x=6;x<=12;x++) for(int y=6;y<=10;y++)
                    {
                        Vector3 p=new(x+.5f,y+.5f,k+.5f);
                        if(s.View.Sample(p)!=current.Sample(p)) differences++;
                    }
                    Require(key=="near"?differences>0:differences==0,"independence "+key+" "+differences);
                }
                if(useLocal) Require(w.Starts==w.Expired+w.Cut+w.Live,"window ledger");
                pairs.Add(new{id,differences,w.Adjusted,w.Recovery,w.Starts,w.Resets,w.Expired,w.Cut,w.Live,w.Candidates,
                    w.MixingPlanes,w.Scanned,w.GeometryRejected,w.Inactive,w.Edges,w.Equal,w.Tiny,w.Exchanges,w.Magnitudes,
                    w.Modified,w.RecoveryOnly,w.Writes,w.CueWrites,w.Supplied,w.Damped,w.ScratchBytes,w.Visits,w.Splits,w.Merges});
                if(key is "wall" or "duct")
                    foreach(bool smooth in new[]{false,true}) Replay(s,opt,smooth,edits:true);
            }
        }
        Save("exchange",pairs);
        var shell=WindScene.Wall(wall:-1);
        var old=shell.Bind(local);
        var pos=new Vector3(.5f,.5f,4.5f);
        shell.World.StageRegion(shell.World.Lattice.ResolveFinest(new(0,0,4),4),OccupancyAuthority.Unavailable);
        Require(shell.Bind(local)==old,"unpublished");
        shell.Publish();
        Require(!shell.Bind(local).Resolved && old.Sample(pos).State==AirState.Exposed,"unresolved withdrawal");
        Console.WriteLine($"PASS local {assertions} assertions");
    }
}
