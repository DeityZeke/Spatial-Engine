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

## Scalar recovery lab

Click **Scalar recovery lab** at the top of Wind scaling. To launch directly append `--scalar` after `--scaling` in the command above. All seven scalar presets use 1 m cells and unit inflow.

![Short downstream recovery](evidence/sandbox.4b-f/Posts-3.png)

1. Choose **Posts**, then **Reset E16**. Click the graph near the wake. **Try 3 m** selects both exact filters and the shorter behavior. To isolate distance alone, keep the filter unchanged and click **Reach** to cycle through off, 1, 2, 3, 4, 8 and 16 m. Off keeps upstream anticipation.
2. Compare **Wall** at 2 and 3 m with [16 m](evidence/sandbox.4b-f/Wall-16.png). Try **Duct** to disable external supply. Strength cycles 1/8, 1/6 and 1/4. The latter two are diagnostic, with oscillation possible at 1/4.
3. Compare **Sparse**, **Dense**, **Clearing** and **Workshop**. Workshop copies the initial sandbox terrain into a rotated view with +X along the display axis, normalized to 1 m/s. Its slice at display y = 10.5 m corresponds to original y = 2.5 m. The ordinary replay separately uses 5 m/s and the complete edit schedule.
4. **Filter** cycles F0, FX, FA and FXA. FX enumerates exchange edges. FA looks ahead by row. Cue counts change from individual lane probes to row words. Candidate counts change from all possible edges to active eligible edges. Transfers and field values should remain unchanged. Click **Adaptive** to compare U2.
5. Raw and smooth switch tracer sampling only. The map and graph show the prepared field. **Pause** stops the bounded tracers. The sampling figure averages the timed reads for one tracer tick since reset. Preparation includes diagnostics. Use the Release evidence for comparisons.

For the [scalar study](Sandbox.4B-F.md), run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BF.ps1 -Phase All -Output artifacts/my-scalar-run` from the repository root. This includes visible capture and takes several minutes. Individual phases in order are Verify, Screen, Bench, Replay, Lab and Report. To regenerate the measured tables and plots alone, build the scaling sample in Release, copy [the archive](evidence/sandbox.4b-f/) into a new output directory and run Report there.

## F2 window filters

Append `--f2` after `--scaling` in the launch command. The [F2 study](Sandbox.4B-F2.md) uses the same seven presets. **Windows** cycles C → FXA → R → E → W → C. Every choice keeps both 4B-F filters. **Reset E16** selects FXA at 16 m, and **Try 3 m** selects C at 3 m. Hold Reach and Strength fixed while comparing implementations. Use the layout button to check direct uniform.

![Sparse forest with F2 counters](evidence/sandbox.4b-f2/Sparse-16.png)

The row under the slice shows whole-solve candidate visits while opening windows, live lanes before exchange, recovery candidates and actual adjustments. Lower visits should leave the field and tracer motion unchanged. At reach zero the local windows are disabled. The in-view preparation clock includes observation overhead.

Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BF2.ps1 -Phase All -Output artifacts/my-f2-run` in a fresh directory from the repository root. The script runs Verify, Screen, Bench, Replay, Lab and Report in order. For offline regeneration, build `examples/Spatial.Scaling.Sample` in Release, copy the [archive](evidence/sandbox.4b-f2/) to a separate output directory and run only Report there. The script accepts `-Godot` for a different executable.

## Reproduce the earlier 4B-S study

Use fresh output directories. Run the following from the root for all phases, including the three timed workers and a visible window.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BS.ps1 -Phase All -Output artifacts/my-scaling-run
```

For individual phases, run **Verify** first to build and test. **Bench** runs the three Release rounds, **Screen** runs the diagnostics and scaling suites, **Lab** compares headless and rendered replays, and **Report** reads completed Bench and Screen files and regenerates CSV and SVG. To replot archived measurements alone, copy the evidence folder to a fresh output path, build the sample in Release and run Report there. The default Godot executable can be changed via `-Godot`. The report generator is [Report.cs](../examples/Spatial.Scaling.Sample/Report.cs).
