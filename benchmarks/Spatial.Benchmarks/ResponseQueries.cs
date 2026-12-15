using System.Diagnostics;
using SpatialLab;

// Diagnostic only. One bounded cycle outside timing, one world, strictly increasing publication revisions.
internal sealed class ResponseQueries
{
    private readonly record struct Query(OccupancyView View, VoxelRay Ray, RayQuery Mode, int? Depth, int Work);
    private readonly HashSet<GridPoint> _cells = [];
    private readonly List<Query> _calls = [];
    private readonly HashSet<DomainPoint> _directions = [];
    private readonly HashSet<Query> _distinct = [];
    private readonly HashSet<(long, GridPoint)> _barriers = [];
    private readonly TreeRayTrace _trace = new(256,256,false);
    private long _roots, _nodes, _fine;
    private int _hit, _miss, _unknown, _witnesses;

    public void Cells(DomainPoint[] positions)
    {
        foreach (var p in positions) _cells.Add(new((long)Math.Floor(p.X), (long)Math.Floor(p.Y), (long)Math.Floor(p.Z)));
    }

    public OccupancyView Record(OccupancyView view) => new(new OccupancyRayRecording(view, (ray,mode,depth,work,revision,answer) =>
    {
        Query q = new(view,ray,mode,depth,work);
        _calls.Add(q);
        _directions.Add(ray.Direction);
        _distinct.Add(q);
        var traced = TreeRayTraversal.Query((TreeSnapshot)view.Backing, ray, mode, depth, work, _trace);
        if (_trace.Truncated || traced.Proof != answer.Proof || traced.Stop != answer.Stop)
            throw new InvalidOperationException("Diagnostic traversal mismatch");
        _roots += _trace.RootProbes;
        _nodes += _trace.NodeVisits;
        _fine += _trace.LocalSteps;
        switch (answer.Proof)
        {
            case RayProof.Hit:
                _hit++;
                var witness = mode == RayQuery.Any ? view.Cast(ray, RayQuery.Closest) : answer;
                if (witness is { Proof: RayProof.Hit, Candidate: { } hit })
                {
                    _witnesses++;
                    _barriers.Add((revision,hit.Cell));
                }
                break;
            case RayProof.Miss: _miss++; break;
            default: _unknown++; break;
        }
    }));

    public object Report()
    {
        var queries = _calls.ToArray();
        var us = new double[7];
        for (int r = -2; r < us.Length; r++)
        {
            int hits = 0;
            long start = Stopwatch.GetTimestamp();
            foreach (var q in queries)
                if (q.View.Cast(q.Ray,q.Mode,q.Depth,q.Work).Proof == RayProof.Hit) hits++;
            double elapsed = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            if (hits != _hit) throw new InvalidOperationException("Replay mismatch");
            if (r >= 0) us[r] = elapsed;
        }
        return new { Calls = queries.Length, Unique = _distinct.Count, Directions = _directions.Count, Cells = _cells.Count,
            Hits = _hit, Misses = _miss, Unresolved = _unknown, Witnesses = _witnesses, UniqueBarriers = _barriers.Count,
            RootProbes = _roots, NodeVisits = _nodes, FineSteps = _fine, CastReplayUs = us };
    }
}
