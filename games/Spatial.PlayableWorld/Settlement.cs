using Godot;
using static Windward.Part;
using static Windward.Kit;

namespace Windward;

// Author in the same order a builder can place the pieces. Keep all IDs and
// state in Building once the recipe has run. No structure-specific runtime nodes.
internal static class Settlement
{
    public static Building New(Landscape land,bool cottage=true)
    {
        Building world=new(land);
        if(cottage)Workbench.Cottage(world,-4);
        Add(world,false);
        return world;
    }

    public static void Add(Building w,bool migrating)
    {
        void Place(Part kind,float x,float y,float z,int angle=0,Stock stock=Stock.Timber,bool open=false)
        {
            var p=Piece.At(kind,new(x,y,z),angle,stock) with{Open=open};
            string why=w.Seed(p);
            if(why=="")return;
            string issue=$"{kind} at {p.P} ({angle}): {why}";
            if(!migrating)throw new InvalidDataException(issue);
            w.Conflicts.Add(issue);
        }

        void House(int x,int front,int half,int depth,bool shop)
        {
            int back=front-depth;
            Stock tile=shop?Stock.Timber:Stock.Iron;
            if(shop)
            {
                for(int i=-13;i<=-5;i+=2)
                for(int z=-7;z>=-13;z-=2)
                    Place(FloorTile,i,-3.18f,z,stock:Stock.Stone);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    for(int z=-7;z>=-13;z-=2)Place(Retaining,-9+sign*5,-3,z,900,Stock.Stone);
                    for(int i=-13;i<=-5;i+=2)Place(Retaining,i,-3,-10+sign*4,0,Stock.Stone);
                }
                Place(CellarFlight,-12,-3,-11.08f,1800);
                for(int z=-7;z>=-13;z-=2)Place(Sill,-14,0,z,900);
            }
            for(int z=front-1;z>back;z-=2)
            for(int i=x-half+1;i<x+half;i+=2)
            {
                if(shop&&z is <=-7 and >=-13&&i< -10)continue;
                Place(FloorTile,i,0,z);
            }
            if(shop)for(int z=-7;z>=-13;z-=2)Place(Rail,-10,.18f,z,900);
            void Bay(Part k,int i,int z,int angle=0)
            {
                Place(k,i,.18f,z,angle);
                if(k==Doorway)Place(Door,i,.18f,z,angle,open:true);
                if(k==WindowBay)Place(angle==0?Casement:Shutter,i,.18f,z,angle,open:angle!=0);
                Place(UpperBay,i,2.78f,z,angle);
            }
            for(int i=x-half+1;i<x+half;i+=2)
            {
                Bay(i==x?Doorway:Math.Abs(i-x)==half-1?WindowBay:Wall,i,front);
                Bay(Wall,i,back,1800);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                int angle=sign==1?900:2700;
                for(int z=front-1;z>back;z-=2)
                    Bay(z==front-3?WindowBay:Wall,x+sign*half,z,angle);
                for(int z=front-1;z>back;z-=2)
                for(int run=0;run<=half-1;run+=2)
                {
                    bool hole=sign==1&&z==(shop?-11:-10)&&run==2;
                    Place(hole?FlueRoof:Roof,x+sign*(half+1-run),3.63f+run*.5f,z,angle,tile);
                }
            }
            for(int z=front-1;z>back;z-=2)
                Place(Ridge,x,3.79f+(half+1)*.5f,z,900,tile);
            foreach(int end in new[]{front,back})Place(shop?GreatGable:LoftGable,x,4.08f,end,end==front?0:1800);
            for(int i=0;i<(shop?7:6);i++)Place(Chimney,x+half-2,.18f+i,shop?-11:-10,0,Stock.Stone);
        }

        House(-9,-4,5,12,true);
        House(10,-7,3,6,false);
        for(int z=3;z<=13;z+=2)
        {
            Place(Fence,-12,0,z,900);
            Place(Fence,-6,0,z,900);
        }
        Place(Steps,1,0,10.5f,0,Stock.Stone);
        var basePiece=Piece.At(TowerFoot,new(21,0,-20));
        float foot=w.BaseY(basePiece);
        Place(TowerFoot,21,foot,-20,0,Stock.Stone);
        for(int i=0;i<5;i++)
            Place(i==0?TowerGate:i%2==0?TowerRing:TowerBand,21,foot+2*i,-20,0,Stock.Stone);
        Place(Beacon,21,foot+10,-20,0,Stock.Iron);
        Place(TowerCap,21,foot+12.4f,-20);
        w.FinishSeed();
    }
}

internal sealed partial class Building
{
    public readonly List<string> Conflicts=[];
    internal string Seed(Piece p)
    {
        var batch=Plan(p,Framing.Optional);
        string reason=Preview(batch,null);
        if(reason!="")return reason;
        foreach(var item in batch)
        {
            var m=new Member(item);
            Insert(m);
            Occupy(m,1);
            NextId=checked(item.Id+1);
        }
        return "";
    }
    internal void FinishSeed()
    {
        if(!Grounded(Pieces.Values))throw new InvalidDataException("Settlement missing support");
        if(spatial.Pending!=0)spatial.Publish();
        history.Clear();cursor=0;Dirty=true;Revision++;
    }
}
