using static System.BitConverter;

public static partial class Work
{
    static (OccupancyView,OccupancyView) Geometry()
    {
        var writer=new OccupancyWorld(new(4,4,4,4));
        writer.StageCell(new(7,7,7),true);
        var first=writer.Publish();
        writer.StageCell(new(1,1,1),true);
        return (first,writer.Publish());
    }
    static RoomHeat Room(OccupancyView view,int edge=32)=>
        new(4,default,new(edge,edge,edge),view,finest:4,start:23);

    static long Replay((OccupancyView a,OccupancyView b) views,bool audit=false)
    {
        var h=Room(views.a);
        h.Heater(1,new(5,5,5),80);
        h.Advance(.125);
        h.Replace(views.b);
        h.Advance(.125);
        h.Remove(1);
        h.Replace(views.a);
        h.Advance(.125);
        if(audit)
        {
            h.VerifyConnections();
            Check(h.Energy==1542000 && h.Count==134 && h.Input==20 && h.Exported==3020 && h.Residual==0,"thermal replay");
            Console.WriteLine($"Restored {h.Count} {h.Energy:R} J {h.Input:R} in {h.Exported:R} out {h.Steps} steps {h.Classes} classes {h.Reads} points");
        }
        return h.Count;
    }

    // Preserve the 1C Tape.Shop order, including the cancelling edit.
    static (GridPoint,bool)[][] Shop()
    {
        List<(GridPoint,bool)> shell=[];
        for(int i=0;i<27;i++)
        for(int j=0;j<64;j++)
        {
            int x=i%3*4+j%4,y=i/3%3*4+j/4%4,z=i/9*4+j/16;
            if(y is 0 or 11 || x is 0 or 11 || z==0 && !(x==3 && y is 1 or 2) || z==11 && !(x==5 && y==3))
                shell.Add((new(x,y,z),true));
        }
        GridPoint d=new(3,1,0),t=new(3,2,0),p=new(5,4,4),q=new(5,5,4),w=new(5,3,11);
        return [shell.ToArray(),[(d,true),(t,true)],[(p,true),(q,true)],[(d,false),(t,false)],
            [(p,false),(q,false)],[(d,true),(d,false)],[(w,true)],[(d,true),(t,true)],[(d,false),(t,false),(w,false)]];
    }

    static long Workshop((GridPoint,bool)[][] tape,bool audit=false)
    {
        var writer=new OccupancyWorld(new(4,4,4,4));
        OccupancyView Edit(int i)
        {
            foreach(var (cell,state) in tape[i])writer.StageCell(cell,state);
            return writer.Publish();
        }
        var h=Room(Edit(0),48);
        h.Heater(1,new(5,5,5),80);
        long samples=0;
        for(int i=0;i<10;i++)
        {
            if(i<8)h.Replace(Edit(i+1));
            if(i==3)h.Heater(1,new(9,5,5),80);
            if(i==6)h.Remove(1);
            h.Advance(.125);
            samples+=DoubleToInt64Bits(h.Publish().Sample(default));
        }
        if(audit)
        {
            h.VerifyConnections();
            Check(h.Count==1728 && h.Contacts==4752 && h.Classes==243 && h.Reads==0 && Math.Abs(h.Residual)<=h.Tolerance,"workshop");
            Console.WriteLine($"Workshop {h.Count} {h.Contacts} contacts {h.Classes} classes {h.Reads} points {h.Energy:R} J {h.Residual:R} residual");
        }
        return samples+h.Count+h.Steps;
    }

    static long Smoke(OccupancyView change,bool audit=false)
    {
        var f=new SmokeField(SmokeMode.Adaptive);
        f.Set(1,new(-2,3,0),1);
        f.Advance(.125);
        var first=f.Publish();
        f.Replace(change);
        f.Advance(.125);
        f.Remove(1);
        f.Advance(.25);
        var current=f.Publish();
        if(audit)
        {
            Check(Math.Abs(current.Ledger.Residual)<1e-8 && Math.Abs(first.RoomQuantity-.125)<1e-8,"smoke balance");
            Console.WriteLine($"Smoke held {first.RoomQuantity:R} current {current.RoomQuantity:R} {current.Ledger} records {f.Records} steps {f.Steps}");
        }
        return DoubleToInt64Bits(first.RoomQuantity)+DoubleToInt64Bits(current.RoomQuantity)+f.Records;
    }

    static void Consumers(Dictionary<string,Func<long>> ops,bool audit)
    {
        var views=Geometry();
        var tape=Shop();
        var points=Enumerable.Range(-32,64).Select(i=>new RoomPoint(i,-i,i+3)).ToArray();
        var sites=points.Select(p=>new Site(p.X,p.Y,p.Z)).ToArray();
        ops["Quarter.64"]=()=>
        {
            long sum=0;
            for(int i=0;i<64;i++)
            {
                var p=points[i].Shift(i%3,1);
                sum+=p.Index(p.Block(16),4)+sites[i].Shift(i%3,-1).Align(16).X;
            }
            return sum;
        };
        ops["Heat.init"]=()=>Room(views.Item1).Count;
        ops["Heat.edit"]=()=>
        {
            var h=Room(views.Item1);
            h.Replace(views.Item2);
            return h.Count;
        };
        ops["Heat.advance"]=()=>
        {
            var h=Room(views.Item1);
            h.Heater(1,new(5,5,5),80);
            h.Advance(.125);
            return h.Steps;
        };
        ops["Heat.views"]=()=>Replay(views);
        ops["Heat.writers"]=()=>Replay(Geometry());
        ops["Heat.workshop"]=()=>Workshop(tape);
        ops["Smoke.init"]=()=>new SmokeField(SmokeMode.Adaptive).Records;
        ops["Smoke.cycle"]=()=>Smoke(views.Item2);
        if(audit)
        {
            Replay(views,true); Workshop(tape,true); Smoke(views.Item2,true);
        }
    }
}
