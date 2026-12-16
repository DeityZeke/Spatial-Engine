# Wind scaling laboratory

Open `tools/Spatial.Viewer/project.godot` with Godot 4.7.2 .NET and the .NET 11 SDK, build and run. Choose **Wind scaling** on the SpatialLab home page. From PowerShell at the repository root you can also launch directly.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --scaling
```

![Forest slice and beam history](evidence/sandbox.4b-s/Forest.png)

1. Start with **Clearing**. Cycle **Depth** to 256 m. Follow wind from left to right. Salmon cells are solid. The background shows forward speed, arrows show projected velocity and gold paths show tracers projected from 3D. Axes stretch to fit. The drawing shows a single horizontal slice.
2. Click the graph to pause and select a plane. The vertical marker locates it on the map. Counts run through that plane, with active counts after merging and peak before merging. The field is already complete. **Jump to outlet** moves the marker. **Resume** advances tracers.
3. Compare **E** with **R** and cycle **Adaptive**, **U1 Fine**, **U2 Direct**. U2 displays lane count. Try returning to E after inspecting the wake. Exterior recovery is disabled for the restricted checker.
4. Choose posts, checker, channel, aligned or staggered rows, forest or clearing. Click a parameter to cycle its values. Forest spacing cycles 16, 8 and 4 m. Forms F1 through F4 add trunk variation, branches and crowns. Depth cycles 64, 128 and 256 m. Pitch toggles 1 and 0.5 m. A dash means the setting does not apply. Lab posts snap the left edge down to keep small gaps visible.
5. Click **Sampling** for raw, existing smooth or experimental one-sided interpolation. This resets paths without rebuilding the field. Each of 96 tracers has a circular buffer of 16 positions with 30 Hz integration. They restart after a blocked step or exit. The lab illustrates behavior. Use the 120 Hz diagnostics in the [study](Sandbox.4B-S.md) for measurements. **Home** closes the lab.

## Reproduce

Use fresh output directories. Run the following from the root for all phases, including the three timed workers and a visible window.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BS.ps1 -Phase All -Output artifacts/my-scaling-run
```

For individual phases, run **Verify** first to build and test. **Bench** runs the three Release rounds, **Screen** runs the diagnostics and scaling suites, **Lab** compares headless and rendered replays, and **Report** reads completed Bench and Screen files and regenerates CSV and SVG. To replot archived measurements alone, copy the evidence folder to a fresh output path, build the sample in Release and run Report there. The default Godot executable can be changed via `-Godot`. The report generator is [Report.cs](../examples/Spatial.Scaling.Sample/Report.cs).
