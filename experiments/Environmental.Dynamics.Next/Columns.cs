using Spatial.Next;

// X east, Y north (one strip for a section), Z up. Origin is the first lower cell corner.
// One solver cell covers Rx by Ry by Rz integer occupancy cells, without rounding.
readonly record struct Grid(GridPoint Origin,int X,int Y,int Z,double Dx,double Dz,int Rx=1,int Ry=1,int Rz=1)
{
    public GridPoint Point(int x,int y,int z)=>new(checked(Origin.X+x),checked(Origin.Y+y),checked(Origin.Z+z));
    public (int W,int H,int D) Dimensions()
    {
        if(X<=0||Y<=0||Z<=0||Rx<=0||Ry<=0||Rz<=0||!(Dx>0&&Dz>0&&double.IsFinite(Dx+Dz)))
            throw new ArgumentException("Invalid map");
        int w=checked(X*Rx),h=checked(Y*Ry),d=checked(Z*Rz);
        if(checked((long)w*h*d)>16_777_216)throw new ArgumentException("Pilot cell limit");
        Point(w,h,d);
        return(w,h,d);
    }
}

// Single-reader cache. Identity includes the immutable publication, even across distinct worlds
// with equal revision numbers. A failed acquisition leaves the previous entry intact.
sealed class Columns
{
    OccupancyView? held;
    Grid key;
    bool masks;
    ColumnGeometry? result;
    public long Reads { get; private set; }
    public long DiscoveryTicks { get; private set; }
    public long ConversionTicks { get; private set; }
    public int TemporaryBytes { get; private set; }

    public ColumnGeometry Acquire(OccupancyView view,Grid map,bool mask)
    {
        ArgumentNullException.ThrowIfNull(view);
        if(ReferenceEquals(view,held)&&key==map&&masks==mask)return result!;
        var start=System.Diagnostics.Stopwatch.GetTimestamp();
        var (w,h,d)=map.Dimensions();
        byte[] cells=new byte[w*h*d];
        long reads=0;
        if(mask)
        {
            for(int z=0;z<d;z+=4)
            for(int y=0;y<h;y+=4)
            for(int x=0;x<w;x+=4)
            {
                var (bits,gaps)=view.Mask(map.Point(x,y,z));reads++;
                for(int k=0;k<4&&z+k<d;k++)
                for(int j=0;j<4&&y+j<h;j++)
                for(int i=0;i<4&&x+i<w;i++)
                {
                    int bit=i+4*j+16*k;
                    if(((gaps>>bit)&1)!=0)throw new InvalidDataException("Unavailable occupancy");
                    cells[x+i+w*(y+j+h*(z+k))]=(byte)((bits>>bit)&1);
                }
            }
        }
        else
        {
            for(int z=0;z<d;z++)
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                cells[x+w*(y+h*z)]=view.GetCell(map.Point(x,y,z)) switch
                {
                    PointOccupancy.Occupied=>1, PointOccupancy.Empty=>0,
                    _=>throw new InvalidDataException("Unavailable occupancy")
                };
                reads++;
            }
        }
        long middle=System.Diagnostics.Stopwatch.GetTimestamp();
        int[] levels=new int[map.X*map.Y];
        for(int y=0;y<map.Y;y++)
        for(int x=0;x<map.X;x++)
        for(int z=0;z<map.Z;z++)
        {
            int first=x*map.Rx+w*(y*map.Ry+h*z*map.Rz);
            for(int k=0;k<map.Rz;k++)
            for(int j=0;j<map.Ry;j++)
            for(int i=0;i<map.Rx;i++)
                if(cells[first]!=cells[first+i+w*(j+h*k)])throw new InvalidDataException("Mixed cell");
            if(cells[first]==0)continue;
            ref int height=ref levels[x+map.X*y];
            if(height!=z)throw new InvalidDataException("Cavity or overhang");
            height++;
        }
        result=new(map.X,map.Y,map.Z,map.Dx,map.Dz,levels);
        held=view;key=map;masks=mask;Reads=reads;TemporaryBytes=cells.Length+4*levels.Length;
        DiscoveryTicks=middle-start;
        ConversionTicks=System.Diagnostics.Stopwatch.GetTimestamp()-middle;
        return result;
    }
}
