namespace SpatialLab.Smoke;

public enum Connectivity { Full, Hybrid, Patch }

public sealed partial class SmokeField
{
    Connectivity contactMode;
    Repair? repair;
    ushort[]? codes;
    public int Derived {get;private set;}
    public int LastConstructed {get;private set;}
    public long NeighborSearches {get;private set;}
    public int StoredContacts=>edges.Count;

    // Experimental policy transition. Rebuild once on selection. Only for the bounded room.
    public void UseConnectivity(Connectivity next)
    {
        if(half!=16||pitch!=0||!Enum.IsDefined(next))throw new ArgumentException();
        if(contactMode==next)return;
        contactMode=next;Derived=0;codes=null;edges=[];
        repair=next==Connectivity.Patch?new():null;
        dirty=true;Connect();
    }

    static int Slot(Site p)=>((p.X+16)>>2)+8*((p.Y>>2)+8*((p.Z+16)>>2));
    readonly record struct Segment(int Start,int Count);
    sealed class Repair
    {
        internal List<Face> Spare=[];
        internal readonly Segment[] Ranges=new Segment[512];
        readonly Node?[] before=new Node?[512],after=new Node?[512];
        internal readonly bool[] Dirty=new bool[512];

        // Within a meter all 64 fine children or all four slabs change together.
        // Coarser leaves span several slots and are always rediscovered.
        internal void Compare(List<Node> leaves)
        {
            Array.Clear(after);Array.Clear(Dirty);
            foreach(var n in leaves)
            {
                if(n.H==16)
                {
                    for(int i=0;i<64;i++)after[Slot(Child(n.P,i,4))]=n;
                }
                else after[Slot(n.P)]??=n;
            }
            for(int i=0;i<512;i++)
            {
                if(before[i]==after[i])continue;
                before[i]=after[i];Dirty[i]=true;
                if(i%8!=0)Dirty[i-1]=true;
                if(i%8!=7)Dirty[i+1]=true;
                if(i/8%8!=0)Dirty[i-8]=true;
                if(i/8%8!=7)Dirty[i+8]=true;
                if(i>=64)Dirty[i-64]=true;
                if(i<448)Dirty[i+64]=true;
            }
        }
    }

    int Reconnect()
    {
        Derived=0;
        if(repair is {} map)
        {
            map.Compare(leaves);
            (edges,map.Spare)=(map.Spare,edges);
        }
        else codes=new ushort[leaves.Count];
        edges.Clear();
        int constructed=0;
        for(int start=0,end;start<leaves.Count;start=end)
        {
            int id=Slot(leaves[start].P);
            end=start+1;
            while(end<leaves.Count&&Slot(leaves[end].P)==id)end++;
            int first=edges.Count;
            if(repair is {} reuse&&!reuse.Dirty[id]&&leaves[start].H!=16)
            {
                var part=reuse.Ranges[id];
                for(int j=part.Start;j<part.Start+part.Count;j++)
                {
                    var f=reuse.Spare[j];edges.Add(f);
                    InteriorArea+=f.Area;
                    if(f.Up)f.A.Roof=false;
                }
            }
            else for(int i=start;i<end;i++)
            {
                var a=leaves[i];
                for(int axis=0;axis<3;axis++)
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int shift=axis*4+(sign>0?2:0);
                    var target=a.P.Shift(axis,sign<0?-1:a.Size(axis));
                    if(codes!=null&&a.H<=4&&target.Align(4)==a.P.Align(4))
                    {
                        if(sign<0)continue;
                        // DFS order is x, then y, then z. Slabs have only a y successor.
                        codes[i]|=(ushort)(2<<shift);
                        InteriorArea+=a.FaceArea(axis);Derived++;
                        if(axis==1)a.Roof=false;
                        continue;
                    }
                    NeighborSearches++;
                    var b=Find(target);
                    double area=a.FaceArea(axis);
                    if(b==null||b.Solid||b.FaceArea(axis)<area||b.FaceArea(axis)==area&&sign<0)continue;
                    if(codes!=null)codes[i]|=(ushort)(1<<shift);
                    var low=sign<0?b:a;var high=sign<0?a:b;
                    edges.Add(new(low,high,area,(a.Size(axis)+b.Size(axis))/8d,axis==1));
                    constructed++;InteriorArea+=area;
                    if(axis==1)low.Roof=false;
                }
            }
            if(repair!=null)repair.Ranges[id]=new(first,edges.Count-first);
        }
        repair?.Spare.Clear();
        return constructed;
    }

    IEnumerable<Face> EnumerateFaces()
    {
        if(codes==null){foreach(var f in edges)yield return f;yield break;}
        int j=0;
        for(int i=0;i<leaves.Count;i++)
        {
            var a=leaves[i];
            for(int code=codes[i],shift=0;code!=0;code>>=2,shift++)
            {
                if((code&3)==1)yield return edges[j++];
                else if((code&3)==2)
                {
                    int axis=shift/2;
                    var b=leaves[i+(a.Slab?1:1<<(2*axis))];
                    yield return new(a,b,a.FaceArea(axis),a.Size(axis)*.25,axis==1);
                }
            }
        }
    }

    // Inspection only. Call immediately after the edit while the owner is stable.
    internal IEnumerable<Site> ReconstructionOwners()
    {
        foreach(var n in leaves)
            if(repair==null||repair.Dirty[Slot(n.P)]||n.H==16)yield return n.P;
    }

    internal IEnumerable<(Site A,Site B,double Area,double Distance,bool Up)> OrderedContacts()
    {
        foreach(var f in EnumerateFaces())yield return(f.A.P,f.B.P,f.Area,f.Distance,f.Up);
    }
}
