InventoryDemo.Run(args.Length==0?null:args[0]);

// Observable physical vectors in world XYZ. The closed loop below is supplied separately.
var wind=Velocity.Procedural(new(new(3,0,1),new(1,0,.5f),.01,.1,7));
Console.WriteLine($"Velocity at 5 s {wind.Sample(new(10,1,2),5)} m/s");

// One-metre cells and a one-metre slice depth. An illustrative smoke-like concentration
// in mg/m³ travels around a closed loop. No generation, chemistry, deposition or ventilation.
var grid=SectionGrid.Flat(8,8,1,1);
double[] u=new double[64],w=new double[64],smoke=new double[64],origin=new double[64];
for(int j=1;j<6;j++)
{
    u[j*8+1]=1;u[j*8+6]=-1;
    w[6*8+j]=1;w[8+j]=-1;
}
smoke[9]=20;smoke[17]=10;origin[9]=1;
var plume=new Scalar(grid,smoke,Scheme.T2);
var marker=new Scalar(grid,origin,Scheme.T0);
var release=plume.Values.ToArray();
var motion=new Movement(grid,u,w,.25);
for(int step=0;step<40;step++)
{
    if(step==20)
    {
        for(int j=0;j<64;j++){u[j]=-u[j];w[j]=-w[j];}
        motion=new Movement(grid,u,w,.25);
    }
    plume.Advance(motion);
    marker.Advance(motion);
}
var final=plume.Values.ToArray();
if(Math.Abs(final.Sum()-release.Sum())>1e-10||final.Min()<0||Math.Abs(marker.Values.ToArray().Sum()-1)>1e-10)
    throw new InvalidDataException("passive inventory");
Console.WriteLine($"10 s, {final.Sum():F6} mg, peak {final.Max():F4} mg/m³, release {release[9]} mg/m³");
Console.WriteLine($"T0 scratch {marker.ScratchBytes} B, T2 scratch {plume.ScratchBytes} B, shared movement {motion.Bytes} B");
