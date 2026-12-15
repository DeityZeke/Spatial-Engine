using Godot;
using SpatialLab;
using System.IO;

public partial class SandboxLab
{
    private async Task VerifyResponse(List<string> checks)
    {
        if (!_paused) TogglePause();
        _windToggle.ButtonPressed = _flowToggle.ButtonPressed = true;
        _shelterToggle.ButtonPressed = false;
        ResetWorld();
        var steps = new List<object>();
        var original = _environment.AcquireResponse();
        var closed = original.Sample(DoorLeft);
        Check(closed.Resolved && closed.Velocity.X == .5f, "Initial shelter");
        await Show("01-original");
        _shelterToggle.ButtonPressed = true;
        await Show("02-closed");
        ChangeDoor(false);
        Check(_environment.AcquireResponse().Sample(DoorLeft).Velocity.X == 2 &&
            ReferenceEquals(original.Flow, _environment.Active.Acquire()), "Paused opening without flow publication");
        await Show("03-open");
        ViewFrom(new(-13.5f,2.5f,-.5f), new(-13.5f,2.5f,-3));
        EditFromAim(true);
        var partial = _environment.AcquireResponse();
        Check(_doorBlocks == 1 && partial.Sample(DoorLeft) == closed &&
              partial.Sample(DoorRight).Velocity.X == 2, "Manual jamb placement splits the probes");
        await Show("04-partial");
        _environment.Place(new(-13,2,-2));
        AdvanceOnce();
        Check(ReferenceEquals(partial.Flow, _environment.Active.Acquire()), "Private advance");
        PublishOnce();
        var changed = _environment.AcquireResponse().Inspect(DoorRight);
        Check(changed.Input.Z > 5 && changed.Multiplier == .25f, "Disturbance redirects upstream ray into wall");
        await Show("05-disturbed");
        _environment.Move(10, new(-6.5,2.5,3.5));
        SingleStep();
        Check(_environment.AcquireResponse().Sample(DoorRight) == partial.Sample(DoorRight), "Moved away");
        await Show("06-moved");
        ChangeDoor(true);
        _environment.RemoveManual();
        SingleStep();
        Check(!_environment.Active.TryGetDisturbance(10, out _) && original.Sample(DoorLeft) == closed &&
            _environment.AcquireResponse().Sample(DoorLeft) == closed, "Retired and restored");
        await Show("07-restored");
        if (GetParent() is LatticeViewer lab)
        {
            var held = _environment.AcquireResponse();
            BackToLaboratories?.Invoke();
            lab.OpenSandbox();
            Check(_environment.Responsive && held.Geometry.SharesPublicationWith(_world.View) &&
                ReferenceEquals(held.Flow, _environment.Active.Acquire()), "Lab return preserves inputs");
        }
        ChangeDoor(false);
        ResetWorld();
        Check(_environment.Responsive && _environment.AcquireResponse().Sample(DoorLeft) == closed &&
            !original.Geometry.SharesPublicationWith(_world.View), "Reset replaces geometry");
        checks.Add("Responsive mode, paused edits, partial opening, changed ray, publication, source move, retirement and reset");
        if (Option("--sandbox-output") is { } path) WriteJson(path + ".door.json", steps);
        GD.Print("PASS responsive doorway transitions");

        async Task Show(string name)
        {
            ViewFrom(new(-22,3.5f,-1.4f), new(-12,2.5f,-1.4f));
            for (int i = 0; i < 12; i++) _environment.Consume(1 / ConsumerHz);
            var v = _environment.AcquireResponse();
            Check(v.Geometry.SharesPublicationWith(_world.View) && _environment.Unresolved == 0, "Current geometry");
            steps.Add(new { name, _doorBlocks, _environment.Responsive, Occupancy = v.Geometry.Revision,
                Flow = v.Flow.Revision, v.Flow.SimulationSeconds, _environment.FlowQueries, _environment.Unresolved,
                Left = Probe(DoorLeft), Right = Probe(DoorRight) });
            if (!Arguments.Contains("--verify-sandbox-rendered")) return;
            RefreshPick();
            UpdateHud(0);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = GetViewport().GetTexture().GetImage();
            string dir = Path.Combine(Option("--sandbox-captures")!, "door");
            Directory.CreateDirectory(dir);
            Check(image.SavePng(Path.Combine(dir, name + ".png")) == Error.Ok, "Door capture");

            object Probe(DomainPoint p)
            {
                var sample = v.Inspect(p);
                var velocity = _environment.Responsive ? sample.Result.Velocity : sample.Input;
                return new { p, velocity.X, velocity.Y, velocity.Z, sample.Result.Resolved,
                    ResponseMultiplier = sample.Multiplier, Proof = sample.Evidence?.Proof.ToString() };
            }
        }
    }
}
