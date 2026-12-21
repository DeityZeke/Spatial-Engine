using System.Numerics;
using SpatialLab.Wind;

static partial class Compare
{
    static readonly Vector3 Mean=new(-1.25f,2,4.5f),Amplitude=new(1,3,-2);
    static WindSource OldWind(bool constant,int seed)=>constant?WindSource.Constant(Mean):
        WindSource.Procedural(new(Mean,Amplitude,.003,.125,seed));
    static Velocity NewWind(bool constant,int seed)=>constant?Velocity.Constant(Mean):
        Velocity.Procedural(new(Mean,Amplitude,.003,.125,seed));
    static void Wind()
    {
        int checks=0;
        foreach(bool constant in new[]{true,false})
        foreach(int seed in new[]{0,int.MinValue,113,-7})
        {
            var a=OldWind(constant,seed);
            var b=NewWind(constant,seed);
            for(int i=-256;i<=256;i++)
            {
                double x=i*16777216.5,z=Sin(i)*112.5,time=i/8d;
                var before=a.Sample(new(x,i,z),time);
                var after=b.Sample(new(x,i,z),time);
                Same([before.X,before.Y,before.Z],[after.X,after.Y,after.Z],"wind");
                checks++;
            }
            Reject(()=>b.Sample(new(double.NaN,0,0),0));
            Reject(()=>b.Sample(default,double.PositiveInfinity));
        }
        Reject(()=>Velocity.Procedural(new(default,default,-1,0,1)));
        Console.WriteLine($"PASS {checks} exact WindSource observations");
    }
}
