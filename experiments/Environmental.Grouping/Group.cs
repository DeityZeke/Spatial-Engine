using static System.Math;
namespace Rooms;

// One sealed pressure component. Reference existing stores. No cell arrays here.
sealed class Group
{
    public readonly int[] Ids;
    public readonly Zone[] Zones;
    public readonly Door[] Doors;
    public bool Touched,Active;
    public int Sweeps;
    readonly double[] delta;
    readonly double[,]? factor;
    readonly (int A,int B)[] ends;
    public long Backing=>Ids.Length*12L+8L*ends.Length+8L*(factor?.Length??0);
    public Group(int[] ids,Zone[] rooms,Door[] doors)
    {
        Ids=ids;Doors=doors;
        Zones=ids.Select(i=>rooms[i]).ToArray();
        delta=new double[ids.Length];
        ends=doors.Select(d=>(Array.BinarySearch(ids,d.L),Array.BinarySearch(ids,d.R))).ToArray();
        if(doors.Length==0)return;
        bool chain=doors.Length==ids.Length-1;
        for(int k=0;k<doors.Length;k++)chain&=ends[k]==(k,k+1);
        if(chain)return;
        // Factor the grounded room Laplacian once per aperture configuration.
        // Only used on the small branched and cyclic fixtures.
        int n=ids.Length;
        factor=new double[n,n];
        for(int i=0;i<doors.Length;i++)
        {
            var (a,b)=ends[i];int area=doors[i].Count;
            factor[a,a]+=area;factor[b,b]+=area;factor[a,b]-=area;factor[b,a]-=area;
        }
        for(int i=1;i<n;i++)
        for(int j=1;j<=i;j++)
        {
            double value=factor[i,j];
            for(int k=1;k<j;k++)value-=factor[i,k]*factor[j,k];
            factor[i,j]=i==j?Sqrt(value):value/factor[j,j];
            if(!double.IsFinite(factor[i,j])||i==j&&factor[i,j]<=0)throw new InvalidDataException("disconnected plan");
        }
    }
    void Refresh()
    {
        foreach(var d in Doors)d.Copy(-1);
    }
    public void Begin()
    {
        foreach(var d in Doors)d.PredictHalo();
        foreach(var z in Zones)z.Predict();
    }
    public void Pressure()
    {
        foreach(var d in Doors)d.Normal(true);
        foreach(var z in Zones)z.BeginPressure();
        Refresh();
    }
    double Balance()
    {
        double peak=0;
        if(factor==null)
        {
            // EF.2B on a sealed chain. Every link is a bridge.
            for(int j=0;j<Doors.Length;j++)
            {
                double mean=Doors[j].Mean(false);
                peak=Max(peak,Abs(mean));
                delta[j+1]=delta[j]+mean;
            }
        }
        else
        {
            Array.Clear(delta);
            // Net incoming flow, retaining any divergence-free cycle flow.
            for(int j=0;j<Doors.Length;j++)
            {
                var (a,b)=ends[j];
                double flux=Doors[j].Count*Doors[j].Mean(false);
                delta[a]-=flux;delta[b]+=flux;
            }
            delta[0]=0;
            for(int i=1;i<delta.Length;i++)
            {
                for(int j=1;j<i;j++)delta[i]-=factor[i,j]*delta[j];
                delta[i]/=factor[i,i];
            }
            for(int i=delta.Length-1;i>=1;i--)
            {
                for(int j=i+1;j<delta.Length;j++)delta[i]-=factor[j,i]*delta[j];
                delta[i]/=factor[i,i];
            }
            foreach(var (a,b) in ends)peak=Max(peak,Abs(delta[a]-delta[b]));
        }
        for(int i=1;i<Zones.Length;i++)Zones[i].Shift(0,delta[i]);
        for(int j=0;j<Doors.Length;j++)
        {
            var (a,b)=ends[j];
            Doors[j].Shift(delta[a],delta[b]);
        }
        return peak;
    }
    public bool Sweep(bool plain)
    {
        if(++Sweeps>(plain?20000:800))throw new InvalidDataException("pressure limit");
        double peak=0;
        for(int color=0;color<2;color++)
        {
            foreach(var z in Zones)peak=Max(peak,z.Relax(color));
            Refresh();
        }
        if(!plain&&Doors.Length>0)peak=Max(peak,Balance());
        return peak<(plain?1e-11:2e-8);
    }
    public double Finish()
    {
        foreach(var z in Zones)z.Correct();
        foreach(var d in Doors)d.Normal(false);
        double div=0;
        foreach(var z in Zones)div=Max(div,z.TransferInterior());
        foreach(var d in Doors)d.Transfer();
        return div;
    }
}
