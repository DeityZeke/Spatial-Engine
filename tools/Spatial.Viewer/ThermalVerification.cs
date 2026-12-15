using Godot;
using SpatialLab;
using System.IO;
using System.Text.Json;

internal sealed partial class ThermalLab
{
    internal async void Verify(TabContainer tabs)
    {
        var tree = tabs.GetTree();
        try
        {
            string path = OS.GetCmdlineUserArgs().First(s => s.StartsWith("--thermal-output="))["--thermal-output=".Length..];
            Directory.CreateDirectory(path);
            bool render = DisplayServer.GetName() != "headless";
            var log = new List<object>();
            var initial = _field.Acquire();
            Frame(3);
            Require(_field.SimulationSeconds == 0,"Pause");
            ToggleRun();
            Frame(.1);
            Require(_field.SimulationSeconds == 2 && ReferenceEquals(initial,_field.Acquire()),"Private update");
            tabs.CurrentTab = 0;
            Frame(.1);
            Require(_field.Acquire().InjectedJ == 16000,"Hidden publication");
            tabs.CurrentTab = _page.GetIndex();
            ToggleRun();
            for (int i = 0; i < 13; i++) Step();
            Require(_field.Acquire().InjectedJ == 120000,"Stationary source");
            await Capture("01-stationary");
            _cursor = ThermalSlice.Right;
            Move();
            _watts.Value = 3000;
            ToggleSecond();
            for (int i = 0; i < 10; i++) Step();
            var v = _field.Acquire();
            Require(v.InjectedJ == 220000 && v.Sample(ThermalSlice.Left) > 20 && v.Sample(_cursor) > 21,"Move and overlap");
            await Capture("02-overlap");
            ToggleSecond();
            ToggleHeater();
            for (int i = 0; i < 10; i++) Step();
            Require(_field.Acquire().InjectedJ == v.InjectedJ && _field.Acquire().Sample(_cursor) < v.Sample(_cursor),"Persistent heat");
            await Capture("03-removed");
            Reset();
            Require(_field.Acquire().Measure().CurrentJ == 0 && _field.SourceCount == 1 && v.InjectedJ == 220000,"Reset");
            File.WriteAllText(Path.Combine(path,render ? "rendered.json" : "headless.json"),JsonSerializer.Serialize(log));
            GD.Print("THERMAL PASS: hidden evolution, private state, step, move, power, overlap, removal and reset");
            tree.Quit();

            async Task Capture(string stage)
            {
                var view = _field.Acquire();
                var balance = view.Measure();
                Require(balance.AbsoluteErrorJ < 1e-5,"Balance");
                log.Add(new { stage,view.SimulationSeconds,view.Revision,view.Substeps,balance,_field.SourceCount,
                    Left=view.Sample(ThermalSlice.Left),Right=view.Sample(ThermalSlice.Right),Box=view.Average(Region()) });
                if (!render) return;
                await tabs.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
                await tabs.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using var image = tabs.GetViewport().GetTexture().GetImage();
                Require(image.SavePng(Path.Combine(path,stage+".png")) == Error.Ok,"Capture");
            }
            static void Require(bool value,string reason)
            {
                if (!value) throw new InvalidOperationException(reason);
            }
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            tree.Quit(1);
        }
    }
}
