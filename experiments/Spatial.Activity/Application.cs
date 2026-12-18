using System.Numerics;
namespace Spatial.Activity;

public enum Execution { Full, Mask, Indices, Hybrid }
public enum Publication { Copy, Layout, Pages }

public sealed partial class Plume
{
    public Execution Application {get;init;}
    public bool NativeLayers {get;init;}
    public bool Transport {get;init;}=true;
    public long Applied,NativeBlocks,NativeValues,Underflows;

    bool Direct(Cell key,Brick b,double keep)
    {
        // Constant staged change per stored scalar, including a change shared across one layer.
        int n=b.Data.Length,run=b.Delta.Length/n;
        for(int j=0;j<n;j++)
        {
            int start=j*run;
            double x=b.Data[j],delta=b.Delta[start];
            if(Transport)
                for(int k=start+1;k<start+run;k++)if(b.Delta[k]!=delta)return false;
            double next=(x+delta)*keep;
            // Delegate new membership and all exceptional arithmetic to ordinary application.
            if(!(next>=0&&double.IsFinite(next))||(x>0)!=(next>0))return false;
        }
        for(int j=0;j<n;j++)
        {
            double x=b.Data[j],m=x+b.Delta[j*run],next=m*keep;
            if(next!=x){b.Data[j]=next;b.Frozen=null;}
            Dissipated+=(m-next)*run;
            if(Diagnostics is {} t)
                for(int k=j*run;k<(j+1)*run;k++)
                {
                    if(x!=next)t.Modified.Add(key.At(k,e));
                    if(m!=next)t.Fading.Add(key.At(k,e));
                }
        }
        if(Transport)Array.Clear(b.Delta);
        NativeBlocks++;NativeValues+=n;Applied+=n;
        Diagnostics?.Native.Add(key);b.Changed=0;
        return true;
    }

    void Apply(Cell key,Brick b,double keep)
    {
        if(b.Data.Length!=b.Delta.Length)
        {
            if(NativeLayers&&sources.Count==0&&Direct(key,b,keep))return;
            b.Expand();Refinements++;
        }
        ulong mask=b.Changed|(Decay==0?0:b.Mask[0]);
        b.Changed=0;
        if(Application==Execution.Full||e!=4||Application==Execution.Hybrid&&BitOperations.PopCount(mask)>=32)
        {
            Applied+=b.Data.Length;
            for(int i=0;i<b.Data.Length;i++)Commit(key,b,i,keep);
        }
        else if(Application==Execution.Indices)
        {
            Span<byte> indices=stackalloc byte[64];
            int count=0;
            for(;mask!=0;mask&=mask-1)indices[count++]=(byte)BitOperations.TrailingZeroCount(mask);
            Applied+=count;
            for(int j=0;j<count;j++)Commit(key,b,indices[j],keep);
        }
        else for(;mask!=0;mask&=mask-1)
        {
            Applied++;Commit(key,b,BitOperations.TrailingZeroCount(mask),keep);
        }
    }
    void Commit(Cell key,Brick b,int i,double keep)
    {
        double x=b.Data[i],m=x+b.Delta[i];b.Delta[i]=0;
        if(m==0&&x==0)return;
        double next=m*keep;
        if(next==0&&m>0)Underflows++;
        b.Store(i,next);Dissipated+=m-next;
        if(Diagnostics is {} t)
        {
            if(x!=next)t.Modified.Add(key.At(i,e));
            if(m!=next)t.Fading.Add(key.At(i,e));
        }
    }
}
