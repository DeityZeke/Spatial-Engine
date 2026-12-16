using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Numerics;

internal static partial class Program
{
    // Unlike the cut case below the expiring lane stays open. Only a
    // transfer across the face can renew its window on this exact plane.
    static void RenewalChecks()
    {
        foreach(int d in new[]{3,16})
        {
            var s=new WindScene(new(-1,0,2,1,48));
            s.Put(-1,0,1,true);
            s.Put(0,0,d+1,true);
            s.Publish();
            SweepWork? oracle=null;
            foreach(var mode in Candidates.Prepend(WindowMode.FXA))
            {
                s.Bind(Profile(d,filter:ScalarFilter.FXA) with{Audit=true,Windows=mode});
                var work=s.Last!;
                oracle??=work;
                Exact(oracle,work);
                var e=work.Events.Single(e=>e.Kind=="recovery" && e.Cell==new SpatialLab.GridPoint(-1,0,d+2));
                Check(e.Before==.875 && e.Steps==d && e.After==.875+.125/d && work.Expired>0,"recipient renewed at expiry");
                Console.WriteLine($"{mode} E{d} at k={d+2} mixed={e.Before:R} restored={e.After:R} remaining={e.Steps}");
            }
        }
        Console.WriteLine($"PASS simultaneous expiry {checks} checks");
    }

    static void WindowChecks()
    {
        FilterChecks();
        static bool Bits(float a,float b)=>BitConverter.SingleToInt32Bits(a)==BitConverter.SingleToInt32Bits(b);
        void Compare(WindScene s,int d,bool restricted)
        {
            var opt=Profile(d,restricted,ScalarFilter.FXA) with{Audit=true};
            var original=s.Bind(opt);
            var w=s.Last!;
            foreach(var f in Candidates)
            {
                var next=s.Bind(opt with{Windows=f});
                Exact(w,s.Last!);
                var b=s.Box;
                for(int k=0;k<b.Length;k++) for(int y=0;y<b.Height;y++) for(int x=0;x<b.Width;x++)
                {
                    var p=b.World(new(b.X+x+.5f,b.Y+y+.5f,k+.5f));
                    var a=original.Sample(p);
                    var r=next.Sample(p);
                    Check(a.State==r.State && Bits(a.Velocity.X,r.Velocity.X) &&
                        Bits(a.Velocity.Y,r.Velocity.Y) && Bits(a.Velocity.Z,r.Velocity.Z),"sample bits");
                }
            }
        }
        for(int i=0;i<71;i++)
        {
            var s=Adverse(i);
            Compare(s,16,i%3==0);
            Compare(s,3,i%3==0);
        }
        foreach(int d in new[]{3,16})
        {
            // The left lane becomes solid at expiry as the right one opens.
            // The roof also changes sky cover.
            WindScene narrow=new(new(-1,0,3,4,48));
            narrow.Put(-1,0,1,true);
            narrow.Put(0,0,1+d,true);
            narrow.Put(-1,0,2+d,true);
            for(int k=d;k<d+4;k++) narrow.Put(0,3,k,true);
            narrow.Publish();
            Compare(narrow,d,false);
            foreach(var f in Candidates)
            {
                var opt=Profile(d,filter:ScalarFilter.FXA);
                var wall=WindScene.Wall(length:48);
                var candidate=opt with{Windows=f};
                for(int j=0;j<4;j++)
                {
                    var old=wall.Bind(candidate);
                    Check(old==wall.Bind(candidate),"reuse");
                    var p=new Vector3(.5f,.5f,8.5f);
                    var before=old.Sample(p);
                    if(j<2 && f==WindowMode.C)
                        foreach(bool smooth in new[]{true,false})
                            Check(Motion(wall,opt,smooth).Equals(Motion(wall,candidate,smooth)),"particle replay");
                    wall.Toggle();
                    Compare(wall,d,false);
                    Check(old.Sample(p)==before && (wall.Bind(candidate).Sample(p).State==AirState.Solid)==wall.Closed,"snapshot");
                }
                var room=WindScene.Wall(wall:-1);
                for(int k=7;k<=9;k++) for(int y=-1;y<=1;y++) for(int x=-1;x<=1;x++)
                    if(x!=0 || y!=0 || k!=8) room.Put(x,y,k,true);
                room.Publish();
                Compare(room,d,false);
                var held=room.Bind(candidate);
                room.World.StageRegion(room.World.Lattice.ResolveFinest(new(0,0,4),4),SpatialLab.OccupancyAuthority.Unavailable);
                room.Publish();
                Check(!room.Bind(candidate).Resolved && held.Sample(new(.5f,.5f,8.5f)).State==AirState.Still,"sealed and withdrawn");
            }
        }
        Console.WriteLine($"PASS F2 {checks} checks");
    }
}
