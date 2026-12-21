namespace IslandLab;

// Factor the constant, depth-weighted column graph once. Last column fixes the gauge.
sealed class Lid
{
    readonly int n, m;
    readonly double[] factor;
    public long Bytes => factor.LongLength * sizeof(double);

    public Lid(Scene s, int[] bottom)
    {
        n = s.N;
        m = s.Area - 1;
        factor = new double[m * (n+1)];
        for (int i=0;i<=m;i++)
        {
            if (i%n>0) Edge(i,i-1);
            if (i>=n) Edge(i,i-n);
        }
        void Edge(int i,int j)
        {
            int weight = s.Layers - Math.Max(bottom[i],bottom[j]);
            factor[j*(n+1)+n] += weight;
            if (i==m) return;
            factor[i*(n+1)+n] += weight;
            factor[i*(n+1)+n+j-i] = -weight;
        }
        for (int i=0;i<m;i++)
        {
            int lo=Math.Max(0,i-n), end=i*(n+1)+n;
            for (int j=lo;j<=i;j++)
            {
                int at=end+j-i, diag=j*(n+1)+n;
                double v=factor[at];
                for(int k=lo;k<j;k++) v-=factor[end+k-i]*factor[diag+k-j];
                factor[at]=i==j ? Math.Sqrt(v) : v/factor[diag];
            }
        }
    }
    public void Solve(double[] b)
    {
        b[m]=0;
        for(int i=0;i<m;i++)
        {
            int d=i*(n+1)+n;
            double v=b[i];
            for(int j=Math.Max(0,i-n);j<i;j++) v-=factor[d+j-i]*b[j];
            b[i]=v/factor[d];
        }
        for(int i=m-1;i>=0;i--)
        {
            int d=i*(n+1)+n;
            double v=b[i]/factor[d];
            b[i]=v;
            for(int j=Math.Max(0,i-n);j<i;j++) b[j]-=factor[d+j-i]*v;
        }
    }
}
