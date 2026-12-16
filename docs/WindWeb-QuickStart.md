# Wind traversal web

Open **Wind traversal web** from the SpatialLab home screen in Godot 4.7.2 .NET. To launch directly from PowerShell at the repository root with the .NET 11 SDK installed, use

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --wind-web
```

![Original sandbox at workshop height](evidence/sandbox.4b-g0/Original.png)

## A five-minute inspection

1. Start with **Wall**. Right-drag to orbit, scroll to zoom, use WASD to pan and move along the viewing axis, Q/E to move down/up in camera space. The axis along travel is displayed left to right by default. World coordinates in the inspector follow the original signed axes. **Pause** freezes the white tracers. The wind field is already complete.
2. Click **Glass + web** to cycle through wire only, geometry only, opaque combined and translucent combined. **Toggle door** closes or reopens the central cell. Click **Recovery** to compare E16 and E3. Each edit or recovery change performs a fresh full solve. **Reset** restores the fixture and camera.
3. Click **Slice** to show all heights or the middle layer. Shift-scroll moves the slice. Ctrl-scroll steps through the longitudinal extent of the finished capture. This reveals recorded geometry and leaves the solution unchanged. The physical surfaces stay visible as context. Toggle **Condensed** to separate the one-plane spans. Enable **Vertices** to see the difference.
4. Pick **Nested**, enable **Footprints** and **Refinement**, then select a pink split. Click an edge or endpoint to select its incident connection. White marks the selection, pink incoming links, mint outgoing links. Use **Focus**, **Isolate**, **Next link**, **Upstream** and **Downstream**. Link selection wraps separately for incoming and outgoing edges. **Clear** releases selection. Cross a merge to see a shared endpoint. The nested display uses the environmental solver. The independent binary/wide structural test is [recorded separately](evidence/sandbox.4b-g0/nested.json).
5. Pick **Posts** and remove or restore the middle post. Try **Repeat**, **Checker**, **Sparse**, **Dense** and **Empty**. Choose **Ordinary** for the actual workshop, terrain and pump house. The inlet button cycles +X, −X, +Z and −Z. The doorway button changes all six door cells.
6. Toggle individual layers below the view. **Resolution** cycles through footprint size, speed, segment length and sample state. **All depths** filters by source side. With large captures, use slices and layer filters to reduce clutter. The count at upper left shows included edges versus all edges and how many survived filtering. Drawing stops at 12,000 edges plus selection context and 60,000 physical faces.

![Individual connection and inspector](evidence/sandbox.4b-g0/Inspector.png)

## Reading the diagram

- Lines along the sweep show coverage. Each owns a square cross-section, with parent ownership ending at a split. Pink and green transitions show partition changes. They can have zero axial length.
- Mint arrows represent routed offers. Violet arrows are actual lateral debits and credits. Red marks show interrupted, blocked or inaccessible sites. Gold recovery markers apply to recorded adjustment sites at incident spans. Some subcell cue or interaction records have no incident coverage endpoint at their own resolution.
- Wind arrows use the reconstructed resultant at the low transverse cell of a span. White tracer tails are a separate 30 Hz raw-sample illustration with endpoint rejection and reseeding. They do not establish conservation or collision correctness.
- Dashboard bytes are array payload. Managed memory, allocation and timing controls are in the [report](Sandbox.4B-G0.md). Build includes the solve and trace. Display CPU covers mesh preparation and submission separately from GPU time. A depth describes the transverse size. Length comes from the endpoints.
- Press **O** to export all indexed lines, including hidden layers, to a timestamped OBJ under Godot’s user data directory. Each vertex comment gives zero-based site ID, side and role flags. Coordinates are world metres. OBJ line indices are one-based, with groups by role. The file omits the response and lookup tables. [Sample export](evidence/sandbox.4b-g0/Wall.obj).

## Normalized response

Choose **G1 weather** in the traversal lab, or append `--normalized` after `--wind-web` in the launch command above. Choose **G0 inspector** to return. [Full findings and limits](Sandbox.4B-G1.md).

1. Select **Workshop**, **Direct blocks**, **Variable**. Watch the speed, response ID, scalar changes, solves and geometry queries. Changes arrive every third tracer step. Select **Full solve** and compare the rebuild count. Switching reader resets its counters. Choose **Unit dense**, **Unit blocks** or **Unit graph** for the other cached representations.
2. Drag the speed bar or use the presets. **Calm** sets zero. **Ramp**, **Gust** and **Abrupt** use simulation time. These are global changes with no travel delay. Pause freezes the clock. Compare raw and interpolated sampling and toggle cosmetic smoke over the same trails.
3. Toggle the door or post, change recovery, or cycle the workshop inlet. Each input change replaces the response. A newly created fixture can restart its geometry revision at 1. The response number counts builds within a reader session. The wireframe is a separate G0 reference capture. Its build, optional full comparison and the selected reader have separate costs. Reader arrays exclude geometry, diagnostic objects and scratch.
4. To see a failure, set workshop −Z, recovery 16 m, direct blocks, **0.25 m/s**, then turn **Compare** on. Coral points mark up to 5,000 cells beyond the 1% local tolerance. Peak error and bit/state differences cover the full volume. Gold arrows show the selected height. Use Shift-scroll to move it. The comparison solves again on each change and can slow the display.

![Comparison with full reconstruction](evidence/sandbox.4b-g1/G1-error.png)

Reproduce G1 in a new directory with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG1.ps1 -Phase All -Output artifacts/my-weather-study`. For offline charts copy the top-level archived JSON files into a fresh directory, build the scaling sample in Release and select `-Phase Report`. The following instructions reproduce G0.

## Reproduce

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase All -Output artifacts/my-web-study
```

Use a fresh directory. The script takes several minutes and opens a visible capture window. Individual phases are Verify, Screen, Memory, Bench, Replay, Lab and Report. Override the executable with `-Godot`. For offline regeneration build `examples/Spatial.Scaling.Sample` in Release, copy the [archived JSON files](evidence/sandbox.4b-g0/) to a new directory and run Report against that directory.
