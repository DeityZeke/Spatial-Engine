static partial class Checks
{
    static string Point(GridPoint p)=>$"{p.X}/{p.Y}/{p.Z}";
    static GridPoint Rotate(int axis,long x,long y,long z)=>axis switch
    {
        0=>new(z,x,y),1=>new(y,z,x),_=>new(x,y,z)
    };
    static DomainPoint Vector(int axis,double x,double y,double z)=>axis switch
    {
        0=>new(z,x,y),1=>new(y,z,x),_=>new(x,y,z)
    };

    // The expected stationary coordinate is selected only by comparing
    // the original double to exact integer slab endpoints.
    static void Boundaries()
    {
        int checkedSteps=0,queries=0,accelerated=0;
        foreach(int shift in Enumerable.Range(0,31))
        {
            long width=1L<<shift;
            long tie=width/2;
            foreach(long bits in new[]{1L,Math.Max(1,tie-1),Math.Max(1,tie),tie+1,width+1,
                         (1L<<52)-1,1L<<52,(1L<<52)+1}.Distinct())
            foreach(int sign in new[]{-1,1})
            foreach(int axis in new[]{0,1,2})
            {
                double s=sign*BitConverter.Int64BitsToDouble(bits);
                GridBounds box=new(new(-width,-width,-width),new(width,width,width));
                var ray=new VoxelRay(Vector(axis,0,.5,s),Vector(axis,1,0,-0d),1);
                var r=new RayInterval(0,1);
                GridPoint expected=Rotate(axis,0,0,s<0?-1:0);
                foreach(var mode in new[]{RayOptions.Scalar,RayOptions.PreparedSigns,RayOptions.HierarchyAxis})
                {
                    var step=RayPreparation.ForTree(mode,ray.Direction).TreeStepper(ray,box,shift,r);
                    Require(step.MoveNext(out var point,out var span)&&span==r&&!step.MoveNext(out _,out _),"stationary step");
                    if(point!=expected)Fail("shift",$"{axis}/{shift}/{sign*bits}/{mode}",Point(point),Point(expected));
                    checkedSteps++;
                }
                var other=Construct.Invoke([ConvertRay(ray),new N.GridBounds(new(-width,-width,-width),new(width,width,width)),shift,new N.RayInterval(0,1)]);
                object?[] args=[null,null];
                Require((bool)Move.Invoke(other,args)!&&((N.RayInterval)args[1]!)==new N.RayInterval(0,1),"next step");
                var p=(N.GridPoint)args[0]!;
                if(new GridPoint(p.X,p.Y,p.Z)!=expected)Fail("shift",$"{axis}/{shift}/{sign*bits}/next",$"{p.X}/{p.Y}/{p.Z}",Point(expected));
                checkedSteps++;
            }
        }

        static string Answer(BrickRayResult r)=>$"{r.Proof}/{r.Stop}/{r.EarlierGap}"+
            (r.Candidate is {} h?$"/{Point(h.Cell)}/{h.Interval.Enter:R}/{h.Interval.Exit:R}":"");
        void Check(string id,BrickRayResult expected,Func<BrickRayResult> query)
        {
            queries++;
            BrickRayResult result;
            try{result=query();}
            catch(ArgumentOutOfRangeException e) when(differences!=null)
            {
                Fail("query",id,"range-"+e.ParamName,Answer(expected));
                return;
            }
            if(result!=expected)Fail("query",id,Answer(result),Answer(expected));
        }
        static BrickRayResult FromNext(N.RayResult q)=>new((RayProof)q.Proof,(QueryStop)q.Stop,
            q.Candidate is {} h?new WorldVoxelHit(new(h.Cell.X,h.Cell.Y,h.Cell.Z),new(h.Interval.Enter,h.Interval.Exit)):null,
            (QueryStop)q.EarlierGap);
        long edge=N.GridPoint.Limit;
        var lattice=new DomainLattice(4,4,4,4);
        foreach(int axis in new[]{0,1,2})
        foreach(long plane in new[]{-1024L,-16,-4,-3,-2,-1,0,1,2,3,4,16,1024,1L<<40,-(1L<<40),edge-32,-edge+32})
        foreach(int profile in new[]{0,1,2})
        {
            var core=new OccupancyWorld(lattice,(OccupancyProfile)profile);
            var next=new N.OccupancyWorld((N.Travel)profile);
            var lower=Rotate(axis,1,0,plane-1);
            var upper=Rotate(axis,1,0,plane);
            void Set(GridPoint p,bool occupied)
            {
                core.StageCell(p,occupied);
                next.Set(new(p.X,p.Y,p.Z),occupied?N.PointOccupancy.Occupied:N.PointOccupancy.Empty);
            }
            long start=plane&~15L;
            var lo=Rotate(axis,-16,-16,start-16);
            var hi=Rotate(axis,16,16,start+16);
            var box=new N.GridBounds(new(lo.X,lo.Y,lo.Z),new(hi.X,hi.Y,hi.Z));
            // Publish distinct scenes and reread the held state after edits.
            Set(lower,true);
            var held=core.Publish();var old=next.Publish();
            Set(lower,false);Set(upper,true);
            var wrong=core.Publish();var alt=next.Publish();
            Set(lower,true);
            var both=core.Publish();var all=next.Publish();
            Set(lower,false);Set(upper,false);
            var empty=core.Publish();var none=next.Publish();
            double[] samples=plane==0?[-double.Epsilon,-1e-20,-1e-9,-0d,+0d,double.Epsilon]:
                [Math.BitDecrement(plane),plane,Math.BitIncrement(plane)];
            foreach(double s in samples)
            foreach(int sign in new[]{1,-1})
            foreach(bool diagonal in new[]{false,true})
            foreach(RayQuery q in new[]{RayQuery.Any,RayQuery.Closest})
            {
                double y=diagonal?(sign>0?-1:2):.5;
                VoxelRay ray=new(Vector(axis,sign>0?0:3,y,s),Vector(axis,sign,diagonal?sign:0,-0d),3);
                // Each occupied alternative has moving slab [1,2) in ray time.
                bool below=s>=plane-1&&s<plane;
                Require(below||s>=plane&&s<plane+1,"slab");
                var cell=below?lower:upper;
                string id=$"a{axis}/p{plane}/{s:R}/{sign}/{(diagonal?2:1)}/{q}";
                foreach(var (label,cv,nv,has) in new[]{("held",held,old,below),("upper",wrong,alt,!below),
                             ("both",both,all,true),("empty",empty,none,false)})
                {
                    BrickRayResult expected=has?new(RayProof.Hit,QueryStop.Complete,
                        q==RayQuery.Closest?new WorldVoxelHit(cell,new(1,2)):null):default;
                    Check($"{id}/{label}/{(OccupancyProfile)profile}",expected,()=>cv.Cast(ray,q).Backing);
                    Check($"{id}/{label}/{(N.Travel)profile}",expected,()=>FromNext(nv.Cast(box,ConvertRay(ray),(N.RayQuery)q)));
                }
                if(profile==0&&q==RayQuery.Closest&&plane is -1 or 0 or 4)
                {
                    var expected=new BrickRayResult(RayProof.Hit,QueryStop.Complete,new(cell,new(1,2)));
                    foreach(var option in new[]{RayOptions.PreparedSigns,RayOptions.AxisRows,RayOptions.MovingMorton,
                        RayOptions.HierarchyAxis,RayOptions.FullClosest|RayOptions.OctantCull})
                        Check($"{id}/{option}",expected,()=>TreeRayTraversal.Query((TreeSnapshot)both.Backing,ray,q,options:option));
                    BrickRayResult observed=default;
                    var recorded=new OccupancyView(new OccupancyRayRecording(both,(_,_,_,_,_,result)=>observed=result.Backing));
                    Check($"{id}/recorded",expected,()=>{var result=recorded.Cast(ray,q);Require(observed==result.Backing,"record");return observed;});
                }
            }
        }
        foreach(int axis in new[]{0,1,2})
        foreach(int sign in new[]{-1,1})
        foreach(double s in new[]{-double.Epsilon,-1e-20,Math.BitDecrement(-1d)})
        {
            long row=s< -1?-2:-1;
            var cell=Rotate(axis,1,0,row);
            VoxelRay ray=new(Vector(axis,sign>0?-8:11,.5,s),Vector(axis,sign,0,0),20);
            var h=new WorldVoxelHit(cell,new(9,10));
            var id=$"a{axis}/{sign}/{s:R}";
            foreach(int k in new[]{0,1,2})
            {
                var core=new OccupancyWorld(lattice,(OccupancyProfile)k);
                var next=new N.OccupancyWorld((N.Travel)k);
                N.GridBounds box=new(new(-16,-16,-16),new(16,16,16));
                var gap=Rotate(axis,sign>0?-4:4,0,-4);
                core.StageRegion(lattice.ResolveFinest(gap,2),OccupancyAuthority.Unavailable);
                next.Replace(new(gap.X,gap.Y,gap.Z),4,N.PointOccupancy.Nonresident);
                core.StageCell(cell,true);
                next.Set(new(cell.X,cell.Y,cell.Z),N.PointOccupancy.Occupied);
                var a=core.Publish();var b=next.Publish();
                foreach(var q in new[]{RayQuery.Closest,RayQuery.Any})
                {
                    var expected=q==RayQuery.Any?new BrickRayResult(RayProof.Hit,QueryStop.Complete):
                        new BrickRayResult(RayProof.Unresolved,QueryStop.Nonresident,h);
                    Check($"{id}/gap/{q}/{(OccupancyProfile)k}",expected,()=>a.Cast(ray,q).Backing);
                    Check($"{id}/gap/{q}/{(N.Travel)k}",expected,()=>FromNext(b.Cast(box,ConvertRay(ray),(N.RayQuery)q)));
                    var stop=new BrickRayResult(RayProof.Unresolved,QueryStop.WorkBudget);
                    Check($"{id}/budget/{q}/{(OccupancyProfile)k}",stop,()=>a.Cast(ray,q,maxWork:0).Backing);
                    Check($"{id}/budget/{q}/{(N.Travel)k}",stop,()=>FromNext(b.Cast(box,ConvertRay(ray),(N.RayQuery)q,0)));
                }
            }
            // Put unavailable and known authority on opposite sides of zero.
            if(row==-1)foreach(bool missingBelow in new[]{false,true})
            foreach(int k in new[]{0,1,2})
            {
                var core=new OccupancyWorld(lattice,(OccupancyProfile)k);
                var next=new N.OccupancyWorld((N.Travel)k);
                var gap=Rotate(axis,0,0,missingBelow?-4:0);
                var solid=Rotate(axis,1,0,missingBelow?0:-1);
                core.StageRegion(lattice.ResolveFinest(gap,2),OccupancyAuthority.Unavailable);
                next.Replace(new(gap.X,gap.Y,gap.Z),4,N.PointOccupancy.Nonresident);
                core.StageCell(solid,true);
                next.Set(new(solid.X,solid.Y,solid.Z),N.PointOccupancy.Occupied);
                var a=core.Publish();var b=next.Publish();
                N.GridBounds box=new(new(-16,-16,-16),new(16,16,16));
                var want=missingBelow?new BrickRayResult(RayProof.Unresolved,QueryStop.Nonresident):
                    new BrickRayResult(RayProof.Hit,QueryStop.Complete,h);
                Check($"{id}/missingBelow={missingBelow}/{(OccupancyProfile)k}",want,()=>a.Cast(ray,RayQuery.Closest).Backing);
                Check($"{id}/missingBelow={missingBelow}/{(N.Travel)k}",want,()=>FromNext(b.Cast(box,ConvertRay(ray))));
            }
            var tree=new HierarchicalBrickGrid(lattice,TreeLayout.Wide64,acceleration:RootAccelerationMode.SpatialMidpoint);
            tree.SetCell(cell,true);
            foreach(int x in new[]{-160,160})tree.SetCell(Rotate(axis,x,1,row),true);
            var view=tree.Publish();
            var trace=new TreeRayTrace(1024,1024);
            var longRay=ray with{Origin=Vector(axis,sign>0?-100:103,.5,s),MaxParameter=200};
            Check($"{id}/root",new(RayProof.Hit,QueryStop.Complete,new(cell,new(101,102))),
                ()=>TreeRayTraversal.Query(view,longRay,RayQuery.Closest,trace:trace));
            if(trace.IndexVisits>0)accelerated++;
            Require(trace.SkippedRoots>0,"root skip");
            var skip=trace.Steps.Take(trace.Count).First(t=>t.Kind==TreeStepKind.RootSkip).Bounds;
            long slab=axis==0?skip.Min.X:axis==1?skip.Min.Y:skip.Min.Z;
            if(!(slab<=s&&s<slab+16))Fail("trace",id,slab.ToString(),"-16");
        }
        Require(accelerated==18,"root line did not run");
        Console.WriteLine($"Boundary step checks {checkedSteps}, queries {queries}, root index {accelerated}");
    }
}
