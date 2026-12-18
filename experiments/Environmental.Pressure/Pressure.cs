using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

sealed partial class Model
{
    // Row zero indices select Block's permanent zero sentinel. The y/z pads
    // are zero in the continuous layout. Rebuild only on an aperture edit.
    readonly record struct Row(int I,int West,int East,int Degree,double Inverse);
    readonly Row[] rows=[];
    readonly double[] rhs=[],r=[],search=[],image=[];

    void Compile()
    {
        int red=0,black=rows.Length/2;
        for(int z=0;z<a.Z;z++)
        for(int y=0;y<a.Y;y++)
        for(int x=0;x<a.X;x++)
        {
            int i=a.At(x,y,z);
            bool open=y<2*scale && z>=scale/2 && z<scale/2+previous*scale/2;
            int west=x==0||x==n&&!open?0:i-1;
            int east=x==a.X-1||x==n-1&&!open?0:i+1;
            int degree=6-(west==0?1:0)-(east==0?1:0)-(y==0||y==a.Y-1?1:0)-(z==0||z==a.Z-1?1:0);
            int index=((x+y+z)&1)==0?red++:black++;
            rows[index]=new(i,west,east,degree,1.0/degree);
        }
        if(red!=black/2 || black!=rows.Length) throw new InvalidDataException("Unequal colors");
    }

    // Red then black, same evaluation order. Keep max out of unchecked
    // sweeps. A nonfinite state must still fail the divergence guard.
    double Sweep(bool check)
    {
        double[] p=a.P;
        int dy=a.Row,dz=a.Plane;
        double peak=0;
        foreach(ref readonly var row in rows.AsSpan())
        {
            int i=row.I;
            double d=(p[row.West]+p[row.East]+p[i-dy]+p[i+dy]+p[i-dz]+p[i+dz]-rhs[i])*row.Inverse-p[i];
            p[i]+=omega*d;
            if(check && Abs(d)>peak) peak=Abs(d);
        }
        return peak;
    }

    void Sor()
    {
        double tolerance=2e-8*h/.25;
        while(++Iterations<=1200)
        {
            bool check=Mode!=Method.Check4 || Iterations%4==0;
            long t=audit?GetTimestamp():0;
            double peak=rows.Length==0?Max(a.Relax(0),a.Relax(1)):Sweep(check);
            if(audit)
            {
                long now=GetTimestamp();
                CoreTicks+=now-t;
                t=now;
            }
            peak=Max(peak,Shift());
            if(audit)
            {
                ShiftTicks+=GetTimestamp()-t;
                if(Iterations==4) Fourth=Measure(out Active4);
            }
            if(!check) continue;
            Tests++;
            if(peak<tolerance) return;
        }
        throw new InvalidDataException("SOR cap");
    }

    double Apply(in Row row,double[] v)
    {
        int i=row.I;
        return row.Degree*v[i]-(v[row.West]+v[row.East]+v[i-a.Row]+v[i+a.Row]+v[i-a.Plane]+v[i+a.Plane]);
    }

    // The sealed Neumann graph has one constant null vector per connected
    // component. Reject incompatible forcing before projecting roundoff away.
    void RemoveMean(double[] values,bool checkForcing)
    {
        int width=count==0?n:2*n;
        for(int start=0;start<2*n;start+=width)
        {
            double sum=0,source=0;
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            {
                int pos=a.At(start,y,z);
                for(int i=pos;i<pos+width;i++)
                {
                    sum+=values[i];
                    if(checkForcing) source+=rhs[i];
                }
            }
            Reductions+=checkForcing?2:1;
            if(checkForcing && !(Abs(source)<1e-10 && Abs(sum)<1e-10))
                throw new InvalidDataException("Incompatible pressure component");
            double mean=sum/(width*a.Z*a.Y);
            for(int z=0;z<a.Z;z++)
            for(int y=0;y<a.Y;y++)
            {
                int pos=a.At(start,y,z);
                for(int i=pos;i<pos+width;i++) values[i]-=mean;
            }
        }
    }

    void Krylov()
    {
        long start=audit?GetTimestamp():0;
        double tolerance=5e-8*h;
        foreach(ref readonly var row in rows.AsSpan()) r[row.I]=-rhs[row.I]-Apply(row,a.P);
        Products++;
        RemoveMean(r,true);
        double dot=0,peak=0;
        foreach(ref readonly var row in rows.AsSpan())
        {
            int i=row.I;
            search[i]=r[i]*row.Inverse;
            dot+=r[i]*search[i];
            peak=Max(peak,Abs(r[i]));
        }
        Tests++; Reductions+=2;
        while(peak>tolerance)
        {
            if(++Iterations>1200) throw new InvalidDataException("PCG cap");
            double denom=0;
            foreach(ref readonly var row in rows.AsSpan())
            {
                int i=row.I;
                image[i]=Apply(row,search);
                denom+=search[i]*image[i];
            }
            Products++; Reductions++;
            if(!(denom>0 && dot>0)) throw new InvalidDataException("PCG breakdown");
            double alpha=dot/denom,next=0;
            peak=0;
            foreach(ref readonly var row in rows.AsSpan())
            {
                int i=row.I;
                a.P[i]+=alpha*search[i];
                r[i]-=alpha*image[i];
                peak=Max(peak,Abs(r[i]));
                next+=r[i]*r[i]*row.Inverse;
            }
            Tests++; Reductions+=2;
            if(audit && Iterations==4)
            {
                CoreTicks+=GetTimestamp()-start;
                Fourth=Measure(out Active4);
                start=GetTimestamp();
            }
            if(peak<=tolerance) break;
            double beta=next/dot;
            foreach(ref readonly var row in rows.AsSpan())
            {
                int i=row.I;
                search[i]=r[i]*row.Inverse+beta*search[i];
            }
            dot=next;
        }
        // Explicitly check the true residual before applying the common
        // sealed aperture constraint. Final face divergence is checked again.
        double actual=0;
        foreach(ref readonly var row in rows.AsSpan())
            actual=Max(actual,Abs(rhs[row.I]+Apply(row,a.P)));
        Products++; Reductions++;
        if(!(actual<=tolerance+1e-13)) throw new InvalidDataException("PCG drift");
        RemoveMean(a.P,false);
        if(audit)
        {
            long t=GetTimestamp();
            CoreTicks+=t-start;
            start=t;
        }
        Shift();
        if(audit) ShiftTicks+=GetTimestamp()-start;
    }
}
