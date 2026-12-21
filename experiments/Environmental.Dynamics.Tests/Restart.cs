static partial class Program
{
    static void RestartInterval()
    {
        // A known source supplies exactly 1200 J/m² per step. The loaded state
        // already contains the first step's heat, even when loading into itself.
        var uniform=new Slice(new("uniform","uniform"),true,true);
        uniform.Advance(6);
        var six=uniform.Publish();
        for(int i=0;i<2;i++)
        {
            uniform.Load(six);
            Require(uniform.External==0&&uniform.Time==6&&uniform.Steps==0,"restart baseline");
            uniform.Advance(12);
            Require(uniform.Steps==1&&uniform.External==1200&&uniform.GrossInput==1200&&
                Abs(uniform.HeatError)<1e-6,"restart heat");
        }

        foreach(bool vertical in new[]{true,false})
        {
            Case s=new("rollback",Method:2,Mode:3);
            var run=new Slice(s,vertical,true);
            run.Advance(600);
            var held=run.Publish();
            run.Advance(900);
            var end=run.Publish();
            run.PeakCheck(6);
            Require(run.External>0&&run.Proposals>0&&run.GrossWork>0&&run.InternalMix>0,"exercise ledgers");
            var work=run.Work;
            Invalid(()=>run.Load(held with{Vertical=!vertical}));
            Require(work.Equals(run.Work)&&Gap(run.Publish(),end)==0,"failed load changed state");

            run.Load(held);
            Require(Gap(run.Publish(),held)==0&&run.Steps==0&&run.Retries==0&&run.Work.Equals(default(Ledger))&&
                run.GrossWork==0&&run.MaxImpulseError==0&&run.EnergyError==0&&run.PeakHeatError==0&&
                run.PeakEnergyError==0&&run.WorstDiv==0&&run.WorstPressure==0&&run.MaxCfl==0,"restart audit");
            Require(run.Lower.Equals(default(Plane))&&run.Upper.Equals(default(Plane))&&
                run.LowPlane.Equals(default(Plane))&&run.InternalHeat==0&&run.InternalMix==0&&
                run.Diff300==0&&run.Diff600==0&&run.Diff1200==0&&run.Proposals==0&&
                run.Limited==0&&run.Blocked==0&&run.GrossCorrection==0&&run.C300==0&&run.C600==0&&
                run.C1200==0&&run.BuildTicks==0&&run.AuditTicks==0&&run.Peak==0&&run.Onset==-1&&
                run.PriorMax==held.W.Max(),"restart diagnostics");
            var fresh=new Slice(s,vertical,true);
            fresh.Load(held);
            run.Advance(900);fresh.Advance(900);
            Require(Gap(run.Publish(),end)==0&&Gap(run.Publish(),fresh.Publish())==0&&
                run.Work.Equals(fresh.Work)&&run.External==fresh.External&&run.KE==fresh.KE&&
                run.MaxImpulseError==fresh.MaxImpulseError&&run.HeatError==fresh.HeatError&&
                run.EnergyError==fresh.EnergyError&&run.Steps==fresh.Steps&&
                run.Lower.Equals(fresh.Lower)&&run.C600==fresh.C600&&run.Diff600==fresh.Diff600,
                "rollback differs from uninterrupted trajectory or fresh accounting");
        }
        Console.WriteLine($"PASS live restart and rollback, uniform interval {uniform.External} J/m², residual {uniform.HeatError:G5}, B/C physical and accounting continuity");
    }
}
