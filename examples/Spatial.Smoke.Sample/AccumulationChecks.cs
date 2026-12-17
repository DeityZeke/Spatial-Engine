using SpatialLab;
using SpatialLab.Smoke;
using System.Runtime.CompilerServices;

internal static partial class Program
{
    static void VerifyArea(SmokeField f,SmokeView v)
    {
        double area=0;
        foreach(var c in v.Cells)
        {
            int Length(int axis)=>axis==1?c.Height:c.H;
            for(int k=0;k<3;k++)
            {
                int a=(k+1)%3,b=(k+2)%3;
                for(int i=0;i<Length(a);i++)for(int j=0;j<Length(b);j++)
                    if(v.Read(c.P.Shift(k,Length(k)).Shift(a,i).Shift(b,j),out _)==Coverage.Air)area+=.0625;
            }
        }
        Check(area==f.InteriorArea,"independent contact tiling");
    }
    static void Manufactured()
    {
        List<object> forms=[],moments=[],controls=[];
        foreach(int meters in new[]{0,1,2,3,4})
        foreach(bool front in new[]{false,true})
        {
            if(!front&&meters==0)continue;
            int ticks=4*meters+(front?1:0);
            var f=Lane(1);f.Seed(p=>p.Y>=32-ticks?1:0);
            var held=f.Publish();f.PackFixture();var v=f.Publish();
            int expected=(meters==4?4:64*meters)+(front?1024:0);
            var filled=v.Cells.ToArray().Count(c=>c.Mass>0);
            Check(expected==filled&&held.Cells.ToArray().Count(c=>c.Mass>0)==1024*ticks,"geometric count");
            Check(v.Quantity(new(-16,0,-16),new(16,32,16))==ticks*16,"regional mass");
            for(int y=0;y<32;y++)Check(Value(v,new(-3,y,1))==(y>=32-ticks?1:0),"signed span");
            VerifyArea(f,v);Audit(v);
            forms.Add(new{meters,front,filled,f.Records,f.Merges,v.Ledger.Initial});
        }
        foreach(string name in new[]{"plume","bands","forced"})
        foreach(int lane in new[]{1,2,3})
        {
            var f=Lane(lane);f.AuditEnabled=true;
            f.Seed(p=>p.Y<16?0:name=="plume"?p.X==1&&p.Z==1?3:1:name=="bands"?1+p.Y%4:1+.1*(p.Y%4));
            var held=f.Publish();var before=Expand(held,out _);
            f.PackFixture();var v=f.Publish();Audit(v);
            var after=Expand(v,out var h);
            double worst=before.Zip(after,(x,y)=>Math.Abs(x-y)).Max();
            if(name!="forced"||lane!=2)Check(worst<=(name=="forced"?1e-14:0),$"{name} C{lane} {worst}");
            if(name=="plume")Check(Value(v,new(1,30,1))==3,"fine plume");
            if(name=="bands"&&lane==3)Check(v.Cells.ToArray().Count(c=>c.Slab)==1024,"profile pack");
            if(name=="forced"&&lane==2)Check(f.Losses?.Count==256,"forced test");
            Check(held.Quantity(new(0,16,0),new(4,32,4))==v.Quantity(new(0,16,0),new(4,32,4))||
                Math.Abs(held.Ledger.Current-v.Ledger.Current)<1e-9,"preserve quantity");
            VerifyArea(f,v);
            f.Set(78,new(9,31,9),5);f.Advance(.025);
            var pulse=f.Publish();Audit(pulse);
            Check(pulse.Read(new(9,31,9),out var cell)==Coverage.Air&&cell.H==1,"pre-deposit detail");
            Check(Expand(held,out _).SequenceEqual(before),"history");
            controls.Add(new{name,lane,worst,held=held.Cells.Length,packed=v.Cells.Length,
                disturbed=f.Records,loss=f.Losses?.FirstOrDefault(),diff=Difference(after,h,before)});
        }
        foreach(string name in new[]{"top","bottom","uniform","two"})
        {
            double[] p=Enumerable.Range(0,16).Select(i=>name switch{
                "top"=>i==15?16d:0,"bottom"=>i==0?16d:0,"two"=>i is 0 or 15?8d:0,_=>1d}).ToArray();
            double[] flat=Enumerable.Repeat(p.Average(),16).ToArray();
            moments.Add(new{name,p,flat,mass=p.Sum()*4,moment=Center(p)*64,center=Center(p),
                flattenedMoment=Center(flat)*64,flattened=Center(flat),shift=Center(flat)-Center(p),local=p.Max(x=>Math.Abs(x-1))});
        }
        foreach(int lane in new[]{2,3})
        {
            var w=new OccupancyWorld(new(4,4,4,4));
            for(int y=0;y<8;y++)for(int z=-4;z<4;z++)w.StageCell(new(0,y,z),true);
            var f=Lane(lane);f.Replace(w.Publish());Source(f,-4);f.Advance(12);
            var held=f.Publish();Audit(held);VerifyArea(f,held);
            Check(held.Quantity(new(4,0,-16),new(16,32,16))==0,"leak");
            w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Unavailable);
            Reject(()=>f.Replace(w.Publish()));
        }
        Archive(new{forms,moments,controls});
    }
    static void TailComparison()
    {
        List<object> rows=[],pulse=[];
        var fields=new[]{Lane(0),Lane(1),Lane(3)};
        foreach(var f in fields){Source(f);f.AuditEnabled=true;}
        for(int t=1;t<=76;t++)
        {
            double[] fine=[];
            for(int i=0;i<3;i++)
            {
                var f=fields[i];
                if(t==49)Off(f);
                if(t==53)f.Decay=1;
                for(int k=0;k<40;k++)f.Advance(.025);
                var v=f.Publish();Audit(v);
                var a=Expand(v,out var sizes);
                if(i==0)fine=a;
                var p=Profile(a);
                rows.Add(new{lane=i==2?3:i,t,v.Ledger.Current,center=Center(p),p,f.Records,f.Merges,
                    slabs=v.Cells.ToArray().Count(c=>c.Slab),vs0=Difference(a,sizes,fine)});
            }
        }
        // Select an actual loaded slab at 128 s and compare a localized disturbance.
        var reference=Lane(0);var slab=Lane(3);slab.AuditEnabled=true;
        foreach(var f in new[]{reference,slab})
        {
            Source(f);
            for(int k=0;k<5120;k++)f.Advance(.025);
        }
        var held=slab.Publish();
        var loaded=held.Cells.ToArray().First(c=>c.Slab&&c.P.Y==31&&c.Concentration>=.1);
        var point=loaded.P.Shift(0,2).Shift(2,2);
        double c0=Value(held,point);
        for(int k=0;k<241;k++)
        {
            if(k==0){reference.Set(90,point,2);slab.Set(90,point,2);}
            if(k==1){reference.Remove(90);slab.Remove(90);}
            long rebuild=slab.Rebuilt;
            int split=slab.Splits;
            reference.Advance(.025);long start=Stamp();slab.Advance(.025);long elapsed=Stamp()-start;
            if(k%10!=0)continue;
            var v=slab.Publish();
            Audit(v);VerifyArea(slab,v);
            var fine=reference.Publish();
            Check(v.Read(point,out var cell)==Coverage.Air&&Value(held,point)==c0,"pulse history");
            if(k==0)Check(cell.H==1,"local reactivation");
            pulse.Add(new{k,point,c0,cell.Slab,cell.H,cell.Concentration,refC=Value(fine,point),elapsed,
                localSplit=slab.Splits-split,rebuilt=slab.Rebuilt-rebuild,slab.Records,slab.Links,slab.EdgeCapacityBytes});
        }
        Archive(new{rows,pulse});
    }

    static void Disturb()
    {
        var fields=Enumerable.Range(0,4).Select(i=>Lane(i,true)).ToArray();
        List<object> rows=[];
        foreach(var f in fields)
        {
            Source(f);f.AuditEnabled=true;
            for(int k=0;k<128*40;k++)f.Advance(.025);
        }
        var w=new OccupancyWorld(new(4,4,4,4));
        GridPoint site=new(2,7,0);
        for(int t=0;t<28;t++)
        {
            if(t==3||t==4)w.StageCell(site,t==3);
            var geometry=w.Publish();
            double[][] reference=new double[2][];
            for(int lane=0;lane<4;lane++)
            {
                var f=fields[lane];
                var old=f.Publish();
                double quantity=old.Quantity(new(8,28,0),new(12,32,4));
                int splits=f.Splits,merges=f.Merges;long rebuilt=f.Rebuilt,ev=f.Evaluations;
                long begin=Stamp();
                switch(t)
                {
                    case 0:Source(f,-9);break;
                    case 1:Source(f,10,1,id:1);break;
                    case 2:Off(f);break;
                    case 3:case 4:f.Replace(geometry);break;
                    case 5:f.Set(91,new(9,31,1),4);break;
                    case 6:f.Remove(91);Off(f,1);break;
                }
                for(int k=0;k<10;k++)f.Advance(.025);
                long elapsed=Stamp()-begin;
                var v=f.Publish();Audit(v);
                if(lane!=0)VerifyArea(f,v);
                if(t==3)Check(Math.Abs(v.Ledger.Displaced-quantity)<1e-9&&v.Read(new(9,31,1),out _)==Coverage.Solid,"solid");
                if(t==5)Check(v.Read(new(9,31,1),out var hit)==Coverage.Air&&hit.H==1,"pulse");
                Check(old.Quantity(new(8,28,0),new(12,32,4))==quantity,"history");
                if(t>=6)Check(v.Ledger.Emitted==old.Ledger.Emitted,"emission stopped");
                var a=Expand(v,out var size);
                if(lane<2)reference[lane]=a;
                double near=0,nearPeak=0;
                for(int x=20;x<32;x++)for(int y=24;y<32;y++)for(int z=12;z<24;z++)
                {
                    int i=x+y*32+1024*z;near=Math.Max(near,Math.Abs(a[i]-reference[0][i]));
                    nearPeak=Math.Max(nearPeak,reference[0][i]);
                }
                rows.Add(new{lane,t,v.Seconds,elapsed,v.Ledger,f.Records,f.Links,f.EdgeCapacityBytes,
                    f.PeakSites,split=f.Splits-splits,merge=f.Merges-merges,rebuilt=f.Rebuilt-rebuilt,
                    outside=v.Cells.ToArray().Count(c=>c.P.X<4||c.P.Y<24||c.P.Z< -4||c.P.Z>=8),
                    evaluated=f.Evaluations-ev,near,nearPeak,probe=size[25+31*32+17*1024],
                    error=Difference(a,size,reference[0]),vs1=lane>1?Difference(a,size,reference[1]):null});
            }
        }
        if(task=="transitions")
        {
            // Preserve every non-cubic transition including those after disturbance.
            Archive(fields.Select((f,lane)=>new{lane,f.Losses,f.Reopened,f.PeakSites,f.PeakEdges,
                f.LoadedMerges,f.MergedMass,f.Rebuilt,f.Ticks,f.Rebuilds}));
        }
        else Archive(rows);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static object DepthCost(int lane,int depth)
    {
        long baseline=GC.GetTotalMemory(true),alloc=Bytes(),a=Stamp();
        var f=Lane(lane);f.Seed(p=>p.Y>=32-depth?1:0);
        long pack=Stamp();f.PackFixture();long end=Stamp();
        long retained=GC.GetTotalMemory(true)-baseline;
        var v=f.Publish();long history=GC.GetTotalMemory(true)-baseline-retained;
        int records=f.Records,links=f.Links;long capacity=f.EdgeCapacityBytes;
        var work=f.ContactAudit();
        long t=Stamp();f.Advance(.025);long pub=Stamp();
        var after=f.Publish();long sample=Stamp();
        double c=Value(after,new(1,32-depth,1));
        double mass=after.Quantity(new(-8,32-depth,-8),new(8,33-depth,8));
        long pulse=Stamp();
        f.Set(97,new(8,31,8),3);f.Advance(.025);long done=Stamp();
        Audit(v);Audit(after);Audit(f.Publish());
        GC.KeepAlive(v);GC.KeepAlive(f);
        return new{lane,depth,build=pack-a,condense=end-pack,retained,history,records,links,capacity,
            work.regular,work.meaningful,work.area,advance=pub-t,publish=sample-pub,read=pulse-sample,
            react=done-pulse,c,mass,after=after.Cells.Length,pulsed=f.Records,traffic=Bytes()-alloc};
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Natural(int lane)
    {
        var rows=new List<object>(10);
        long heldBytes=0;
        long baseline=GC.GetTotalMemory(true),allocated=Bytes();
        var f=Lane(lane);Source(f);
        foreach(int t in new[]{8,48,128,256,512,1024,1144,1176})
        {
            if(t==1144)Off(f);
            if(t==1176)f.Decay=1;
            while(f.Seconds<t)f.Advance(.025);
            long live=GC.GetTotalMemory(true)-baseline-heldBytes;
            long history=History(f);
            var (regular,meaningful,area)=f.ContactAudit();
            long before=Bytes();
            rows.Add(new{lane,t,live,history,f.Sites,f.Records,f.Links,f.EdgeCapacityBytes,f.ScratchBytes,
                f.EstimatedBytes,f.PeakRecords,f.PeakSites,f.PeakEdges,regular,meaningful,area,traffic=before-allocated,loh=Loh()});
            heldBytes+=Bytes()-before;
            Budget();
        }
        GC.KeepAlive(f);
        return rows;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static long History(SmokeField f)
    {
        long before=GC.GetTotalMemory(true);var v=f.Publish();
        long bytes=GC.GetTotalMemory(true)-before;Audit(v);GC.KeepAlive(v);return bytes;
    }
    static void Ownership()
    {
        var order=task.EndsWith('1')?new[]{0,1,2,3}:new[]{3,2,1,0};
        foreach(int lane in order)DepthCost(lane,9);
        List<object> fixedArea=[],natural=[];
        foreach(int lane in order)
        {
            foreach(int depth in new[]{2,4,8,12,16,24})
                for(int i=0;i<5;i++)fixedArea.Add(DepthCost(lane,depth));
            natural.Add(Natural(lane));
        }
        Archive(new{fixedArea,natural});
    }
}
