using Spatial.Next;

// Root coordinates, inclusive here. Only Bounds converts to public cell coordinates.
struct Axis
{
    public long Min,Max;
    public int Low,High;
    public readonly bool Lost=>Low==0||High==0;
    public void Add(long x,bool first){
        if(first||x<Min){Min=x;Low=1;}else if(x==Min)Low=checked(Low+1);
        if(first||x>Max){Max=x;High=1;}else if(x==Max)High=checked(High+1);
    }
    public void Drop(long x){
        if(x==Min&&--Low<0)throw new InvalidDataException();
        if(x==Max&&--High<0)throw new InvalidDataException();
    }
    public int Repair(Dictionary<long,int> keys){
        if(!Lost)return 0;
        Min=long.MaxValue;Max=long.MinValue;
        foreach(var (x,n) in keys){
            if(x<Min){Min=x;Low=n;}
            if(x>Max){Max=x;High=n;}
        }
        return keys.Count;
    }
}
struct Faces
{
    public Axis X,Y,Z;
    public int Count;
    public readonly GridBounds? Bounds=>Count==0?null:new(new(X.Min*16,Y.Min*16,Z.Min*16),new((X.Max+1)*16,(Y.Max+1)*16,(Z.Max+1)*16));
    public readonly bool Lost=>Count>0&&(X.Lost||Y.Lost||Z.Lost);
    public void Add(GridPoint p){
        bool first=Count==0;
        Count=checked(Count+1);
        X.Add(p.X,first);Y.Add(p.Y,first);Z.Add(p.Z,first);
    }
    public void Drop(GridPoint p){
        if(Count<=0)throw new InvalidDataException();
        X.Drop(p.X);Y.Drop(p.Y);Z.Drop(p.Z);
        if(--Count==0)this=default;
    }
    public readonly string Supports=>$"{X.Low} {X.High} {Y.Low} {Y.High} {Z.Low} {Z.High}";
}
sealed class Maps
{
    internal readonly Dictionary<long,int> X=new(),Y=new(),Z=new();
    static void Change(Dictionary<long,int> a,long x,int sign){
        int next=checked(a.GetValueOrDefault(x)+sign);
        if(next<0)throw new InvalidDataException();
        if(next==0)a.Remove(x);else a[x]=next;
    }
    public void Apply(GridPoint p,int sign){Change(X,p.X,sign);Change(Y,p.Y,sign);Change(Z,p.Z,sign);}
    public int Repair(ref Faces f)=>f.Count==0?0:f.X.Repair(X)+f.Y.Repair(Y)+f.Z.Repair(Z);
    public int Capacity=>X.Capacity+Y.Capacity+Z.Capacity;
    public int Unique=>X.Count+Y.Count+Z.Count;
    static void Trim(Dictionary<long,int> a){
        if(a.Capacity>64&&a.Capacity/4>a.Count)a.TrimExcess();
    }
    public void Trim(){Trim(X);Trim(Y);Trim(Z);}
}
