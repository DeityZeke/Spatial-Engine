using System.Security.Cryptography;
using System.Text.Json;
using static System.Diagnostics.Stopwatch;

namespace Windward;

// Two independently checked manifests. Overwrite only inactive data, then
// replace the inactive manifest. An interrupted write cannot retire the head.
internal sealed class WorldJournal(string path)
{
    internal sealed record Generation(int Format,long Number,Guid World,string Room,string Construction,
        bool Alternate,RunState Run);
    const string RoomKey="workshop/main:0A:234x2";
    static readonly JsonSerializerOptions Options=new(){RespectRequiredConstructorParameters=true};
    public Generation? Head {get;private set;}
    public long CaptureTicks,SerializeTicks,IoTicks,Writes,ConstructionTicks;
    public bool Recovered;
    string Data(bool alternate)=>alternate?path+".second":path;
    public string CurrentPath=>Data(Head?.Alternate??false);
    string FileName(int slot)=>path+".run"+slot;
    static string Hash(byte[] data)=>Convert.ToHexString(SHA256.HashData(data));
    public Building? Open(Landscape land,bool heat,bool wind)
    {
        List<Generation> valid=[];
        for(int slot=0;slot<2;slot++)
        {
            string file=FileName(slot);
            if(!File.Exists(file))continue;
            try
            {
                if(new FileInfo(file).Length>32768)throw new InvalidDataException();
                var bytes=File.ReadAllBytes(file);
                if(bytes.Length<=32||!SHA256.HashData(bytes.AsSpan(32)).AsSpan().SequenceEqual(bytes.AsSpan(0,32)))
                    throw new InvalidDataException();
                var g=JsonSerializer.Deserialize<Generation>(bytes.AsSpan(32),Options);
                if(g is not {Format:1,Room:RoomKey}||g.World==Guid.Empty||g.Number<=0||g.Number%2!=slot)
                    throw new InvalidDataException();
                valid.Add(g);
            }
            catch(Exception e) when(e is IOException or InvalidDataException or JsonException){Recovered=true;}
        }
        foreach(var g in valid.OrderByDescending(x=>x.Number))
        {
            try
            {
                string file=Data(g.Alternate);
                if(new FileInfo(file).Length>2400000||Hash(File.ReadAllBytes(file))!=g.Construction)
                    throw new InvalidDataException();
                var world=Building.Load(file,land);
                var support=heat?RoomChannel.Check(world.Pieces.Values):default;
                new EnvironmentRun(heat,wind,support).Restore(g.Run);
                Head=g;
                return world;
            }
            catch(Exception e) when(e is IOException or InvalidDataException or ArgumentException){Recovered=true;}
        }
        if(Recovered)throw new InvalidDataException("Neither generation is usable");
        return null;
    }
    public void Commit(Building world,EnvironmentRun run,bool construction,bool reset=false)
    {
        bool replace=construction||Head==null||reset;
        bool alt=Head!=null&&(replace?!Head.Alternate:Head.Alternate);
        long start=GetTimestamp();
        var snapshot=run.State;
        long captured=GetTimestamp();
        byte[]? data=replace?world.Encode():null;
        long encoded=GetTimestamp();
        var next=new Generation(1,checked((Head?.Number??0)+1),reset||Head==null?Guid.NewGuid():Head.World,
            RoomKey,data!=null?Hash(data):Head!.Construction,alt,snapshot);
        var payload=JsonSerializer.SerializeToUtf8Bytes(next,Options);
        var bytes=new byte[32+payload.Length];
        SHA256.HashData(payload,bytes.AsSpan(0,32));payload.CopyTo(bytes,32);
        long serialized=GetTimestamp();
        if(data!=null)
        {
            long begin=GetTimestamp();
            Write(Data(alt),data);
            ConstructionTicks+=GetTimestamp()-begin+encoded-captured;
        }
        Write(FileName((int)(next.Number%2)),bytes);
        Head=next;Writes++;
        world.MarkSaved();
        CaptureTicks+=captured-start;SerializeTicks+=serialized-captured;IoTicks+=GetTimestamp()-serialized;
    }
    static void Write(string name,byte[] data)
    {
        string temp=name+".tmp";
        using(var stream=new FileStream(temp,FileMode.Create,System.IO.FileAccess.Write,FileShare.None))
        {
            stream.Write(data);
            stream.Flush(true);
        }
        File.Move(temp,name,true);
    }
    public void Archive(string prefix)
    {
        foreach(string name in new[]{path,path+".second",FileName(0),FileName(1)})
            if(File.Exists(name))File.Copy(name,prefix+name[path.Length..]);
    }
}
