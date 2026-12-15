namespace SpatialLab.Refinement;

internal readonly record struct Box(int U,int V,int K,int Side=1,bool Missing=false);

internal sealed class Scenario
{
    public readonly Corridor Space;
    public readonly OccupancyWorld World;
    public readonly List<Box> Shapes=[];
    public Scenario(int bits,int blocks=2,int axis=3)
    {
        Space=new(bits,blocks,axis);
        World=new(new DomainLattice(bits,4,4,4));
    }
    public void Edit(Box shape,bool add=true)
    {
        var (u,v,k,s,missing)=shape;
        if(u<0 || v<0 || (long)u+s>Space.N || (long)v+s>Space.N || k<0 || (long)k+s>(long)Space.N*Space.Blocks ||
           s<1 || missing && (s!=4 || ((u|v|k)&3)!=0)) throw new ArgumentOutOfRangeException(nameof(shape));
        if(missing)
            World.StageRegion(World.Lattice.ResolveFinest(Space.Cell(u,v,k),Space.Bits-2),
                add?OccupancyAuthority.Unavailable:OccupancyAuthority.Empty);
        else
            for(int z=0;z<s;z++) for(int y=0;y<s;y++) for(int x=0;x<s;x++)
                World.StageCell(Space.Cell(u+x,v+y,(long)k+z),add);
        if(add) Shapes.Add(shape); else Shapes.Remove(shape);
    }

    public static Scenario Make(string name,int bits=6,int blocks=2,int axis=3)
    {
        var scene=new Scenario(bits,blocks,axis);
        int n=scene.Space.N;
        void Point(int u,int v,int z=0) => scene.Edit(new(u,v,n+z));
        switch(name)
        {
            case "empty": break;
            case "single": Point(n/3,n/3); break;
            case "second": Point(1,1); Point(5,3); break;
            case "staged": Point(1,1); Point(5,1); Point(1,2); Point(37,1); break;
            case "cluster":
            case "scatter":
                int stride=name=="cluster"?16:48;
                foreach(int u in new[]{0,stride}) foreach(int v in new[]{0,stride})
                    Point(u+(u==0?15:0),v+(v==0?15:0));
                break;
            case "siblings":
                for(int i=0;i<16;i++) Point((i%4)*16+2,(i/4)*16+2);
                break;
            case "broad":
                for(int i=0;i<16;i+=2) scene.Edit(new(i%4*n/4,i/4*n/4,n,n/4));
                break;
            case "child": scene.Edit(new(0,0,n,n/4)); break;
            case "partial":
            case "wall":
            case "hole":
                for(int y=0;y<n;y++) for(int x=0;x<n;x++)
                    if(name=="wall" || name=="hole" && (x!=n/2 || y!=n/2) || name=="partial" && x<n/2)
                        Point(x,y);
                break;
            case "hidden": Point(1,1);Point(1,1,1); Point(1,1,n-1); break;
            case "behind": scene.Edit(new(0,0,n,n)); scene.Edit(new(2,3,n*2)); break;
            case "unknown": scene.Edit(new(0,0,n,4,true)); Point(8,8); break;
            default: throw new ArgumentException(name);
        }
        scene.World.Publish();
        return scene;
    }
}
