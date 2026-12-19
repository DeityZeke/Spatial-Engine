using static System.Math;
namespace ThroughFlow;

// Each channel keeps its own EF.3B room handles and ledger. Only the primary
// channel owns active pressure. Swap the handle list for the scalar sweep,
// restoring the primary before the next projection or observation.
sealed class Channel
{
    public readonly Room[] Stores;
    public double Input,Output,Stock,PeakError;
    public int First=-1;
    public Channel(World w,bool primary)
    {
        Stores=primary?(Room[])w.Rooms.Clone():w.C.Layout();
    }
    public void Move(World w,int tick,bool pulse,Policy use)
    {
        w.Input=Input;w.Output=Output;
        if(use==Policy.Flux)w.Prepared<Flux>(pulse);
        else if(use==Policy.Weights)w.Prepared<Weights>(pulse);
        else w.Transport(pulse);
        Input=w.Input;Output=w.Output;
        Stock=0;
        foreach(var room in Stores)Stock+=room.Stock;
        PeakError=Max(PeakError,w.Error);
        if(First<0&&Input>0&&Output>=Input*.001)First=tick;
    }
}
readonly struct Flux;
readonly struct Weights;

sealed partial class World
{
    readonly record struct Transfer(int Donor,int Receiver,double Fraction,bool Portal);
    double[]? signed;
    Transfer[]? stencil;
    int used;
    public long Extra=>8L*(signed?.Length??0)+24L*(stencil?.Length??0);

    public void Prepare(Policy policy)
    {
        if(policy==Policy.Flux)
        {
            if(signed==null||signed.Length<Faces.Length)signed=new double[Faces.Length];
            for(int j=0;j<Faces.Length;j++)signed[j]=Dt*Area*U[j];
        }
        else
        {
            if(stencil==null||stencil.Length<Faces.Length)stencil=new Transfer[Faces.Length];
            used=0;
            for(int j=0;j<Faces.Length;j++)
            {
                if(U[j]==0)continue;
                var e=Faces[j];
                double fraction=Abs(Dt*Area*U[j])/Volume;
                stencil[used++]=new(U[j]>0?e.A:e.B,U[j]>0?e.B:e.A,fraction,e.Port>=0||e.Boundary);
            }
        }
    }

    // Preserve EF.3B transfer order, per-owner ledgers and simultaneous apply.
    // R4 stores outgoing fractions. The remaining share stays in the donor.
    public void Prepared<T>(bool pulse) where T:struct
    {
        Array.Clear(delta);
        foreach(var r in Rooms)
        {
            r.Exchange=0;
            r.Dye.CopyTo(Dye,r.Start);
        }
        Enter=Exit=0;
        int n=typeof(T)==typeof(Flux)?Faces.Length:used;
        for(int j=0;j<n;j++)
        {
            int from,to;
            double multiplier;
            bool port;
            if(typeof(T)==typeof(Flux))
            {
                var e=Faces[j];
                double q=signed![j];
                from=q>=0?e.A:e.B;
                to=q>=0?e.B:e.A;
                multiplier=Abs(q);
                port=e.Port>=0||e.Boundary;
            }
            else
            {
                var f=stencil![j];
                from=f.Donor;to=f.Receiver;
                multiplier=f.Fraction;
                port=f.Portal;
            }
            double amount=multiplier*(from>=0?Dye[from]:pulse&&from==-1?1:0);
            if(from>=0)delta[from]-=amount;
            if(to>=0)delta[to]+=amount;
            if(port)
            {
                double mass=typeof(T)==typeof(Flux)?amount:amount*Volume;
                if(from<0)Enter+=mass;
                else Rooms[owner[from]].Exchange-=mass;
                if(to<0)Exit+=mass;
                else Rooms[owner[to]].Exchange+=mass;
            }
        }
        Input+=Enter;Output+=Exit;
        double total=0;
        Error=0;
        foreach(var r in Rooms)
        {
            double sum=0;
            for(int i=0;i<r.Size;i++)
            {
                double d=delta[r.Start+i];
                double c=r.Dye[i]+=typeof(T)==typeof(Flux)?d/Volume:d;
                Check(c>=-1e-10&&c<=1+1e-7,"prepared bounds");
                sum+=c;
            }
            double next=sum*Volume;
            Error=Max(Error,Abs(next-r.Stock-r.Exchange));
            total+=r.Stock=next;
        }
        Error=Max(Error,Abs(total+Output-Input));
        Check(Error<=1e-9*Max(1,Input),"prepared ledger");
    }
}
