// Separate, untimed diagnostics. Use the installed driver and the same one-edit tapes.
internal static class Retention
{
    static void Main()=>Proof.RetentionChecks();
}

internal static partial class Proof
{
    internal static void RetentionChecks()
    {
        Console.WriteLine("case,thermalBytes,geometryRoots,nodeBytes,terminalBytes,heldManagedBytes,retired");
        foreach(var name in new[]{"roots8","extent128","extent256","extent536870912",
                                     "east","west","remote","roots64","roots256","roots512"})
        {
            int size=name.StartsWith("roots",StringComparison.Ordinal)?int.Parse(name[5..]):8;
            var t=Tape.Change("one",size,name switch {"east"=>400000000,"west"=>-400000000,_=>0},
                name=="remote"?256:0) with {Keep=1};
            if(name.StartsWith("extent",StringComparison.Ordinal))
            {
                int extent=int.Parse(name[6..]);
                Check(t.Box.Min.X>=-extent && t.Box.Max.X<=extent);
            }
            var w=new Writer(Lane.A,t.Box);
            w.Apply(t.Initial);
            var heat=Stock.New(t.Box,w.Publish());
            w.Apply(t.Edits[0]!);
            var next=w.Publish();
            heat.Replace(next.Core);
            var memory=((TreeSnapshot)next.Core.Backing).Memory;
            Life(Lane.A,t);
            var (weak,bytes)=Resident(Lane.A,t);
            GC.Collect();
            Check(!weak.IsAlive);
            Console.WriteLine($"{name},{heat.EdgeBytes+heat.ListBytes+heat.ScratchBytes},{memory.Roots},{memory.NodeBytes},{memory.TerminalBytes},{bytes},{!weak.IsAlive}");
        }
    }
}
