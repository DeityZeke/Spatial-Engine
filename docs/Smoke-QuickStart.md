# Smoke laboratory

For C3 correctness and speed checks, use the [longitudinal smoke commands](../scripts/Regression1/README.md). The [recovery review](Regression.1.md) covers initial and established accumulation, repeated openings and integrated fire. Full remains the ordinary connectivity policy.

## Fire lab

From the repository root run

```powershell
dotnet build tools/Spatial.Viewer -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --smoke --fire
```

Or select **Fire lab** in Smoke Lab. Presets restore a paused scene. **Play**, **Step**, speed, reset, **Jump +3 s**, free camera and **Clean** (Esc to return) work across presets. **6C Wind** returns to the previous workshop.

* **Fireplace** starts empty. Play through 32 s. At 1 s the controller turns on smoke and heat. At 13–15 s wind and both openings come on in sequence. The draft strengthens at 18 s, the fire goes out at 21, openings close at 24 and reopen at 26. Flow reverses at 28. Toggle **Script on** to manual before replacing scheduled events.
* **Draft first** starts clean with both ports open. Run briefly, then enable smoke. Try X = 3 m, Y = 1.375 m and 12 m/s. Sweep the emitter laterally using Z. **Inside** starts at the higher position. **Speed sweep** increases speed every 3 s in one continuous history. See the [independent starts](evidence/sandbox.6d/capture.csv) for matched measurements.
* **Smoke** and **Heat** independently register or remove the emitter and heater. Adjust rates separately. **Extinguish** in the lower controls removes both, preserves the fields and cancels scripted events. The preset with that name runs a six-second fire. **Hot** and **Cooled** use synthetic air, independent of the real heater. **Input** cycles real, hot and cold. H0 ignores air temperature. H1 samples it. **Sync H0 / H1** resets C0, C1 and two C3 runs, with the lower left C3 always H0. For a comparison keep the other lanes on H1.
* **Shear** enables optional mixing. Toggle it independently. W1 prescribes a narrow jet, W2 balances the whole pair. Door and window are independent. **Accumulated** and **Roof** restore historical smoke with fresh ambient heat. Use **Hatch** in Roof. **Chimney** shelters the shaft and stops emission at six seconds. **Y bands** allows heading and profile edits.
* **Heat** shows sampled air, smoke dots and real thermal boundaries over the smoke grid. Select the adjacent display control to cycle temperature, gradient and upward preference. Wheel moves the cut. Gradient is a clipped finite difference at the edges. Rise uses local probe and overhead concentration. **Wire**, **Changes** and **Work** inspect smoke subdivision and activity. **Wind** overlays vectors and passive dots for the sampled stream, with dots omitted in the shaft and roof. Dots are visual probes only. **Raw** shows concentration or the hatch supply view. Strong opacity can hide thin details.
* Capture tracks intended wall export over emitted quantity in clean wall scenarios. The dashboard shows the latest smoke tick, heat update and wind binding in ms. Heat uses a fixed patch around the initial emitter. Moving the fire can leave it on coarse support. The heat map shows a separate conducting box. Wind does not carry heat here.

[6D results](Sandbox.6D.md) · [Matched frames](evidence/sandbox.6d/index.html)

## Wind and cross-drafts

From the repository root run

```powershell
dotnet build tools/Spatial.Viewer -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --smoke --draft
```

Or select **Wind** at the upper left in Smoke Lab. **6B** returns to the ventilation workshop. Each preset, jump or sync change restores the scene, pauses, and selects prescribed W1 (Still starts off). **Wind** in the middle tab strip shows air over smoke. **Air only** hides concentration. Arrows indicate projected direction and saturate in length. Dots mark out-of-plane motion. Change the cut with the wheel. **Clean** hides controls until Esc. Use **Sources** for the original placement, flow, decay and camera controls. Keep the four-cell source inside chimney air.

* Compare **Low draft**, **Near layer**, **Direct** and **Arch** after 12 s. Low draft loads the 1,024 s room, stops emission and opens west and east. Direct raises both ports. Arch prescribes a path rising into smoke and returning to the low outlet. Neither a door nor a window alone drives the prescribed stream. **Sealed** starts with both closed. Toggle West and East independently. **Reversal** flips after 12 s. Watch air even when the ceiling hardly moves.
* Choose **Sync + W0** first for matched C0, C1, C3 without wind and C3 with the chosen input. Change the model after sync. W1 uses a prescribed stream, W2 a balanced carrier, D2/D4 raw environmental velocity consumed through W1. W2 and the raw adapters are available on meter-aligned opposing wall scenes. W1 indoor and W2 use the X component. Raw fields can accumulate artificial concentrations.
* Compare **Still**, **Crosswind**, **Y bands**, **Smooth**, **Shear** and **Chimney**. Base speed scales the entire profile. Heading rotates in the XZ plane from +X. Rotate advances 3° at 10 Hz. Gust oscillates between 30% and 100% over 4 s. Manual Reverse changes velocity immediately. For the interrupted shaft test remove the source at 2 s. **Roof** loads the deep hatch with crosswind above it. Its Wind view shows the X projection over the exterior and the earlier measured transfer overlay.
* For repeatable timings and exact updates see the [archived matched views](evidence/sandbox.6c/index.html) and [findings](Sandbox.6C.md). Captures use scripted stepping. The viewer displays the achieved rate separately from the requested rate.

## Ventilating an accumulated room

Build as below and append `--vents` after `--smoke` for the C3 workshop. Or choose **Ventilation** in Smoke Lab. Switching from an incompatible legacy mode or legacy sync starts a fresh sealed workshop. C0 is dense, C1 cubic adaptive and C3 layered adaptive.

1. Choose **1,024 s** for a sealed 2.5 m layer or **128 s** for a thinner start. Each jump restores canonical sources and settings, resets the outlet mask and pauses. **Reset** starts empty. Play from empty to see the entire accumulation. Use speed, pause and step (.025 s) to approach an event. The owner stops at 1,200 s.
2. Choose **V1 Passive** or **V2 Local** and **Roof**. A preset immediately opens the displayed ports. Amber denotes closed and mint open. Adjust edge and minimum coordinates in meters. Ceiling X and Z start at −4, east wall Y starts at the floor. **Edit** cycles the selected port. Toggle it or **Seal all**. Overlaps are rejected. The wall exhausts to a clean sink. Only the roof has a visible exterior.
3. To follow the [deep replay](Sandbox.6B.md), open at 1,024 s, stop sources at 1,040, seal at 1,088, reopen at 1,104 and inspect at 1,184. Manual inputs occur between updates. Use the [recorded matched sequence](evidence/sandbox.6b/index.html) for exact event timing.
4. **Supply** cuts vertically through the selected opening and shows the top 25 cm from above. Gross in and return are opposing face rates from the room. Through and back cross the roof. Arrows show signed net transfers at the previous transport step, scaled separately in each view. Concentrations show the published result. Allow a step after changing selection. Raw, Wire, Changes, Section and Work inspect the interior. **Compare** synchronizes three representations and C3 with the other discharge law. Enabling sync resets the run. Then jump or play.
5. Switch to **Sources / camera** for placement, motion, intensity, decay, inspection and fly controls without leaving the run. Selecting a legacy field, sync or whole top here resets into the original lab. Adjust opacity and exposure for the upper layer. **Clean view** hides controls until Esc. Outside sight lines use translucent cutaway walls. Smoke texture and lighting are cosmetic.

The workshop uses six embedded, fixed laboratory starts. The [replay script](../scripts/Run-Sandbox6B.ps1) regenerates and checks them. These files are specific to this experiment.

## Original lab

Build the Godot .NET viewer, run SpatialLab and choose **Smoke lab** beside the title. To open directly from the repository root on the development machine, run

```powershell
dotnet build tools/Spatial.Viewer -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --smoke
```

The lab opens paused in a sealed 8 m cube with **C1 (original S2)** and a 2 U/s emitter. The default is manual continuous input. At 48 seconds nothing switches off. **Stop all** keeps the existing plume, and **Decay** is independent. The lab pauses at the 1,200 s research limit or earlier work limits and retains the last state. **Back** returns to SpatialLab.

![Volumetric smoke](evidence/sandbox.6a-c/c3-0054.png)

## Watch the layer condense

1. Select **C3 Slabs** and press **Play**. Use + or − for 0.25× through 32×, or cycle the multiplier. The live rate measures achieved simulated seconds per wall second. Heavy views and synchronized runs can fall behind. The solver always advances in .025 s requests with internal stability steps. Pause and **Step** to inspect one request.
2. Try 16×. At about 54 s the first sufficiently loaded meter groups collapse into slabs. Choose **Wire** and look for violet strips above the plume. By 128 s, compare ceiling coverage with layer depth. Around 415 s C3 reaches 2 m. Watch the mint record line fall while amber depth and blue mass rise. **Diagnostics** toggles the dashboard, history and extra observations. Graphs show the last 126 published samples with local scales. Fine and total counts share a scale.
3. At 1,024 s stop all emitters. Leave decay disabled for 120 s. The mass stays in the room while the lower plume clears. Turn on decay for the final retreat. For precise comparison use the [matched capture sequence](evidence/sandbox.6a-c/sequence.html). Manual clicks are timed by the operator.
4. **Sync all four** restarts C0 fine, C1 adaptive, C2 interior approximation and C3 horizontal profiles together. **Compare** shows all four raw cuts at the same time. In sync, switch among C0–C3 without restarting to inspect any other view. All edits go to all four owners. Outside sync the field buttons restart. **S1 Meter** and **S3 Halo** retain the earlier controls. Changing enclosure or exiting sync resets the run. **Open top** uses the original whole-top escape rule.

## Explore and edit

* **Volume** draws 80 samples through the 3D published concentration. Right-drag to orbit. Use the wheel to zoom. Choose **Fly**, hold the right button and use WASD with Q/E down/up. Move inside to look up or orbit above the ceiling. **Home view** restores the exterior. Walls and ceiling switch backdrop guides. Opacity and procedural shading are cosmetic. Reduce opacity inside thick smoke.
* **Raw** maps concentration directly without smoothing. Navy is zero, teal approximately 1.4 and amber 32 U/m³ or higher. **Section** adds cell outlines, emitter projections and, in the vertical cut, mean-by-height bars and the dashed layer boundary. The ceiling is the upper bound. Depth counts contiguous planes with ≥50% of area at c ≥.10 U/m³. Toggle horizontal or vertical, then use the wheel or cut buttons. Click a paused slice for a record’s signed quarter-meter origin, extent, mass and concentration.
* **Wire** shows actual records by size. Blue, gold and mint mark 4, 1 and .25 m cubes. Violet marks 1 × .25 × 1 m slabs. **Wire 3D** projects unique edges. Narrow the display with the nonempty or active filter. Use a slice if overlapping edges obscure the interior.
* **Changes** marks recent splits in violet, merges in gold for one simulated second with diagnostics on, gradient/source demand in mint and mature fine detail still held in rose. The latter is a proxy. Individual rejection counts are in the [report](Sandbox.6A-C.md). **Work** marks net movement in mint, through-flow in violet (incoming above 1e−6 U/s and net below 5% of incoming), loaded low-change regions in blue, recent merges in gold and quiet space in slate. These colors use the last transport pass. Dense lanes only distinguish active and idle.
* **Add** or **Move** enters placement on the current cut. Click the destination. The third coordinate follows the cut. The source footprint snaps to an interior seam. Cycle IDs with **# ›**, switch the selected source on or off or remove it. Up to twelve sources can coexist. Flow adjusts only the selected emitter. Rise, spread and decay apply to the whole field. **Reset** restores one emitter and default coefficients.

The advance timer covers all requested models. Draw CPU includes canvas preparation and excludes GPU completion. Replay screenshots may show batch frame rates as the verifier advances between captures. [Research report](Sandbox.6A-C.md) · [6A archive](Sandbox.6A.md) · [Future experiments](ENVIRONMENTAL_SMOKE_RESEARCH.md)
