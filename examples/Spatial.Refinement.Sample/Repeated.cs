using System.Runtime.CompilerServices;
using SpatialLab.Refinement;

internal static partial class Program
{
    static void Repeated()
    {
        (int U,int V)[] sites=[(1,1),(1,1),(5,1),(9,9),(13,13),(13,13)];
        List<object> rows=[];
        foreach(int factor in new[]{2,4})
        {
            var scene=new Scenario(4,1+2*sites.Length);
            for(int i=0;i<sites.Length;i++)
                scene.Edit(new(sites[i].U,sites[i].V,(2*i+1)*scene.Space.N));
            var held=scene.World.Publish();
            var run=new Traversal(256);
            var history=new Counts[scene.Space.Blocks];
            long arenaBytes=run.CapacityBytes;
            long workingBytes=checked(arenaBytes+Unsafe.SizeOf<Counts>());
            long sampledBytes=checked(workingBytes+(long)history.Length*Unsafe.SizeOf<Counts>());
            void Record(int block,string phase,Counts counters)
            {
                rows.Add(new{factor,block,phase,counters,arenaBytes,workingBytes,sampledBytes});
            }

            // Sample one continuous traversal. Verify with separate passes so logging
            // and the exhaustive oracle do not enter the working buffer accounting.
            var result=run.Run(held,scene.Space,factor,checkpoints:history);
            string partition=Verify(run,result,scene,factor);
            long peak=1;
            HashSet<(int U,int V)> covered=[];
            HashSet<(int U,int V,int Side)> prefixes=[];
            for(int b=0;b<history.Length;b++)
            {
                var c=history[b];
                var previous=b==0?default:history[b-1];
                bool obstacle=(b&1)!=0;
                if(obstacle)
                {
                    var p=sites[b/2];
                    if(covered.Add(p))
                    {
                        for(int s=scene.Space.N;s>1;s/=factor) prefixes.Add((p.U/s,p.V/s,s));
                        peak=Math.Max(peak,checked(1L+(factor*factor-1L)*prefixes.Count-(covered.Count-1L)));
                    }
                    else Check(c.Generated==previous.Generated && c.Active==previous.Active,"hidden obstruction");
                }
                else if(b>0)
                {
                    Check(c.Queries==previous.Queries+1 && c.BeamVisits==previous.BeamVisits,"shared clear proof");
                    Check(c.RemainingFragmentation==previous.RemainingFragmentation,"clearing retains ownership");
                }
                Check(c.Incoming==1 && c.Peak==peak && c.Splits==prefixes.Count && c.Merges==0,"prefix ownership");
                Check(c.Generated==1L+factor*factor*prefixes.Count && c.Terminals==covered.Count &&
                    c.Terminations==covered.Count && c.RemainingFragmentation==(factor*factor-1L)*prefixes.Count,"fragmentation");
                Check(c.Blocked==covered.Count && c.Open+c.Blocked==scene.Space.Area && c.Unknown==0,"blocked area");
                Check(c.Visits==c.Queries && c.BeamVisits<=c.Visits && c.PeakBytes<=arenaBytes,"cost");
                Record(b,b==0?"inlet":obstacle?"obstacle":"clearing",c);
            }
            Check(result.Equals(history[^1]),"final sample");
            foreach(int order in new[]{1,2})
                Check(partition==Verify(run,run.Run(held,scene.Space,factor,siblingOrder:order),scene,factor),"repeat order");
            List<Step> trace=[];
            var audited=run.Run(held,scene.Space,factor,trace);
            Audit(trace,audited,factor);
            Check(audited.Equals(result),"instrumentation");
            HashSet<int> parents=[];
            long beamVisits=0;
            foreach(var e in trace)
            {
                if(e.Kind is "launch" or "exit") continue;
                if(!parents.Contains(e.Id)) beamVisits++;
                if(e.Kind=="split") parents.Add(e.Id);
            }
            Check(result.BeamVisits==beamVisits,"live beam visits");

            foreach(var shape in scene.Shapes.ToArray()) scene.Edit(shape,false);
            var collapsed=run.CollapseClear(scene.World.Publish());
            Verify(run,collapsed,scene,factor);
            Audit(trace,collapsed,factor);
            Check(collapsed.Active==1 && collapsed.Merges==result.Splits && collapsed.RemainingFragmentation==0 &&
                collapsed.Terminals==0 && collapsed.Terminations==covered.Count && run.Records.Length==1,"repeat collapse");
            Record(history.Length-1,"removed",collapsed);
            Save("repeated-"+factor,trace);
        }
        var high=new Counts{Classifications=int.MaxValue,Reads=1};
        Check(high.Queries==2147483648L,"wide counter");
        high.Classifications=long.MaxValue;
        bool overflow=false;
        try { _=high.Queries; } catch(OverflowException) {overflow=true;}
        Check(overflow,"checked query overflow");
        Save("repeated",rows);
    }
}
