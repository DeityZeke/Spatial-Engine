using System.Reflection;
using static ExchangeKind;
const int n=4096;
foreach(int side in new[]{1,32})
foreach(var scheme in new[]{Scheme.T0,Scheme.T2})
{
    var grid=SectionGrid.Flat(64,64,side,side);
    double[] values=new double[n];
    Episode[] operations=new Episode[n];
    double sum=0,carry=0;
    decimal exact=0;
    for(int i=0;i<n;i++)
    {
        decimal c=i%3==0?2.1m:2m;
        exact+=c*side*side;
        values[i]=(double)c;
        double mass=values[i]*side*side;
        operations[i]=new(i,Lose,i,0,1,mass);
        double part=mass-carry,next=sum+part;
        carry=next-sum-part;
        sum=next;
    }
    var owner=new Inventory(new("third",grid,scheme,operations),values);
    var prior=owner.Publish();
    var ledger=owner.Budget;
    var movement=new Movement(grid,new double[n],new double[n],1);
    string result="accepted";
    try{owner.Advance(0,1,movement);}
    catch(ArithmeticException ex)
    {
        result="rejected "+ex.Message;
        if(owner.Time!=0||owner.AirMass!=prior.AirMass||owner.Budget!=ledger||
           !owner.Values.SequenceEqual(values)||!owner.Stores.SequenceEqual(prior.Stores)||
           owner.Transfers.IndexOfAnyExcept(default(Transfer))>=0)throw new Exception("partial commit");
    }
    T[] Inspect<T>(string field)=>(T[])typeof(Inventory).GetField(field,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(owner)!;
    var pending=Inspect<Transfer>("pending");
    for(int j=0;j<n;j++)if(pending[j].Accepted!=operations[j].Rate)throw new Exception("short withdrawal");
    if(Inspect<double>("trial").AsSpan().IndexOfAnyExcept(0d)>=0)throw new Exception("trial residue");
    double diff=sum-prior.AirMass;
    Console.WriteLine($"{scheme} volume={side*side} decimal={exact} air={prior.AirMass:G17} withdrawn={sum:G17} difference={diff:R} ulp={Math.BitIncrement(sum)-sum:R} trial=0 fullWithdrawals={n} {result} acceptedTime={owner.Time}");
}
