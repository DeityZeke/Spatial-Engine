using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static double Degrees(Vector3 a,Vector3 b)
    {
        var cross=Vector3.Cross(a,b);
        return Math.Atan2(Math.Sqrt(Heading.Squared(cross)),Vector3.Dot(a,b))*180/Math.PI;
    }
    static readonly int[] RecoveryD=[16,3];
    static IEnumerable<double> BoundariesD()
    {
        for(int i=0;i<=16;i++)
        foreach(double e in new[]{-1e-6,0,1e-6}) yield return i*22.5+e;
    }
    static IEnumerable<Vector3> CentersD(WindBox b)
    {
        for(int z=b.Inlet;z<b.Inlet+b.Length;z++)
        for(int y=b.Y;y<b.Y+b.Height;y++)
        for(int x=b.X;x<b.X+b.Width;x++) yield return new(x+.5f,y+.5f,z+.5f);
    }
    static void GeometryD()
    {
        List<object> angles=[],area=[],symmetry=[],gains=[];
        foreach(int d in RecoveryD)
        {
            var empty=DirectionalScenes.Get("empty");
            var cache=new DirectionCache();
            foreach(int id in new[]{1,2,3,4})
            foreach(double angle in Enumerable.Range(0,361).Select(x=>(double)x).Concat(BoundariesD()))
            {
                var view=cache.Bind(empty,d,id,angle,1);
                var expected=Heading.Unit(angle);
                var v=view.Sample(default);
                double error=Degrees(expected,v.Velocity),mag=v.Velocity.Length();
                double step=Vector3.Distance(v.Velocity,cache.Bind(empty,d,id,angle+1e-6,1).Sample(default).Velocity);
                if(id%2==0) Check(Math.Abs(mag-1)<=1e-5 && error<=.01 && step<=1e-5,"empty continuity");
                double actual=Heading.Wrap(Math.Atan2(v.Velocity.Z,v.Velocity.X)*180/Math.PI);
                angles.Add(new{d,id,angle,actual,error,mag,step});
                Check(view.Sample(new(16,0,0)).State==AirState.Unresolved && view.Sample(new(-16,0,-16)).State==AirState.Exposed,"boundary");
            }
            foreach(int size in new[]{4,8,16})
            foreach(double angle in new[]{45d,135,225,315,22.5,67.5})
            {
                int at=size==8?-24:0;
                WindScene world=new(new(at,-2,size,size,size){Inlet=at},1,4);
                world.Publish();
                var scene=WebCase.Scene("cube",world);
                var f=Heading.Prepare(scene,d,angle);
                var l=f.Balance!;
                Check(l.Faces==2*size*size && l.Cells==size*(2*size-1) && Math.Abs(l.Outlet-l.Area)<1e-8,"inlet");
                if(size==4 && angle==45) Check(Math.Abs(l.Area-16*Math.Sqrt(2))<1e-9,"area");
                foreach(var p in CentersD(scene.Box)) Check(f.Acquire().Sample(p).Velocity==Heading.Unit(angle),"free stream");
                area.Add(new{size,d,angle,l});
            }

            foreach(var name in new[]{"block","wall","offset","corner","single","crack","open","stairs","channel","fence","intersect","room","ordinary"})
            {
                var original=DirectionalScenes.Get(name);
                var b=original.Box;
                foreach(int turn in new[]{-1,0,1,2,3,4})
                {
                    Vector3 Map(Vector3 p)=>turn switch{-1=>new(-p.X,p.Y,p.Z),1=>new(-p.Z,p.Y,p.X),
                        2=>new(-p.X,p.Y,-p.Z),3=>new(p.Z,p.Y,-p.X),_=>p};
                    Vector3 shift=turn==4?new(-40,0,16):default;
                    WindScene target=new(b with{X=b.X+(int)shift.X,Inlet=b.Inlet+(int)shift.Z},1,4);
                    foreach(var p in CentersD(b))
                        if(original.Geometry.GetCell(new((int)MathF.Floor(p.X),(int)MathF.Floor(p.Y),(int)MathF.Floor(p.Z)))==PointOccupancy.Occupied)
                        {
                            var t=Map(p)+shift;
                            target.World.StageCell(new((int)MathF.Floor(t.X),(int)MathF.Floor(t.Y),(int)MathF.Floor(t.Z)),true);
                        }
                    target.Publish();
                    var other=WebCase.Scene(name,target);
                    foreach(double angle in new[]{45d,22.5})
                    {
                        double transformed=turn<0?180-angle:angle+90*turn;
                        var a=Heading.Prepare(original,d,angle).Acquire();
                        var r=Heading.Prepare(other,d,transformed).Acquire();
                        var dense=Heading.Prepare(other,d,transformed,true).Acquire();
                        double peak=0,sum=0;
                        int states=0,moving=0;
                        foreach(var p in CentersD(b))
                        {
                            var q=Map(p)+shift;
                            var v=a.Sample(p);var t=r.Sample(q);
                            Check(WebField.Equal(t,dense.Sample(q)),"blocks");
                            if(turn==0) Check(WebField.Equal(v,t),"repeat");
                            Check((v.State==AirState.Solid)==(t.State==AirState.Solid),"transformed solid");
                            if(v.State!=t.State) states++;
                            double e=Vector3.Distance(Map(v.Velocity),t.Velocity);
                            peak=Math.Max(peak,e);sum+=e*e;
                            if(name is "crack" or "stairs" && p.X+p.Z>1 || name=="room" &&
                                Math.Max(Math.Abs(p.X-.5),Math.Max(Math.Abs(p.Z-.5),Math.Abs(p.Y-.5)))<4)
                                Check(v.Velocity==default,"sealed "+name);
                            if(p.X+p.Z>1 && v.Velocity!=default) moving++;
                        }
                        if(name=="open") Check(moving>0,"open corridor");
                        double rms=Math.Sqrt(sum/(b.Area*b.Length));
                        symmetry.Add(new{name,d,angle,turn,peak,rms,states,moving,ledger=a.First.Balance});
                        Check(peak<=.01 && rms<=.001,"symmetry "+name);
                    }
                }
                Save("symmetryD",symmetry);
            }
            WindScene ws=new(new(0,0,8,8,8),1,6);
            ws.Publish();
            var own=new DirectionCache();
            var old=own.Bind(WebCase.Scene("old",ws),d,4,22.5,5);
            var prior=old.Sample(default);
            ws.Put(0,0,0,true);ws.Publish();
            var s=WebCase.Scene("solid",ws);
            var block=own.Bind(s,d,4,225,0,false);
            Check(block.Sample(default).State==AirState.Solid && block.Sample(Vector3.One).State==AirState.Still,"calm");
            ws.World.StageRegion(ws.World.Lattice.ResolveFinest(new(0,0,0),4),OccupancyAuthority.Unavailable);
            ws.Publish();
            foreach(int id in new[]{1,2,3,4})
                Check(own.Bind(WebCase.Scene("unknown",ws),d,id,22.5,0).Sample(default).State==AirState.Unresolved,"unknown");
            Check(WebField.Equal(old.Sample(default),prior) && prior.Velocity!=default && block.Sample(default).State==AirState.Solid,"history");
            // Synthetic modified samples exercise the actual composition and clamp.
            HeadingField Local(Vector3 v)=>new(s,0,null,new(s.Geometry,s.Flow,s.Box,
                Enumerable.Repeat(new AirSample(v,AirState.Modified),512).ToArray()),0,0,null);
            foreach(var factor in new[]{1f,-1,-.5f,0})
            foreach(int id in new[]{2,4})
            {
                var test=new DirectionView(Local(Vector3.UnitX*4),Local(Vector3.UnitX*(4*factor)),
                    Heading.Select(id,id==2?45:22.5),1);
                var after=test.Sample(default,out var raw);
                Check(factor==1?raw.X>4 && after.Velocity.X==4:factor!=-1 || after.State==AirState.Still,"gain");
                gains.Add(new{d,id,factor,raw,after});
            }
            Save("areaD",area);Save("anglesD",angles);Save("gainsD",gains);
        }
        Console.WriteLine($"PASS geometry {checks} checks");
    }
}
