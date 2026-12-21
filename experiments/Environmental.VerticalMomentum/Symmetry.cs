using IslandLab;
#if REVERSE
namespace IslandLab
{
    sealed partial class Atmosphere
    {
        // On the flat straight coast the matrix is invariant to north reflection.
        sealed class Lid(Scene scene,int[] bottom)
        {
            readonly global::IslandLab.Lid solver=new(scene,bottom);
            public long Bytes=>solver.Bytes;
            public void Solve(double[] b)
            {
                void Reflect()
                {
                    int n=scene.N;
                    for(int y=0;y<n/2;y++)for(int x=0;x<n;x++)
                    {
                        int i=y*n+x,j=(n-y-1)*n+x;
                        (b[i],b[j])=(b[j],b[i]);
                    }
                }
                Reflect();solver.Solve(b);Reflect();
            }
        }
    }
}
#endif
static partial class Program
{
    static void Symmetry(string dir)
    {
#if REVERSE
        string[] ids=["Order"];
#else
        string[] ids=["Coast","Repeat","CoastB","Perturb","Mirror","Tiny","Fine"];
#endif
        foreach(string id in ids)
        {
            long start=GetTimestamp();
            int n=id=="Fine"?48:32,k=id=="CoastB"?12:6,m=n*n;
            Atmosphere a=new(new(id,"coast",N:n,Layers:k));
            Slice b=new(new(id,"solar",Dx:a.S.Dx,Dz:a.S.Dz,Dt:12,Single:true),false);
            double eps=id switch {"Perturb" or "Mirror"=>1e-5,"Tiny"=>1e-7,_=>0};
            int offset=(id=="Mirror"?n-1-n/4:n/4)*n+n/2;
            a.Theta[offset]+=eps;a.Theta[offset+1]-=eps;
            var archive=File.ReadAllLines($"docs/evidence/ed.1a/profiles/{(k==6?"Coast":"CoastB")}-hourly.csv");
            var names=archive[0].Split(',');
            string path=$"{dir}/{id}";
            using var file=new StreamWriter(path+".csv");
            file.WriteLine("s,thetaVar,uVar,vVar,wVar,maxRange,maxV,edgeRms,interiorRms,rising,sinking,spacing,peakW,peakDown,maxTvsB,maxUvsB,maxWvsB,rmsWvsB,energyError,closure,wall");
            var frames=new List<object>();
            int plane=((int)(1200/a.S.Dz)-1)*m;
            double first=-1,roundoff=-1,physical=-1,early=0;
            void Detect()
            {
                if(physical>=0)return;
                double spread=0;
                for(int i=0;i<m*k;i++)
                {
                    int j=i/m*m+i%n;
                    spread=Max(spread,Max(Max(Abs(a.W[i]-a.W[j]),Abs(a.U[i]-a.U[j])),
                        Max(Abs(a.Theta[i]-a.Theta[j]),Abs(a.V[i]))));
                }
                if(spread>0&&first<0)first=a.Time;
                if(spread>1e-12&&roundoff<0)roundoff=a.Time;
                if(spread>.01&&physical<0)physical=a.Time;
            }
            for(int t=0;t<=16*3600;t+=300)
            {
                while(a.Time<t){a.Step(t-a.Time);Detect();}
                b.Advance(t);Detect();
                double range=0,edge=0,mid=0,maxT=0,maxU=0,maxW=0,rms=0;
                int ne=0,nm=0;
                double[] vars=new double[4];
                for(int z=0;z<k;z++)for(int x=0;x<n;x++)
                {
                    int i=z*m+x,j=x*k+z,v=0;
                    foreach(var f in new[]{a.Theta,a.U,a.V,a.W})
                    {
                        double sum=0,min=double.MaxValue,max=double.MinValue;
                        for(int y=0;y<n;y++)
                        {
                            double d=f[i+y*n]-f[i];
                            sum+=d;min=Min(min,d);max=Max(max,d);
                        }
                        range=Max(range,max-min);
                        for(int y=0;y<n;y++)
                        {
                            int at=i+y*n;
                            double d=f[at]-f[i]-sum/n;
                            vars[v]+=d*d/a.Active;
                            if(v!=3)continue;
                            if(y<n/8||y>=7*n/8){edge+=d*d;ne++;}
                            else{mid+=d*d;nm++;}
                            maxT=Max(maxT,Abs(a.Theta[at]-b.T[j]));
                            maxU=Max(maxU,Abs(a.U[at]-b.U[j]));
                            maxW=Max(maxW,Abs(a.W[at]-b.W[j]));
                            rms+=Pow(a.W[at]-b.W[j],2);
                        }
                        v++;
                    }
                }
                var map=a.W[plane..(plane+m)];
                int up=map.Count(w=>w>.01),down=map.Count(w=>w<-.01);
                double peak=a.W.Max(),low=a.W.Min(),leak=a.Blocked();
                Require(leak==0,"wall");
                if(id is "Coast" or "CoastB")
                {
                    if(t<=21600)early=Max(early,Max(maxT,Max(maxU,maxW)));
                    if(t%3600==0)
                    {
                        string[] line=archive[1+t/3600].Split(',');
                        double Value(string key)=>double.Parse(line[Array.IndexOf(names,key)]);
                        Require(up==Value("upKm2")/.5625&&down==Value("downKm2")/.5625&&
                            Abs(peak-Value("peakW"))<1e-8&&Abs(low-Value("minW"))<1e-8,$"archive {id} {t}");
                    }
                }
                // Mean distance between starts of alongshore half-height bands on the peak x.
                int col=Array.IndexOf(map,map.Max())%n;
                double cutoff=Max(.01,map.Max()*.5);
                var starts=Enumerable.Range(0,n).Where(y=>map[y*n+col]>cutoff&&
                    (y==0||map[(y-1)*n+col]<=cutoff)).ToArray();
                string spacing=starts.Length<2?"":((starts[^1]-starts[0])*a.S.Dx/(starts.Length-1)).ToString();
                file.WriteLine($"{t},{string.Join(',',vars)},{range},{a.V.Max(Abs)},{Sqrt(edge/ne)},{Sqrt(mid/nm)},{up},{down},{spacing},{peak},{low},{maxT},{maxU},{maxW},{Sqrt(rms/a.Active)},{a.Balance().EnergyError},{a.WorstResidual},{leak}");
                if(t%900==0)frames.Add(new{t,n,map,up,down,section=Enumerable.Range(0,n).Select(x=>b.W[x*k+plane/m]).ToArray()});
                Require(GetElapsedTime(start).TotalSeconds<899,"symmetry limit");
            }
            File.WriteAllText(path+".json",JsonSerializer.Serialize(frames));
            Console.WriteLine($"{id} first={first} above1e-12={roundoff} above0.01={physical} early={early} seconds={GetElapsedTime(start).TotalSeconds}");
            Require(early<1e-5,"early B correspondence");
            if(id=="Repeat")
            {
                file.Close();
                Require(File.ReadAllText(path+".json")==File.ReadAllText(dir+"/Coast.json")&&
                    File.ReadAllText(path+".csv")==File.ReadAllText(dir+"/Coast.csv"),"repeat");
            }
        }
    }
}
