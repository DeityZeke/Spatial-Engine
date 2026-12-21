using Godot;
using static Godot.Vector3;
using static Windward.Part;
using static Windward.Kit;
using static System.Diagnostics.Stopwatch;

namespace Windward;

internal sealed partial class Building
{
    readonly List<Change> history=[];
    int cursor;
    public bool Dirty{get;private set;}

    // Check only the contact islands beside the cut. A closed cycle cannot
    // bootstrap itself. Pieces grounded directly on terrain terminate the search.
    static bool Adjacent(Member a,Member b)=>a.Touches(b,.014f)||Pair(a.Data,b.Data)||Pair(b.Data,a.Data)||
        (a.Data.Kind==Brace||b.Data.Kind==Brace)&&a.Data.P.DistanceTo(b.Data.P)<3;
    bool Grounded(IEnumerable<Member> subset)
    {
        HashSet<int> ok=[];
        List<Member> pending=[];
        foreach(var m in subset)
            if(TerrainRoot(m.Data))ok.Add(m.Data.Id);
            else pending.Add(m);
        while(pending.Count>0)
        {
            int old=pending.Count;
            for(int i=pending.Count-1;i>=0;i--)
            {
                var m=pending[i];
                Nearby(m.Data.P,9,around);
                if(!Supports(m,around,ok))continue;
                ok.Add(m.Data.Id);
                pending[i]=pending[^1];pending.RemoveAt(pending.Count-1);
            }
            if(old==pending.Count)return false;
        }
        return true;
    }
    bool CheckCut(List<Member> removed)
    {
        HashSet<Member> island=[];
        Queue<Member> queue=new(removed);
        while(queue.TryDequeue(out var m))
        {
            Nearby(m.Data.P,9,around);
            foreach(var n in around)
                if(!island.Contains(n)&&Adjacent(m,n))
                {
                    island.Add(n);
                    if(!TerrainRoot(n.Data))queue.Enqueue(n);
                }
        }
        return Grounded(island);
    }
    static bool SameShape(Change c)=>c.Before.Length==1&&c.After.Length==1&&
        c.Before[0] with{Stock=c.After[0].Stock,Wear=c.After[0].Wear}==c.After[0];
    string Apply(Change c,Vector3? player)
    {
        if(c.Before.Length==0&&c.After.Length==0)return "Nothing selected";
        bool same=SameShape(c);
        List<Member> removed=[];
        foreach(var p in c.Before)removed.Add(Erase(p.Id));
        string reason="";
        if(!same)
        {
            reason=Preview(c.After,player);
            if(reason==""&&removed.Count==1&&c.After.Length==1&&c.After[0].Leaf&&removed[0].Data.Open!=c.After[0].Open)
            {
                var leaf=c.After[0];
                for(int i=0;i<=16&&reason=="";i++)
                {
                    var slab=Boxes(leaf.Kind)[0].World(leaf.Pose*Hinge(leaf.Kind,i/16f));
                    var swept=slab with{Size=slab.Size+new Vector3(.012f,0,.12f)};
                    foreach(var n in around)
                        if(!Pair(leaf,n.Data))foreach(var b in n.Parts)
                            if(swept.Overlaps(b))reason="Swing blocked";
                    if(player is {} pos&&swept.Overlaps(new(new(Basis.Identity,pos+Up*.91f),new(.68f,1.8f,.68f)),.04f))
                        reason="Step out of the swing";
                }
            }
            if(reason==""&&removed.Count!=0&&c.After.Length==0&&!CheckCut(removed))
                reason="Supports another piece · remove that first";
        }
        if(reason!=""){foreach(var m in removed)Insert(m);return reason;}
        foreach(var p in c.After)
        {
            Insert(new(p));NextId=Math.Max(NextId,p.Id+1);
        }
        if(!same)
        {
            long start=GetTimestamp();
            foreach(var m in removed)Occupy(m,-1);
            foreach(var p in c.After)Occupy(Pieces[p.Id],1);
            if(spatial.Pending!=0)spatial.Publish();
            PublicationTicks+=GetTimestamp()-start;
        }
        Dirty=true;Revision++;
        Refresh?.Invoke(c);
        return "";
    }
    string Commit(Change c,Vector3? player)
    {
        string reason=Apply(c,player);
        if(reason!="")return reason;
        history.RemoveRange(cursor,history.Count-cursor);
        history.Add(c);
        if(history.Count>96)history.RemoveAt(0);
        cursor=history.Count;
        return "";
    }
    public string Place(Piece p,Framing mode=Framing.Optional,Vector3? player=null)=>
        Commit(new([],Plan(p,mode)),player);
    public string Remove(int id)=>Commit(new([Pieces[id].Data],[]),null);
    public string Toggle(int id,Vector3 player)
    {
        var p=Pieces[id].Data;
        return p.Leaf?Commit(new([p],[p with{Open=!p.Open}]),player):"Aim at a door, sash or shutter";
    }
    public string Replace(int id,Stock stock)
    {
        var p=Pieces[id].Data;
        return p.Stock==stock?"Already this material":Commit(new([p],[p with{Stock=stock,Wear=0}]),null);
    }
    public string Hit(int id)
    {
        var p=Pieces[id].Data;
        int wear=p.Wear+(p.Stock switch{Stock.Timber=>12,Stock.Stone=>2,_=>1});
        return wear>=p.Life?Remove(id):Commit(new([p],[p with{Wear=wear}]),null);
    }
    public string History(bool undo,Vector3 player)
    {
        if(undo?cursor==0:cursor==history.Count)return "No more history";
        var c=history[undo?cursor-1:cursor];
        string result=Apply(undo?new(c.After,c.Before):c,player);
        if(result=="")cursor+=undo?-1:1;
        return result;
    }
    const int Magic=0x42444E57;
    internal void MarkSaved()=>Dirty=false;
    internal byte[] Encode()
    {
        if(Pieces.Count>100000||NextId>2000000000)throw new IOException("Construction save capacity exceeded");
        using var stream=new MemoryStream(16+23*Pieces.Count);
        {
            using var w=new BinaryWriter(stream);
            w.Write(Magic);w.Write(2);w.Write(NextId);w.Write(Pieces.Count);
            foreach(var m in Pieces.Values)
            {
                var p=m.Data;
                w.Write(p.Id);w.Write((byte)p.Kind);w.Write(p.X);w.Write(p.Y);w.Write(p.Z);
                w.Write((ushort)p.Angle);w.Write((byte)p.Stock);w.Write((ushort)p.Wear);w.Write(p.Open);
            }
            w.Flush();
            return stream.ToArray();
        }
    }
    public void Save(string path)
    {
        var data=Encode();
        string temp=path+".tmp";
        using(var stream=new FileStream(temp,FileMode.Create,System.IO.FileAccess.Write,FileShare.None))
        {
            stream.Write(data);stream.Flush(true);
        }
        if(File.Exists(path))File.Replace(temp,path,path+".bak");
        else File.Move(temp,path);
        Dirty=false;
    }
    public static Building Load(string path,Landscape? terrain,bool upgrade=false)
    {
        using var r=new BinaryReader(File.OpenRead(path));
        if(r.ReadInt32()!=Magic)throw new InvalidDataException("Unknown building format");
        int version=r.ReadInt32();
        if(version is not (1 or 2))throw new InvalidDataException("Unknown building version");
        Building world=new(terrain){NextId=r.ReadInt32()};
        int count=r.ReadInt32();
        if(count is <0 or >100000||world.NextId is <1 or >2000000000||r.BaseStream.Length!=16L+23L*count)
            throw new InvalidDataException("Invalid building header");
        for(int i=0;i<count;i++)
        {
            Piece p=new(r.ReadInt32(),(Part)r.ReadByte(),r.ReadInt32(),r.ReadInt32(),r.ReadInt32(),
                r.ReadUInt16(),(Stock)r.ReadByte(),r.ReadUInt16());
            int open=r.ReadByte();
            if(!Enum.IsDefined(p.Kind)||version==1&&p.Kind>Rail||Direct(p.Kind)||!Enum.IsDefined(p.Stock)||p.Angle>=3600||
                p.Id<1||p.Id>=world.NextId||world.Pieces.ContainsKey(p.Id)||p.Wear>=p.Life||
                open>(p.Leaf?1:0)||p.P.Length()>50000)
                throw new InvalidDataException("Invalid building record");
            Member m=new(p with{Open=open==1});
            world.Nearby(p.P,9,world.around);
            string why=world.Space(m,null);
            if(why!="")throw new InvalidDataException(why);
            world.Insert(m);
        }
        if(!world.Grounded(world.Pieces.Values))throw new InvalidDataException("Unanchored building");
        foreach(var m in world.Pieces.Values)world.Occupy(m,1);
        world.spatial.Publish();
        if(version==1&&terrain!=null)
        {
            r.Close();
            string archive=path+".v1."+DateTime.UtcNow.Ticks;
            if(upgrade)File.Copy(path,archive);
            Settlement.Add(world,true);
            if(upgrade)
            {
                if(world.Conflicts.Count>0)File.WriteAllLines(archive+".conflicts.txt",world.Conflicts);
                world.Save(path);
            }
        }
        return world;
    }
}
