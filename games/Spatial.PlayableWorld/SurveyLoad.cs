using Godot;
using Spatial.Volumes;
using Windward;
using static Windward.Part;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    IEnumerable<int> SurveyLong()
    {
        var b=bench!;var w=b.World;var m=b.Map!;var s=survey!;
        foreach(int f in Go(-9,3))yield return f;
        var panel=w.Pieces.Values.Single(n=>n.Data.Kind==InfillPanel&&n.Data.X==-11000&&n.Data.Z==-4000).Data.Id;
        var door=w.Pieces.Values.Single(n=>n.Data.Kind==Door&&n.Data.X==-9000&&n.Data.Z==-4000).Data.Id;
        for(int i=0;i<16;i++)
        {
            m.AddProbe(new(-9-i*.2f,1.4f,-3.965f),"Point "+i);
            if(i<3)s.comparison.Add(m.Probes[i].Id);
        }
        Press(Key.I);Press(Key.Key5);Press(Key.Key6);Press(Key.Key7);Press(Key.Key8);
        yield return 45;
        List<double> times=new(4000);
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2),edits=0;
        long bytes=Allocated(),begin=GetTimestamp(),taken=m.SampleCount,draws=s.MarkerDraws,refresh=s.Refreshes;
        float distance=0;
        while(GetTimestamp()-begin<60*Frequency)
        {
            var pos=motor.Position;
            long start=GetTimestamp();
            double seconds=(start-begin)/(double)Frequency;
            float z=(int)(seconds/3)%2==0?-.8f:3;
            float dz=z-pos.Z;
            buildDrive=Math.Abs(dz)<.15?default:new(new Vector2(0,Math.Sign(dz)).Rotated(orbit.Yaw));
            orbit.Yaw=.17f*Mathf.Sin((float)seconds);
            if(seconds>edits*1.5)
            {
                Accept((edits%4) switch{0=>w.Toggle(door,pos),1=>w.Remove(panel),2=>w.History(true,pos),_=>w.Toggle(door,pos)});
                edits++;
            }
            yield return 1;
            times.Add(Micros(GetTimestamp()-start)/1000);
            distance+=pos.DistanceTo(motor.Position);
        }
        long allocated=Allocated()-bytes;
        Need(distance>40&&edits==40,"movement coverage");
        GD.Print($"SUSTAINED frames={times.Count} metres={distance:F1} edits={edits} ms={Stats(times.ToArray())} maxMs={times.Max():F2} over25={times.Count(x=>x>25)} over50={times.Count(x=>x>50)} managedB={allocated} gc={GC.CollectionCount(0)-g0}/{GC.CollectionCount(1)-g1}/{GC.CollectionCount(2)-g2} samples={m.SampleCount-taken} markerDraws={s.MarkerDraws-draws} rebuilds={s.Refreshes-refresh}");
    }

    IEnumerable<int> ContributorCosts()
    {
        yield return 4;
        // Use the same edit callback for all cases. Only the offscreen
        // population and the extent of one synthetic registration vary.
        foreach(int count in new[]{357,1000,10000})
        {
            var w=count==357?bench!.World:new Building(null);
            if(count!=357)
            {
                Workbench.Cottage(w);
                for(int i=38;i<count;i++)Accept(w.Place(Piece.At(Foundation,new(100+i%100*3,.18f,60+i/100*3))));
            }
            var map=count==357?bench!.Map!:new SurveyMap(w,"",false);
            int door=w.Pieces.Values.First(n=>n.Data.Kind==Door).Data.Id;
            var panel=w.Pieces.Values.First(n=>n.Data.Kind==InfillPanel).Data.Id;
            var player=new Vector3(-30,1,30);
            foreach(bool broad in count==357?new[]{false}:new[]{false,true})
            {
                if(broad)
                {
                    var island=map.View.Volumes[0].Id;
                    map.Registry.SetBounds(island,new(-40000,-5000,-40000,425000,36000,400000));
                    map.Registry.SetGeometry(island,w.Pieces.Keys.Select(id=>new GeometryRef(id,id)).ToArray());
                    map.Registry.Publish();
                }
                long payload=map.View.Volumes.Sum(v=>v.Geometry.Length)*16L;
                foreach(string op in new[]{"place","remove","door","stock","wear"})
                {
                    double[] total=new double[12],volume=new double[12],occupancy=new double[12];
                    long affected=0,examined=0,copied=0,allocated=0;
                    for(int i=-3;i<12;i++)
                    {
                        var tile=Piece.At(Foundation,new(8,.18f,12));
                        if(op=="remove")Accept(w.Place(tile));
                        long a=map.RevisedAreas,n=map.Examined,c=map.Copied,pub=map.PublicationTicks,
                            occ=w.PublicationTicks,bytes=Allocated(),start=GetTimestamp();
                        Accept(op switch{
                            "place"=>w.Place(tile),"remove"=>w.Remove(w.NextId-1),"door"=>w.Toggle(door,player),
                            "stock"=>w.Replace(panel,Stock.Iron),_=>w.Hit(panel)});
                        long ticks=GetTimestamp()-start;
                        if(i>=0)
                        {
                            total[i]=Micros(ticks);allocated+=Allocated()-bytes;
                            volume[i]=Micros(map.PublicationTicks-pub);
                            occupancy[i]=Micros(w.PublicationTicks-occ);
                            affected+=map.RevisedAreas-a;examined+=map.Examined-n;copied+=map.Copied-c;
                        }
                        Accept(w.History(true,player));
                        if(op=="remove")Accept(w.History(true,player));
                    }
                    Need(op!="wear"||affected==0,"wear");
                    GD.Print($"EDIT n={count} broad={broad} op={op} totalUs={Stats(total)} registryUs={Stats(volume)} occupancyUs={Stats(occupancy)} affected={affected/12} examined={examined/12} copied={copied/12} managedB={allocated/12} geometryPayloadB={payload}");
                }
            }
            if(count!=357)map.Detach();
        }
    }
}
