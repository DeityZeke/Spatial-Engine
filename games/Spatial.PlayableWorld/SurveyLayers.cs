using Godot;
using Spatial.Next;
using static Godot.Vector3;
using static Godot.Mathf;
using static Windward.SurveyMap;
using static System.Diagnostics.Stopwatch;

namespace Windward;

internal sealed partial class Survey
{
    readonly GridPoint[] buffer=new GridPoint[512];
    readonly HashSet<GridPoint> occupied=[];
    readonly HashSet<Vector3I> samples=[];
    internal const int CellBudget=2048;
    static readonly Color cyan=new("48ecff"),mint=new("50efad"),gold=new("ffcf59"),coral=new("ff635e"),violet=new("b891ff");
    static Color CountColor(int n)=>n switch{1=>cyan,2=>mint,<=4=>gold,<=8=>new("ff883e"),_=>coral};
    Color Paint(Member m)
    {
        var p=m.Data;
        return Surface switch{
            Tint.Material=>p.Stock switch{Stock.Timber=>new("ff9a37"),Stock.Stone=>new("80baff"),Stock.Iron=>new("d982ff"),_=>Colors.Gray},
            Tint.Durability=>((float)p.Wear/p.Life) switch{0=>mint,<.35f=>gold,<.68f=>new("ff812d"),_=>coral},
            Tint.Support=>world.TerrainRoot(p)?mint:Building.Carries(p.Kind)?cyan:violet,
            _=>Color.FromHsv((p.Id*.618034f)%1,.77f,1)
        };
    }
    StandardMaterial3D Material(Color color)
    {
        if(!paints.TryGetValue(color,out var mat))
        {
            mat=new(){AlbedoColor=new(color,Opacity),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,DepthDrawMode=BaseMaterial3D.DepthDrawModeEnum.Disabled};
            if(paints.Count>=1024)paints.Clear();
            paints[color]=mat;
        }
        return mat;
    }
    void ClearPaint()
    {
        foreach(int id in painted)
            if(world.Pieces.ContainsKey(id))
            {
                var model=Yard.ModelOf(bench.View.Body(id));model.Visible=true;model.MaterialOverlay=null;
            }
        painted.Clear();cut.Clear();
    }
    bool InSlice(Aabb b)=>!Slice||b.Position[Axis]<Height+Thickness*.5f&&b.End[Axis]>Height-Thickness*.5f;
    bool InArea(Aabb b)=>!Isolate||Bounds(Selected.Bounds).Intersects(b);
    void Prepare(Vector3 eye)
    {
        long start=GetTimestamp();
        ClearPaint();layer.Clear();
        Pieces=Cells=Volumes=Pins=Candidates=0;Warning="";
        world.Nearby(eye,Range+6,local);
        Candidates=local.Count;
        var area=Selected;
        var ids=Regions&&Page==1?area.Geometry.Select(g=>(int)g.PieceId).ToHashSet():null;
        foreach(var m in local)
        {
            if(m.Bounds.GetCenter().DistanceTo(eye)>Range)continue;
            bool member=ids?.Contains(m.Data.Id)==true;
            var body=bench.View.Body(m.Data.Id);
            var mesh=Yard.ModelOf(body);
            if(!InSlice(m.Bounds)||Isolate&&!Meets(m,area.Bounds))
            {
                mesh.Visible=false;cut.Add(body.GetRid());painted.Add(m.Data.Id);continue;
            }
            if(Pieces>=768){Warning="Piece limit · narrow the range";continue;}
            if(Surface!=Tint.None||member)
            {
                mesh.MaterialOverlay=Material(Surface==Tint.None?new(Palette[map.Areas[Area].Hue]):Paint(m));
                painted.Add(m.Data.Id);
            }
            if(Collision)layer.Collider(body,cyan,Opacity);
            if(member&&Surface!=Tint.None)layer.Box(m.Bounds.Grow(.005f),new(Palette[map.Areas[Area].Hue]),0,Border*.55f);
            if(Collision||Surface!=Tint.None||member)Pieces++;
        }
        if(Grid)PrepareGrid();
        if(Regions)
        {
            for(int i=0;i<map.Areas.Count;i++)
            {
                var tag=map.Areas[i];
                bool picked=Area==i;
                if(!tag.Visible||Isolate&&!picked||!map.View.TryGet(new(tag.Id),out var v))continue;
                var bounds=Bounds(v.Bounds);
                if(!bounds.Grow(Range).HasPoint(eye)||!InSlice(bounds))continue;
                layer.Box(bounds,new(Palette[tag.Hue]),Opacity*(picked?.28f:.095f),Border*(picked?1:.6f));
                Volumes++;
            }
        }
        if(Markers)
        {
            foreach(var p in map.Probes)
            {
                if(!p.Visible||p.Point.DistanceTo(eye)>Range||!InSlice(new(p.Point,One*.01f))||!InArea(new(p.Point,One*.01f)))continue;
                Color color=!p.Enabled?Colors.Gray:map.Readings[p.Id].Last.State==PointOccupancy.Occupied?gold:mint;
                layer.Box(new(p.Point-One*.068f,One*.136f),color,.65f,1);
                layer.Line(p.Point,p.Point+Vector3.Up*.55f,color);Pins++;
            }
        }
        PrepareTicks+=GetTimestamp()-start;
        start=GetTimestamp();layer.Submit(Through);
        gridBatch?.Show(Cells,Opacity,Border,Through);
        SubmitTicks+=GetTimestamp()-start;
    }
    void PrepareGrid()
    {
        var present=world.Observation;
        if(Mode is GridMode.Overlap or GridMode.Centre)
        {
            float size=Sizes[Resolution];
            var centre=(Vector3I)(Point/size).Floor();
            samples.Clear();
            world.Nearby(Point,18*size+7,near);
            foreach(var m in near)
            foreach(var part in m.Parts)
            {
                var lo=((Vector3I)(part.Bounds.Position/size).Floor()).Max(centre-Vector3I.One*8);
                var hi=((Vector3I)(part.Bounds.End/size).Ceil()).Min(centre+Vector3I.One*9);
                var inverse=part.Pose.AffineInverse();
                var shape=new Aabb(-part.Size*.5f,part.Size);
                for(int x=lo.X;x<hi.X;x++)for(int y=lo.Y;y<hi.Y;y++)for(int z=lo.Z;z<hi.Z;z++)
                {
                    var cell=new Vector3I(x,y,z);
                    var box=new Aabb((Vector3)cell*size,One*size);
                    if(!InSlice(box)||!InArea(box)||samples.Contains(cell))continue;
                    bool hit=Mode==GridMode.Centre?shape.HasPoint(inverse*box.GetCenter()):
                        part.Overlaps(new(new(Basis.Identity,box.GetCenter()),box.Size),-.00001f);
                    if(hit)samples.Add(cell);
                }
            }
            foreach(var s in samples)
                if(!DrawCell((Vector3)s*size,size,Mode==GridMode.Overlap?violet:gold))break;
            return;
        }
        occupied.Clear();
        var center=Cell(Point);
        int r=Min(10,Range*2);
        void Read(OccupancyView view)
        {
            for(long x=(center.X-r)&~7L;x<=center.X+r;x+=8)
            for(long y=(center.Y-r)&~7L;y<=center.Y+r;y+=8)
            for(long z=(center.Z-r)&~7L;z<=center.Z+r;z+=8)
            {
                var result=view.Copy(new(x,y,z),buffer);
                if(!result.IsExact)Warning="Incomplete published coverage";
                for(int i=0;i<result.Written;i++)
                {
                    var cell=buffer[i];
                    if(Math.Abs(cell.X-center.X)>r||Math.Abs(cell.Y-center.Y)>r||Math.Abs(cell.Z-center.Z)>r)continue;
                    var box=new Aabb(Origin(cell),One*.5f);
                    if(InSlice(box)&&InArea(box))occupied.Add(cell);
                }
            }
        }
        Read(present);
        if(Held!=null)Read(Held);
        foreach(var cell in occupied)
        {
            Color color=Mode==GridMode.Counts?CountColor(world.Contributions(cell)):cyan;
            if(Held!=null)
                color=present.GetCell(cell)!=PointOccupancy.Occupied?coral:
                    Held.GetCell(cell)==PointOccupancy.Occupied?new("708dac"):mint;
            if(!DrawCell(Origin(cell),.5f,color))break;
        }
    }
    bool DrawCell(Vector3 origin,float size,Color color)
    {
        if(Cells==CellBudget){Warning="2,048 cell limit · slice to narrow";return false;}
        (gridBatch??=new(root)).Set(Cells++,origin,size,color);
        return true;
    }
    void Highlight()
    {
        focus.Clear();supports.Clear();dependents.Clear();
        if(world.Pieces.TryGetValue(Target,out var member))
        {
            foreach(var solid in member.Parts)focus.Box(solid.Pose,solid.Size+One*.021f,gold,.025f,1);
            if(Collision&&member.Data.Kind is Part.CellarFlight or Part.Stairs)focus.Collider(bench.View.Body(Target),cyan,.67f);
            if(Detail)focus.Box(member.Bounds.Grow(.024f),Colors.White,0,.4f);
            if(Surface==Tint.Support||Detail)
            {
                world.Contacts(member,supports,dependents);
                if(Surface==Tint.Support)
                {
                    var centre=member.Bounds.GetCenter();
                    foreach(var other in supports)focus.Line(centre,other.Bounds.GetCenter(),mint);
                    foreach(var other in dependents)focus.Line(centre,other.Bounds.GetCenter(),coral);
                }
            }
        }
        if(Grid)focus.Box(new(Origin(Cell(Point)),One*.5f),Colors.White,.035f,1);
        if(corner is {} first)
        {
            var second=Snap(Aim);
            focus.Box(new(first.Min(second),first.Max(second)-first.Min(second)),gold,.12f,1);
        }
        if(chimney is {} p)
        {
            var top=new Vector3(p.X,10,p.Z);var bottom=new Vector3(p.X,.25f,p.Z);
            int middle=Hit(top,bottom,out _);
            int edge=Hit(top+Right*.36f,bottom+Right*.36f,out var brick);
            focus.Line(top,bottom,middle==0?mint:coral);
            focus.Line(top+Right*.36f,brick,coral);
            focus.Box(new(brick-One*.05f,One*.1f),coral,.6f,1);
            Bore=$"Bore ray  {(middle==0?"clear":"hit")}   /   +360 mm  {(edge==0?"clear":"hit")}\nCentre cell   {world.Observation.GetCell(Cell(Point))}";
        }
        focus.Submit(true);
    }
}
