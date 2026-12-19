using static System.Math;
namespace Rooms;

static partial class Transit
{
    static readonly string[] fills=["Outlet","Inlet","Uniform","Middle","TwinA","TwinB","Speck","Stripe","Clear"];
    static readonly Form[] pipeForms=[Form.Raw,Form.Runs,Form.Sparse,Form.Best,Form.Buckets,Form.Mean,Form.Centroid];
    static double[] Fill(string name)
    {
        var a=new double[1000];
        void Mark(int start,int length)=>Array.Fill(a,1d,start,length);
        switch(name)
        {
            case "Outlet":Mark(900,100);break;
            case "Inlet":Mark(0,100);break;
            case "Uniform":Array.Fill(a,.1);break;
            case "Middle":Mark(350,100);break;
            case "TwinA":case "TwinB":
                foreach(int i in new[]{0,8,12,81,90,99})Mark(i*10,10);
                foreach(int i in name=="TwinA"?new[]{30,45,55,60}:new[]{35,40,50,65})Mark(i*10,10);
                break;
            case "Speck":Mark(999,1);break;
            case "Stripe":for(int i=0;i<a.Length;i+=2)a[i]=1;break;
            case "Clear":break;
            default:throw new ArgumentException(name);
        }
        return a;
    }
    static Column Native(double[] x)
    {
        var p=new Column(x.Length);
        p.Remove(x.Length);
        foreach(double c in x)p.Add(1,c,false);
        return p;
    }
    static double Shift(double[] x,bool forward)
    {
        int n=x.Length;
        int first=forward?n-10:0;
        double total=0;
        for(int i=first;i<first+10;i++)total+=x[i];
        Array.Copy(x,forward?0:10,x,forward?10:0,n-10);
        Array.Clear(x,forward?0:n-10,10);
        return total;
    }
    static double Moment(double[] x,int power)
    {
        double sum=0;
        for(int i=0;i<x.Length;i++)sum+=x[i]*Pow(i+.5,power);
        return sum;
    }
    static void Pipes()
    {
        using var summary=Csv("pipe","fill,schedule,form,encoding,records,bytes,nativeBytes,checkpoints,front,onePct,initial,peak,delivered,retained,maxBalance,maxLocal,deliveryL1,wrong,exact,detector");
        using var trace=Csv("outlets","fill,schedule,form,time,actual,expected,total,stored");
        using var moments=Csv("moments","fill,volume,marked,centroid,spatialVariance,first,last,peak,canInherit");
        foreach(int k in new[]{0,1,2})Close(Moment(Fill("TwinA"),k),Moment(Fill("TwinB"),k),"matched moment");
        foreach(string fill in fills)
        {
            var original=Fill(fill);
            double total=original.Sum();
            bool clear=fill=="Clear";
            bool inherited=true;
            try{_=new Image(original,Form.Inherit);}
            catch(InvalidOperationException){inherited=false;}
            Require(clear==inherited,"inheritance admission");
            double? center=clear?null:Moment(original,1)/total;
            double? variance=clear?null:Moment(original,2)/total-center*center;
            moments.WriteLine($"{fill},1000,{total},{center},{variance},{Array.FindIndex(original,x=>x>0)},{Array.FindLastIndex(original,x=>x>0)},{original.Max()},{inherited}");
            foreach(string schedule in new[]{"Forward","Reverse","Pause","Return","Cycles"})
            {
                var continuous=Native(original);
                double[] control=(double[])original.Clone(),expected=new double[140];
                int Sign(int i)=>schedule=="Reverse"||schedule=="Return"&&i>=40?-1:1;
                int Time(int i)=>i+(schedule=="Pause"&&i>=40?3600:0);
                for(int i=0;i<expected.Length;i++)
                {
                    if(i==40&&schedule=="Pause")
                    {
                        double held=continuous.Marker;
                        for(int j=0;j<3600;j++)Close(continuous.Move(0,0),0,"still");
                        Close(continuous.Marker,held,"idle control");
                    }
                    expected[i]=Shift(control,Sign(i)>0);
                    Close(continuous.Move(Sign(i)*10,0),expected[i],"native oracle");
                    continuous.Audit();Close(continuous.Marker,control.Sum(),"native resident");
                    int at=0;
                    for(int r=0;r<continuous.Count;r++)
                    {
                        var segment=continuous[r];
                        for(int j=0;j<segment.Litres;j++)
                            Require(control[at++]==segment.Fraction,"ordered position");
                    }
                    Require(at==control.Length,"native coverage");
                }
                int First(double[] values,double target)
                {
                    double sum=0;
                    for(int i=0;i<values.Length;i++)
                    {
                        sum+=values[i];
                        if(sum>=target-1e-10)return Time(i);
                    }
                    return -1;
                }
                if(schedule=="Forward"&&fill is "Outlet" or "Inlet" or "Uniform")
                {
                    Require(First(expected,1e-8)==(fill=="Inlet"?90:0),"ideal front");
                    Close(expected[0],fill=="Outlet"?10:fill=="Inlet"?0:1,"initial composition");
                }
                foreach(var form in pipeForms)
                {
                    double[] x=(double[])original.Clone(),truth=(double[])original.Clone();
                    var image=new Image(x,form,100);
                    double[] actual=new double[expected.Length];
                    int checks=0,wrong=0;
                    double discharged=0,ledger=0,local=0,l1=0;
                    void Restart(Image snapshot)
                    {
                        double before=x.Sum(),first=Moment(x,1);
                        var next=new double[x.Length];
                        snapshot.Restore(next);
                        Close(next.Sum(),before,"condensation");
                        if(form==Form.Centroid)Close(Moment(next,1),first,"centroid");
                        x=next;checks++;
                    }
                    Restart(image);
                    var saved=(double[])x.Clone();
                    for(int i=0;i<expected.Length;i++)
                    {
                        if(i>0&&schedule=="Cycles"&&i%7==0||i==40&&schedule is "Pause" or "Return")
                            Restart(new Image(x,form,100));
                        for(int j=0;j<x.Length;j++)
                        {
                            Require(x[j]>=-1e-10&&x[j]<=1+1e-10,"composition");
                            local=Max(local,Abs(truth[j]-x[j]));
                        }
                        Shift(truth,Sign(i)>0);
                        actual[i]=Shift(x,Sign(i)>0);
                        discharged+=actual[i];l1+=Abs(actual[i]-expected[i]);
                        if((actual[i]>=5)!=(expected[i]>=5))wrong++;
                        double resident=x.Sum();
                        Close(resident+discharged,total,"pipe ledger");
                        ledger=Max(ledger,Abs(resident+discharged-total));
                        if(form is Form.Best or Form.Buckets or Form.Centroid or Form.Mean)
                            trace.WriteLine($"{fill},{schedule},{form},{Time(i)},{actual[i]/10},{expected[i]/10},{discharged},{resident}");
                    }
                    var old=new double[1000];image.Restore(old);
                    Require(saved.AsSpan().SequenceEqual(old),"pipe snapshot alias");
                    Close(old.Sum(),total,"immutable snapshot");
                    int front=First(actual,1e-8),p01=First(actual,Max(1e-8,.01*total));
                    bool Near(int a,int b)=>a<0||b<0?a==b:Abs(a-b)<=1;
                    bool detector=Near(front,First(expected,1e-8))&&Near(p01,First(expected,Max(1e-8,.01*total)))&&
                        Abs(actual.Max()-expected.Max())<=.5+1e-10&&l1<=.05*total+1e-8&&wrong==0;
                    bool exact=local<=1e-8&&l1<=1e-8;
                    if(form is Form.Raw or Form.Runs or Form.Sparse or Form.Best)Require(exact&&detector,"lossless");
                    summary.WriteLine($"{fill},{schedule},{form},{image.Kind},{image.Records},{image.Payload},{Native(original).Bytes},{checks},{front},{p01},{actual[0]/10},{actual.Max()/10},{discharged},{x.Sum()},{ledger},{local},{l1},{wrong},{exact},{detector}");
                }
            }
        }
    }
}
