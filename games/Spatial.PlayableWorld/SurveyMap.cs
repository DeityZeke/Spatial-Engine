using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Godot;
using Spatial.Next;
using Spatial.Objects;
using Spatial.Volumes;
using static Godot.Vector3;

namespace Windward;

// Presentation, coordinate conversion and authorship stay with Windward.
internal sealed record Designation(long Id,string Name,int Hue,bool Visible=true,bool User=false);
internal sealed record Marker(int Id,string Name,int X,int Y,int Z,int Interval=500,bool Enabled=true,bool Visible=true)
{
    internal Vector3 Point=>new Vector3(X,Y,Z)/1000f;
}
internal readonly record struct Reading(double Time,GridPoint Cell,PointOccupancy State,int Boxes,int Regions,long Revision,
    int Piece,int Contributors,long Construction);
internal sealed class Measurements
{
    public readonly Reading[] Values=new Reading[24];
    public readonly AirSample[] Air=new AirSample[240];
    public int AirCount,AirNext;
    public AirSample Latest=>Air[(AirNext+Air.Length-1)%Air.Length];
    public AirSample At(int i)=>Air[(AirNext+Air.Length-AirCount+i)%Air.Length];
    public void RecordAir(AirSample sample)
    {
        Air[AirNext]=sample;AirNext=(AirNext+1)%Air.Length;
        AirCount=Math.Min(Air.Length,AirCount+1);
    }
    public int Count,Next;
    public double Due;
    public Reading Last=>Values[(Next+Values.Length-1)%Values.Length];
    public void Record(Reading point,int ms)
    {
        Values[Next]=point;
        Next=(Next+1)%Values.Length;
        Count=Math.Min(Count+1,Values.Length);
        double period=ms*.001;
        // Preserve the requested phase across frame jitter. Skip missed slots,
        // since a new sample cannot reconstruct a past measurement.
        if(Due==0)Due=point.Time+period;
        else Due+=period*Math.Max(1,1+Math.Floor((point.Time-Due+1e-6)/period));
    }
}

internal sealed class SurveyMap
{
    internal static readonly Box MainBounds=SettlementSpace.MainBounds;
    internal long SaveTicks;
    readonly SettlementSpace site;
    readonly Building world;
    readonly string file;
    internal VolumeRegistry Registry=>site.Registry;
    internal VolumeView View=>site.View;
    internal List<Designation> Areas=>site.Areas;
    internal readonly List<Marker> Probes=[];
    internal readonly Dictionary<int,Measurements> Readings=[];
    int nextProbe=1;
    public bool Dirty {get=>site.Dirty;private set=>site.Dirty=value;}
    public string Notice="";
    public string RecoveryWarning="";
    public long Examined=>site.Examined;
    public long Copied=>site.Copied;
    public long PublicationTicks=>site.PublicationTicks;
    public long RevisedAreas=>site.RevisedAreas;
    public long MeasureTicks,MarkerVersion,QueryTicks,Queries,SampleCount;
    public const int MaxProbes=256,MaxAreas=128;
    public static readonly string[] Palette=["68d9ff","ffb568","86e1bd","e897ca","a99dff","ffdc74","75aaff","d8ef8c"];
    public static Box PointBox(Vector3 p)
    {
        // Snap only roundoff at an authored millimetre. Floor negative fractional positions.
        static long Mm(float v)
        {
            double x=v*1000d;
            double nearest=Math.Round(x);
            return (long)((float)(nearest/1000d)==v?nearest:Math.Floor(x));
        }
        long x=Mm(p.X),y=Mm(p.Y),z=Mm(p.Z);
        return new(x,y,z,x+1,y+1,z+1);
    }
    public static GridPoint Cell(Vector3 p)=>new(Mathf.FloorToInt(p.X*2),Mathf.FloorToInt(p.Y*2),Mathf.FloorToInt(p.Z*2));
    public static Vector3 Origin(GridPoint c)=>new(c.X*.5f,c.Y*.5f,c.Z*.5f);
    public static Aabb Bounds(Box b)=>new(new Vector3(b.X,b.Y,b.Z)*.001f,new Vector3(b.EndX-b.X,b.EndY-b.Y,b.EndZ-b.Z)*.001f);

    public SurveyMap(Building building,string path,bool restore):this(new SettlementSpace(building),path,restore){}
    public SurveyMap(SettlementSpace space,string path,bool restore,string? construction=null)
    {
        site=space;world=space.World;file=path+".inspection.json";
        if(restore)TryLoad(construction??path);
    }
    public void Detach()=>site.Detach();
    public static bool Meets(Member member,Box box,bool boundary=true)=>SettlementSpace.Meets(member,box,boundary);

    public int Query(Vector3 p,Span<VolumeId> hits)
    {
        long start=Stopwatch.GetTimestamp();
        int count=View.Query(PointBox(p),hits);
        Queries++;QueryTicks+=Stopwatch.GetTimestamp()-start;
        return count;
    }
    readonly List<Member> candidates=[];
    public Reading Sample(Vector3 p,double time,Measurements? prior=null)
    {
        var cell=Cell(p);
        var view=world.Observation;
        SampleCount++;
        int pieces=0,hit=0,boxes=world.Contributions(cell);
        // Only construction solids depend on the build revision. A probe move
        // replaces its history. Region queries still see the latest registration.
        if(prior is {Count:>0}&&prior.Last.Construction==world.Revision)
            (hit,pieces)=(prior.Last.Piece,prior.Last.Contributors);
        else
        {
            var extent=new Aabb(Origin(cell),One*.5f).Grow(.0001f);
            world.Nearby(p,9,candidates);
            foreach(var member in candidates)
            {
                if(!member.Bounds.Intersects(extent))continue;
                bool contributes=false;
                foreach(var part in member.Parts)
                {
                    if(Building.Contributes(part,cell))contributes=true;
                    if(part.Bounds.HasPoint(p)&&new Aabb(-part.Size*.5f,part.Size).HasPoint(part.Pose.AffineInverse()*p))
                        hit=member.Data.Id;
                }
                if(contributes)pieces++;
            }
        }
        return new(time,cell,view.GetCell(cell),boxes,Query(p,[]),view.Revision,hit,pieces,world.Revision);
    }
    public void Observe(double time,RoomChannel? heat=null)
    {
        long start=Stopwatch.GetTimestamp();
        Spatial.Observations.Status status=default;
        var source=heat?.Acquire(out status);
        foreach(var p in Probes)
        {
            var h=Readings[p.Id];
            if(!p.Enabled||h.Due>time+1e-6)continue;
            var next=Sample(p.Point,time,h);
            if(h.Count==0||next.State!=h.Last.State)MarkerVersion++;
            h.Record(next,p.Interval);
            if(heat!=null)h.RecordAir(heat.Sample(source,p.Point,time,status));
        }
        MeasureTicks+=Stopwatch.GetTimestamp()-start;
    }
    public static bool Valid(Box b)=>b.X>=-100000&&b.Y>=-100000&&b.Z>=-100000&&b.EndX<=100000&&b.EndY<=100000&&b.EndZ<=100000
        &&b.X<b.EndX&&b.Y<b.EndY&&b.Z<b.EndZ;
    public static bool Valid(Vector3 p)=>p.IsFinite()&&p.Abs()[(int)p.Abs().MaxAxisIndex()]<=100;
    public int AddArea(Box b,string name)
    {
        if(!Valid(b)||Areas.Count>=MaxAreas)return -1;
        var id=Registry.Register(2,b,site.References(b));
        Areas.Add(new(id.Value,name,Areas.Count%Palette.Length,User:true));
        Registry.Publish();Dirty=true;return Areas.Count-1;
    }
    public void Resize(int index,Box b)
    {
        if(!Valid(b)||!Areas[index].User)return;
        VolumeId id=new(Areas[index].Id);
        if(!Registry.SetBounds(id,b))return;
        Registry.SetGeometry(id,site.References(b));
        Registry.Publish();Dirty=true;
    }
    public void DropArea(int index)
    {
        if(!Areas[index].User)return;
        Registry.Remove(new(Areas[index].Id));
        Registry.Publish();Areas.RemoveAt(index);Dirty=true;
    }
    public void Style(int i,Designation tag)
    {
        Areas[i]=tag;Dirty=true;
    }
    public int AddProbe(Vector3 p,string name)
    {
        if(!Valid(p)||Probes.Count>=MaxProbes||nextProbe==int.MaxValue)return -1;
        int id=nextProbe++;
        var mm=(Vector3I)(p*1000).Round();
        MarkerVersion++;Probes.Add(new(id,name,mm.X,mm.Y,mm.Z));
        Readings[id]=new();Dirty=true;return Probes.Count-1;
    }
    public void Edit(int index,Marker marker)
    {
        var prior=Probes[index];
        if(!Valid(marker.Point))return;
        Probes[index]=marker;
        if(prior.Point!=marker.Point)Readings[prior.Id]=new();
        if(prior.Enabled!=marker.Enabled||prior.Interval!=marker.Interval)Readings[prior.Id].Due=0;
        MarkerVersion++;Dirty=true;
    }
    public void DropProbe(int index)
    {
        MarkerVersion++;Readings.Remove(Probes[index].Id);Probes.RemoveAt(index);Dirty=true;
    }

    sealed record Archive(int Format,string Construction,long WrittenUtc,int MillimetresPerMetre,
        byte[] Registry,Designation[] Areas,Marker[] Probes,int NextProbe,long Stamp,Dictionary<int,long> Pieces);
    static string Fingerprint(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
    static readonly JsonSerializerOptions options=new(){RespectRequiredConstructorParameters=true};
    bool TryLoad(string path)
    {
        if(!File.Exists(file))return false;
        try
        {
            if(new FileInfo(file).Length>16000000)throw new InvalidDataException();
            var a=JsonSerializer.Deserialize<Archive>(File.ReadAllBytes(file),options)!;
            string fingerprint=Fingerprint(path);
            if(a.Construction==fingerprint&&a.WrittenUtc!=File.GetLastWriteTimeUtc(path).Ticks)
                throw new InvalidDataException("Construction time changed");
            if(a.Format!=1||a.MillimetresPerMetre!=1000||a.Construction!=fingerprint||
                a.WrittenUtc!=File.GetLastWriteTimeUtc(path).Ticks||a.Areas.Length is <11 or >MaxAreas||
                a.Probes.Length>MaxProbes||a.NextProbe<=0||a.Stamp<0||a.Stamp>long.MaxValue-int.MaxValue)
                throw new InvalidDataException("Incompatible history");
            var loaded=VolumeRegistry.Load(a.Registry);
            var view=loaded.Acquire();
            if(view.Volumes.Length!=a.Areas.Length||!view.Ports.IsEmpty||view.Revision>=long.MaxValue-int.MaxValue||
                a.Areas.Select(t=>t.Id).Distinct().Count()!=a.Areas.Length||a.Areas.Count(t=>!t.User)!=11)
                throw new InvalidDataException();
            foreach(var tag in a.Areas)
                if(!view.TryGet(new(tag.Id),out var v)||!Valid(v.Bounds)||v.OwnerId!=(tag.User?2:1)||
                    tag.Name.Length is 0 or >32||tag.Hue<0||tag.Hue>=Palette.Length)throw new InvalidDataException();
            foreach(var probe in a.Probes)
                if(probe.Id<=0||probe.Id>=a.NextProbe||probe.Interval is <100 or >60000||
                    probe.Name.Length is 0 or >32||!Valid(probe.Point)||!Readings.TryAdd(probe.Id,new()))throw new InvalidDataException();
            foreach(var authored in View.Volumes)
                if(!view.TryGet(authored.Id,out var item)||item.OwnerId!=1||item.Bounds!=authored.Bounds)
                    throw new InvalidDataException("Authored support mismatch");
            site.Stamp=a.Stamp;
            foreach(int id in world.Pieces.Keys)
                site.Stamps[id]=a.Pieces.TryGetValue(id,out var r)&&r>0&&r<=a.Stamp?r:++site.Stamp;
            Dirty=false;
            foreach(var v in view.Volumes)Dirty|=loaded.SetGeometry(v.Id,site.References(v.Bounds));
            loaded.Publish();
            site.Registry=loaded;Areas.Clear();Areas.AddRange(a.Areas);Probes.AddRange(a.Probes);nextProbe=a.NextProbe;
            return true;
        }
        catch(Exception ex)
        {
            Readings.Clear();
            Notice=RecoveryWarning=ex.Message=="Construction time changed"?"Save time changed. Previous survey preserved. New survey history.":"Inspection save mismatch or damage. Previous survey preserved. New history.";
            GD.PushWarning(Notice+" "+ex.Message);
            return false;
        }
    }

    public void Save(string path,bool constructionChanged)
    {
        if(!Dirty&&!constructionChanged)return;
        long started=Stopwatch.GetTimestamp();
        try
        {
            var a=new Archive(1,Fingerprint(path),File.GetLastWriteTimeUtc(path).Ticks,1000,VolumeRegistry.Save(View),
                Areas.ToArray(),Probes.ToArray(),nextProbe,site.Stamp,site.Stamps);
            string temp=file+".tmp";
            File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(a));
            if(File.Exists(file))
            {
                if(RecoveryWarning!=""&&Notice!="")File.Copy(file,file+".recovered-"+DateTime.UtcNow.Ticks);
                File.Replace(temp,file,file+".bak");
            }
            else File.Move(temp,file);
            Dirty=false;Notice="";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
        {
            Dirty=true;Notice="Inspection save failed";GD.PushWarning(ex.Message);
        }
        finally{SaveTicks+=Stopwatch.GetTimestamp()-started;}
    }
}
