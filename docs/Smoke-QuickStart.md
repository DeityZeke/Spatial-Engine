# Smoke laboratory

Build the Godot .NET viewer, run SpatialLab and choose **Smoke lab** beside the title. To open directly from the repository root on the development machine, run

```powershell
dotnet build tools/Spatial.Viewer -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --smoke
```

The room starts paused, empty and sealed. S2 is selected with one 2 U/s source. **Play** or step by **+ 0.1 s**. Cycle speed up to 8×. Speed changes the playback clock only. The run stops at 90 simulated seconds. **Reset** restarts that model and enclosure with the central source and default coefficients.

1. Watch at 1× until the smoke reaches the top. Switch to **Section** around 8 s. The side bars show horizontal mean concentration by height. The arrows indicate sampled vertical exchange direction. The dashed line marks the bottom of the contiguous layer covering at least half the area at 0.10 U/m³.
2. Click inside the field to move the selected source. **Add**, then click to place another. **Next** cycles through the registered emitters. Amber means enabled. The ring marks selection. **Turn off** keeps a source available for reactivation. **Remove** forgets it. Either change leaves accumulated smoke in place. Up to twelve emitters can each span four deposit sites. Z places their footprint on the nearest interior seam.
3. Adjust emission, rise or lateral spreading. Pause to compare **Raw density** with **Volumes** at the same Z. Use the slice buttons to move through the depth. The raw grid uses a fixed logarithmic concentration color map. Volume boundaries show actual resolution. Teal indicates last-step activity, violet new children, gold eligible families just condensed. Tiny fluxes count as active. No threshold culls them from these counters.
4. Remove all sources. Watch redistribution. Enable **Dissipation** for exponential loss at 1/s. The owner charges the last residual below 1e−7 U to retirement. Select **Open top** to start a fresh plume with an upward escape account.
5. Model buttons restart. **S0** uses uniform 0.25 m cells, **S1** uniform meters, **S2** adaptive look-ahead and **S3** a fixed neighborhood around current emitters. **Back** returns to the home screen.

**Natural** uses a translucent, noise-modulated projection of the published column integral. Visual swirls are cosmetic. The display can saturate while mass keeps increasing. Use the measured ledger, raw slices and [reference comparisons](Sandbox.6A.md) to assess correctness. The advance timer covers the synchronous call. Draw CPU includes diagnostic inspection, texture preparation and canvas commands, excluding GPU completion. Automated captures use the matched .025 s requests. The interactive .1 s requests can give slightly different results.

![Smoke spreading beneath the ceiling](evidence/sandbox.6a/stage4-0.png)

[Raw density](evidence/sandbox.6a/stage4-1.png) · [Volumes](evidence/sandbox.6a/stage4-2.png) · [Section](evidence/sandbox.6a/stage4-3.png) · [Future research](ENVIRONMENTAL_SMOKE_RESEARCH.md)
