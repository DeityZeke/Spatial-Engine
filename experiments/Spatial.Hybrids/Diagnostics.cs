namespace Tuned;

public sealed partial class View
{
    // Copy populations for the viewer. Never expose storage.
    public int[] Partitions()=>Table.Select(b=>b?.Length??0).ToArray();
}
