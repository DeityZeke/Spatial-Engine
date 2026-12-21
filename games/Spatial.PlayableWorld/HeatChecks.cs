using Godot;
using Windward;
using Spatial.Observations;
using Spatial.Volumes;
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
        Need(air.Check(old,air,RoomChannel.Temperature with{Unit="C"},0,0)==Status.Unsupported&&
            air.Check(old,air,RoomChannel.Temperature,10000,200)==Status.Expired&&
            air.Check(old,null,RoomChannel.Temperature,0,0)==Status.Missing,"availability");
        Press(Key.E);Need(!h.Run.State.Lit,"out of reach");
        h.Run.Switch();h.Run.Tick(90);h.Run.Switch();
        Need(h.Run.State.Energy!.Value.SuppliedJ==720000&&m.View==old&&air.Read(p).Value==283.15&&
            h.Current!.Read(p with{Y=2130}).Value>h.Current.Read(p with{Y=2129}).Value,"independent heat");
        Need(air.Check(old,h.Current,RoomChannel.Temperature,h.Now,100000)==Status.Incompatible,"stale binding");
        Need(h.Read(new(-8,1,-8),0).Celsius>10,"refresh");
        h.Run.Pause(true);var state=h.Run.State;var lifetime=h.Lifetime;h.Run.Tick(2);
        Need(state==h.Run.State,"paused");
        var stable=h.Current;
        int overlay=m.AddArea(SurveyMap.MainBounds,"User room");
        Need(h.Current==stable&&m.View.Query(SurveyMap.MainBounds,[],RoomChannel.Temperature.Channel)==1,"no duplicated provider");
        m.DropArea(overlay);
        int panel=w.Pieces.Values.Single(a=>a.Data.Kind==InfillPanel&&a.Data.X==-11000&&a.Data.Z==-4000).Data.Id;
        var solid=new Point(-11000,1400,-4058);
        Need(stable!.Read(solid).Status==Status.Unsupported&&stable.Read(solid with{Z=-4160}).Status==Status.Available,"wall seam");
        Accept(w.Hit(panel));Need(h.Current==stable,"wear");
        Accept(w.Replace(panel,Stock.Iron));Need(h.Current!=stable,"material");
        var prior=h.Current!;
        Accept(w.Remove(panel));
        Need(h.Current!.Read(solid).Status==Status.Available&&prior.Read(solid).Status==Status.Unsupported&&
            prior.Check(m.View,prior,RoomChannel.Temperature,h.Now,1000)==Status.Incompatible,"held coverage");
        Accept(w.History(true,motor.Position));Accept(w.History(false,motor.Position));Accept(w.History(true,motor.Position));
        Need(h.Current!.Read(solid).Status==Status.Unsupported&&h.Run.State==state&&h.Lifetime==lifetime,"preserve state");
        var floor=w.Pieces.Values.Single(x=>x.Data.Kind==FloorTile&&x.Data.Y==0&&x.Data.X==-7000&&x.Data.Z==-11000);
        h.Run.Switch();Accept(w.Remove(floor.Data.Id));Need(!h.Installed&&!h.Run.State.Lit,"retire stove");
        Accept(w.History(true,motor.Position));Need(h.Installed&&!h.Run.State.Lit,"recover stove");
        Need(IronStove.Conflicts(new Member(Piece.At(Wall,IronStove.Foot))),"reserved footprint");
        s.heatMesh.VerifyMask=true;
        foreach(int plane in new[]{0,1,2})s.heatMesh.Update(h,h.Current,plane,plane==1?1200:-11000,5,30,40,false,0);
        s.heatMesh.Hide();s.heatMesh.VerifyMask=false;
        Press(Key.I);Press(Key.F7);h.Run.Pause(false);yield return 20;
        Need(h.Run.State.Milliseconds>state.Milliseconds,"cursor clock");
        Press(Key.F7);Press(Key.I);
        h.Run.Reset();Need(h.Lifetime!=lifetime&&h.Current!.Read(p).Value==283.15,"new lifetime");
        ReplayChecks();
        h.Run.Reset();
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
            for(int i=0;i<count;i++)Need(v.Query(p.Bounds,[],RoomChannel.Temperature.Channel)==1,"lookup");
            double scan=Micros(GetTimestamp()-t)/count;
            t=GetTimestamp();
            for(int i=0;i<count;i++)Need(h.Acquire(out _)!=null,"known");
            double known=Micros(GetTimestamp()-t)/count;
            t=GetTimestamp();
            for(int i=0;i<count;i++)Need(current!.Read(p).Value==283.15,"held");
            GD.Print($"LOCAL volumes={v.Volumes.Length} scanUs={scan:F4} boundCheckUs={known:F4} retainedUs={Micros(GetTimestamp()-t)/count:F4} builds={h.Builds-builds}");
        }
        // Disposable scaling records never enter an application archive.
        JournalChecks();
        GD.Print("HEAT independent time, structure, persistence, collision and observation checks passed");
    }
    void ReplayChecks()
    {
        var b=bench!;var w=b.World;var h=b.Heat!;var s=survey!;var m=b.Map!;
        int floor=w.Pieces.Values.Single(x=>x.Data.Kind==FloorTile&&x.Data.Y==0&&x.Data.X==-7000&&x.Data.Z==-11000).Data.Id;
        int door=w.Pieces.Values.Single(x=>x.Data.Kind==Door&&x.Data.X==-9000&&x.Data.Z==-4000).Data.Id;
        foreach(float face in new[]{-.5f,0f,.5f})
        {
            int index=(int)(2*face);
            Need(SurveyMap.Cell(new(float.BitDecrement(face),0,0)).X==index-1&&
                SurveyMap.Cell(new(face,0,0)).X==index&&SurveyMap.Cell(new(float.BitIncrement(face),0,0)).X==index,"adjacent faces");
        }
        void Construct(SourceReplay.Edit edit)
        {
            long prior=h.Geometry;
            Accept(edit switch{
                SourceReplay.Edit.RemoveFloor=>w.Remove(floor),
                SourceReplay.Edit.Hinge=>w.Toggle(door,motor.Position),
                _=>w.History(true,motor.Position)});
            Need(h.Geometry>prior,"synchronous support");
        }
        var empty=new EnvironmentRun(true,true,new(true,true));
        string reference=SourceReplay.History(empty);
        var independent=Settlement.New(island);
        var space=new SettlementSpace(independent);
        var quiet=new EnvironmentRun(true,true,new(true,true));
        var channel=new RoomChannel(space,quiet);
        string unseen=SourceReplay.History(quiet,edit=>Accept(edit switch{
            SourceReplay.Edit.RemoveFloor=>independent.Remove(floor),
            SourceReplay.Edit.Hinge=>independent.Toggle(door,Motor.Spawn),
            _=>independent.History(true,Motor.Spawn)}));
        Need(unseen==reference&&channel.Validations==0&&channel.Reads==0&&quiet.WindReads==0,"no inspection layer");
        GD.Print($"UNSEEN {unseen} real edits, no Survey or requests");
        channel.Detach();space.Detach();
        foreach(int pins in new[]{0,1,256})
        {
            if(pins==1){s.Toggle();s.ShowHeat(true);s.Markers=true;}
            while(m.Probes.Count<pins)m.AddProbe(new(-8,1,-8),"Replay");
            long reads=h.Reads,requests=h.Validations;
            string digest=SourceReplay.History(h.Run,Construct,()=>s.Update(.1f));
            Need(digest==reference&&(pins==0?h.Validations==requests:h.Reads>reads),"survey independence");
            GD.Print($"PHYSICAL {digest} pins={pins} reads={h.Reads-reads} requests={h.Validations-requests}");
        }
        s.Toggle();
    }

    void JournalChecks()
    {
        var world=Settlement.New(island);
        var run=new EnvironmentRun(true,true,new(true,true));
        run.Switch();run.Tick(7.055);
        string path=Path.Combine(output,"paired.bin");
        var writer=new WorldJournal(path);
        writer.Commit(world,run,true);
        var first=writer.Head!;
        string blocker=path+".run0.tmp";
        Directory.CreateDirectory(blocker);
        run.Tick(.99);
        try{writer.Commit(world,run,true);throw new InvalidDataException("expected interrupted save");}
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
        Directory.Delete(blocker);
        var reader=new WorldJournal(path);
        Need(reader.Open(island,true,true)!=null&&reader.Head==first,"previous complete");
        writer.Commit(world,run,false);
        reader=new(path);
        Need(reader.Open(island,true,true)!=null&&reader.Head!.Run==run.State,"retry without inspection");
        var resumed=new EnvironmentRun(true,true,new(true,true));
        resumed.Restore(reader.Head!.Run);
        resumed.Tick(43.123);run.Tick(43.123);
        Need(resumed.State==run.State,"continuation");
        File.WriteAllText(path+".run0","partial");
        reader=new(path);
        Need(reader.Open(island,true,true)!=null&&reader.Head==first&&reader.Recovered,"damaged");
        var other=new SettlementSpace(world);
        var source=new RoomChannel(other,run);
        var twin=new SettlementSpace(world);
        var peer=new RoomChannel(twin,resumed);
        Need(source.Current!.Revision==peer.Current!.Revision&&
            source.Current.Check(twin.View,peer.Current,RoomChannel.Temperature,run.State.Milliseconds,500)==Status.Incompatible,"fork");
        source.Detach();peer.Detach();other.Detach();twin.Detach();
        var partial=world.Pieces.Values.Where(m=>m.Data.Kind!=UpperBay||m.Data.X!=-13000||m.Data.Z!=-4000);
        Need(!RoomChannel.Check(partial).Valid,"missing anchor despite remaining panels");
        Need(RoomChannel.Check(world.Pieces.Values.Append(new Member(Piece.At(Wall,IronStove.Foot))))==
            new Support(true,false),"appliance conflict");
        var absent=new EnvironmentRun(true,false,new(true,true));
        absent.Switch();absent.Tick(.5);var before=absent.State.Energy;
        absent.Edit(default);absent.Tick(10);
        Need(absent.State.Energy==before&&!absent.State.Lit,"suspension");
    }

    IEnumerable<int> RestoreHeat(bool damaged)
    {
        var b=bench!;var h=b.Heat!;var s=survey!;var m=b.Map!;
        Need(h.Installed,"installation");
        if(damaged)
        {
            Need(b.Journal!.Recovered&&b.Journal.Head!=null&&h.Run.State.Lit,"fallback without inspection");
            b.Save(true);
            yield break;
        }
        Need(m.Probes.Count==4&&m.Probes[0].Name=="Floor","paired inspection");
        var prior=b.Journal!.Head!.Run;
        Need(h.Run.State.Lit&&h.Lifetime==prior.Lifetime&&prior.Weather==new Weather(268.15,false,43)&&
            h.Run.State.Milliseconds-prior.Milliseconds is >=0 and <=1000,"restart without offline progression");
        GD.Print($"RESTORE {h.Lifetime} saved={prior} live={h.Run.State}");
        LookFrom(new(-8.3f,1.6f,-8.4f),new(-7,.92f,-11));Press(Key.I);Press(Key.Key1);s.Open(11);
        yield return 65;Snapshot("restored");
        Need(h.Run.State.Energy!.Value.SuppliedJ>prior.Energy!.Value.SuppliedJ,"continues");
    }
}
