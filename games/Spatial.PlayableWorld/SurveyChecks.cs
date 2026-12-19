using Godot;
using Spatial.Next;
using Spatial.Volumes;
using Spatial.Objects;
using Windward;
using static Windward.Part;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    IEnumerable<int> SurveyChecks()
    {
        yield return 4;
        var b=bench!;var s=survey!;var map=b.Map!;
        var w=b.World;
        var old=map.View;
        var before=w.Observation;
        var panel=w.Pieces.Values.Single(m=>m.Data.Kind==InfillPanel&&m.Data.X==-11000&&m.Data.Z==-4000);
        List<Member> supports=[],users=[];
        w.Contacts(panel,supports,users);
        Need(supports.Count==3,"panel contacts");
        var post=supports.Single(m=>m.Data.X==-12000);
        w.Contacts(post,supports,users);
        Need(users.Count>=2&&w.Remove(post.Data.Id)!="","shared support");
        Accept(w.Hit(panel.Data.Id));
        Need(ReferenceEquals(map.View,old),"wear invalidated geometry");
        Accept(w.Replace(panel.Data.Id,Stock.Iron));
        Need(w.Pieces[panel.Data.Id].Data.Stock==Stock.Iron&&map.View.Revision>old.Revision,"material");
        var sash=w.Pieces.Values.First(m=>m.Data.Kind==Casement).Data;
        Accept(w.Toggle(sash.Id,motor.Position));
        Need(w.Pieces[sash.Id].Data.Open!=sash.Open,"opened sash");
        Accept(w.History(true,motor.Position));Accept(w.History(false,motor.Position));
        var rev=w.Revision;before=w.Observation;old=map.View;
        Press(Key.I);Press(Key.Key9);Press(Key.K);yield return 10;
        Need(s.Held==before&&map.View==old&&w.Revision==rev&&s.Pieces>0,"presentation-only cut");
        Press(Key.I);
        Need(s.Held==null&&s.Prior==null&&s.Vertices==0&&b.View.Body(sash.Id).Visible,"release snapshots");
        long samples=map.SampleCount;
        yield return 16;Need(samples==map.SampleCount,"disabled");

        string file=Path.Combine(output,"fixture.bin");
        Building room=new(null);
        var m=new SurveyMap(room,file,false);
        int a=m.AddArea(new(-1000,0,-1000,0,1000,0),"West");
        int east=m.AddArea(new(0,0,-1000,1000,1000,0),"East");
        var west=new VolumeId(m.Areas[a].Id);
        var loc=new Vector3(-.0005f,.2f,-.7f);
        VolumeId[] hits=new VolumeId[32];
        Need(hits.AsSpan(0,m.Query(loc,hits)).Contains(west)&&
            !hits.AsSpan(0,m.Query(loc with{X=0},hits)).Contains(west)&&
            SurveyMap.Cell(loc).X==-1,"signed seams");
        Need(SurveyMap.PointBox(new(-3.18f,-.001f,0)).X==-3180&&
            SurveyMap.PointBox(new(-3.1801f,0,0)).X==-3181,"millimetre boundary");
        var prior=m.View;
        Need(prior.TryGet(west,out var area)&&area.Geometry.IsEmpty&&area.Channels.IsEmpty,"empty");
        m.Resize(a,area!.Bounds);Need(m.View==prior,"same assignment");
        m.Registry.SetChannel(west,new(7),33);m.Registry.Publish();
        Need(m.View.Query(area.Bounds,[],new(7))==1&&prior.Query(area.Bounds,[],new(7))==0&&
            m.View.TryGet(west,out var attached)&&attached.StructuralRevision==area.StructuralRevision,"independent diagnostic binding");
        m.Registry.Detach(west,new(7));m.Registry.Publish();
        m.DropArea(east);m.DropArea(a);
        Need(!m.View.TryGet(west,out _)&&prior.TryGet(west,out _),"removal and retention");
        var origin=new Vector3(-2,.18f,-2);
        Accept(room.Place(Piece.At(Foundation,origin)));
        Accept(room.Place(Piece.At(Wall,origin+Back)));
        var edge=new GridPoint(-3,2,-2);
        int Total()=>room.Pieces.Values.Sum(member=>member.Parts.Count(part=>Building.Contributes(part,edge)));
        Need(Total()>1&&Total()==room.Contributions(edge),"multiple contributors");
        Accept(room.Remove(room.NextId-1));
        Need(Total()==1&&room.Contributions(edge)==1&&room.Observation.GetCell(edge)==PointOccupancy.Occupied,"remaining post");
        Accept(room.Remove(4));Accept(room.Remove(3));
        Need(room.Contributions(edge)==0&&room.Observation.GetCell(edge)==PointOccupancy.Empty,"final removal");
        int p=m.AddProbe(loc,"Post");
        var mark=m.Probes[p];
        for(int i=0;i<40;i++)m.Observe(i);
        var h=m.Readings[mark.Id];
        Need(h.Count==24&&h.Last.Time==39,"ring");
        m.Edit(p,mark with{Enabled=false});m.Observe(55);
        Need(h.Last.Time==39,"paused");
        m.Edit(p,mark with{X=500});m.Observe(60);
        Need(m.Readings[mark.Id].Count==1&&m.Readings[mark.Id].Last.Cell.X==1,"move");
        m.DropProbe(p);Need(m.Readings.Count==0,"retire");
        room.Save(file);
        m.Registry.SetGeometry(new(1),[new GeometryRef(9999,1)]);m.Registry.Publish();
        m.Save(file,true);m.Detach();
        var read=new SurveyMap(room,file,true);
        Need(read.View.History==m.View.History&&read.Areas.Count==11&&read.View.Volumes[0].Geometry.Length==room.Pieces.Count,"reconciled");
        read.Detach();
        var bytes=File.ReadAllBytes(file);
        File.WriteAllText(file+".inspection.json","{");
        var fresh=new SurveyMap(room,file,true);
        Need(fresh.Notice!=""&&fresh.View.History!=m.View.History&&bytes.SequenceEqual(File.ReadAllBytes(file)),"bad metadata");
        fresh.Detach();
        Press(Key.B);Press(Key.F10);Press(Key.F10);yield return 5;
        Need(b.World.Pieces.Count==0&&b.Map!.View.History!=map.View.History,"reset");
        Press(Key.F10,true);Press(Key.F10,true);yield return 4;
        Need(b.World.Pieces.Count>200,"reconstruct");
        SurveyScale();
    }

    static void SurveyScale()
    {
        foreach(int n in new[]{11,100,1000})
        {
            var v=new VolumeRegistry();
            for(int i=0;i<n;i++)v.Register(1,new Box(i*2000,0,0,i*2000+4000,4000,4000));
            var view=v.Publish();
            double[] times=new double[2000];
            var ids=new VolumeId[16];
            for(int i=-500;i<times.Length;i++)
            {
                long start=GetTimestamp();
                int count=view.Query(new(2500,500,500,2501,501,501),ids);
                if(i>=0)times[i]=Micros(GetTimestamp()-start);
                Need(count==2,"constant results");
            }
            GD.Print($"SURVEY registrations={n} twoMatchesUs={Stats(times)}");
        }
        foreach(var (n,offset) in new[]{(38,50),(1000,50),(1000,3000)})
        {
            Building site=new(null);
            Workbench.Cottage(site);
            for(int i=38;i<n;i++)Accept(site.Place(Piece.At(Foundation,new(offset+i%100*3,.18f,40+i/100*3))));
            var times=new double[1000];List<Member> local=[];
            GridPoint[] cells=new GridPoint[512];
            int count=0;
            for(int i=-100;i<times.Length;i++)
            {
                long start=GetTimestamp();
                site.Nearby(new(8,1,0),14,local);
                count=site.Observation.Copy(new(16,0,-8),cells).Written;
                if(i>=0)times[i]=Micros(GetTimestamp()-start);
            }
            Need(local.Count==38&&count>0,"local inspection");
            GD.Print($"SURVEY resident={n} offset={offset} local={local.Count} cells={count} inspectUs={Stats(times)}");
        }
    }
}
