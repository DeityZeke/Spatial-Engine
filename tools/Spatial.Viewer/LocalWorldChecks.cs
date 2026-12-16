using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using V=System.Numerics.Vector3;

public partial class SandboxLab
{
    private static SweepOptions LocalWind => new SweepOptions(Upstream:2,BlendOnly:true,Spread:16,Exterior:true){Local=true};

    private object CheckEnclosure(SweepOptions? options=null)
    {
        var world=new SandboxWorld(_size);
        var writer=new DownstreamWind();
        var rows=new List<object>();
        DownstreamView? held=null;
        var entrance=new V(-13.5f,2.5f,-1.5f);
        AirSample original=default;
        var openings=new List<GridPoint>();
        for(int x=-14;x<=-2;x++) for(int z=-9;z<=6;z++) for(int y=0;y<=8;y++)
        {
            if(x!=-14 && x!=-2 && z!=-9 && z!=6 && y!=0 && y!=8) continue;
            GridPoint p=new(x,y,z);
            if(world.View.GetCell(p)==PointOccupancy.Empty) openings.Add(p);
        }
        foreach(var (door,back,sides,axis) in new[]{(true,true,true,1),(false,true,true,1),(true,false,true,1),
            (false,false,false,1),(true,true,true,1),(true,true,true,-1),(false,false,false,-1)})
        {
            world.Door(!door);
            world.Edit(openings.Select(p=>new SandboxBlockEdit(p,p.X==-2?!back:!sides)).ToArray());
            var box=new WindBox(-32,-8,64,32,64,axis){Inlet=-32};
            var flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(
                FlowSource.Uniform(world.Lattice,box.World(new(0,0,5))),0,4,4))).Acquire();
            var view=writer.Bind(world.View,flow,box,(options??LocalWind) with { Audit=true },out var work);
            if(!view.Resolved || writer.Acquire()!=view || !view.Geometry.SharesPublicationWith(world.View) ||
                (held!=null && held.Sample(entrance)!=original)) throw new InvalidOperationException("history");
            int aperture=0;
            double front=0,rear=0,inside=0,leak=0;
            for(int x=-14;x<=-2;x++) for(int z=-9;z<=6;z++) for(int y=0;y<=8;y++)
            {
                GridPoint p=new(x,y,z);
                var value=view.Sample(new(x+.5f,y+.5f,z+.5f));
                if(value.State==AirState.Solid) continue;
                if(x==-14 || x==-2 || z==-9 || z==6 || y==0 || y==8) aperture++;
                else inside+=value.Velocity.Length();
                if(SandboxWorld.DoorCell(p)) front+=value.Velocity.X;
                if(x==-2) rear+=value.Velocity.X;
                foreach(var f in SandboxWorld.Faces)
                    if(world.View.GetCell(SandboxWorld.Add(p,f))==PointOccupancy.Occupied)
                        leak+=Math.Max(0,V.Dot(value.Velocity,new(f.X,f.Y,f.Z)));
            }
            var supply=work!.Events.Count(e=>e.Kind=="recovery" && SandboxWorld.Workshop(e.Cell) && e.Cell.Y<=8);
            // Exercise every doorway and rear-window face in both directions, including
            // attempted crossings against the rebuilt closed geometry.
            int accepted=0,blocked=0;
            foreach(int x in new[]{-14,-2})
            foreach(int sign in new[]{-1,1})
            for(int y=x==-14?1:4;y<=(x==-14?3:5);y++)
            for(int z=x==-14?-2:1;z<=(x==-14?-1:2);z++)
            {
                V face=new(sign>0?x:x+1,y+.5f,z+.5f);
                var step=V.UnitX*(.05f*sign);
                bool pass=WindTracks.Sweep(view,face-step,face+step)>AirState.Solid;
                if(pass!=(x==-14?door:back)) throw new InvalidOperationException("Aperture sweep");
                if(pass) accepted++; else blocked++;
            }
            if(supply!=0 || leak>1e-6 || (door ? front*axis<=0 : front!=0) || (!back && rear!=0) ||
                (!sides && (inside!=0 || aperture!=0)) || (sides && inside<=0) || work.Supplied<=0 ||
                (door && back && axis==1 && held!=null && view.Sample(entrance)!=original))
                throw new InvalidOperationException($"Enclosure {door} {back} {sides} {axis} {front} {rear} {inside} {aperture} {leak} {supply}");
            held??=view;
            original=held.Sample(entrance);
            rows.Add(new{door,back,sides,axis,aperture,front,rear,inside,supply,leak,accepted,blocked,work.Supplied});
        }
        return new{openings,rows};
    }

    private object CheckLocalWorld()
    {
        var enclosure=CheckEnclosure();
        var observations=new List<object>();
        foreach(int axis in new[]{1,3,-1,-3})
        {
            var world=new SandboxWorld(_size);
            var box=new WindBox(-32,-8,64,32,64,axis){Inlet=-32};
            var flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(
                FlowSource.Uniform(world.Lattice,box.World(new(0,0,5))),0,4,4))).Acquire();
            var writer=new DownstreamWind();
            var v=writer.Bind(world.View,flow,box,LocalWind with {Audit=true},out var w);
            var fine=writer.Bind(world.View,flow,box,LocalWind with {Layout=BeamLayout.Fine},out _);
            if(!v.Resolved || w!.Adjusted==0 || w.Recovery==0 || w.Supplied==0 || w.Exchanges==0 ||
                Math.Abs(w.Prescribed+w.Supplied-w.Damped-w.Capacity-w.Inaccessible-w.Outlet)>1e-6)
                throw new InvalidOperationException("World participation");
            double leak=0;
            for(int y=-8;y<24;y++) for(int x=-32;x<32;x++) for(int z=-32;z<32;z++)
            {
                V p=new(x+.5f,y+.5f,z+.5f);
                var a=v.Sample(p);
                if(a!=fine.Sample(p) || !(a.Velocity.Length()<=20.00001) || a.State==AirState.Unresolved ||
                    (a.State==AirState.Solid)!=(world.View.GetCell(new(x,y,z))==PointOccupancy.Occupied))
                    throw new InvalidOperationException($"Signed volume {axis} {p}");
                foreach(var f in SandboxWorld.Faces)
                {
                    V normal=new(f.X,f.Y,f.Z);
                    if(v.Sample(p+normal).State==AirState.Solid) leak+=Math.Max(0,V.Dot(a.Velocity,normal));
                }
            }
            if(leak>1e-6) throw new InvalidOperationException("World leak "+leak);
            var events=w.Events.Where(e=>e.Cell.Y>=2 && e.Cell.Y<12 && Math.Abs(e.Cell.Z)<18 &&
                Math.Abs(e.Cell.X)<23 && WorldSky(e.Cell)).ToArray();
            bool WorldSky(GridPoint p)
            {
                for(long y=p.Y;y<24;y++) if(world.View.GetCell(new(p.X,y,p.Z))!=PointOccupancy.Empty) return false;
                return true;
            }
            V Position(GridPoint p)=>new(p.X+.5f,p.Y+.5f,p.Z+.5f);
            var cues=events.Where(e=>e.Kind=="cue" && (v.Sample(Position(e.Cell)).Velocity.Y!=0 ||
                (Math.Abs(axis)==1?v.Sample(Position(e.Cell)).Velocity.Z:v.Sample(Position(e.Cell)).Velocity.X)!=0)).ToArray();
            var wake=events.Where(e=>e.Kind=="recovery" && e.After>e.Before).ToArray();
            if(cues.Length==0 || wake.Length==0) throw new InvalidOperationException("Outdoor events");
            var examples=cues.Take(5).Concat(wake.Take(5)).Select(e=>new{e,sample=v.Sample(Position(e.Cell)),
                obstruction=e.Kind=="cue"?world.View.GetCell(new(e.Cell.X+Math.Sign(axis)*(Math.Abs(axis)==1?e.Steps+1:0),
                    e.Cell.Y,e.Cell.Z+Math.Sign(axis)*(Math.Abs(axis)==3?e.Steps+1:0))).ToString():null}).ToArray();
            var map=axis==1?events.Where(e=>e.Cell.Y==3).ToArray():[];
            world.Stage(SandboxWorld.LocalEdit,true);
            if(writer.Bind(world.View,flow,box,LocalWind with {Layout=BeamLayout.Fine},out var same)!=fine || same!=null)
                throw new InvalidOperationException("private edit");
            world.Publish();
            var after=writer.Bind(world.View,flow,box,LocalWind,out _);
            int modified=0;
            for(int y=-8;y<24;y++) for(int x=-32;x<32;x++) for(int z=-32;z<32;z++)
            {
                V p=new(x+.5f,y+.5f,z+.5f);
                if(v.Sample(p)!=after.Sample(p)) modified++;
            }
            if(modified==0 || v.Sample(Position(SandboxWorld.LocalEdit)).State==AirState.Solid ||
                after.Sample(Position(SandboxWorld.LocalEdit)).State!=AirState.Solid) throw new InvalidOperationException("retention");
            observations.Add(new{axis,leak,examples,map,modified,w.Adjusted,w.Recovery,w.Supplied,w.Damped,
                w.ScratchBytes,v.PayloadBytes,storage=Uniformity(v),edited=Uniformity(after)});
        }
        return new{enclosure,observations};
    }

    private static object Uniformity(DownstreamView view)
    {
        var box=view.Box;
        AirSample Read(int x,int y,int z)=>view.Sample(box.World(new(x-31.5f,y-7.5f,z-31.5f)));
        int prevailing=0,runs=0;
        int[] states=new int[5];
        for(int y=0;y<32;y++) for(int x=0;x<64;x++) for(int z=0;z<64;z++)
        {
            var a=Read(x,y,z);
            states[(int)a.State]++;
            if(a.Velocity==box.World(new(0,0,5))) prevailing++;
            if(z==0 || a!=Read(x,y,z-1)) runs++;
        }
        object Blocks(int s)
        {
            int uniform=0,modified=0;
            for(int y=0;y<32;y+=s) for(int x=0;x<64;x+=s) for(int z=0;z<64;z+=s)
            {
                var a=Read(x,y,z);
                bool equal=true;
                for(int j=0;j<s;j++) for(int i=0;i<s;i++) for(int k=0;k<s;k++) equal&=Read(x+i,y+j,z+k)==a;
                if(equal){uniform++; if(a.State==AirState.Modified) modified++;}
            }
            return new{uniform,modified};
        }
        return new{prevailing,runs,states,four=Blocks(4),eight=Blocks(8)};
    }
}
