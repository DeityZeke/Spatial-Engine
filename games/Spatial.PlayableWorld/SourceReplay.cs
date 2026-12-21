using System.Security.Cryptography;
using System.Text.Json;

namespace Windward;

// The same committed construction commands are projected to appliance
// availability in the console. In Godot the edit and undo hit real pieces.
internal static class SourceReplay
{
    internal enum Edit { Hinge,RemoveFloor,Undo }
    internal static string History(EnvironmentRun run,Action<Edit>? construct=null,Action? observe=null)
    {
        using var hash=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Apply(Edit edit)
        {
            bool installed=edit!=Edit.RemoveFloor;
            if(construct==null)run.Edit(new(true,installed));
            else construct(edit);
            if(run.State.Support!=new Support(true,installed))throw new InvalidDataException("edit support");
        }
        run.Reset();
        run.Switch();
        for(int step=0;step<50;step++)
        {
            switch(step)
            {
                case 6:Apply(Edit.Hinge);break;
                case 12:run.Prescribe(new(268.15,false,43));break;
                case 18:Apply(Edit.RemoveFloor);break;
                case 23:Apply(Edit.Undo);break;
                case 28:run.SetPower(3000);run.Switch();break;
                case 32:run.Prescribe(new(303.15,true,43));break;
                case 42:run.Switch();break;
                case 47:Apply(Edit.Hinge);break;
            }
            run.Tick(.1);
            observe?.Invoke();
            hash.AppendData(JsonSerializer.SerializeToUtf8Bytes(run.State with{Lifetime=Guid.Empty}));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }
}
