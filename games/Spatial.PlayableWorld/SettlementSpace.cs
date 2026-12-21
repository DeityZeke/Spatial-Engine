using Godot;
using Spatial.Volumes;
using Spatial.Objects;
using System.Diagnostics;

namespace Windward;

internal sealed class SettlementSpace
{
    internal static readonly Box MainBounds=new(-14000,180,-16000,-4000,4080,-4000);
    internal readonly Building World;
    internal VolumeRegistry Registry=new();
    internal VolumeView View=>Registry.Acquire();
    internal VolumeId Room=>View.Volumes.ToArray().Single(v=>v.OwnerId==1&&v.Bounds==MainBounds).Id;
    internal readonly List<Designation> Areas=[];
    internal readonly Dictionary<int,long> Stamps=[];
    internal long Stamp,Examined,Copied,PublicationTicks,RevisedAreas;
    internal bool Dirty;
    internal SettlementSpace(Building world)
    {
        World=world;
        foreach(int id in world.Pieces.Keys)Stamps[id]=++Stamp;
        Author();
        world.Refresh+=Changed;
    }
    public void Detach()=>World.Refresh-=Changed;

    void Author()
    {
        void Area(string name,Box box,int hue,bool visible=true)
        {
            var id=Registry.Register(1,box,References(box));
            Areas.Add(new(id.Value,name,hue,visible));
        }
        Area("Island",new(-40000,-5000,-40000,40000,36000,40000),0,false);
        Area("Settlement",new(-17000,-4000,-24000,25000,22000,16000),1,false);
        Area("Workshop",new(-15000,-3180,-16000,-3000,7180,-4000),2);
        Area("Main room",MainBounds,0);
        Area("Cellar",new(-14000,-3000,-14000,-4000,0,-6000),4);
        Area("Roof space",new(-14000,4080,-16000,-4000,6800,-4000),1);
        Area("Workshop flue",new(-6440,180,-11440,-5560,7180,-10560),5);
        Area("Cottage",new(2000,-360,-4000,6000,4300,0),3);
        Area("Pump house",new(6000,0,-13000,14000,6300,-7000),6);
        int top=World.Pieces.Values.FirstOrDefault(m=>m.Data.Kind==Part.TowerFoot&&m.Data.X==21000&&m.Data.Z==-20000)?.Data.Y
            ??Mathf.RoundToInt(World.BaseY(Piece.At(Part.TowerFoot,new(21,0,-20)))*1000);
        Area("Lighthouse",new(18200,top-4000,-22800,23800,top+15800,-17200),5);
        Area("Courtyard",new(-12000,0,-5000,11500,3200,6000),7);
        Registry.Publish();Dirty=true;
    }

    // Touching a face counts for contributors, never for point membership.
    public static bool Meets(Member member,Box box,bool boundary=true)
    {
        var region=new Aabb(new Vector3(box.X,box.Y,box.Z)*.001f,new Vector3(box.EndX-box.X,box.EndY-box.Y,box.EndZ-box.Z)*.001f);
        float tolerance=boundary?.0001f:-.0001f;
        if(!region.Grow(tolerance).Intersects(member.Bounds))return false;
        var body=new Solid(new(Basis.Identity,region.GetCenter()),region.Size);
        foreach(var part in member.Parts)if(part.Overlaps(body,tolerance))return true;
        return false;
    }
    internal GeometryRef[] References(Box bounds)=>World.Pieces.Values.Where(m=>Meets(m,bounds))
        .Select(m=>new GeometryRef(m.Data.Id,Stamps[m.Data.Id])).ToArray();

    void Changed(Change edit)
    {
        Dirty=true; // wear also changes the construction file fingerprint
        if(edit.Before.Length==1&&edit.After.Length==1&&
            edit.Before[0] with{Wear=edit.After[0].Wear}==edit.After[0])return;
        long start=Stopwatch.GetTimestamp();
        var old=edit.Before.Select(p=>new Member(p)).ToArray();
        foreach(var p in edit.Before)Stamps.Remove(p.Id);
        foreach(var p in edit.After)Stamps[p.Id]=++Stamp;
        var removed=edit.Before.Select(p=>(long)p.Id).ToHashSet();
        foreach(var v in View.Volumes)
        {
            if(!old.Any(m=>Meets(m,v.Bounds))&&!edit.After.Any(p=>Meets(World.Pieces[p.Id],v.Bounds)))continue;
            Examined+=v.Geometry.Length;
            var refs=v.Geometry.Where(r=>!removed.Contains(r.PieceId)).ToList();
            foreach(var p in edit.After)if(Meets(World.Pieces[p.Id],v.Bounds))refs.Add(new(p.Id,Stamps[p.Id]));
            Copied+=refs.Count;
            if(Registry.SetGeometry(v.Id,refs.ToArray()))RevisedAreas++;
        }
        Registry.Publish();
        PublicationTicks+=Stopwatch.GetTimestamp()-start;
    }

}
