namespace Baseline;

static partial class Program
{
    // Supplement to the single .25 s call. Each request restarts the substep limit.
    static void Support()
    {
        using var input=File.OpenRead("docs/evidence/sandbox.6b/C3-1024.br");
        var c3=SmokeField.LoadStart(input);
        c3.AuditEnabled=true;
        c3.Bind(Discharge.Passive,[new(1,Surface.Ceiling,-14,-14,1)]);
        Check(c3.Rebuilt==21816,"pulse");
        Log(new{kind="pulse",c3.Records,c3.Rebuilt,c3.Links});
        for(int lane=0;lane<3;lane++)
        {
            var f=Room(lane,"walls");f.Remove(1);
            for(int i=0;i<10;i++)f.Advance(.025);
            long regular=f.ExteriorContacts-10*f.RequestedTiles;
            Check(regular==(lane==0?471040:0),"ten requests");
            Log(new{kind="ten",lane,regular,f.Steps,f.Records,f.ExteriorCellsChecked,f.ExteriorStepsSkipped});
        }
        foreach(string key in new[]{"C0","C3","S3","S4"})
        {
            SmokeField? owner=null;Plume? plume=null;
            Trial("accumulated",key,"replay",()=>
            {
                if(owner!=null){owner.Advance(.025);return Bits(owner.Publish().Ledger.Current);}
                plume!.Step();return plume.Publish().Values;
            },reset:()=>
            {
                if(key[0]=='S'){plume=Loaded(key=="S4");return;}
                using var file=File.OpenRead($"docs/evidence/sandbox.6b/{key}-1024.br");
                owner=Restore(file);
            });
        }
        // Vary unrelated geometry independently of rooms. The 8 m active room is present throughout.
        foreach(int count in new[]{0,128,2048})
        {
            var w=new N.OccupancyWorld();
            for(int y=0;y<10;y++)for(int x=0;x<10;x++)
            for(int z=0;z<10;z++)if(x is 0 or 9||z is 0 or 9||y==9)w.Set(new(x,y,z),N.PointOccupancy.Occupied);
            for(int i=0;i<count;i++)w.Set(new(32+i,16,16),N.PointOccupancy.Occupied);
            var v=w.Publish();var field=Run(4096,geometry:v);
            double m=Audit(field);
            var snapshot=field.Publish();
            w.Set(new(3999,0,0),N.PointOccupancy.Occupied);
            field.Replace(w.Publish());
            Check(snapshot.Inventory().SequenceEqual(field.Publish().Inventory()),"distant edit");
            Log(new{kind="residency",count,field.Active,field.Blocks,field.Inspections,m});
            Trial("geometry","G"+count,"replay",()=>Run(4096,geometry:v).Publish().Values);
        }

        for(int i=0;i<128;i++)
        {
            var f=Run(steps:12);
            long t=Now(),a=Bytes();
            var v=f.Publish();long pub=Now(),bytes=Bytes()-a;
            double? first=v.Read(Origin);long read=Now();
            for(int j=0;j<64;j++)sink^=Bits(f.Publish().Read(Origin)!.Value);
            long repeated=Now();
            Log(new{kind="observe",i,pub=pub-t,bytes,read=read-pub,repeat=repeated-read,first});
        }
        foreach(int stride in new[]{0,1,4,8,16})
        {
            var f=Run(steps:0);
            int last=0;int max=0;
            for(int i=1;i<=16;i++)
            {
                f.Step();
                if(stride>0&&i%stride==0){last=i;f.Publish();}
                max=Math.Max(max,i-last);
            }
            Log(new{kind="cadence",stride,age=stride==0?(double?)null:max*Plume.Dt,
                mass=Audit(f),f.Transfers,signal=f.Publish().Read(Origin)});
        }
    }
}
