namespace ThroughFlow;

record Case(string Name, int Rooms, int Planes=4, int Width=4, int Height=4,
    double H=.5, double Speed=.5, int Aperture=0, int Ports=1,
    int Force=0, int Views=0, string Routes="", int Steps=0)
{
    public const double Dt=.2;
    public const int Formation=128;
    public int Duration=>Steps>0 ? Steps : (int)Math.Ceiling(3*Rooms*Planes*H/Speed/Dt)+100;
    public double Head=>Speed*H*(Routes=="" ? Rooms*Planes : 16);
    public int Stage(int tick)=>Routes=="loop" ? Math.Max(0,tick/60) : 0;

    public static readonly Case[] All=[
        .. new[]{2,4,8,16,32}.Select(n=>new Case($"line{n}",n)),
        new("hall",4,Speed:.25,Steps:1200),
        .. new[]{"parallel","lengths","restricted","lower","loop"}.Select(r=>
            new Case(r,5,Speed:r=="lower"?.125:.25,Routes:r,Steps:r=="loop"?300:1200)),
        .. new[]{1,2,4,8,16}.Select(n=>new Case($"gap{n}",2,Speed:.125,Aperture:n,Steps:600)),
        new("spot",8,Force:1), new("patch",8,Force:8),
        new("one",1,64), new("four",4,16), new("ports",16,Ports:4),
        new("wide",4,Width:8), new("shortWide",4,Planes:2,Width:8,Steps:340),
        new("fine",4,8,8,8,.25),
        new("points",16,Views:1), new("copies",16,Views:2)
    ];

    public Room[] Layout()
    {
        int count=0;
        Room Add(int x,int y)
        {
            var room=new Room(count,x,y,Height);
            count+=room.Size;
            return room;
        }
        if(Routes=="")return Enumerable.Range(0,Rooms).Select(_=>Add(Planes,Width)).ToArray();
        bool equal=Routes=="parallel";
        return [Add(4,4),Add(equal?8:4,1),Add(8,1),Add(equal?8:12,2),Add(4,4)];
    }
}

sealed class Room(int start,int planes,int width,int height)
{
    public readonly int Start=start, X=planes, Y=width, Plane=width*height;
    public readonly double[] Pressure=new double[planes*width*height], Dye=new double[planes*width*height];
    public int Size=>Dye.Length;
    public int End=>Start+Size;
    public double Net, Exchange, Stock;
}

readonly record struct Face(int A,int B,int Axis,int Port,int Patch)
{
    public bool Boundary=>A<0||B<0;
    public int W=>Boundary?2:1;
}

readonly record struct Port(int From,int To,int First,int Count);
sealed partial class World
{
    public readonly Case C;
    public readonly Room[] Rooms;
    public Face[] Faces=[];
    public Port[] Links=[];
    public double[] U=[];
    public int Stage=-1;
    public double Left,Right;
    public readonly int N;
    public readonly double Area,Volume;

    public World(Case c)
    {
        C=c;
        Rooms=c.Layout();
        N=Rooms[^1].End;
        Area=c.H*c.H;
        Volume=Area*c.H;
        Init();
        Configure(0);
    }

    // Each portal owns one contiguous group of normal faces. An upstream
    // face always precedes its transverse neighbours even across owner cuts.
    public void Configure(int stage)
    {
        if(stage==Stage)return;
        Stage=stage;
        (Left,Right)=stage>=3?(0d,C.Head):(C.Head,0d);
        var links=new List<Port>();
        var openings=new Dictionary<int,(int B,int Link)>();
        void Join(int from,int to,int source,int target,int count)
        {
            var r=Rooms[from];
            int first=r.End-r.Plane+source;
            for(int j=0;j<count;j++)openings.Add(first+j,(Rooms[to].Start+target+j,links.Count));
            links.Add(new(from,to,first,count));
        }
        if(C.Routes=="")
        {
            int count=C.Aperture==0?Rooms[0].Plane:C.Aperture;
            if(count%C.Ports!=0)throw new InvalidDataException();
            for(int i=1;i<Rooms.Length;i++)
            for(int j=0;j<C.Ports;j++)
                Join(i-1,i,j*count/C.Ports,j*count/C.Ports,count/C.Ports);
        }
        else
        {
            int slot=0;
            for(int i=1;i<=3;i++)
            {
                int size=Rooms[i].Plane;
                int open=size;
                if(i==1)
                {
                    if(C.Routes is "restricted" or "lower" || stage==1)open=1;
                    if(stage is 2 or 3)open=0;
                }
                Join(0,i,slot,0,open);
                Join(i,4,0,slot,size);
                slot+=size;
            }
        }
        Links=links.ToArray();
        List<Face> edges=[];
        for(int j=0;j<Rooms[0].Plane;j++)edges.Add(new(-1,j,0,-1,0));
        for(int k=0;k<Rooms.Length;k++)
        {
            Room r=Rooms[k];
            for(int i=r.Start;i<r.End;i++)
            {
                int lane=(i-r.Start)%r.Plane;
                if(i+r.Plane<r.End)
                {
                    int patch=k==2 && (i-r.Start)/r.Plane==1 && lane<C.Force?1:0;
                    edges.Add(new(i,i+r.Plane,0,-1,patch));
                }
                else if(k==Rooms.Length-1)edges.Add(new(i,-2,0,-1,0));
                else if(openings.TryGetValue(i,out var next))edges.Add(new(i,next.B,0,next.Link,0));
                if(lane+C.Height<r.Plane)edges.Add(new(i,i+C.Height,1,-1,0));
                if((lane+1)%C.Height!=0)edges.Add(new(i,i+1,2,-1,0));
            }
        }
        var prior=Faces;
        var old=U;
        Faces=edges.ToArray();
        U=new double[Faces.Length];
        if(prior.Length>0)
        {
            var keep=new Dictionary<Face,double>();
            for(int j=0;j<prior.Length;j++)keep.Add(prior[j],old[j]);
            for(int j=0;j<Faces.Length;j++)U[j]=keep.GetValueOrDefault(Faces[j]);
        }
        Array.Clear(diag);
        foreach(var f in Faces)
        {
            if(f.A>=0)diag[f.A]+=f.W;
            if(f.B>=0)diag[f.B]+=f.W;
        }
    }
}
