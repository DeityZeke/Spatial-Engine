using System.Numerics;
using SpatialLab.Flow;
using SpatialLab.Downstream;

namespace SpatialLab.Scaling;

// For each corner require every incident cell in the sub-box from the owner.
// A single clear permutation cannot justify cutting a blocked edge or vertex.
internal static class Sampling
{
    public static Vector3 Read(DownstreamView view,Vector3 p,int policy,ref long reads,ref long fallbacks)
    {
        var owner=view.Sample(p);
        reads++;
        if(policy==0 || owner.State<=AirState.Solid) return owner.Velocity;
        var q=p-new Vector3(.5f);
        Vector3 lower=new(MathF.Floor(q.X),MathF.Floor(q.Y),MathF.Floor(q.Z));
        Vector3 t=q-lower, sum=default;
        int origin=(t.X>=.5f?1:0)|(t.Y>=.5f?2:0)|(t.Z>=.5f?4:0);
        Span<AirSample> samples=stackalloc AirSample[8];
        float weights=0;
        int loaded=1<<origin;
        samples[origin]=owner;
        for(int i=0;i<8;i++)
        {
            float weight=((i&1)==0?1-t.X:t.X)*((i&2)==0?1-t.Y:t.Y)*((i&4)==0?1-t.Z:t.Z);
            if(weight==0) continue;
            bool safe=true;
            int delta=origin^i;
            for(int bits=delta;bits!=0;bits=(bits-1)&delta)
            {
                int j=origin^bits;
                if((loaded&(1<<j))==0)
                {
                    samples[j]=view.Sample(lower+new Vector3((j&1)+.5f,((j>>1)&1)+.5f,((j>>2)&1)+.5f));
                    loaded|=1<<j;
                    reads++;
                }
                if(samples[j].State<=AirState.Solid){safe=false;break;}
                if(policy==1) break;
            }
            if(!safe)
            {
                if(policy==2) continue;
                fallbacks++;return owner.Velocity;
            }
            sum+=weight*samples[i].Velocity;weights+=weight;
        }
        if(weights==0){fallbacks++;return owner.Velocity;}
        return policy==2?sum/weights:sum;
    }
}
