using Godot;
using SpatialLab;
using System.IO;
using System.Text.Json;

internal sealed partial class ThermalLab
{
    private readonly record struct FrameInterval(double Ms, double PauseMs, int Gen0, int Gen1, int Gen2,
        long TotalAllocated, long Steps, long Publication, long LohAfter);
    private FrameInterval[]? _frames;
    private string _gcPath = "";
    private int _frameIndex = -180;
    private long _previous;
    private TimeSpan _pause;

    // Sample before the next update. Publication and step counts describe the preceding interval.
    private void RecordInterval()
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        var pause = GC.GetTotalPauseDuration();
        if (_frameIndex >= 0)
        {
            _frames![_frameIndex] = new(System.Diagnostics.Stopwatch.GetElapsedTime(_previous,now).TotalMilliseconds,
                (pause-_pause).TotalMilliseconds,GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2),
                GC.GetTotalAllocatedBytes(false),_field.Substeps,_field.Acquire().Revision,
                GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes);
        }
        _previous = now;
        _pause = pause;
        if (++_frameIndex < _frames!.Length) return;
        _running = false;
        File.WriteAllText(Path.Combine(_gcPath,"paced.json"),JsonSerializer.Serialize(new {
            WarmFrames=180,Engine.MaxFps,Runtime=System.Environment.Version.ToString(),System.Runtime.GCSettings.IsServerGC,
            Settings=GC.GetConfigurationVariables(),Frames=_frames,Balance=_field.Acquire().Measure()
        }));
        _frames = null;
        GD.Print("THERMAL GC PASS");
        _page.GetTree().Quit();
    }

    internal async void Verify(TabContainer tabs)
    {
        var tree = tabs.GetTree();
        try
        {
            string path = OS.GetCmdlineUserArgs().First(s => s.StartsWith("--thermal-output="))["--thermal-output=".Length..];
            Directory.CreateDirectory(path);
            if (OS.GetCmdlineUserArgs().Contains("--thermal-gc"))
            {
                SwitchMode();
                Engine.MaxFps = 60;
                _gcPath = path;
                _frames = new FrameInterval[1200];
                ToggleRun();
                return;
            }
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
            SwitchMode();
            for (int i = 0; i < 10; i++) Step();
            Require(_field.Acquire().Sample(East)==20,"Sealed");
            await Capture("04-sealed");
            ToggleDoor();
            for (int i = 0; i < 10; i++) Step();
            Require(_field.Acquire().Sample(East)>20,"Passage");
            await Capture("05-open");
            ToggleDoor();
            ToggleHeater();
            for (int i = 0; i < 5; i++) Step();
            Require(_field.Acquire().Sample(East)>20 && _field.Acquire().ExportedJ==0,"Reclose");
            await Capture("06-retained");
            ToggleBlock();
            Require(_field.Acquire().ImportedJ==8000 && _field.Acquire().ExportedJ>0,"Block ledger");
            await Capture("07-block");
            ToggleWall();
            Step();
            ToggleBlock();
            Require(_field.Acquire().ExportedJ>8000,"Block removal");
            await Capture("08-transmit");
            Reset();
            Require(_field.Acquire().Measure().CurrentJ==0 && !_open && !_conducting,"Partition reset");
            SwitchMode();
            TogglePatch();
            Require(_patch!.FineBlocks==0,"Coarse environment");
            await CapturePatch("09-coarse");
            ToggleLayer();
            for (int i=0;i<10;i++) Step();
            Require(_patch.FineBlocks==128 && _patch.Acquire().Sample(Exit)==20,"Physical wall");
            await CapturePatch("10-wall");
            ToggleGap();
            for (int i=0;i<10;i++) Step();
            Require(_patch.Acquire().Sample(Exit)>20,"Heat through narrow opening");
            await CapturePatch("11-gap");
            ToggleGap();
            ToggleHeater();
            ToggleLayer();
            Require(_patch.DeferredBlocks>0 && _patch.Acquire().Measure().CurrentJ>0,"Preserve gradients");
            await CapturePatch("12-deferred");
            for (int i=0;i<500 && _patch.FineBlocks>0;i++) Advance();
            Publish();
            Refresh();
            Require(_patch.FineBlocks==0,"Merge");
            await CapturePatch("13-merged");
            Reset();
            Require(_patch!.FineBlocks==0 && _patch.SimulationSeconds==0,"Patch reset");
            TogglePatch();
            tabs.CurrentTab = 0;
            File.WriteAllText(Path.Combine(path,render ? "rendered.json" : "headless.json"),JsonSerializer.Serialize(log));
            GD.Print("THERMAL PASS: original, partition, passage, reclosure, material edits, local refinement, merge, reset and return");
            tree.Quit();

            async Task CapturePatch(string stage)
            {
                var v = _patch!.Acquire();
                var balance = v.Measure();
                Require(balance.AbsoluteErrorJ < 1e-5,"Patch balance");
                log.Add(new { stage,v.SimulationSeconds,v.Revision,v.GeometryRevision,v.Substeps,v.FineBlocks,v.DeferredBlocks,
                    _patch.Merges,_patch.MaxMergeChangeK,Left=v.Sample(Entry),Right=v.Sample(Exit),balance });
                await Render(stage);
            }

            async Task Capture(string stage)
            {
                var view = _field.Acquire();
                var balance = view.Measure();
                Require(balance.AbsoluteErrorJ < 1e-5,"Balance");
                log.Add(new { stage,view.SimulationSeconds,view.Revision,view.Substeps,balance,_field.SourceCount,
                    Left=view.Sample(_world==null ? ThermalSlice.Left : West),Right=view.Sample(_world==null ? ThermalSlice.Right : East),
                    Box=view.Average(Region()),view.GeometryRevision,view.Partition,WestMean=view.Average(WestBox),EastMean=view.Average(EastBox) });
                await Render(stage);
            }

            async Task Render(string stage)
            {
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
