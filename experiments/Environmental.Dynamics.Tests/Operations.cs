using IslandLab;
static partial class Program
{
    static void Invalid(Action action)
    {
        try{action();}
        catch(Exception ex) when(ex is ArgumentException or ArithmeticException){return;}
        throw new InvalidDataException("Expected rejection");
    }

    static void Operations()
    {
        var deps=typeof(Scalar).Assembly.GetReferencedAssemblies();
        Require(deps.All(x=>x.Name!.StartsWith("System.")),"unexpected dependency");
        Console.WriteLine("Dynamics imports "+string.Join(", ",deps.Select(x=>x.Name)));
        var grid=SectionGrid.Flat(8,8,1,1);
        double[] u=new double[64],w=new double[64];
        // Tiled clockwise cycles, open domain edges closed. Each donor sends exactly .25.
        for(int i=0;i<64;i+=2)if(i%16<8)
        {
            u[i]=1;u[i+1]=-1;w[i]=-1;w[i+8]=1;
        }
        var forward=new Movement(grid,u,w,.25);
        var reverse=new Movement(grid,u.Select(x=>-x).ToArray(),w.Select(x=>-x).ToArray(),.25);
        Invalid(()=>new Movement(grid,u,w,1));
        Invalid(()=>new Movement(grid,u,new double[64],.25));
        Invalid(()=>new Movement(grid,u,w,double.NaN));
        Invalid(()=>new Scalar(grid,u,Scheme.T1));
        Invalid(()=>new Scalar(grid,u,Scheme.T2,3));
        Invalid(()=>new Scalar(grid,u,(Scheme)9));
        double[][] fixtures=[
            [..Enumerable.Range(0,64).Select(i=>Exp(-.1*(Pow(i%8-3,2)+Pow(i/8-3,2))))],
            [..Enumerable.Range(0,64).Select(i=>i>14&&i<35?5d:0)],
            [..Enumerable.Range(0,64).Select(i=>Sin(i*.5))],
            [..Enumerable.Range(0,64).Select(i=>i%8==0?1d:0)]];
        foreach(var scheme in Enum.GetValues<Scheme>())
        {
            var owners=fixtures.Select(v=>new Scalar(grid,v,scheme,scheme==Scheme.T1?.003:null)).ToArray();
            var initial=owners[1].Values.ToArray();
            Invalid(()=>owners[1].Advance(new Movement(SectionGrid.Flat(8,8,1,1),u,w,.25)));
            Require(owners[1].Values.SequenceEqual(initial),"incompatible support mutated");
            for(int t=0;t<32;t++)foreach(var owner in owners)owner.Advance(t<16?forward:reverse);
            for(int k=0;k<fixtures.Length;k++)
            {
                double[] v=owners[k].Values.ToArray(),input=fixtures[k];
                Require(Abs(v.Sum()-input.Sum())<1e-10&&v.Min()>=input.Min()-1e-12&&v.Max()<=input.Max()+1e-12,"inventory");
                Require(owners[k].ScratchBytes==(scheme==Scheme.T0?512:2560),"scratch");
                // Alternate owners above, repeat a single field from its initial state here.
                var copy=new Scalar(grid,input,scheme,scheme==Scheme.T1?.003:null);
                for(int t=0;t<32;t++)copy.Advance(t<16?forward:reverse);
                Require(copy.Values.SequenceEqual(v),"cross-field interference");
            }
            Require(initial.SequenceEqual(fixtures[1]),"held");
        }
        // Air at (1,1) is isolated by a cavity wall. (1,2) is solid above it.
        byte[] faces=[7,3,1, 5,1,0, 5,5,1];
        // Close the incoming edges at (0,1) and (1,0).
        faces[1]=1;faces[3]=1;
        var box=new SectionGrid(3,3,1,1,faces);
        double[] pocket=new double[9];pocket[4]=5;
        var field=new Scalar(box,pocket,Scheme.T2);
        field.Advance(new Movement(box,new double[9],new double[9],1));
        Require(field.Values.SequenceEqual(pocket),"sealed cavity");
        Invalid(()=>new Movement(box,pocket,new double[9],.01));
        Invalid(()=>new Pressure(box));
        // A nonzero cycle below the roof, beside a sealed air cell at 6.
        byte[] wall=[7,3,1, 5,1,0, 1,1,1];
        var local=new SectionGrid(3,3,1,1,wall);
        double[] substance=[1,0,0,0,0,0,7,0,0];
        var moving=new Scalar(local,substance,Scheme.T2);
        var flow=new Movement(local,[1,-1,0,0,0,0,0,0,0],[-1,0,0,1,0,0,0,0,0],.2);
        for(int k=0;k<8;k++)moving.Advance(flow);
        Require(moving.Values[6]==7&&moving.Values[5]==0&&moving.Values[3]>0&&
            Abs(moving.Values.ToArray().Sum()-8)<1e-12,"obstruction");
        var interleaved=new Scalar(grid,fixtures[0],Scheme.T0);
        var isolated=new Scalar(grid,fixtures[0],Scheme.T0);
        for(int k=0;k<8;k++){interleaved.Advance(forward);moving.Advance(flow);}
        for(int k=0;k<8;k++)isolated.Advance(forward);
        Require(interleaved.Values.SequenceEqual(isolated.Values),"domain isolation");
        faces[4]=5;
        Invalid(()=>new SectionGrid(3,3,1,1,faces));
        var solver=new Pressure(grid);
        double[] h=new double[64],v0=new double[64],rhs=new double[64],phi=new double[64];
        h[10]=1;v0[40]=-.5;
        Require(solver.Project(h,v0,rhs,phi)<1e-12&&phi[^1]==0,"band projection");
        Require(solver.Project(h,v0,rhs,phi)<1e-12,"factor reuse");
        Invalid(()=>solver.Project(h,h,rhs,phi));
        var mix=new Diffusion(grid,.1,0,new double[64]);
        Ledger work=new();
        double[] heat=[..fixtures[1]];
        mix.Apply(heat,Field.Thermal,1,ref work);
        Require(Abs(heat.Sum()-fixtures[1].Sum())<1e-10,"thermal exchange");
        Invalid(()=>mix.Apply(heat,Field.Thermal,10,ref work));
        mix.Apply(h,Field.Horizontal,1,ref work);
        mix.Apply(v0,Field.Vertical,1,ref work);
        Require(Forcing.Patch(200,1,2,2)==100&&Forcing.Buoyancy(1,1,9.81,293)==0,"forcing");
        Require(Exchange.Adjust(293,0,0,0)==0&&Exchange.Fall(.0002,5)==0&&Exchange.SolarVector(0).Up==0,"island laws");
        Require(new Atmosphere(new("dry"),minimal:true).Vapour.Length==0,"optional water");
        Console.WriteLine("PASS owned scalar transport, isolated support, independent pressure, mixing and exchange");
    }
}
