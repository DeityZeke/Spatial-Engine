using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static double PctD(List<double> values,double p)
    {
        if(values.Count==0) return 0;
        values.Sort();
        return values[(int)Math.Ceiling(p*values.Count)-1];
    }
    static bool[] NearD(WebCase scene,Vector3[] points)
    {
        var b=scene.Box;
        var near=new bool[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            var p=points[i];
            if(scene.Geometry.GetCell(new((int)MathF.Floor(p.X),(int)MathF.Floor(p.Y),(int)MathF.Floor(p.Z)))!=PointOccupancy.Occupied) continue;
            int x=i%b.Width,y=i/b.Width%b.Height,z=i/b.Area;
            for(int k=Math.Max(0,z-1);k<=Math.Min(z+1,b.Length-1);k++)
            for(int j=Math.Max(0,y-1);j<=Math.Min(y+1,b.Height-1);j++)
            for(int a=Math.Max(0,x-1);a<=Math.Min(x+1,b.Width-1);a++) near[k*b.Area+j*b.Width+a]=true;
        }
        return near;
    }

    sealed class WakeD
    {
        readonly double[] low=Enumerable.Repeat(double.MaxValue,100).ToArray(),high=Enumerable.Repeat(double.MinValue,100).ToArray();
        public int count,length;
        public double width,offset,along,through,bypass,center;
        public void Observe(Vector3 p,Vector3 v,Vector3 heading)
        {
            var q=p-new Vector3(.5f);
            if(q.Z==0)
            {
                double forward=Math.Max(v.Z,0);
                if(Math.Abs(q.X)<=3 && Math.Abs(q.Y)<=3) through+=forward;
                else bypass+=forward;
                if(q.X==0 && q.Y==0) center=v.Z;
            }
            double t=Vector3.Dot(q,heading);
            if(t<1 || Vector3.Dot(v,heading)>=.9) return;
            int bin=(int)t;
            double x=q.X*heading.Z-q.Z*heading.X;
            low[bin]=Math.Min(low[bin],x);high[bin]=Math.Max(high[bin],x);
            width=Math.Max(width,high[bin]-low[bin]+1);
            length=Math.Max(length,bin);
            offset+=x;along+=t;count++;
        }
        public double Orientation=>Math.Atan2(offset,along)*180/Math.PI;
        public double Fraction=>through/Math.Max(1e-15,through+bypass);
    }
    static object CompareD(string name,int d,int id,double angle,WindBox box,DirectionView target,
        DirectionView sample,Vector3[] points,bool[] near,List<object> maps)
    {
        int air=0,close=0,edge=0,still=0,falseStill=0,falseMoving=0,reverse=0,clamp=0,state=0;
        double sum=0,local=0,outer=0,peak=0,speed=0,raw=0,bounded=0,removed=0,turn=0;
        List<double> angles=[];
        Vector3 worst=default;
        WakeD reference=new(),actual=new();
        var heading=Heading.Unit(angle);
        double[] spatial=new double[16];int[] counts=new int[16],clips=new int[16];
        for(int i=0;i<points.Length;i++)
        {
            Vector3 p=points[i];
            var a=target.Sample(p);var b=sample.Sample(p,out var before);
            Check(a.State!=AirState.Unresolved && b.State!=AirState.Unresolved &&
                (a.State==AirState.Solid)==(b.State==AirState.Solid),"direction coverage");
            if(angle%(id<3?90:45)==0) Check(WebField.Equal(a,b),"heading identity");
            if(a.State==AirState.Solid) continue;
            if(a.State!=b.State) state++;
            var u=a.Velocity;var v=b.Velocity;
            Check(Heading.Squared(v)<=16 && Heading.Squared(u)<=16,"velocity");
            if(name=="room" && Math.Max(Math.Abs(p.X-.5),Math.Max(Math.Abs(p.Y-.5),Math.Abs(p.Z-.5)))<4 ||
                name is "crack" or "stairs" && p.X+p.Z>1 || name=="sealed" && p.Z>1)
                Check(v==default && u==default,"seal "+name);
            int x=i%box.Width,z=i/box.Area;
            int tile=x*4/box.Width+4*(z*4/box.Length);
            double diff=Vector3.Distance(u,v),sq=diff*diff;
            counts[tile]++;spatial[tile]+=sq;
            if(diff>peak){peak=diff;worst=p;}
            air++;sum+=sq;
            if(near[i]){close++;local+=sq;}
            if(x<2 || z<2 || x>=box.Width-2 || z>=box.Length-2){edge++;outer+=sq;}
            speed+=Math.Abs(u.Length()-v.Length());
            raw=Math.Max(raw,before.Length());bounded=Math.Max(bounded,v.Length());
            if(Heading.Squared(before)>16)
            {
                clamp++;clips[tile]++;
                removed+=Vector3.Dot(before-v,heading);
                turn=Math.Max(turn,Degrees(before,v));
            }
            if(v.Length()<.01f){still++;if(u.Length()>=.01f) falseStill++;}
            else if(u.Length()<.01f) falseMoving++;
            else
            {
                double a1=Degrees(u,v);
                angles.Add(a1);if(a1>90) reverse++;
            }
            reference.Observe(p,u,heading);actual.Observe(p,v,heading);
        }
        double rms=Math.Sqrt(sum/air),nearRms=Math.Sqrt(local/Math.Max(1,close));
        double median=PctD(angles,.5),p95=PctD(angles,.95),max=PctD(angles,1);
        bool wall=name is "wall" or "offset" or "closed" or "twin" or "duct";
        bool wake=(wall || name=="block") && reference.width>=2;
        bool pass=rms<=.1 && nearRms<=.25 && median<=5 && p95<=20 &&
            (!wall || Math.Abs(reference.Fraction-actual.Fraction)<=.1) &&
            (!wake || Math.Abs(actual.width-reference.width)<=.2*reference.width);
        maps.Add(new{name,d,id,angle,spatial,counts,clips});
        return new{name,d,id,angle,air,close,edge,rms,nearRms,peak,worst,speed=speed/air,
            edgeRms=Math.Sqrt(outer/Math.Max(1,edge)),insideRms=Math.Sqrt(Math.Max(0,sum-outer)/Math.Max(1,air-edge)),
            moving=angles.Count,median,p95,max,reverse,state,still,falseStill,falseMoving,clamp,raw,bounded,removed,turn,
            reference,actual,wall,wake,pass};
    }

    static void AccuracyD(bool forest)
    {
        List<object> rows=[],maps=[];
        string[] fixtures=forest?["sparse","dense","tall"]:
            ["block","wall","closed","offset","twin","duct","sealed","corner","single","crack","open","stairs","fence","channel",
             "intersect","posts","shift","narrow","repeat","stagger","room","roof","windows","partial","door","ordinary"];
        string tag=forest?"forestD":"accuracyD";
        foreach(string name in fixtures)
        {
            var scene=DirectionalScenes.Get(name);
            var points=CentersD(scene.Box).ToArray();
            var near=NearD(scene,points);
            foreach(int d in RecoveryD)
            {
                var cache=new DirectionCache();
                double[] list=name is "ordinary" or "wall"?[0,5,10,15,22.5,30,40,45,50,60,67.5,75,85,90,135,180,225,270,315]:
                    name is "block" or "posts" or "twin" or "offset" or "duct" or "narrow" or "shift" or "repeat" or "stagger" || forest?
                    [22.5,45,67.5]:[45];
                foreach(double angle in list)
                {
                    var target=Heading.Prepare(scene,d,angle).Acquire();
                    for(int id=1;id<=4;id++)
                    {
                        var sample=cache.Bind(scene,d,id,angle,1);
                        rows.Add(CompareD(name,d,id,angle,scene.Box,target,sample,points,near,maps));
                    }
                }
            }
            Save(tag,rows);Save(tag+"Maps",maps);
            Console.WriteLine($"PASS {name} {checks} assertions");
        }
    }
}
