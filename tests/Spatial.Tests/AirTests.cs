using SpatialLab.Thermal;

internal static class AirTests
{
    public static void Balance()
    {
        var c = new AirParameters(234,234);
        AirState cold = new(c.AmbientK,c.AmbientK);
        void Test(bool ok) { if(!ok) throw new Exception("Air balance"); }
        var idle = new LayeredAir(c,cold);
        idle.Advance(3600000,0);
        Test(idle.State.LowerK==cold.LowerK && idle.State.UpperK==cold.UpperK);
        var closed = c with { LowerLoss=0,UpperLoss=0 };
        var air = new LayeredAir(closed,new(270,310));
        air.Advance(3600000,0);
        Test(Math.Abs(air.ResidualJ)<.01 && air.State.LowerK>289 && air.State.UpperK<291);
        air.Advance(600000,8000);
        Test(Math.Abs(air.StoredJ-air.InitialJ-4800000)<.01);
        var exact = c with { UpperLoss=105, UpperFraction=.5 };
        foreach(int ms in new[]{100,200})
        {
            var a=new LayeredAir(exact,cold);
            for(int t=0;t<3600000;t+=ms)a.Advance(ms,6000);
            double reference=c.AmbientK+3000d/105*(1-Math.Exp(-3600*105/c.LowerCapacity));
            Test(Math.Abs(a.State.UpperK-reference)<.0001 && Math.Abs(a.ResidualJ)<.01);
            Console.WriteLine($"AIR dt={ms} errorK={a.State.UpperK-reference:E5} residualJ={a.ResidualJ:E5}");
        }
        var on=new LayeredAir(c,cold);
        var control=new LayeredAir(c,cold);
        var first=on.Publish();
        for(int i=1;i<=36000;i++)
        {
            var power=i<=12000?8000:i<=18000?3000:0;
            on.Advance(100,power);
            control.Advance(100,power);
            if(i%2==0)on.Publish();
            if(i%7==0)control.Publish();
            if(i is 600 or 3000 or 12000 or 18000 or 36000)
                Console.WriteLine($"AIR t={i/10} lower={on.State.LowerK-273.15:F5} upper={on.State.UpperK-273.15:F5} residualJ={on.ResidualJ:E5}");
            Test(on.State==control.State && Math.Abs(on.ResidualJ)<.01);
            if(i==18000)control=new LayeredAir(c,control.State,control.Revision,control.InitialJ);
        }
        Test(first==cold && on.State.SuppliedJ==11400000 && on.State.UpperK<290 && on.State.LowerK>cold.LowerK);
    }
}
