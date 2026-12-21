using System.Reflection;

static partial class Checks
{
    delegate int ChildIndex(ref Site p,Site origin,int width);
    static void Quarter(BinaryWriter log)
    {
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var index=typeof(Site).GetMethod("Offset",flags)!.CreateDelegate<ChildIndex>();
        var meter=typeof(Site).GetProperty("Meter",flags)!.GetMethod!;
        var child=typeof(SmokeField).GetMethod("Child",BindingFlags.NonPublic|BindingFlags.Static)!
            .CreateDelegate<Func<Site,int,int,Site>>();
        int count=0;
        void Test(int x,int y,int z,int h)
        {
            count++;
            var p=new RoomPoint(x,y,z);
            var s=new Site(x,y,z);
            int Floor(int i)=>(int)(Math.Floor((double)i/h)*h);
            RoomPoint expected=new(Floor(x),Floor(y),Floor(z));
            Site e=new(expected.X,expected.Y,expected.Z);
            Require(p.Block(h)==expected && s.Align(h)==e,"signed floor");
            log.Write(e.X);log.Write(e.Y);log.Write(e.Z);
            foreach(int a in new[]{-1,0,1,2,3})
            foreach(int d in new[]{-1,1})
            {
                long u=(long)x+(a==0?d:0),v=(long)y+(a==1?d:0),w=(long)z+(a is not (0 or 1)?d:0);
                Require(p.Shift(a,d)==new RoomPoint((int)u,(int)v,(int)w),"thermal shift");
                bool Fits(long i)=>i is >=int.MinValue and <=int.MaxValue;
                bool fits=Fits(u)&&Fits(v)&&Fits(w);
                try
                {
                    var moved=s.Shift(a,d);
                    Require(fits && moved==new Site((int)u,(int)v,(int)w),"smoke shift");
                }
                catch(OverflowException) when(!fits){}
            }
        }
        foreach(int h in new[]{1,2,4,8,16,32,256,1<<30})
        {
            for(int x=-12;x<=12;x++)for(int y=-12;y<=12;y++)for(int z=-12;z<=12;z++)Test(x,y,z,h);
            Test(int.MinValue,int.MaxValue,-1,h);
        }
        var random=new Random(57123);
        int Draw()=>(int)random.NextInt64(int.MinValue,1L+int.MaxValue);
        for(int i=0;i<20000;i++) Test(Draw(),Draw(),Draw(),1<<random.Next(31));
        foreach(int h in new[]{1,2,4,16})
        foreach(int o in new[]{int.MinValue,-64,0,64,int.MaxValue-63})
        {
            Site start=new(o,o,o);
            RoomPoint origin=new(o,o,o);
            for(int i=0;i<64;i++)
            {
                int x=(i&3)*h,y=((i>>2)&3)*h,z=(i>>4)*h;
                var point=child(start,i,h);
                Require(point==new Site(o+x,o+y,o+z),"smoke child");
                foreach(int k in new[]{0,h-1})
                {
                    Site end=new(o+x+k,o+y+k,o+z+k);
                    Require(index(ref end,start,h)==i && origin.Offset(x+k,y+k,z+k).Index(origin,h)==i,"child");
                    log.Write(i);
                }
            }
        }
        for(int i=-33;i<=33;i++)
        {
            var m=(GridPoint)meter.Invoke(new Site(i,i,i),null)!;
            Require(m.X==Math.Floor(i/4d) && (i%4!=0 || m.X==i/4),"metre");
        }
        Site negative=new(-1,0,0);
        RoomPoint tick=new(-1,0,0);
        foreach(int h in new[]{0,-2,3})
        {
            Require(negative.Align(h).X==(-1 & -h) && tick.Block(h).X==(-1 & -h),"raw mask");
            if(h!=0)Require(index(ref negative,default,h)==0 && tick.Index(default,h)==0,"truncation");
        }
        void Throws<T>(Action action) where T:Exception
        {
            try{action();}catch(T){return;}
            throw new Exception(typeof(T).Name);
        }
        Throws<DivideByZeroException>(()=>index(ref negative,default,0));
        Throws<DivideByZeroException>(()=>tick.Index(default,0));
        Throws<OverflowException>(()=>negative.Align(int.MinValue));
        Require(tick.Block(int.MinValue).X==int.MinValue,"unchecked mask");
        Site high=new(int.MaxValue,0,0);
        Throws<OverflowException>(()=>index(ref high,negative,1));
        Require(new RoomPoint(int.MaxValue,0,0).Index(tick,1)==int.MinValue,"unchecked subtraction");
        Console.WriteLine($"Ticks {count}, 1280 child positions, checked Smoke and unchecked Thermal");
    }
}
