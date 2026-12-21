internal sealed partial class Writer
{
    Page? prior;
    HashSet<int>? touched;

    void Track(GridPoint p)
    {
        if(kind!=Lane.H || prior==null) return;
        int i=box.Slot(p);
        if(i>=0) (touched??=[]).Add(i);
    }

    Page Prepare(N.OccupancyView view,bool completeList)
    {
        Pair[] values;
        int reads;
        if(prior==null || !completeList || kind==Lane.G)
        {
            values=new Pair[box.Size];
            for(int i=0;i<values.Length;i++) values[i]=Page.Native(view,box.Cell(i));
            reads=values.Length;
        }
        else if(ReferenceEquals(prior.Next,view) || touched is not {Count:>0})
        {
            values=prior.Words!;
            reads=0;
        }
        else
        {
            values=(Pair[])prior.Words!.Clone();
            foreach(int i in touched) values[i]=Page.Native(view,box.Cell(i));
            reads=touched.Count;
        }
        touched?.Clear();
        var result=new Page(kind,box,next:view,words:values,fetched:reads);
        if(kind==Lane.H) prior=result;
        return result;
    }
}
