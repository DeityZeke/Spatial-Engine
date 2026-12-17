namespace Micro;

public readonly record struct Sample(PointOccupancy Value,int SourceDepth);

public sealed partial class Writer
{
    // Replacement removes all enclosed edits. Edges are dyadic, so overlap implies nesting.
    public void Replace(CellAddress address,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        var box=Addressing.Grid.GetFinestBounds(address);
        var p=box.Min;
        var cell=new GridPoint(p.X>>10,p.Y>>10,p.Z>>10);
        int n=1<<(14-address.Depth);
        if(n==16384){FillRegion(cell,state);return;}
        if(n>=1024){
            int side=n>>10;
            for(int z=0;z<side;z++)for(int y=0;y<side;y++)for(int x=0;x<side;x++)
                Set(new(cell.X+x,cell.Y+y,cell.Z+z),state);
            return;
        }
        var patch=Change(Addressing.Region(cell));
        var d=new Fine((int)p.X&16383,(int)p.Y&16383,(int)p.Z&16383,n,state);
        patch.Replace(d,Addressing.Index(cell));
    }
    private sealed partial class Patch
    {
        internal void Replace(Fine d,int id)
        {
            var extra=new List<Fine>(Basis.Extra??[]);
            while(true)
            {
                var value=Bits==null?Basis.Base(id):
                    ((Gaps?[id>>6]??0)&(1UL<<id))!=0?Nonresident:
                    (Bits[id>>6]&(1UL<<id))!=0?Occupied:Empty;
                int best=1024;
                for(int i=extra.Count-1;i>=0;i--){
                    var a=extra[i];
                    if(a.Edge<=d.Edge&&d.Contains(a.X,a.Y,a.Z))extra.RemoveAt(i);
                    else if(a.Edge<best&&a.Contains(d.X,d.Y,d.Z)){best=a.Edge;value=a.State;}
                }
                if(d.State==value)break;
                extra.Add(d);
                int edge=2*d.Edge;
                Fine parent=new(d.X&-edge,d.Y&-edge,d.Z&-edge,edge,d.State);
                int matching=0;
                foreach(var a in extra)
                    if(a.Edge<edge&&parent.Contains(a.X,a.Y,a.Z)){
                        if(a.Edge!=d.Edge||a.State!=d.State){matching=-1;break;}
                        matching++;
                    }
                if(matching!=8)break;
                if(edge==1024){
                    extra.RemoveAll(a=>parent.Contains(a.X,a.Y,a.Z));
                    Set(id,d.State);
                    break;
                }
                d=parent;
            }
            Basis=Basis with {Extra=extra.Count==0?null:extra.ToArray()};
        }
    }
}

public sealed partial class View
{
    public Sample At(GridPoint tick)
    {
        var cell=new GridPoint(tick.X>>10,tick.Y>>10,tick.Z>>10);
        var t=Find(Addressing.Region(cell));
        return Value(t,(int)tick.X&16383,(int)tick.Y&16383,(int)tick.Z&16383);
    }
    private static Sample Value(Tile t,int x,int y,int z)
    {
        int edge=1024;
        var state=t.Base(Addressing.Index(new(x>>10,y>>10,z>>10)));
        if(t.Extra!=null)foreach(var a in t.Extra)
            if(a.Edge<edge&&a.Contains(x,y,z)){edge=a.Edge;state=a.State;}
        return new(state,edge<1024?14-BitOperations.Log2((uint)edge):t.N==0&&t.Unknown==null?0:4);
    }
    public RegionResult Logical(CellAddress address)
    {
        var p=Addressing.Grid.GetFinestBounds(address).Min;
        var cell=new GridPoint(p.X>>10,p.Y>>10,p.Z>>10);
        var t=Find(Addressing.Region(cell));
        if(t.Extra==null&&address.Depth<=4)return Classify(cell,16>>address.Depth);
        int flags=Evidence(t,(int)p.X&16383,(int)p.Y&16383,(int)p.Z&16383,1<<(14-address.Depth));
        return (flags&4)!=0?new(RegionOccupancy.Unresolved,QueryStop.Nonresident):
            new(flags==1?RegionOccupancy.Empty:flags==2?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
    }
    private static int Evidence(Tile t,int x,int y,int z,int edge)
    {
        var box=new Fine(x,y,z,edge,Empty);
        bool split=edge>1024;
        if(!split&&t.Extra!=null)foreach(var a in t.Extra)
            if(a.Edge<edge&&box.Contains(a.X,a.Y,a.Z)){split=true;break;}
        if(!split)return 1<<(int)Value(t,x,y,z).Value;
        int result=0,h=edge/2;
        for(int i=0;i<8;i++){
            result|=Evidence(t,x+(i&1)*h,y+((i>>1)&1)*h,z+(i>>2)*h,h);
            if((result&4)!=0)break;
        }
        return result;
    }
}
