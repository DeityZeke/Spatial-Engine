using Boundary;
internal static partial class Proof
{
    static void Masks()
    {
        var lanes=Enum.GetValues<Lane>().Where(l=>l!=Lane.A).ToArray();
        var rng=new Random(31007);
        var room=Trial.New(Box.Small,new Writer(Lane.A,Box.Small).Publish());
        int total=0;
        // Batched, signed, straddling zero. Alternate full-domain and single-cell gaps.
        for(int batch=0;batch<18;batch++)
        {
            Box box=Box.Mixed;
            var map=new Map();
            var writers=lanes.Select(l=>new Writer(l,box)).ToArray();
            for(int j=0;j<box.Size;j++)
            {
                bool coarse=batch==0 && j==255;
                if(coarse) foreach(var w in writers[..3]) w.Set(box.Cell(j),2);
                for(int k=0;k<64;k++)
                {
                    int state=batch switch {
                        0 when j<64=>k==j?1:0,
                        0 when j<128=>k==j-64?2:0,
                        0 when j==128=>0,0 when j==129=>1,0 when j==130=>k%2,
                        0 when coarse=>2,0 or 1=>rng.Next(3),
                        _=>rng.Next(64)<(j%63+1)?1:0};
                    if(state==0) continue;
                    var p=box.Cell(j,k);
                    map.Put(p,state);
                    for(int i=coarse || state==2?3:0;i<writers.Length;i++) writers[i].Set(p,state);
                }
            }
            Page[] pages=writers.Select(w=>w.Publish()).ToArray();
            for(int j=0;j<box.Size;j++)
            {
                var p=box.At(j);
                var expected=map.Expected(p);
                var visitor=new Gather(Origin(p));
                visitor.Bits(Origin(p),Order.Morton(expected.Bits),Order.Morton(expected.Gaps));
                Check(new Pair(visitor.BitsLinear,visitor.Missing)==expected);
                foreach(var page in pages)
                {
                    if(page.Kind<=Lane.C && expected.Gaps is not (0 or ulong.MaxValue)) continue;
                    Pair Read()=>page.Kind==Lane.Clone?new(room.Original(page.Core,p)):page.Read(p);
                    if(expected.Gaps!=0 && page.Kind<=Lane.B) Reject<InvalidOperationException>(()=>Read());
                    else
                    {
                        var pair=Read();
                        Check(pair==expected,$"{page.Kind} {batch} {j}");
                        if(expected.Gaps!=0) Reject<InvalidOperationException>(()=>pair.Require());
                    }
                    total++;
                }
            }
        }

        var multiple=new Gather(default);
        multiple.Solid(new(new(-4,-4,-4),new(2,4,4)),PointOccupancy.Occupied);
        multiple.Solid(new(new(2,0,0),new(4,4,8)),PointOccupancy.Nonresident);
        Check(multiple.BitsLinear==0x3333333333333333 && multiple.Missing==~multiple.BitsLinear);
        foreach(long x in new[]{-N.GridPoint.Limit,N.GridPoint.Limit-4,-4,0})
        {
            var core=new OccupancyWorld(new(4,4,4,4));
            var next=new N.OccupancyWorld();
            GridPoint o=new(x,x,x);
            core.StageCell(o,true);next.Set(new(x,x,x),N.PointOccupancy.Occupied);
            var v=core.Publish();
            Check(Gather.Direct(v,o)==new Pair(1) && Gather.Public(v,o)==new Pair(1));
            Check(Page.Native(next.Publish(),o)==new Pair(1));
            Reject<InvalidOperationException>(()=>Gather.Public(v,o,0));
            Reject<InvalidOperationException>(()=>Gather.Public(v,o,budget:0));
            Reject<InvalidOperationException>(()=>Gather.Direct(v,o,0));
            core.StageRegion(core.Lattice.ResolveFinest(o,2),OccupancyAuthority.Occupied);
            var full=core.Publish();
            Check(Gather.Direct(full,o).Bits==ulong.MaxValue && Gather.Direct(v,o).Bits==1);
        }
        foreach(int x in new[]{int.MinValue,-16,0,int.MaxValue-15})
        {
            RoomPoint p=new(x,x,x);
            Check(Ticks(Origin(p))==p);
        }
        Reject<OverflowException>(()=>Ticks(new(1L<<29,0,0)));
        Reject<OverflowException>(()=>Ticks(new(long.MinValue,0,0)));
        Reject<ArgumentException>(()=>Origin(new(-1,0,0)));
        Reject<ArgumentException>(()=>Origin(new(0,4,0)));
        Reject<ArgumentException>(()=>Origin(new(0,0,15)));
        Reject<NotSupportedException>(()=>Gather.Direct(new OccupancyWorld(new(4,4,4,4),OccupancyProfile.Lean).Acquire(),default));
        Console.WriteLine($"{{\"maskChecks\":{total},\"randomKnown\":4096,\"seed\":31007}}");
    }
}
