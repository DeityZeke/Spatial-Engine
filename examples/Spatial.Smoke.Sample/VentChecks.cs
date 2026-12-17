using SpatialLab;
using SpatialLab.Smoke;

internal static partial class Program
{
    static void VentChecks()
    {
        List<object> rows=[],edits=[],partitions=[];
        foreach(var law in new[]{Discharge.Passive,Discharge.Local})
        foreach(int lane in Models)
        {
            var uniform=Lane(lane);uniform.Rise=0;
            uniform.Seed(_=>1);
            uniform.Advance(.1);
            Check(Expand(uniform.Publish(),out _).All(x=>x==1),"constant closed diffusion");
            uniform.Rise=1.5;uniform.Bind(law,[Roof(1)]);uniform.Advance(.025);
            Check(Math.Abs(uniform.CurrentRate-(1.5+.36+(law==Discharge.Local?.6:0))/16)<1e-12,"first face");
            BalanceCheck(uniform.Publish());
            var left=Load(lane);var right=Load(lane);
            var pair=Fixture("unequal");
            for(int i=3;i>=0;i--)right.Set(i,new(-1+i%2,1,-1+i/2),.5);
            left.Bind(law,pair);right.Bind(law,pair.Reverse().ToArray());
            for(int k=0;k<120;k++)
            {
                left.Advance(.025);right.Advance(.025);
                if(k%3==0)left.Publish();
            }
            var l=left.Publish();var r=right.Publish();
            Check(l.Cells.SequenceEqual(r.Cells)&&l.Ventilation!.ExteriorMass.SequenceEqual(r.Ventilation!.ExteriorMass),"ordering and readers");
            Reject(()=>left.Bind(law,[pair[0],pair[0] with{Id=9}]));
            var w=new OccupancyWorld(new(4,4,4,4));
            w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Unavailable);
            Reject(()=>left.Replace(w.Publish()));
            Check(left.Publish().Ventilation!.Revision==l.Ventilation!.Revision,"failed edit");
            for(int k=0;k<32;k++)
            {
                left.Bind(law,k%2==0?[]:pair);
                double before=left.RoofNet;
                left.Advance(.025);
                if(k%2==0)Check(left.RoofNet==before,"toggle");
                BalanceCheck(left.Publish());
            }
            Check(l.Ventilation!.RoofNet==r.Ventilation!.RoofNet&&l.Cells.SequenceEqual(r.Cells),"held");
            var one=Load(lane);one.AuditEnabled=true;
            Site point=new(-14,31,-14);
            var prior=one.Publish();prior.Read(point,out var target);
            if(lane==3)Check(target.Slab&&target.Concentration>.1,"loaded slab");
            int splits=one.Splits;long rebuilt=one.Rebuilt,ev=one.Evaluations;
            var opening=Roof(1,point.X,point.Z);
            long s=Stamp();one.Bind(law,[opening]);long ready=Stamp()-s;
            var bound=one.Publish();
            Check(bound.Read(point,out var pinned)==Coverage.Air&&pinned.H==1&&
                Expand(prior,out _).SequenceEqual(Expand(bound,out _)),"exact restore");
            int changed=one.Splits-splits,requests=one.RequestedTiles;
            long contacts=one.Rebuilt-rebuilt;
            long t=Stamp();one.Advance(.025);long reaction=Stamp()-t;
            double first=one.RoofNet;
            Check(first>0,"fine flow");
            long examined=one.Evaluations-ev;
            one.Bind(Discharge.Sealed,[]);
            double regroup=-1;
            long worst=0;
            for(int k=1;k<=480;k++)
            {
                t=Stamp();one.Advance(.025);worst=Math.Max(worst,Stamp()-t);
                if(k%10==0)
                {
                    var snap=one.Publish();BalanceCheck(snap);
                    if(regroup<0&&snap.Read(point,out var result)==Coverage.Air&&result.Slab)regroup=k*.025;
                }
            }
            Check(first==one.RoofNet,"closed after pulse");
            edits.Add(new{lane,law,point,requests,changed,contacts,examined,ready,reaction,worst,first,regroup,
                one.Merges,one.Reopened,one.Rebuilt,before=Counts(prior),bound=Counts(bound),after=Counts(one.Publish())});
            static object Counts(SmokeView v)
            {
                var cells=v.Cells.ToArray();
                return new{count=cells.Length,fine=cells.Count(c=>c.H==1),slabs=cells.Count(c=>c.Slab),
                    cubes=cells.Count(c=>!c.Slab&&c.H>1)};
            }

            // Explicit partition with a closable, offset passage in its top meter.
            var field=Lane(lane);
            field.Seed(p=>p.X<0&&p.Y>=28?2:0);
            var wall=new OccupancyWorld(new(4,4,4,4));
            for(int z=-4;z<4;z++)for(int y=0;y<8;y++)wall.StageCell(new(0,y,z),true);
            field.Replace(wall.Publish());
            Reject(()=>field.Bind(law,[Roof(1,1,1)]));
            field.Bind(law,[Roof(4,8)]);field.ObserveHatch=0;
            for(int phase=0;phase<3;phase++)
            {
                if(phase>0){wall.StageCell(new(0,7,2),phase==2);field.Replace(wall.Publish());}
                double entered=0,before=field.RoofNet;
                for(int k=0;k<240;k++){field.Advance(.025);entered+=field.Supply.Incoming*.025;}
                var v=field.Publish();BalanceCheck(v);
                if(phase==0)Check(entered==0&&field.RoofNet==0,"solid separation");
                if(phase==1)Check(field.RoofNet>0,"accessible path");
                partitions.Add(new{lane,law,phase,entered,escaped=field.RoofNet-before,v.Ledger,
                    left=v.Quantity(new(-16,0,-16),new(0,32,16)),right=v.Quantity(new(4,0,-16),new(16,32,16))});
            }
            var a=Load(lane);var b=Load(lane);
            a.Bind(law,Fixture("offset"));b.Bind(law,Fixture("mirror"));
            for(int k=0;k<120;k++){a.Advance(.025);b.Advance(.025);}
            var aa=Expand(a.Publish(),out _);var bb=Expand(b.Publish(),out _);
            double mirror=aa.Select((x,i)=>Math.Abs(x-bb[i^31])).Max();
            if(lane==0)Check(mirror<=1e-8,"mirror");
            rows.Add(new{law,lane,mirror,held=l.Ledger.Current,ordered=l.Ventilation.RoofNet});
            Budget();
        }
        Archive(new{rows,edits,partitions});
    }

    static double[] Rings(double[] grid,Aperture p)
    {
        double[] sums=new double[33];int[] counts=new int[33];
        for(int x=-16;x<16;x++)for(int z=-16;z<16;z++)
        {
            int d=Math.Max(0,Math.Max(Math.Max(p.U-x,p.V-z),Math.Max(x-p.U-p.Size+1,z-p.V-p.Size+1)));
            sums[d]+=grid[x+16+31*32+1024*(z+16)];counts[d]++;
        }
        return sums.TakeWhile((_,j)=>counts[j]>0).Select((v,j)=>v/counts[j]).ToArray();
    }
    static void SupplyChecks()
    {
        List<object> rows=[],cases=[];
        foreach(int lane in new[]{0,3})
        foreach(var law in new[]{Discharge.Passive,Discharge.Local})
        {
            double baseline=0,supply=0;
            double[] coarse=[];
            foreach(string name in new[]{"deep","halfStep","meter","pair","single"})
            {
                int hz=name=="halfStep"?80:40,seconds=name=="deep"?84:8;
                double dt=1d/hz;
                var f=Load(lane);var control=Load(lane);
                var ports=name=="single"?new[]{Roof(4,-8)}:Fixture(name=="halfStep"?"deep":name);
                var p=ports[0];
                var before=f.Publish();double previous=Rings(Expand(before,out _),p)[0],initial=previous;
                double incoming=0,returned=0,through=0,back=0,localMax=0,drop=-1,recovered=-1;
                f.ObserveHatch=p.Id;f.Bind(law,ports);
                double prevSlope=0,prevRoom=before.RoomQuantity;
                int reversed=0,empty=0,maxRing=0;
                double[] last=[];
                for(int k=0;k<seconds*hz;k++)
                {
                    if(k==16*hz){Off(f);Off(control);}
                    if(k==64*hz)f.Bind(Discharge.Sealed,[]);
                    if(k==80*hz)f.Bind(law,ports);
                    bool open=k<64*hz||k>=80*hz;
                    f.Advance(dt);control.Advance(dt);
                    var q=f.Supply;
                    double instant=(k+1)*dt;
                    if(open)
                    {
                        incoming+=dt*q.Incoming;returned+=dt*q.Returning;
                        through+=dt*q.Through;back+=dt*q.Back;
                        double slope=q.Mean-previous;
                        if(k!=80*hz&&Math.Abs(prevSlope)>.0001&&Math.Abs(slope)>.0001&&prevSlope*slope<0)reversed++;
                        previous=q.Mean;prevSlope=slope;
                        if(drop<0&&q.Mean<.75*initial)drop=k*dt;
                        double expected=q.Mean*p.Area*.25+dt*(q.Incoming-q.Returning-q.Through+q.Back);
                        // Directly read the post-step patch. Aperture support is pinned.
                        double after=f.PatchQuantity(p);
                        localMax=Math.Max(localMax,Math.Abs(expected-after));
                        Check(localMax<=2.048e-6,"patch balance");
                    }
                    if((k+1)%hz!=0&&k!=0&&(k+1)%(hz/4)!=0)continue;
                    var v=f.Publish();BalanceCheck(v);
                    last=Expand(v,out _);
                    var rings=Rings(last,p);
                    var original=Rings(Expand(control.Publish(),out _),p);
                    int extent=0;
                    for(int j=1;j<rings.Length;j++)if(Math.Abs(rings[j]-original[j])>=.1*original[j])extent=j;
                    maxRing=Math.Max(extent,maxRing);
                    if(!open&&recovered<0&&Math.Abs(rings[0]-rings[1])<=.10*rings[1])recovered=instant-64;
                    double[] below=new double[10];
                    for(int y=0;y<10;y++)for(int u=0;u<p.Size;u++)for(int z=0;z<p.Size;z++)
                        below[y]+=last[p.U+u+16+32*(31-y)+1024*(p.V+16+z)]/(16*p.Area);
                    if(below.All(c=>c<.1)&&rings[1]>=.1)empty++;
                    double depth=Layer(CoverageOf(last));
                    double layer=depth==0?0:Profile(last).TakeLast((int)(4*depth)).Average();
                    rows.Add(new{lane,law,name,t=instant,open,generated=k<16*hz?2:0,rings,below,layer,depth,
                        extent=extent*.25,room=v.RoomQuantity,change=v.RoomQuantity-prevRoom,
                        netRate=f.CurrentRate,q,incoming,returned,through,back,net=f.RoofNet,localMax});
                    prevRoom=v.RoomQuantity;
                    if(k+1==8*hz&&name=="deep"){coarse=last;baseline=through;supply=incoming;}
                    if((k+1)%hz==0)Budget();
                }
                cases.Add(new{lane,law,name,initial,patch=initial*p.Area*.25,drop,recovered,incoming,returned,
                    through,back,localMax,maxExtent=maxRing*.25,empty,reversed,
                    convergence=name!="halfStep"?null:new{local=coarse.Zip(last,(a,b)=>Math.Abs(a-b)).Max(),
                        crossing=Math.Abs(through-baseline),supply=Math.Abs(supply-incoming),baseline,coarseSupply=supply,peak=last.Max()}});
                Console.WriteLine($"{lane} {law} {name}");
            }
        }
        Archive(new{rows,cases});
    }
}
