extern alias immediate;
using Old=immediate::Slice;

static partial class Compare
{
    static readonly string[] Operators=["Constant","Waves","Donor","Limited","FourLimited","Projection",
        "Thermal","Horizontal","Vertical","Combined","Restart"];

    // Pair complete operator clients. Original pressure, mixing and prescribed APIs require Slice.
    // Construction includes the minimum compatible owner. Hot intervals reuse every array.
    static Row Operator(string name,bool original)
    {
        Row r=new();
        if(name is "Constant" or "Waves")
        {
            bool constant=name=="Constant";
            r.Steps=131072;r.Active=1;
            r.Begin();
            long start=GetTimestamp();
            var before=original?OldWind(constant,37):null;
            var after=original?null:NewWind(constant,37);
            r.InitMs=Ms(GetTimestamp()-start);
            long bytes=Alloc();start=GetTimestamp();
            double check=0;
            if(before!=null)
                for(int i=0;i<r.Steps;i++)check+=before.Sample(new(i*.25,1,-i*.125),i/60d).Z;
            else
                for(int i=0;i<r.Steps;i++)check+=after!.Sample(new(i*.25,1,-i*.125),i/60d).Z;
            r.AdvanceMs=Ms(GetTimestamp()-start);r.AdvanceAllocB=Alloc()-bytes;
            r.End();r.InitAllocB=r.AllocB-r.AdvanceAllocB;
            r.Checksum=check;r.Finish([]);return r;
        }
        const int n=32;
        int count=name=="FourLimited"?4:1;
        bool project=name=="Projection",restart=name=="Restart";
        bool scalar=name is "Donor" or "Limited" or "FourLimited";
        int method=name=="Donor"?0:scalar||restart?2:0;
        var (initial,u,w)=Inputs(count,n);
        Case s=new(name,Dx:37.5,Dz:37.5,Width:1200,Lid:1200,Mode:scalar||project?0:3,Method:method);
        var prior=Baseline(s);
        int length=n*n;
        if(project)u[25]+=.25;
        r.Steps=project?48:restart?128:160;r.Active=length;
        if(!restart&&!project)r.Seconds=r.Steps*(scalar?s.Dx:1);
        Old[]? old=null;
        Scalar[]? fields=null;
        Movement? flow=null;
        Diffusion? mix=null;
        Pressure? factor=null;
        Slice? current=null;
        Frame? frame=null;
        immediate::Frame? saved=null;
        double[] x=[],z=[],rhs=[],phi=[],heat=[];
        Ledger ledger=new();immediate::Ledger historical=new();
        r.Begin();
        long alloc=Alloc(),t=GetTimestamp();
        if(original)
        {
            old=new Old[count];
            for(int k=0;k<count;k++)
            {
                var b=old[k]=new(prior,project||restart);
                initial[k].CopyTo(b.T,0);u.CopyTo(b.U,0);w.CopyTo(b.W,0);
                r.FactorMs+=Ms(b.Setup);r.FactorB+=b.FactorBytes;
                r.StateB+=8L*(4*length+2*n);r.MeshB+=4*n;
                r.ScratchB+=b.Logical-b.FactorBytes-8L*(4*length+2*n)-4*n;
            }
            if(restart)saved=old[0].Publish();
        }
        else if(restart)
        {
            current=new(s,true);
            initial[0].CopyTo(current.T,0);u.CopyTo(current.U,0);w.CopyTo(current.W,0);
            frame=current.Publish();r.FactorMs=Ms(current.Setup);r.FactorB=current.FactorBytes;
            r.StateB=8L*(4*length+2*n);r.MeshB=4*n;r.ScratchB=current.Logical-r.FactorB-r.StateB-r.MeshB;
        }
        else
        {
            var grid=SectionGrid.Flat(n,n,s.Dx,s.Dz);
            r.MeshB=grid.Bytes;
            if(scalar)
            {
                flow=new(grid,u,w,s.Dx);
                fields=new Scalar[count];r.StateB=flow.Bytes;
                for(int k=0;k<count;k++)
                {
                    fields[k]=new(grid,initial[k],(Scheme)method);
                    r.StateB+=fields[k].StateBytes;r.ScratchB+=fields[k].ScratchBytes;
                }
            }
            else if(project)
            {
                x=[..u];z=[..w];rhs=new double[length];phi=new double[length];
                long ft=GetTimestamp();factor=new(grid);r.FactorMs=Ms(GetTimestamp()-ft);
                r.StateB=r.ScratchB=16L*length;r.FactorB=factor.Bytes;
            }
            else
            {
                mix=new(grid,s.Coefficient,s.Slope,new double[length]);
                if(name is "Thermal" or "Combined")heat=[..initial[0]];
                if(name is "Horizontal" or "Combined")x=[..u];
                if(name is "Vertical" or "Combined")z=[..w];
                r.StateB=8L*(heat.Length+x.Length+z.Length);r.ScratchB=8L*length;
            }
        }
        if(restart)r.HistoryB=8L*(4*length+n);
        r.InitMs=Ms(GetTimestamp()-t);r.InitAllocB=Alloc()-alloc;
        alloc=Alloc();t=GetTimestamp();
        for(int j=0;j<r.Steps;j++)
        {
            if(old!=null)
            {
                var b=old[0];
                if(scalar){foreach(var owner in old)owner.Prescribed(s.Dx);}
                else if(project){u.CopyTo(b.U,0);w.CopyTo(b.W,0);b.Project(b.U,b.W);}
                else if(restart)b.Load(saved!);
                else
                {
                    if(name is "Horizontal" or "Combined")b.Diffuse(b.U,Old.Field.Horizontal,1,ref historical);
                    if(name is "Vertical" or "Combined")b.Diffuse(b.W,Old.Field.Vertical,1,ref historical);
                    if(name is "Thermal" or "Combined")b.Diffuse(b.T,Old.Field.Thermal,1,ref historical);
                }
            }
            else if(scalar){foreach(var field in fields!)field.Advance(flow!);}
            else if(restart)current!.Load(frame!);
            else if(project){u.CopyTo(x,0);w.CopyTo(z,0);r.Div=factor!.Project(x,z,rhs,phi);}
            else
            {
                if(x.Length>0)mix!.Apply(x,Field.Horizontal,1,ref ledger);
                if(z.Length>0)mix!.Apply(z,Field.Vertical,1,ref ledger);
                if(heat.Length>0)mix!.Apply(heat,Field.Thermal,1,ref ledger);
            }
        }
        r.AdvanceMs=Ms(GetTimestamp()-t);r.AdvanceAllocB=Alloc()-alloc;
        r.End();
        void Sum(ReadOnlySpan<double> values)
        {
            for(int j=0;j<values.Length;j++)r.Checksum+=(j+1)*values[j];
        }
        if(scalar)for(int k=0;k<count;k++)
        {
            if(old!=null)Sum(old[k].T);else Sum(fields![k].Values);
        }
        else
        {
            if(project||restart||name is "Horizontal" or "Combined")Sum(old?[0].U??current?.U??x);
            if(project||restart||name is "Vertical" or "Combined")Sum(old?[0].W??current?.W??z);
            if(restart||name is "Thermal" or "Combined")Sum(old?[0].T??current?.T??heat);
        }
        r.Finish([]);return r;
    }
    static void OperationsTiming(string dir,int worker)
    {
        using var log=File.CreateText($"{dir}/ops{worker}.csv");
        var fields=typeof(Row).GetFields();
        log.WriteLine("worker,rep,order,job,lane,"+string.Join(",",fields.Select(f=>f.Name)));
        for(int rep=-1;rep<=3;rep++)
        for(int j=0;j<Operators.Length;j++)
        {
            int index=(worker+rep+j+1)%Operators.Length;
            string op=Operators[index];
            double? answer=null;
            for(int i=0;i<2;i++)
            {
                bool original=((index+i+worker+rep)&1)==0;
                var row=Operator(op,original);
                answer??=row.Checksum;
                log.WriteLine($"{worker},{rep},{i},Op{op},{(original?"Frozen":"Direct")},"+string.Join(",",fields.Select(f=>f.GetValue(row))));
                Need(answer==row.Checksum&&row.Div<1e-10,op+" operator output");
            }
        }
    }
}
