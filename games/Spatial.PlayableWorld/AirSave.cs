using System.Text.Json;
using SpatialLab.Thermal;
using static System.Diagnostics.Stopwatch;
namespace Windward;

internal sealed partial class WorkshopHeat
{
    readonly string file;
    bool preserve;
    sealed record Archive(int Format,Guid Save,Guid History,long Volume,long Geometry,long ResourceId,
        string StoveId,Guid Owner,long Revision,long PublishedMs,AirParameters Config,AirState State,double Initial,
        bool Lit,bool Installed,int Watts,int Rate,int Publication,int Speed,bool Paused,double Pending);

    void Load(bool paired)
    {
        if(!File.Exists(file)&&map.AirSave==Guid.Empty&&!paired)return;
        try
        {
            if(!paired||map.AirSave==Guid.Empty||!File.Exists(file)||new FileInfo(file).Length>32768)
                throw new InvalidDataException();
            var a=JsonSerializer.Deserialize<Archive>(File.ReadAllBytes(file),
                new JsonSerializerOptions{RespectRequiredConstructorParameters=true,AllowDuplicateProperties=false})!;
            if(a.Format!=1||a.Save!=map.AirSave||a.History!=map.View.History||a.Volume!=Room.Value||
                !map.View.TryGet(Room,out var volume)||volume.StructuralRevision!=a.Geometry||
                a.StoveId!=Source||a.ResourceId!=Resource||a.Owner==Guid.Empty||a.Config!=Model.Parameters||
                a.Watts is <1 or >10000||a.Rate is not (100 or 200)||a.Publication is not (200 or 500 or 1000)||
                a.Speed is not (1 or 5 or 10 or 30 or 60)||a.Pending<0||a.Pending>=200||
                a.PublishedMs<0||a.PublishedMs>a.State.Milliseconds||a.State.Milliseconds>1_000_000_000_000||
                a.State.Steps>1_000_000_000_000||a.Revision is <=0 or >1_000_000_000_000||
                a.Initial!=Model.InitialJ||a.Lit&&!a.Installed)throw new InvalidDataException();
            var restored=new LayeredAir(a.Config,a.State,a.Revision,a.Initial);
            if(Math.Abs(restored.ResidualJ)>1||!double.IsFinite(restored.ResidualJ))throw new InvalidDataException();
            Model=restored;Power=a.Watts;Lit=a.Lit;StepMs=a.Rate;PublishMs=a.Publication;Speed=a.Speed;
            Paused=a.Paused;pending=a.Pending;Lifetime=a.Owner;
        }
        catch(Exception ex) when(ex is IOException or JsonException or ArgumentException or UnauthorizedAccessException or InvalidDataException or NullReferenceException)
        {
            preserve=true;
            Recovery="Air save missing or incompatible · fresh cold start";
            Godot.GD.PushWarning(Recovery);
        }
    }

    // Write the environmental half first. A new inspection token commits the matching pair.
    public Guid Stage()
    {
        long start=GetTimestamp();
        Guid token=Guid.NewGuid();
        var data=new Archive(1,token,map.View.History,Room.Value,geometry,Resource,Source,Lifetime,Model.Revision,
            Model.Published.Milliseconds,Model.Parameters,Model.State,Model.InitialJ,Lit,Installed,Power,
            StepMs,PublishMs,Speed,Paused,pending);
        string temp=file+".tmp";
        File.WriteAllBytes(temp,JsonSerializer.SerializeToUtf8Bytes(data));
        if(File.Exists(file))
        {
            if(preserve)File.Copy(file,file+".recovered-"+DateTime.UtcNow.Ticks);
            File.Replace(temp,file,file+".bak");
        }
        else File.Move(temp,file);
        preserve=false;
        SaveTicks+=GetTimestamp()-start;
        return token;
    }
}
