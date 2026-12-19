using Godot;
using Windward;
using static Windward.Part;
using static Godot.Vector3;

public partial class Island
{
    IEnumerable<int> VillageTrial()
    {
        var b=bench!;
        var w=b.World;
        Need(w.Pieces.Count==357,"startup");
        int Ray(Vector3 a,Vector3 z)
        {
            using var query=PhysicsRayQueryParameters3D.Create(a,z,1);
            using var hit=GetWorld3D().DirectSpaceState.IntersectRay(query);
            if(hit.Count==0)return 0;
            int id=b.View.Identify(hit["collider"].AsGodotObject());
            return id==0?-1:id;
        }
        int Front(float x)=>Ray(new(x,1.68f,-2),new(x,1.68f,-5));
        void Look(Vector3 from,Vector3 at)
        {
            orbit.Camera.GlobalPosition=from;
            Vector3 d=(at-from).Normalized();
            orbit.Yaw=Mathf.Atan2(-d.X,-d.Z);
            orbit.Pitch=Mathf.RadToDeg(Mathf.Asin(-d.Y));
        }
        yield return 25;
        Press(Key.F4);
        Need(orbit.Free,"detached camera");
        Look(new(10,20,23),new(1,5,-6));yield return 16;Snapshot("harbour");
        Look(new(-9,3.6f,3.8f),new(-9,3.15f,-6));yield return 16;Snapshot("workshop");
        foreach(var p in new[]{new Vector3(-6,0,-11),new Vector3(11,0,-10)})
        {
            Need(Ray(p+Vector3.Up*9,p+Vector3.Up*.25f)==0,"blocked chimney");
            Need(Ray(p+Vector3.Up*9+Right*.36f,p+Vector3.Up*.25f+Right*.36f)>0,"missing brickwork");
            foreach(var axis in new[]{Right,Left,Forward,Back})
            {
                var edge=p+axis*.46f;
                Need(Ray(edge+Vector3.Up*8,edge+Vector3.Up*4)>0,"open flashing");
            }
        }
        foreach(var (x,z,r) in new[]{(-9,-4,5),(10,-7,3)})
        for(int i=-r*20+1;i<r*20;i++)
        {
            float offset=i*.05f;
            var point=new Vector3(x+offset,4.10f+(r-Math.Abs(offset))*.5f,z);
            Need(Ray(point+Back,point+Forward)>0,$"gap under slope {point}");
        }
        Need(Front(-9)==0,"closed entrance");
        int sash=Front(-13);
        Need(sash>0&&w.Pieces[sash].Data.Kind==Casement,"glass");
        var before=w.Observation;
        Accept(w.Toggle(sash,motor.Position));yield return 4;
        Spatial.Next.GridPoint cell=new(-26,3,-8);
        Need(Front(-13)==0&&before.GetCell(cell)==Spatial.Next.PointOccupancy.Occupied&&
            w.Observation.GetCell(cell)==Spatial.Next.PointOccupancy.Empty,"sash aperture");
        Look(new(-11,1.68f,-1),new(-11,1.68f,-4));
        Press(Key.B);yield return 6;
        int panel=Front(-11);
        Need(panel>0&&b.Target==panel&&w.Pieces[panel].Data.Kind==InfillPanel,"wall aim");
        Press(Key.Delete);yield return 4;
        Need(Front(-11)==0&&w.Observation.GetCell(new(-22,3,-8))==Spatial.Next.PointOccupancy.Empty,"ghost wall");
        Press(Key.B);
        Look(new(-11.5f,2,-.4f),new(-11.5f,1.5f,-4));yield return 16;Snapshot("opened");
        b.Save(true);
        var restored=Building.Load(Path.Combine(output,"exercise.bin"),island);
        Need(!restored.Pieces.ContainsKey(panel)&&restored.Pieces[sash].Data.Open,"persist workshop edits");
        Accept(w.History(true,motor.Position));yield return 5;Need(Front(-11)==panel,"restored wall");
        Look(new(21,18,-14),new(21,17.3f,-20));Press(Key.B);Pick(TowerCap);yield return 12;
        int cap=b.Target;
        Need(cap>0&&w.Pieces[cap].Data.Kind==TowerCap,"tower access");
        Press(Key.Delete);yield return 5;
        Need(!w.Pieces.ContainsKey(cap),"remove cap");
        Look(new(21,20,-16),new(21,16.75f,-20));yield return 5;
        Need(b.Reason==""&&b.Tool.Joined,"cap snap "+b.Reason);
        Click();yield return 5;
        Need(w.Pieces[w.NextId-1].Data.Kind==TowerCap&&w.Pieces.Count==357,"place cap");
        Press(Key.B);Look(new(3,6,3),new(13,4,-12));yield return 24;Snapshot("pump");
        GD.Print("Verified chimney bores, glass, wall removal, publication, reload and tower replacement");
    }

    void CheckSettlement()
    {
        string file=Path.Combine(output,"village.bin");
        var w=Settlement.New(island);
        var recipe=w.Pieces.Values.Select(m=>m.Data).OrderBy(p=>p.Id).ToArray();
        Need(recipe.Length==357&&w.Conflicts.Count==0,"settlement recipe");
        var catalog=Joinery.Pages.SelectMany(page=>page).ToHashSet();
        Need(recipe.All(p=>catalog.Contains(p.Kind)),"developer-only part");
        foreach(var p in recipe.Where(p=>p.Leaf))
        {
            Need(w.Toggle(p.Id,Zero)=="",$"swing {p}");
            Accept(w.Toggle(p.Id,Zero));
        }
        w.Save(file);
        var loaded=Building.Load(file,island);
        Need(recipe.All(p=>loaded.Pieces[p.Id].Data==p),"settlement round trip");
        var flight=recipe.Single(p=>p.Kind==CellarFlight);
        Accept(loaded.Remove(flight.Id));
        var tool=new Joinery{Kind=CellarFlight};
        var aim=flight.P;
        var stairs=tool.Find(loaded,aim,aim+Vector3.Up*3,Vector3.Down,aim);
        Need(tool.Joined&&Building.Match(stairs,flight),$"cellar stair snap {stairs}");
        Accept(loaded.Place(stairs));
        foreach(var p in recipe.Reverse())
        {
            string reason=w.Remove(p.Id);
            Need(reason=="",$"dismantle {p} {reason}");
        }
        Need(w.Cells==0&&w.Pieces.Count==0,"ghost occupancy after dismantling");
        w.Save(file);
        Need(Building.Load(file,island).Pieces.Count==0,"dismantled settlement respawned");
        foreach(var p in recipe)Accept(w.Place(p));
        Need(w.Cells==loaded.Cells&&w.Pieces.Count==recipe.Length,"player rebuild");
        GD.Print($"Settlement {recipe.Length} pieces, {w.Cells} cells, {recipe.Count(p=>p.Leaf)} hinges. Dismantle and rebuild passed");

        void Migrate(string path,int? skipped)
        {
            byte[] bytes=File.ReadAllBytes(path);
            int count=BitConverter.ToInt32(bytes,12);
            var imported=Building.Load(path,island,true);
            var backups=Directory.GetFiles(output,Path.GetFileName(path)+".v1.*").Where(p=>!p.EndsWith(".txt")).ToArray();
            Need(backups.Length==1&&bytes.SequenceEqual(File.ReadAllBytes(backups[0])),"original archive");
            var saved=File.ReadAllBytes(path);
            Need(BitConverter.ToInt32(saved,4)==2&&bytes.AsSpan(16).SequenceEqual(saved.AsSpan(16,23*count)),"legacy records changed");
            if(skipped==0)Need(imported.Pieces.Count==count+319&&imported.Conflicts.Count==0,"duplicate cottage or missing settlement");
            if(skipped>0)Need(imported.Conflicts.Count>=skipped&&File.Exists(backups[0]+".conflicts.txt"),"missing conflict report");
            var again=Building.Load(path,island,true);
            Need(again.Pieces.Count==imported.Pieces.Count&&again.NextId==imported.NextId&&
                imported.Pieces.Values.All(m=>again.Pieces[m.Data.Id].Data==m.Data),"repeated migration");
            GD.Print($"Migrated {count} legacy pieces to {again.Pieces.Count}, skipped {imported.Conflicts.Count} placements");
        }
        foreach(string name in new[]{"cleared","legacy-cottage","overlap"})
        {
            string path=Path.Combine(output,name+".bin");
            Building old=new(island);
            if(name!="cleared")
            {
                Workbench.Cottage(old,-4);
                int door=old.Pieces.Values.Single(m=>m.Data.Kind==Door).Data.Id;
                Accept(old.Toggle(door,Right*20));Accept(old.Hit(door));
            }
            if(name=="overlap")Accept(old.Place(Piece.At(Foundation,new(-11,.18f,-5))));
            old.Save(path);
            // v1 and v2 share the payload layout. Use v1 kinds only.
            using(var stream=File.OpenWrite(path)){stream.Position=4;stream.Write(BitConverter.GetBytes(1));}
            Migrate(path,name=="overlap"?1:0);
        }
        string sample=Path.Combine(output,"legacy.bin");
        if(File.Exists(sample))Migrate(sample,null);
    }
}
