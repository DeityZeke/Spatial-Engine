using System.Numerics;
using SpatialLab.Downstream;
using SpatialLab.Flow;

static partial class Program
{
    private static void AttributeStalls()
    {
        foreach(var (key,opt) in new (string,SweepOptions)[]{
            ("a3",new()),("blend",new(Upstream:2,BlendOnly:true)),("local",Model() with {Local=true})})
        {
            var scene=WindScene.Wall();
            var view=scene.Bind(opt with {Audit=true});
            var routes=scene.Last!.Routes.ToDictionary(r=>(r.X,r.Y,r.Z));
            object InspectPoint(Vector3 p,bool smooth)
            {
                var a=view.Sample(p);
                var interpolated=WindTracks.Smooth(view,p,a.Velocity,out bool fallback);
                var q=p-new Vector3(.5f);
                Vector3 cell=new(MathF.Floor(q.X),MathF.Floor(q.Y),MathF.Floor(q.Z));
                var t=q-cell;
                List<object> support=[];
                float lengths=0;
                string reason="none";
                for(int i=0;i<8;i++)
                {
                    float weight=((i&1)==0?1-t.X:t.X)*((i&2)==0?1-t.Y:t.Y)*((i&4)==0?1-t.Z:t.Z);
                    if(weight==0) continue;
                    Vector3 center=cell+new Vector3((i&1)+.5f,((i>>1)&1)+.5f,(i>>2)+.5f);
                    var sample=view.Sample(center);
                    if(sample.State<=AirState.Solid && reason=="none") reason=sample.State.ToString();
                    lengths+=sample.Velocity.Length()*weight;
                    support.Add(new{center,weight,state=sample.State.ToString(),sample.Velocity});
                }
                Require(fallback==(reason!="none"),"fallback support");
                routes.TryGetValue(((int)MathF.Floor(p.X),(int)MathF.Floor(p.Y),(int)MathF.Floor(p.Z)),out var route);
                bool opposed=route.Left*route.Right>0 || route.Up*route.Down>0;
                var used=smooth?interpolated:a.Velocity;
                bool stationary=used.Length()<=.05f;
                bool lost=used!=default && p+used/120==p;
                string cause=lost?"precision":!stationary?"moving":smooth && fallback?"fallback":
                    smooth && lengths>.05f?"interpolated cancellation":
                    opposed?(smooth && support.Count==1?"symmetric center":"raw opposition"):"sheltered or weak";
                return new{p,state=a.State.ToString(),raw=a.Velocity,interpolated,applied=smooth&&!fallback,reason,
                    route,opposed,stationary,cause,support,proposed=p+used/120};
            }
            foreach(bool smooth in new[]{false,true})
            {
                List<Vector3> points=[];
                Vector3[] axes=[Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY];
                foreach(var dir in axes)
                for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++) for(int z=-2;z<=2;z++)
                    points.Add(new Vector3(.5f,.5f,7.5f)+dir*2+new Vector3(x,y,z)*.2f);
                foreach(var dir in axes) foreach(float z in new[]{7.5f,5.5f})
                foreach(var offset in new[]{Vector3.Zero,Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
                    points.Add(new Vector3(.5f,.5f,z)+dir*2+offset*.25f);
                var run=new WindTracks(points.Count){Interpolate=smooth,Record=true};
                foreach(var p in points) run.Emit(p,run.Count<500?"grid":"offset");
                run.Advance(scene);
                var first=run.Points.Select(p=>p.Position).ToArray();
                while(run.Step<3840) run.Advance(scene);
                Require(run.AcceptedInvalid==0 && run.Unavailable==0,"swept probes");
                var records=points.Select((p,i)=>{
                    var end=run.Points[i];
                    return new{index=i,end.Cohort,start=InspectPoint(p,smooth),first=first[i],end.Position,end.Status,end.Moved,
                        end.Attempted,end.Passage,final=end.Active?InspectPoint(end.Position,smooth):null};
                }).ToArray();
                string id=key+(smooth?"-smooth":"-raw");
                Save("stalls-"+id,new{id,records,run.Attempts,run.AcceptedInvalid,run.Fallbacks});
                Save("motion-"+id,new{profile=Profile(scene,smooth),motion=Replay(scene,opt,smooth),repeated=Stagnation(scene,smooth)});
            }
        }
        Console.WriteLine($"PASS local attribution {assertions} assertions");
    }
}
