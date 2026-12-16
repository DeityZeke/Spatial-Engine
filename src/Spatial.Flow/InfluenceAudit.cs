namespace SpatialLab.Flow;

// Only the laboratory attaches an audit. Arrays are indexed by travel plane then lane.
internal struct InfluencePoint
{
    internal double Incoming,Exchange,Restoration;
    internal int OpenUntil,Until;
    internal bool Face,Shared,Exposed,Restore;
}

internal sealed class InfluenceAudit(int volume)
{
    internal readonly InfluencePoint[] Points=new InfluencePoint[volume];
    internal Action<int,double[],int[]>? Before;
    internal Func<int,int,int,double,double>? Transfer;
    internal int Order;
    internal int Offset;

    internal void Start(int k,double[] input,int[] expiry)
    {
        Offset=k*input.Length;
        Before?.Invoke(k,input,expiry);
        for(int i=0;i<input.Length;i++)
        {
            ref var p=ref Points[Offset+i];
            p.Incoming=input[i];
            p.OpenUntil=p.Until=expiry[i];
        }
    }

    internal void Face(int i,int j,bool shared)
    {
        ref var a=ref Points[Offset+i];
        ref var b=ref Points[Offset+j];
        a.Face=b.Face=true;
        a.Shared|=shared;b.Shared|=shared;
    }

    internal void Recovery(int i,int end,bool exposed,bool restore,double delta,double added)
    {
        ref var p=ref Points[Offset+i];
        p.Until=end;p.Exposed=exposed;p.Restore=restore;p.Exchange=delta;p.Restoration=added;
    }

    internal double Fold(int i,Span<double> values)
    {
        if(Order==1) values.Reverse();
        if(Order==2) return values[0]+((values[1]+values[2])+(values[3]+values[4]));
        if(Order==3) return ((values[0]+values[1])+values[2])+(values[3]+values[4]);
        if(Order==4)
        {
            uint state=(uint)(1729+Offset+i);
            for(int n=4;n>0;n--)
            {
                state=unchecked(state*1664525+1013904223);
                int j=(int)(state%(n+1));
                (values[n],values[j])=(values[j],values[n]);
            }
        }
        double result=0;
        foreach(double v in values) result+=v;
        return result;
    }
}
