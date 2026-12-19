using Godot;
using Windward;
using static Windward.Part;
using static Godot.Vector3;
using static System.Diagnostics.Stopwatch;

public partial class Island
{
    static void Need(bool ok,string description)
    {
        if(!ok)throw new InvalidDataException(description);
    }
    static void Accept(string error){Need(error=="",error);}
    void BuildChecks()
    {
        Need(tune.Normal==2&&tune.Walk==1.3f&&tune.NormalRate==1&&tune.WalkRate==1.055f,"gait");
        Building site=new(island);
        CheckSettlement();
        Workbench.Cottage(new(island),-4);
        Workbench.Cottage(site);
        GD.Print($"Cottage {site.Pieces.Count} parts");
        string file=Path.Combine(output,"test.bin");
        site.Save(file);
        var restored=Building.Load(file,island);
        Need(restored.Pieces.Count==site.Pieces.Count,"demo reload");
        foreach(var member in site.Pieces.Values)
            Need(restored.Pieces[member.Data.Id].Data==member.Data,"stable identity");
        var origin=new Vector3(-2,.18f,-2);
        Piece Tile(Part kind,float x=0,float y=0,float z=0)=>Piece.At(kind,origin+new Vector3(x,y,z));
        Building w=new(null);
        Need(w.Place(Tile(Foundation,y:.6f))!=""&&w.Place(Tile(Stud))!="","floating");
        Accept(w.Place(Tile(Foundation)));
        var v=w.Observation;
        Need(w.Place(Tile(Foundation))!=""&&w.Place(Tile(Foundation,x:.1f))!="","duplicate / overlap");
        Need(w.Place(Tile(Wall,z:1),Framing.Required)!=""&&w.Place(Tile(Door))!="","required framing");
        Need(w.Place(Tile(Stud),player:origin)!="","through actor");
        Accept(w.Place(Tile(Doorway,z:1)));
        Need(w.Pieces.Count==5,"direct assembly");
        Accept(w.History(true,Zero));
        Need(w.Pieces.Count==1,"atomic undo");Accept(w.History(false,Zero));
        Accept(w.Place(Tile(Door,z:1)));
        var door=w.Pieces.Values.Single(x=>x.Data.Kind==Door).Data;
        Need(w.Remove(1)!=""&&w.Remove(door.Id-1)!="","support cut");
        var closed=w.Observation;
        Spatial.Next.GridPoint cell=new(-4,2,-2);
        Need(v.GetCell(cell)==Spatial.Next.PointOccupancy.Empty&&closed.GetCell(cell)==Spatial.Next.PointOccupancy.Occupied,"held empty");
        Accept(w.Toggle(door.Id,Zero));
        Need(w.Observation.GetCell(cell)==Spatial.Next.PointOccupancy.Empty&&closed.GetCell(cell)==Spatial.Next.PointOccupancy.Occupied,"open");
        Need(w.Toggle(door.Id,door.P)!="","unsafe close");
        Accept(w.Replace(door.Id,Stock.Stone));Accept(w.Hit(door.Id));
        w.Save(file);
        var copy=Building.Load(file,null);
        Need(copy.Pieces[door.Id].Data==w.Pieces[door.Id].Data&&copy.Pieces[door.Id].Data.Wear==2,"damage");
        Accept(w.Place(Tile(Foundation,x:2)));
        Accept(w.Place(Tile(WindowBay,2,0,1)));
        Need(w.Pieces.Values.Count(x=>x.Data.Kind==Stud)==3,"shared post");
        Accept(w.Place(Tile(Shutter,2,0,1)));
        int shutter=w.NextId-1;
        Accept(w.Toggle(shutter,Right*20));
        Accept(w.Toggle(shutter,Right*20));
        Need(w.Remove(3)!="","shared support");
        Accept(w.Remove(shutter));
        var shared=new Spatial.Next.GridPoint(-2,2,-2);
        Need(w.Observation.GetCell(shared)==Spatial.Next.PointOccupancy.Occupied,"shared before");
        Accept(w.Remove(shutter-1));
        Need(w.Observation.GetCell(shared)==Spatial.Next.PointOccupancy.Occupied,"shared after");
        Accept(w.History(true,Zero));Accept(w.History(false,Zero));
        var fine=Piece.At(Foundation,new(-1.237f,.18f,5.318f),237);
        Need(fine.X==-1237&&fine.Z==5318&&Joinery.Align(fine.P,500,null).X==-1,"precision");
        Building row=new(null);Joinery tool=new(){Origin=fine};
        var current=fine;
        for(int i=0;i<100;i++)
        {
            Accept(row.Place(current));
            var next=tool.Stabilize(current.Offset(Foundation,2,0,0));
            Need(next.P.DistanceTo(fine.P+fine.Axis.X*(2*(i+1)))<.001f,"drift");
            current=next;
        }
        row.Save(file);Need(Building.Load(file,null).Pieces[100].Data==row.Pieces[100].Data,"fine reload");
        var broken=File.ReadAllBytes(file);
        File.WriteAllBytes(file,broken[..^1]);
        try{Building.Load(file,null);throw new Exception("truncation");}catch(InvalidDataException){}
        var snap=new Joinery();
        var wanted=fine.P+fine.Axis.Z*2;
        var picked=snap.Find(row,fine.P+fine.Axis.Z, fine.P+Vector3.Up*4+fine.Axis.Z, Vector3.Down, fine.P);
        Need(snap.Joined&&picked.P.DistanceTo(wanted)<.002f,"rotated snap");
        Building floors=new(null);
        Accept(floors.Place(Tile(Foundation)));
        foreach(int x in new[]{-1,1})Accept(floors.Place(Tile(Stud,x)));
        Accept(floors.Place(Tile(Beam,y:2.4f)));
        Accept(floors.Place(Tile(InfillPanel),Framing.Required));
        Accept(floors.Place(Tile(Brace)));
        Accept(floors.Place(Tile(Ceiling,y:2.6f)));
        Accept(floors.Place(Tile(Ceiling,x:2,y:2.6f)));
        Need(floors.Remove(4)!=""&&floors.Remove(1)!="","grounded cycle");
        Need(w.History(true,Zero)==""&&w.History(false,Zero)=="","redo");
        Building hillside=new(island);
        var slope=Piece.At(Foundation,new(8,0,21));
        var rise=hillside.BaseY(slope);
        Need(rise>.18f,"uneven trial");
        Accept(hillside.Place(slope with{Y=Mathf.RoundToInt(rise*1000)}));
        SurfaceChecks(file);
        var deep=new Building(null);
        for(int i=0;i<97;i++)Accept(deep.Place(Tile(Foundation,x:i*3)));
        for(int i=0;i<96;i++)Accept(deep.History(true,Zero));
        Need(deep.History(true,Zero)!=""&&deep.Pieces.Count==1,"history limit");
        Building tilted=new(null);
        Accept(tilted.Place(fine));
        var bay=fine.Offset(Doorway,0,0,1);
        Accept(tilted.Place(bay));
        Accept(tilted.Place(bay with{Kind=Door}));
        Accept(tilted.Toggle(tilted.NextId-1,Right*20));
        tilted.Save(file);
        Need(Building.Load(file,null).Pieces[tilted.NextId-1].Data.Open,"rotated hinge restore");
        var b=bench!;
        Accept(b.World.Place(Piece.At(Foundation,new(8,.18f,12))));
        b.Save(true);
        Press(Key.B);Press(Key.F10);Need(b.World.Pieces.Count==1,"reset first press");
        Press(Key.F10);Need(b.World.Pieces.Count==0&&Building.Load(Path.Combine(output,"exercise.bin"),island).Pieces.Count==0,"confirmed reset");
        Press(Key.F10);Press(Key.F10,shift:true);Need(b.World.Pieces.Count==0,"reset choice must match");
        Press(Key.F10,shift:true);
        Need(b.World.Pieces.Count==357&&Building.Load(Path.Combine(output,"exercise.bin"),island).Pieces.Count==357,"restore blueprint");
        GD.Print("BUILD CHECKS PASS");
    }

    void SurfaceChecks(string file)
    {
        static Piece AimDown(Joinery tool,Building w,Vector3 p)=>
            tool.Find(w,p,p+Vector3.Up*4,Vector3.Down,p+Back*3);
        foreach(var kind in new[]{Foundation,FloorTile})
        foreach(int angle in new[]{0,237})
        foreach(float offset in new[]{-.5f,0,.5f})
        {
            Building w=new(null);
            var tile=Piece.At(kind,new(-6,kind==Foundation?.18f:0,-8),angle);
            Accept(w.Place(tile));
            var top=tile.P+Vector3.Up*Kit.Height(kind);
            var target=top+tile.Axis.Z*offset;
            var tool=new Joinery{Kind=Wall,Origin=tile};
            var wall=AimDown(tool,w,target);
            Need(tool.Joined&&wall.P.DistanceTo(target)<.002f,"partition grid");
            // The partition must still fit after both perpendicular outer bays.
            foreach(int side in new[]{-1,1})
                Accept(w.Place(tile.Offset(Wall,side,Kit.Height(kind),0,side*900)));
            Accept(w.Place(wall));
            Need(w.Remove(1)!="","support removal");
            w.Save(file);
            Need(Building.Load(file,null).Pieces.Count==w.Pieces.Count,"partition reload");
        }
        foreach(var kind in new[]{FloorTile,HalfFloor})
        {
            Building terrain=new(island);
            var point=new Vector3(8,0,21);point.Y=terrain.Ground(point);
            var floor=AimDown(new(){Kind=kind},terrain,point);
            Accept(terrain.Place(floor));terrain.Save(file);
            Need(Building.Load(file,island).Pieces[1].Data.P==floor.P,"slope reload");
            Need(new Building(null).Place(Piece.At(kind,new(0,.1f,0)))!="","floating floor");
        }
        foreach(int turn in new[]{0,900,1800,2700})
        {
            Building w=new(null);
            var tile=Piece.At(Foundation,new(0,.18f,0),237);
            Accept(w.Place(tile));
            Joinery tool=new(){Kind=Stairs,Origin=tile,Turn=turn};
            var axis=(tile with{Angle=tile.Angle+turn}).Axis;
            foreach(int side in new[]{-1,0,1})
            {
                var stairs=AimDown(tool,w,tile.P+axis.X*(side*.55f));
                Need(stairs.P.DistanceTo(tile.P+axis.X*(side*.3f))<.002f&&stairs.Angle==237+turn,"stair lanes");
                Accept(w.Preview(w.Plan(stairs,Framing.Optional),null));
            }
        }
    }
}
