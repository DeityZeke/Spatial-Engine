static partial class Checks
{
    static void Queries(BinaryWriter log)
    {
        int count=0,gaps=0,budgets=0,earlier=0,retained=0;
        void Write(int proof,int stop,int gap,WorldVoxelHit? hit)
        {
            count++;
            if(stop==(int)QueryStop.Nonresident)gaps++;
            if(stop==(int)QueryStop.WorkBudget)budgets++;
            if(gap!=0)earlier++;
            log.Write(proof);log.Write(stop);log.Write(gap);
            log.Write(hit.HasValue);
            if(hit is not {} h)return;
            log.Write(h.Cell.X);log.Write(h.Cell.Y);log.Write(h.Cell.Z);
            log.Write(h.Interval.Enter);log.Write(h.Interval.Exit);
        }

        foreach(long center in new[]{0L,1L<<40,-(1L<<40),N.GridPoint.Limit-64,-N.GridPoint.Limit+64})
        foreach(int depth in new[]{4,5})
        foreach(int profile in new[]{0,1,2})
        {
            var lattice=new DomainLattice(depth,depth,depth,depth);
            var owner=new OccupancyWorld(lattice,(OccupancyProfile)profile);
            var next=new N.OccupancyWorld((N.Travel)profile);
            N.GridBounds box=new(new(center-64,-32,-32),new(center+64,32,32));
            owner.StageRegion(lattice.ResolveFinest(new(center-4,0,0),depth-2),OccupancyAuthority.Unavailable);
            for(int x=-4;x<0;x++)for(int y=0;y<4;y++)for(int z=0;z<4;z++)
                next.Set(new(center+x,y,z),N.PointOccupancy.Nonresident);
            foreach(int i in new[]{0,5,31,47})
            {
                owner.StageCell(new(center+i,0,0),true);
                next.Set(new(center+i,0,0),N.PointOccupancy.Occupied);
            }
            var held=owner.Publish(); var old=next.Publish();
            owner.StageRegion(lattice.ResolveFinest(new(center-4,0,0),depth-2),OccupancyAuthority.Empty);
            next.Replace(new(center-4,0,0),4,N.PointOccupancy.Empty);
            owner.StageCell(new(center,0,0),false);
            next.Set(new(center,0,0),N.PointOccupancy.Empty);
            var current=owner.Publish();var fresh=next.Publish();
            foreach(bool history in new[]{true,false})
            {
                var c=history?held:current;
                var n=history?old:fresh;
                foreach(double o in new[]{center-64d,center-5d,center-1d,(double)center,Math.BitIncrement(center),
                    Math.BitDecrement(center),center+1d,center+64d})
                foreach(var direction in new DomainPoint[]{new(1,0,-0d),new(-1,-0d,0),new(1,1,1),new(-1,.01,0)})
                foreach(int b in Enumerable.Range(0,33).Append(128).Append(int.MaxValue))
                foreach(int d in new[]{0,2,4})
                foreach(var q in new[]{RayQuery.Any,RayQuery.Closest})
                {
                    VoxelRay ray=new(new(o,.5,.5),direction,128);
                    if(history) retained++;
                    var a=c.Cast(ray,q,d==4?depth:d,b);
                    var h=n.Cast(box,ConvertRay(ray),(N.RayQuery)q,b,d);
                    Write((int)a.Proof,(int)a.Stop,(int)a.EarlierGap,a.Candidate);
                    Write((int)h.Proof,(int)h.Stop,(int)h.EarlierGap,h.Candidate is {} p?
                        new(new(p.Cell.X,p.Cell.Y,p.Cell.Z),new(p.Interval.Enter,p.Interval.Exit)):null);
                    if(b==int.MaxValue && d==4 && q==RayQuery.Closest && direction.X==1 && direction.Y==0 && o==center-5)
                    {
                        Require(a.Candidate?.Cell.X==center+(history?0:5) && h.Candidate?.Cell.X==center+(history?0:5),"first hit");
                        Require(a.Proof==(history?RayProof.Unresolved:RayProof.Hit) &&
                            h.Proof==(history?N.RayProof.Unresolved:N.RayProof.Hit),"history proof");
                    }
                }
            }
            void Reject(Action run)
            {
                try {run();}
                catch(ArgumentException e){log.Write(e.GetType().Name);log.Write(e.ParamName??"");return;}
                throw new Exception("Invalid input accepted");
            }
            VoxelRay valid=new(default,new(1,0,0),10);
            foreach(var r in new[]{valid with{Direction=default}, valid with{MaxParameter=-1},
                valid with{Origin=new(double.NaN,0,0)},valid with{Direction=new(1,double.PositiveInfinity,0)},
                valid with{Origin=new(N.GridPoint.Limit+1,0,0)},valid with{MaxParameter=double.NaN}})
            {
                Reject(()=>held.Cast(r,RayQuery.Any));
                Reject(()=>old.Cast(box,ConvertRay(r)));
            }
            Reject(()=>held.Cast(valid,RayQuery.Any,maxWork:-1));
            Reject(()=>old.Cast(box,ConvertRay(valid),budget:-1));
            Reject(()=>old.Cast(box with{Min=new(center-63,0,0)},ConvertRay(valid)));
        }
        Require(gaps>0 && budgets>0 && earlier>0,"coverage");
        foreach(int k in new[]{0,1,2})
        {
            var a=new OccupancyWorld(new DomainLattice(4,4,4,4),(OccupancyProfile)k);
            var b=new N.OccupancyWorld((N.Travel)k);
            foreach(int z in new[]{-1,0})
            {
                a.StageCell(new(1,0,z),true);
                b.Set(new(1,0,z),N.PointOccupancy.Occupied);
            }
            var av=a.Publish();var bv=b.Publish();
            foreach(double z in new[]{-double.Epsilon,-1e-20,-1e-9,0})
            {
                VoxelRay ray=new(new(0,.5,z),new(1,0,0),3);
                long? cell;
                try {cell=av.Cast(ray,RayQuery.Closest).Candidate?.Cell.Z;}
                catch(ArgumentOutOfRangeException error) when(error.ParamName=="z" && z<0 && z+4==4)
                {
                    cell=98; // terminal local subtraction rounded up to 4
                }
                var bc=bv.Cast(new(new(-16,-16,-16),new(16,16,16)),ConvertRay(ray)).Candidate;
                string label=cell==98?"z-range":cell?.ToString()??"miss";
                Console.WriteLine($"Parallel z {z:R} expected {Math.Floor(z)} {(OccupancyProfile)k} {label} {(N.Travel)k} {bc?.Cell.Z}");
                log.Write(cell??99);log.Write(bc?.Cell.Z??99);
                if(cell!=Math.Floor(z) || bc?.Cell.Z!=Math.Floor(z))defects++;
                Require(cell==Math.Floor(z) || (z==-double.Epsilon && cell is null or 0) || cell==98,"parallel core");
                Require(bc?.Cell.Z==Math.Floor(z) || (z==-double.Epsilon && bc?.Cell.Z==0),"parallel next");
            }
        }
        Console.WriteLine($"Results {count}, held {2*retained}, nonresident {gaps}, work stops {budgets}, earlier gaps {earlier}");
    }
}
