namespace Micro;

public readonly record struct WordInfo(Brick Base,int PayloadOffset,int FirstException,int Exceptions);
public sealed partial class View
{
    // Read-only diagnostic of the base plane before sub-metre replacement.
    public WordInfo Inspect(GridPoint cell)
    {
        var t=Find(Addressing.Region(cell));
        int i=Addressing.Index(cell)>>6;
        int first=-1,count=0,offset=-1;
        if(t.Data is ushort[] ids){
            first=Tile.Lower(ids,64*i);
            count=Tile.Lower(ids,64*(i+1))-first;
            if(count!=0)offset=2*first;
        }else if(t.Data is ulong[] words){
            ulong flag=1UL<<i;
            if(words.Length==64)offset=8*i;
            else if((words[0]&flag)!=0)offset=8*(1+BitOperations.PopCount(words[0]&(flag-1)));
        }
        return new(new(t.Word(i),~(t.Unknown?[i]??0)),offset,first,count);
    }
}
