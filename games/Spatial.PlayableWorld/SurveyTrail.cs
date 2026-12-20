using Godot;
using Windward;
using static Windward.Part;
using static Godot.Vector3;

public partial class Island
{
    void LookFrom(Vector3 from,Vector3 at)
    {
        if(!orbit.Free)Press(Key.F4);
        orbit.Camera.GlobalPosition=from;
        var d=(at-from).Normalized();
        orbit.Yaw=Mathf.Atan2(-d.X,-d.Z);
        orbit.Pitch=Mathf.RadToDeg(Mathf.Asin(-d.Y));
        survey!.Dirty();
    }
    IEnumerable<int> SurveyTrail()
    {
        var s=survey!;var b=bench!;var w=b.World;
        yield return 12;
        b.Tell("",0);
        foreach(int f in Go(-9,3))yield return f;
        yield return 16;Snapshot("normal");
        Press(Key.I);yield return 25;Snapshot("material");
        foreach(int f in Go(-11,-2.7f))yield return f;
        foreach(int f in Aim(new(-11,1.54f,-4)))yield return f;
        Press(Key.J);yield return 20;Snapshot("component");
        Need(s.Target>0&&w.Pieces[s.Target].Data.Kind==InfillPanel,"aim at infill");
        Press(Key.Key3);yield return 16;Snapshot("supports");
        Press(Key.Key2);Click();yield return 34;Snapshot("damage");
        Need(w.Pieces[s.Target].Data.Wear==12,"punch");
        int panel=s.Target;
        Press(Key.J);Press(Key.L);Press(Key.K);yield return 10;
        Press(Key.B);
        foreach(int f in Aim(new(-11,1.54f,-4)))yield return f;
        Need(b.Target==panel,"build reticle");
        Press(Key.Delete);yield return 15;Press(Key.B);yield return 22;Snapshot("history");
        var cell=SurveyMap.Cell(s.Point);
        Need(!w.Pieces.ContainsKey(panel)&&s.Held!.GetCell(cell)!=w.Observation.GetCell(cell),"retained occupancy");
        Press(Key.B);Press(Key.Z,ctrl:true);Press(Key.B);yield return 20;
        Need(w.Pieces.ContainsKey(panel),"restore");
        Press(Key.Backspace);
        Press(Key.Tab);yield return 22;Snapshot("outside");
        foreach(var p in new Vector2[]{new(-11,0),new(-9,0),new(-9,-5.15f)})
            foreach(int f in Go(p.X,p.Y))yield return f;
        var map=b.Map!;
        Need(map.Query(motor.Position+Vector3.Up,[])>=4,"main room membership");
        yield return 24;Snapshot("workshop");
        foreach(int f in Go(-12,-5.15f))yield return f;
        orbit.Pitch=33;
        foreach(int f in Go(-12,-12.6f))yield return f;
        Need(motor.Position.Y<-2.7f&&map.Query(motor.Position+Vector3.Up,[])>=4,"cellar");
        Press(Key.T);orbit.Yaw+=2.3f;orbit.Pitch=8;yield return 24;Snapshot("cellar");
        Press(Key.Key7);Press(Key.Key5);
        LookFrom(new(-10.8f,2,-5.3f),new(-12,-1.5f,-9));
        yield return 28;Snapshot("ramp");
        Press(Key.Key5);Press(Key.Key7);Press(Key.Key9);s.Height=-1.4f;s.Thickness=2;
        LookFrom(new(-6,7,-5),new(-9,-2,-10));yield return 30;Snapshot("cutaway");Press(Key.Key9);
        LookFrom(new(-9,-1.5f,-7),new(-9,0,-7.1f));yield return 15;
        int floor=s.Target;
        Need(floor>0&&w.Pieces[floor].Data.Kind==FloorTile,"shared floor "+floor);
        var previous=map.View;
        Press(Key.J);Accept(w.Replace(floor,Stock.Stone));yield return 25;Snapshot("shared");
        foreach(int area in new[]{3,4})
        {
            var id=new Spatial.Volumes.VolumeId(map.Areas[area].Id);
            Need(previous.TryGet(id,out var old)&&map.View.TryGet(id,out var now)&&
                old.Geometry.Any(g=>g.PieceId==floor)&&now.StructuralRevision>old.StructuralRevision,"shared update");
        }
        Press(Key.J);Press(Key.Tab,true);Press(Key.Backspace);
        LookFrom(new(-11.65f,1.9f,-1.7f),new(-12,1.9f,-4));
        Press(Key.Key4);Press(Key.O);Press(Key.Key9);Press(Key.J);Press(Key.Key0);
        yield return 26;Snapshot("counts");
        Need(w.Contributions(SurveyMap.Cell(s.Point))>1,"overlap");
        Press(Key.J);Press(Key.Backspace);
        LookFrom(new(-5.74f,9,-10.68f),new(-6,6.5f,-11));yield return 20;Snapshot("chimney");
        Press(Key.P);s.Thickness=.5f;
        yield return 26;Snapshot("published");
        Need(s.Bore.Contains("Bore ray  clear")&&s.Bore.Contains("+360 mm  hit")&&s.Bore.Contains("Occupied"),s.Bore);
        foreach(string label in new[]{"250","125","1000","500"})
        {
            Press(Key.U);yield return 24;Snapshot("grid"+label);
            Need(s.DiagnosticHit==(label is "1000" or "500"),"aligned chimney "+label);
        }
        Press(Key.Backspace);Press(Key.Tab,true);
        void Mark(string name)
        {
            Press(Key.N);Press(Key.R);s.FinishName(name);
        }
        LookFrom(new(-8,2,-6),new(-8,.18f,-6.1f));yield return 12;Mark("Indoors");
        LookFrom(new(-8,2,1),new(-8,0,0));yield return 12;Mark("Courtyard");
        int Find(Part k,int x,int z)=>w.Pieces.Values.Single(m=>m.Data.Kind==k&&m.Data.X==x*1000&&m.Data.Z==z*1000).Data.Id;
        int door=Find(Door,-9,-4);
        Accept(w.Toggle(door,motor.Position));
        LookFrom(new(-9,1.4f,-2),new(-9,1.4f,-4));yield return 14;
        Need(s.Target==door,"door reticle");
        Mark("Threshold");
        for(int i=0;i<3;i++)Press(Key.C);
        yield return 40;
        var history=map.Readings[map.Probes[2].Id];
        var closed=history.Last;
        Accept(w.Toggle(door,motor.Position));yield return 46;
        LookFrom(new(-7.45f,2.1f,-.6f),new(-9.45f,1.3f,-3.5f));
        Press(Key.Key5);yield return 20;Snapshot("hinge");Press(Key.Key5);
        Need(history.Last.State!=closed.State,"threshold changes");
        Accept(w.Toggle(door,motor.Position));yield return 36;
        Need(history.Last.State==closed.State,"threshold restored");
        LookFrom(new(-9,2.6f,2),new(-9,1,-4));Press(Key.Key0);yield return 26;Snapshot("probes");
        Press(Key.Tab);Press(Key.Backspace);
        LookFrom(new(8,5,18),new(8,1,11));
        Press(Key.Key1);Press(Key.B);
        void Add(Part k,int x,int z,int yaw=0)=>Accept(w.Place(Piece.At(k,new(x,.18f,z),yaw)));
        foreach(int x in new[]{7,9})foreach(int z in new[]{10,12}){Add(Foundation,x,z);yield return 6;}
        foreach(int z in new[]{10,12}){Add(Wall,6,z,2700);Add(Wall,10,z,900);yield return 6;}
        Add(Wall,7,9,1800);Add(Wall,9,9,1800);yield return 18;Snapshot("construction");
        Add(Doorway,7,13);Add(Door,7,13);Add(WindowBay,9,13);Add(Shutter,9,13);
        Press(Key.B);Press(Key.Key1);Press(Key.Tab);
        LookFrom(new(5.5f,3,8.52f),new(5.5f,0,8.5f));yield return 12;Press(Key.N);
        LookFrom(new(9.98f,5,13.05f),new(9.98f,2.78f,13));yield return 12;Press(Key.N);
        Need(s.Area==11,"create region");Press(Key.R);s.FinishName("Garden annex");
        Press(Key.Right,true);Press(Key.Down,true);Press(Key.C);
        LookFrom(new(8,6,18),new(8,1,11));yield return 26;Snapshot("annex");
        var initial=s.Selected;
        Need(initial.Geometry.Length>12,"contributors");
        Add(Wall,8,10,900);yield return 14;
        Accept(w.Toggle(Find(Shutter,9,13),motor.Position));yield return 16;
        Accept(w.Remove(Find(InfillPanel,7,9)));yield return 18;
        Need(initial.Id==s.Selected.Id&&initial.StructuralRevision+3<=s.Selected.StructuralRevision,"annex edits");
        Press(Key.Key5);Press(Key.Key9);Press(Key.Key0);s.Height=1.4f;
        yield return 26;Snapshot("combined");
        Press(Key.Tab,true);Press(Key.Backspace);
        Accept(w.Place(Piece.At(Foundation,new(5,.18f,16),330)));
        LookFrom(new(6,2.8f,18.6f),new(5,.15f,16));
        Press(Key.Key5);Press(Key.J);yield return 24;Snapshot("rotated");
        Need(s.Target>0&&w.Pieces[s.Target].Data.Angle==330,"rotated part");
        b.Save(true);
        File.WriteAllText(Path.Combine(output,"survey.txt"),SurveyStamp(map));
    }

    static string SurveyStamp(SurveyMap m)=>$"{m.View.History} {m.View.Revision} {m.Areas.Last()} "+string.Join("/",m.Probes);
    IEnumerable<int> SurveyRestore()
    {
        var m=bench!.Map!;
        Need((m.Probes.Count==3&&m.Areas.Last().Name=="Garden annex"||m.Probes.Count==7&&m.Probes[6].Name=="Brick")&&
            File.ReadAllText(Path.Combine(output,"survey.txt"))==SurveyStamp(m),"survey restart "+SurveyStamp(m));
        yield return 4;
    }
}
