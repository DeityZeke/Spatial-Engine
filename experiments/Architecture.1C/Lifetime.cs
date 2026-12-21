internal static partial class Proof
{
    // Chronological control independent of the solver and of which backend publishes no-ops.
    static void Lifetime()
    {
        int checkedPages=0;
        foreach(var lane in All)
        {
            var t=Tape.Shop();
            var owner=new Writer(lane,t.Box);
            var cells=new Map();
            var held=new List<(Page Page,long Revision,Pair[] Expected)>();
            long Revision(Page p)=>lane<=Lane.C?p.Core.Revision:p.Next?.Revision??-1;
            Pair Read(Page p,int i)=>lane<=Lane.Clone?
                Gather.Direct(p.Core,t.Box.Cell(i)):p.Read(t.Box.At(i));
            void Publish(Edit[] edits)
            {
                foreach(var e in edits) cells.Put(e.P,e.Solid?1:0);
                owner.Apply(edits);
                var p=owner.Publish();
                var expected=Enumerable.Range(0,t.Box.Size).Select(i=>cells.Expected(t.Box.At(i))).ToArray();
                if(held.Count!=0 && !expected.SequenceEqual(held[^1].Expected))
                    Check(!held[^1].Page.SharesPublicationWith(p));
                if(lane==Lane.H && held.Count!=0)
                {
                    int touched=edits.Select(e=>t.Box.Slot(e.P)).Distinct().Count();
                    Check(p.Fetched==(held[^1].Page.SharesPublicationWith(p)?0:touched));
                }
                held.Add((p,Revision(p),expected));
            }
            Publish(t.Initial);
            foreach(var edits in t.Edits) Publish(edits??[]);
            foreach(var old in held)
            {
                Check(old.Page.SharesPublicationWith(old.Page) && old.Revision==Revision(old.Page));
                for(int i=0;i<t.Box.Size;i++) Check(old.Expected[i]==Read(old.Page,i));
                checkedPages++;
            }
            // Re-enter a known brick after an unavailable publication.
            var o=t.Box.Cell(0);
            var coarse=lane<=Lane.C;
            if(coarse)
            {
                var w=new OccupancyWorld(new(4,4,4,4));
                var address=w.Lattice.ResolveFinest(o,2);
                w.StageRegion(address,OccupancyAuthority.Unavailable);
                var gap=w.Publish();
                w.StageRegion(address,OccupancyAuthority.Empty);
                var known=w.Publish();
                Check(!known.SharesPublicationWith(gap) && Gather.Direct(known,o)==default &&
                    Gather.Direct(gap,o)==new Pair(0,ulong.MaxValue));
            }
            else
            {
                owner.Set(o,2);
                var gap=owner.Publish();
                owner.Set(o,1);
                var known=owner.Publish();
                Check(!known.SharesPublicationWith(gap) && (Read(known,0).Bits&1)!=0 && Read(gap,0).Gaps==1);
            }
        }
        Console.WriteLine($"{{\"historicalWorkshopPages\":{checkedPages},\"recheckedRoots\":{checkedPages*27}}}");
    }
}
