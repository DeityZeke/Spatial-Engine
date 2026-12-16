using SpatialLab.Scaling;

internal static partial class Program
{
    static void Matrix(string group)
    {
        if(group=="worlds")
        {
            foreach(int side in new[]{64,128,256,512,1024,2048})
            foreach(string kind in new[]{"empty","forest"})
                Screen(new(kind+side,kind,side,side<256?32:64,side,Spacing:16),side==64?"SREU":"S");
            Screen(new("wide-limit",Width:128,Length:128,Spacing:16),"E");
            Screen(new("height","empty",64,64,64),"SREU");
            Screen(new("heightForest",Height:64,Length:256),"SREU");
            Screen(new("volume-limit","empty",64,64,2048),"E");
            Screen(new("staging-limit",Width:1024,Height:64,Length:1024,Spacing:2),"S");
        }
        if(group=="depth")
        {
            foreach(int l in new[]{16,32,64,128,256,512,1024,2048})
            {
                Screen(new("clear"+l,"empty",Length:l),"SREU",l>256);
                Screen(new("prefix"+l,Length:l),"SREU",l>256,l==2048);
            }
            Screen(new("kilometre",Length:1024,Spacing:4),"SREU",true);
            Screen(new("longDense",Length:2048,Spacing:2),"SREU",true);
            Screen(new("heightLong",Height:64,Length:2048),"SREU",true);
        }
        if(group=="forest")
        {
            foreach(int seed in new[]{1729,4099,7919}) Screen(new("seed"+seed,Seed:seed),"SREU");
            foreach(int d in new[]{16,8,4,2}) Screen(new("density"+d,Spacing:d,Length:128),"SREU");
            foreach(string pattern in new[]{"aligned","stagger","random","cluster"})
                Screen(new(pattern,Distribution:pattern,Length:128),"SREU");
            foreach(int form in new[]{0,1,2,3,4}) Screen(new("form"+form,Form:form,Length:128),"SREU");
            Screen(new("terrain",Terrain:true,Length:128),"SREU");
            Screen(new("edits"),"SET");
            Screen(new("exit",Length:256,ForestEnd:128,Clearing:128),"SRIEU");
            Screen(new("two",Length:384,ForestEnd:128,Clearing:128),"SRIEU");
            Screen(new("exitDense",Length:256,Spacing:2,ForestEnd:128,Clearing:128),"SRIEU");
        }
        if(group=="obstacles")
        {
            foreach(var c in Case.Principal) Screen(c,"REFU");
            Case p=Case.Posts();
            foreach(int count in new[]{1,7}) Screen(p with{Name="count"+count,Count=count},"REU");
            foreach(int v in new[]{1,4})
            {
                Screen(p with{Name="width"+v,Size=v},"REU");
                Screen(p with{Name="gap"+v,Gap=v},"REU");
            }
            Screen(p with{Name="half",Half=true},"REU");
            foreach(int l in new[]{1,4,16,64,256})
                Screen(p with{Name="channel"+l,Thickness=l,Length=32+l},"REU");
            foreach(var (posts,rows) in new[]{(3,2),(3,3),(4,4),(7,6)})
            foreach(var dist in new[]{"aligned","stagger"})
                Screen(p with{Name=$"grid{posts}-{rows}-{dist}",Size=1,Count=posts,Rows=rows,Length=96,Distribution=dist},"REU");
            foreach(int gap in new[]{4,16,32})
                Screen(p with{Name="offset"+gap,Rows=3,Interval=gap,Distribution="stagger",Length=128},"REU");
            foreach(int n in new[]{4,8,32,64}) Screen(Case.Check(n),"REU");
            foreach(int units in new[]{16,8,4,2,1})
                Screen(Case.Check() with{Name="freq"+units,Size=units/4d,Pitch=Math.Min(1,units/4d)},"REU");
            Screen(Case.Check() with{Name="free",Width=32,Height=32,Restricted=false},"REU");
        }
    }
}
