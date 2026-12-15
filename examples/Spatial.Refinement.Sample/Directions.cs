using SpatialLab;
using SpatialLab.Refinement;

internal static partial class Program
{
    static void Directions()
    {
        List<object> masks=[], rays=[];
        foreach(int n in new[]{2,4,8,16})
        for(int i=-1;i<=1;i++) for(int j=-1;j<=1;j++) for(int k=-1;k<=1;k++)
        {
            Direction d=new(i,j,k);
            int a=d.Axes;
            if(a==0) continue;
            int unique=0,physical=0,shared=0,corners=0;
            var m=Entry.For(d);
            ulong[] components=[m.X,m.Y,m.Z];
            for(int x=0;x<n;x++) for(int y=0;y<n;y++) for(int z=0;z<n;z++)
            {
                int[] p=[x,y,z];
                int faces=0;
                for(int axis=0;axis<3;axis++)
                {
                    int previous=p[axis]-d.At(axis);
                    bool incoming=previous<0 || previous>=n;
                    if(incoming) faces++;
                    if(n!=4) continue;
                    ulong bit=1UL<<Entry.Index(x,y,z);
                    Check(((components[axis]&bit)!=0)==incoming,"face membership");
                    if(!incoming) continue;
                    var start=new GridPoint(axis==0?(i>0?0:8):2*x+1,axis==1?(j>0?0:8):2*y+1,
                        axis==2?(k>0?0:8):2*z+1);
                    var hit=Entry.Trace(start,d);
                    long T(long q,int sign)=>sign==0?long.MaxValue:sign>0?8-q:q;
                    long dt=Math.Min(T(start.X,i),Math.Min(T(start.Y,j),T(start.Z,k)));
                    GridPoint exit=new(start.X+dt*i,start.Y+dt*j,start.Z+dt*k);
                    Check(!hit.Blocked && hit.Exit==exit && Entry.Trace(exit,d.Reverse).Exit==start,"exact exit");
                    Check(Entry.Trace(start,d,bit).Blocked,"entry blocker");
                    rays.Add(new{d.Compass,axis,start,exit,hit.Visited});
                }
                if(faces>0) unique++;
                physical+=faces;
                if(faces>1) shared++;
                if(faces==3) corners++;
            }
            int expected=n*n*n-(int)(Math.Pow(n-1,a)*Math.Pow(n,3-a));
            Check(unique==expected && physical==a*n*n && physical-shared-corners==unique,"entry formula");
            if(n==4)
            {
                Check(m.Cells==unique && m.Patches==physical && Math.Abs(m.Projection-16*Math.Sqrt(a))<1e-12,"projection");
                var rev=Entry.For(d.Reverse);
                for(int b=0;b<64;b++) Check(((rev.Union>>(63-b))&1)==((m.Union>>b)&1),"reversal");
                var corner=new GridPoint(i<0?8:0,j<0?8:0,k<0?8:0);
                var end=Entry.Trace(corner,d);
                Check(end.Visited==4 && Entry.Trace(end.Exit,d.Reverse).Exit==corner,"edge tie");
                if(a>1)
                {
                    int axis=i!=0?0:1;
                    int u=(i<0?3:0)+(axis==0?i:0),v=(j<0?3:0)+(axis==1?j:0);
                    var guard=Entry.Trace(corner,d,1UL<<Entry.Index(u,v,k<0?3:0));
                    Check(guard.Blocked && guard.Visited==1,"corner guard");
                }
            }
            masks.Add(new{n,d.Compass,i,j,k,unique,expected,physical,shared,corners,
                x=n==4?m.X.ToString("X16"):null,y=n==4?m.Y.ToString("X16"):null,z=n==4?m.Z.ToString("X16"):null,
                union=n==4?m.Union.ToString("X16"):null,projected=physical/Math.Sqrt(a)});
        }
        // SE from west. At x=1, z=[.5,2) shifts to [1.5,3). Clip to unit children.
        var clips=Enumerable.Range(0,4).Select(z=>Math.Max(0,Math.Min(6,2*z+2)-Math.Max(3,2*z))).ToArray();
        Check(clips.SequenceEqual(new[]{0,1,2,0}) && clips.Sum()==3,"partial face clipping");
        Save("directions",new{masks,rays,clips});
    }
}
