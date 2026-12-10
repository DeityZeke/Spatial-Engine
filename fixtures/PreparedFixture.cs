namespace SpatialLab;

internal static class PreparedFixture
{
    public static PreparedSnapshot Create(int parents, int length, bool mixed, byte presence = byte.MaxValue)
    {
        var records = new PreparedParent[parents];
        for (int p = 0; p < parents; p++)
        {
            var children = new List<PreparedChild>();
            for (int key = 0; key < PreparedParent.Fanout; key++)
                if ((presence & (1 << key)) != 0)
                    children.Add(new(Column(length, p, key, mixed), Column(length == 8 ? 64 : 8, p, key, mixed: false)));
            records[p] = new PreparedParent(presence, children.ToArray());
        }
        return new PreparedSnapshot(records, length, length == 8 ? 64 : 8);
    }

    private static PreparedColumn Column(int length, int parent, int key, bool mixed)
    {
        ulong full = ulong.MaxValue >> (64 - length);
        if (mixed && key < 3)
            return PreparedColumn.Tagged(length, (NumericEncoding)key, (short)(parent % 19));
        bool sparse = mixed && key % 2 == 1;
        ulong presence = sparse ? full & 0x2020202020202025UL : full;
        ulong absolute = mixed ? presence & 0x1010101010101010UL : 0;
        short[] values = new short[System.Numerics.BitOperations.PopCount(presence)];
        int next = 0;
        for (int i = 0; i < length; i++)
            if ((presence & (1UL << i)) != 0)
                values[next++] = Value(parent, key, i);
        return PreparedColumn.Create(length, presence, absolute, values);
    }

    public static short Value(int parent, int key, int local) => (short)((parent * 13 + key * 3 + local * 7) % 97 - 48);
}
