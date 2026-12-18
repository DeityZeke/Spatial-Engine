namespace Detail;

// Enumerate actual physical support only for explicit inspection outside timing.
public sealed partial class View
{
    public IEnumerable<(GridPoint Tick,int Depth,bool Page)> Physical(){
        if(Detail==null)yield break;
        foreach(var (root,r) in Detail){
            if(r.Flat!=null){
                var p=Scale(root,14);
                foreach(var f in r.Flat)yield return (Add(p,f.X,f.Y,f.Z),f.Depth,false);
                continue;
            }
            foreach(var (id,g) in r.Groups){
                var cell=Origin(root,id);
                if(g.Data is ulong[]){
                    foreach(var (k,value) in g.All())yield return (At(cell,k),Depth(k),false);
                    continue;
                }
                var keys=g.Data is Page[] a?a.Select(x=>x.Prefix):((Bytes[])g.Data).Select(x=>x.Prefix);
                foreach(var key in keys){
                    // Depth 5 uses the half-width subset inside the owning metre.
                    uint path=Math.Max(key,1u);
                    yield return (At(cell,path),Depth(path),true);
                }
            }
        }
    }
}
