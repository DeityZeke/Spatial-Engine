extern alias frozen;
using HistoricalScalar=frozen::Slice;
using IslandLab;

static partial class Compare
{
    static void Reject(Action operation)
    {
        try{operation();}
        catch(Exception e)when(e is ArgumentException or InvalidDataException or OverflowException){return;}
        throw new Exception("Invalid input accepted");
    }
    static (double[][] Initial,double[] U,double[] W) Inputs(int count,int n=64)
    {
        double Psi(int x,int z)=>x==0||z==0||x==n||z==n?0:.12*n/PI*Sin(PI*x/n)*Sin(PI*z/n);
        double[] u=new double[n*n],w=new double[n*n];
        var initial=Enumerable.Range(0,count).Select(_=>new double[n*n]).ToArray();
        for(int i=0;i<n*n;i++)
        {
            int x=i/n,z=i%n;
            u[i]=Psi(x+1,z+1)-Psi(x+1,z);
            w[i]=Psi(x,z+1)-Psi(x+1,z+1);
            for(int k=0;k<count;k++)
                initial[k][i]=k switch
                {
                    0=>Sin((x+z)*2*PI/n),
                    1=>Exp(-.02*(Pow(x-n/2,2)+Pow(z-n/2,2))),
                    2=>x>n/4&&x<n/2&&z<n/2?1:0,
                    3=>z==0?1:0,
                    _=>.5+.5*Cos(k*x+.14*z)
                };
        }
        return(initial,u,w);
    }
    static void Scalars()
    {
        foreach(int count in new[]{1,2,4,8})
        {
            var (initial,u,w)=Inputs(count,32);
            var fields=Enum.GetValues<Pass>().Select(_=>new Passive(32,32,initial,u,w)).ToArray();
            // Independent archived T0 on unit spacing. One prescribed owner per quantity.
            var archived=initial.Select(v=>{
                var x=new HistoricalScalar(new("passive",Width:32,Lid:32,Dx:1,Dz:1,Single:true),false);
                v.CopyTo(x.T,0);return x;
            }).ToArray();
            for(int t=0;t<64;t++)
            {
                if(t==32)
                {
                    for(int i=0;i<u.Length;i++){u[i]=-u[i];w[i]=-w[i];}
                    foreach(var p in fields)p.Supply(u,w);
                }
                foreach(var pass in Enum.GetValues<Pass>())fields[(int)pass].Advance(pass);
                for(int k=0;k<count;k++)
                {
                    var x=archived[k];u.CopyTo(x.U,0);w.CopyTo(x.W,0);x.Prescribed(1);
                    foreach(var p in fields)Same(x.T,p.Field(k).ToArray(),"field interference");
                    Need(Abs(x.T.Sum()-initial[k].Sum())<1e-9&&x.T.Min()>=initial[k].Min()-1e-12&&x.T.Max()<=initial[k].Max()+1e-12,"scalar");
                }
            }
            Need(fields[0].PreparedBytes==0&&fields[2].Preparations==2&&fields[3].Preparations==2,"invalidation");
            var bad=(double[])u.Clone();bad[^1]=1;
            Reject(()=>fields[2].Supply(bad,w));bad[^1]=0;bad[3]=double.NaN;
            Reject(()=>fields[2].Supply(bad,w));Reject(()=>fields[2].Supply(u,new double[w.Length]));
            Need(fields[2].Read(3)==(u[3],w[3]),"failed supply");
            Console.WriteLine($"PASS {count} passive scalars, 64 steps x 4 paths, reversed motion, exact frozen donor");
        }
        foreach(int method in new[]{1,2})
        {
            var (values,u,w)=Inputs(4,32);
            Case s=new("limited",Width:32,Lid:32,Dx:1,Dz:1,Single:true,Method:method);
            var owners=values.Select(v=>{var x=new Slice(s,false);v.CopyTo(x.T,0);return x;}).ToArray();
            foreach(var x in owners){u.CopyTo(x.U,0);w.CopyTo(x.W,0);}
            for(int t=0;t<32;t++)foreach(var x in owners)x.Prescribed(1);
            for(int k=0;k<4;k++)
            {
                var x=new HistoricalScalar(Historical(s),false);
                values[k].CopyTo(x.T,0);u.CopyTo(x.U,0);w.CopyTo(x.W,0);
                for(int t=0;t<32;t++)x.Prescribed(1);
                Same(x.T,owners[k].T,"limiter ownership");
            }
            Console.WriteLine($"PASS T{method} interleaved vs independent limiting");
        }
    }
    static void Contracts()
    {
        Scalars();
        Reject(()=>new Atmosphere(new("dry",Rain:true)));
        Reject(()=>new Atmosphere(new("wet",Moist:true),minimal:true));
        Reject(()=>new Slice(new("bad",Method:3),true));
        Reject(()=>new Slice(new("bad",Mode:-1),true));
        Reject(()=>new Slice(new("bad",Coefficient:-1),true));
        foreach(string kind in new[]{"pulse","ridge"})
        foreach(bool mask in new[]{false,true})
        foreach(long shift in new[]{0,1L<<34,-(1L<<34)})
        {
            Case s=new("check",kind,Method:2,Mode:3);
            var direct=new Slice(s,true,true);
            Grid g=new(new(shift-1,-shift+3,7),64,1,12,375,150,2,1,2);
            var world=Register(g,direct.Heights);
            var v=world.Publish();
            var cache=new Columns();
            var shape=cache.Acquire(v,g,mask);
            var old=new Slice(s,true,false,shape);
            old.Advance(600);direct.Advance(600);
            Same(old.T,direct.T,"terrain");Same(old.W,direct.W,"wind");
            var held=old.Publish();
            var p=g.Point(4,0,0);
            world.Set(p,PointOccupancy.Nonresident);world.Discard();
            Need(cache.Acquire(world.Publish(),g,mask)==shape,"cancel");
            world.Set(p,PointOccupancy.Nonresident);
            Reject(()=>cache.Acquire(world.Publish(),g,mask));
            Need(cache.Acquire(v,g,mask)==shape,"failure isolation");
            world.Set(p,PointOccupancy.Occupied);
            Reject(()=>cache.Acquire(world.Publish(),g,mask));
            world.Set(p,PointOccupancy.Empty);
            for(int j=0;j<2;j++)for(int i=0;i<2;i++)world.Set(g.Point(4+i,0,2+j),PointOccupancy.Occupied);
            Reject(()=>cache.Acquire(world.Publish(),g,mask));
            for(int j=0;j<2;j++)for(int i=0;i<2;i++)world.Set(g.Point(4+i,0,j),PointOccupancy.Occupied);
            world.Set(g.Point(0,1,0),PointOccupancy.Nonresident);
            var edited=cache.Acquire(world.Publish(),g,mask);
            var fresh=new Slice(s,true,true,edited);
            Need(edited.Height(2)==2&&shape.Height(2)==0&&fresh.Active==old.Active-2&&v.GetCell(p)==PointOccupancy.Empty,"history");
            Reject(()=>fresh.Load(held));
            Reject(()=>fresh.Publish().Read(s,-11000,10));
            Reject(()=>new Slice(s with{Dx=750},true,true,edited));
            fresh.Advance(600);old.Advance(1200);direct.Advance(1200);
            Same(old.T,direct.T,"retained domain");
            Need(held.Time==600&&held.Read(s,-11000,10)==held.T[24],"held observation");
            var other=Register(g,direct.Heights).Publish();
            Need(cache.Acquire(other,g,mask).Height(2)==0,"independent world");
            Console.WriteLine($"PASS {kind} mask={mask} translation={shift} refinement, gaps, mixed, overhang, edit, discard, held, restart rejection");
        }
        foreach(string kind in new[]{"pulse","ridge"})
        {
            var old=new HistoricalScalar(new("projection",kind),true);
            var grid=new SectionGrid(old.Floor,old.Z,old.Dx,old.Dz);
            var pressure=new Pressure(grid);
            double[] u=new double[old.N],w=new double[old.N],rhs=new double[old.N],phi=new double[old.N];
            for(int i=0;i<old.N;i++){if(grid.East(i))u[i]=Sin(i);if(grid.Up(i))w[i]=Cos(i);}
            u.CopyTo(old.U,0);w.CopyTo(old.W,0);
            old.Project(old.U,old.W);
            Need(pressure.Project(u,w,rhs,phi)<1e-10,"projected divergence");
            Same(old.U,u,"east projection");Same(old.W,w,"up projection");
            u[^1]=1;Reject(()=>pressure.Project(u,w,rhs,phi));
        }
        Console.WriteLine("PASS independent flat and ridge projection, wall rejection");
        Console.WriteLine("PASS contracts");
    }
}
