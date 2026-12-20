using Godot;
using Windward;
using Spatial.Observations;
using Spatial.Volumes;
using System.Text.Json;
using static Windward.Part;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    IEnumerable<int> HeatChecks()
    {
        var b=bench!;var h=b.Heat!;var m=b.Map!;var w=b.World;var s=survey!;
        yield return 10;
        var air=h.Current!;
        var old=m.View;
        var p=new Point(-8000,900,-8000);
        Need(air.Read(p).Value==283.15&&air.CellMm==0&&h.Split==2130,"cold");
        Status At(long x,long y,long z)=>h.Current!.Read(new(x,y,z)).Status;
        Need(At(-8000,179,-8000)==Status.Outside&&At(-8000,4080,-8000)==Status.Outside&&
            At(-4000,1000,-9000)==Status.Outside&&At(-8000,181,-8000)==Status.Available,"half-open room");
        Need(At(-7000,800,-11000)==Status.Unsupported&&At(-6000,1600,-11000)==Status.Available&&
            At(-5640,1600,-11000)==Status.Unsupported,"body, bore, stone");
        Need(m.Sample(new(-6,1.6f,-11),0).State==Spatial.Next.PointOccupancy.Occupied,"coarse bore");
        Need(air.Check(old,air,WorkshopHeat.Temperature with{Unit="C"},0,0)==Status.Unsupported&&
            air.Check(old,air,WorkshopHeat.Temperature,10000,200)==Status.Expired&&
            air.Check(old,null,WorkshopHeat.Temperature,0,0)==Status.Missing,"availability");
        Press(Key.E);Need(!h.Lit,"out of reach");
        h.Switch();h.Tick(90);h.Switch();
        Need(h.Model.State.SuppliedJ==720000&&m.View==old&&air.Read(p).Value==283.15&&
            h.Current!.Read(p with{Y=2130}).Value>h.Current.Read(p with{Y=2129}).Value,"independent heat");
        Need(air.Check(old,h.Current,WorkshopHeat.Temperature,h.Now,100000)==Status.Incompatible,"stale binding");
        Need(h.Read(new(-8,1,-8),0).Celsius>10,"refresh");
        h.Paused=true;var state=h.Model.State;var lifetime=h.Lifetime;h.Tick(2);
        Need(state==h.Model.State,"paused");
        var stable=h.Current;
        int overlay=m.AddArea(SurveyMap.MainBounds,"User room");
        Need(h.Current==stable&&m.View.Query(SurveyMap.MainBounds,[],WorkshopHeat.Temperature.Channel)==1,"no duplicated provider");
        m.DropArea(overlay);
        int panel=w.Pieces.Values.Single(a=>a.Data.Kind==InfillPanel&&a.Data.X==-11000&&a.Data.Z==-4000).Data.Id;
        var solid=new Point(-11000,1400,-4058);
        Need(stable!.Read(solid).Status==Status.Unsupported&&stable.Read(solid with{Z=-4160}).Status==Status.Available,"wall seam");
        Accept(w.Hit(panel));Need(h.Current==stable,"wear");
        Accept(w.Replace(panel,Stock.Iron));Need(h.Current!=stable,"material");
        var prior=h.Current!;
        Accept(w.Remove(panel));
        Need(h.Current!.Read(solid).Status==Status.Available&&prior.Read(solid).Status==Status.Unsupported&&
            prior.Check(m.View,prior,WorkshopHeat.Temperature,h.Now,1000)==Status.Incompatible,"held coverage");
        Accept(w.History(true,motor.Position));Accept(w.History(false,motor.Position));Accept(w.History(true,motor.Position));
        Need(h.Current!.Read(solid).Status==Status.Unsupported&&h.Model.State==state&&h.Lifetime==lifetime,"preserve state");
        var floor=w.Pieces.Values.Single(x=>x.Data.Kind==FloorTile&&x.Data.Y==0&&x.Data.X==-7000&&x.Data.Z==-11000);
        h.Switch();Accept(w.Remove(floor.Data.Id));Need(!h.Installed&&!h.Lit,"retire stove");
        Accept(w.History(true,motor.Position));Need(h.Installed&&!h.Lit,"recover stove");
        Need(IronStove.Conflicts(new Member(Piece.At(Wall,IronStove.Foot))),"reserved footprint");
        s.heatMesh.VerifyMask=true;
        foreach(int plane in new[]{0,1,2})s.heatMesh.Update(h,h.Current,plane,plane==1?1200:-11000,5,30,40,false,0);
        s.heatMesh.Hide();s.heatMesh.VerifyMask=false;
        Press(Key.I);Press(Key.F7);h.Paused=false;yield return 20;
        Need(h.Model.State.Milliseconds>state.Milliseconds,"cursor clock");
        Press(Key.F7);Press(Key.I);
        h.Reset();Need(h.Lifetime!=lifetime&&h.Current!.Read(p).Value==283.15,"new lifetime");
        var current=h.Current;long builds=h.Builds;
        int remote=w.Pieces.Values.First(a=>a.Data.Kind==Part.Door&&a.Data.X>0).Data.Id;
        Accept(w.Toggle(remote,motor.Position));
        Need(h.Current==current&&h.Builds==builds,"remote geometry");
        foreach(int n in new[]{0,100,1000})
        {
            for(int i=0;i<n;i++)m.Registry.Register(9,new(10000000+i,0,0,10000001+i,1,1));
            if(n==1000)m.Registry.Register(10,new(-40000000,-5000000,-40000000,40000000,36000000,40000000));
            var v=m.Registry.Publish();
            const int count=5000;
            long t=GetTimestamp();
            for(int i=0;i<count;i++)Need(v.Query(p.Bounds,[],WorkshopHeat.Temperature.Channel)==1,"lookup");
            double scan=Micros(GetTimestamp()-t)/count;
            t=GetTimestamp();
            for(int i=0;i<count;i++)Need(h.Acquire(out _)!=null,"known");
            double known=Micros(GetTimestamp()-t)/count;
            t=GetTimestamp();
            for(int i=0;i<count;i++)Need(current!.Read(p).Value==283.15,"held");
            GD.Print($"LOCAL volumes={v.Volumes.Length} scanUs={scan:F4} boundCheckUs={known:F4} retainedUs={Micros(GetTimestamp()-t)/count:F4} builds={h.Builds-builds}");
        }
        // Disposable scaling records never enter an application archive.
        string copy=Path.Combine(output,"paired.bin");w.Save(copy);
        var original=new SurveyMap(w,copy,false);
        var heat=new WorkshopHeat(w,original,h.Stove,copy,false);heat.Switch();heat.Tick(7);
        original.Save(copy,true);
        var archive=File.ReadAllBytes(copy+".air.json");
        var token=heat.Lifetime;
        foreach(string kind in new[]{"good","missing","damaged","stale","otherResource"})
        {
            var map=new SurveyMap(w,copy,true);
            File.WriteAllBytes(copy+".air.json",archive);
            if(kind=="missing")File.Delete(copy+".air.json");
            if(kind=="damaged")File.WriteAllText(copy+".air.json","{");
            if(kind=="stale")File.WriteAllText(copy+".air.json",System.Text.Encoding.UTF8.GetString(archive).Replace(map.AirSave.ToString(),Guid.NewGuid().ToString()));
            if(kind=="otherResource"){map.Registry.SetChannel(heat.Room,WorkshopHeat.Temperature.Channel,999);map.Registry.Publish();}
            var restored=new WorkshopHeat(w,map,h.Stove,copy,true);
            Need(restored.Current!.Instance!=heat.Current!.Instance&&
                heat.Current.Check(map.View,heat.Current,WorkshopHeat.Temperature,7000,500)==Status.Incompatible,"fork");
            Need(kind=="good"?restored.Model.State==heat.Model.State&&restored.Lifetime==token:
                restored.Recovery!=""&&!restored.Lit&&restored.Lifetime!=token,"recovery "+kind);
            restored.Detach();map.Detach();
        }
        GD.Print("HEAT independent time, structure, persistence, collision and observation checks passed");
    }

    IEnumerable<int> RestoreHeat(bool damaged)
    {
        var b=bench!;var h=b.Heat!;var s=survey!;var m=b.Map!;
        Need(m.Probes.Count==4&&m.Probes[0].Name=="Floor"&&h.Installed,"paired inspection");
        if(damaged)
        {
            Need(h.Recovery!=""&&!h.Lit&&h.Model.State.SuppliedJ==0,"protected cold start");
            b.Save(true);
            Need(Directory.GetFiles(output,"*.air.json.recovered-*").Length>0,"preserved corrupt state");
            yield break;
        }
        using var archive=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output,"exercise.bin.air.json")));
        var saved=archive.RootElement;
        var prior=saved.GetProperty("State").Deserialize<SpatialLab.Thermal.AirState>();
        Need(h.Lit&&h.Lifetime==saved.GetProperty("Owner").GetGuid()&&h.Room.Value==saved.GetProperty("Volume").GetInt64()&&
            h.Model.State.Milliseconds-prior.Milliseconds is >=0 and <=1000,"restart without offline progression");
        GD.Print($"RESTORE {h.Lifetime} saved={prior} live={h.Model.State}");
        LookFrom(new(-8.3f,1.6f,-8.4f),new(-7,.92f,-11));Press(Key.I);Press(Key.Key1);s.Open(11);
        yield return 65;Snapshot("restored");
        Need(h.Model.State.SuppliedJ>prior.SuppliedJ,"continues");
    }
}
