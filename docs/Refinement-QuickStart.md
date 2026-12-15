# Ray refinement laboratory

Open **Ray refinement** on the SpatialLab home screen. For direct launch from the repository root in PowerShell, use the Godot Mono installation and .NET 11.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer -- --refinement
```

1. **Launch** sends one 16 m square through two clear blocks. Pause or **Step** through the next structural event. Playback groups ordinary child passes. The event number includes skipped display steps.
2. **Mix block** adds a solid 4 m cube. Select **Go deeper** twice to replace it with a nested 1 m cube and then a .25 m terminal cell. Wide subdivision reaches 46 leaves before termination and 45 active afterward.
3. **Add branch** adds a second cell. **Unknown** includes an unavailable 4³ brick. **One cell** returns to the single terminal. Each change starts a fresh traversal.
4. **Remove all** rechecks both clear blocks, restores terminal owners and collapses siblings bottom-up. Generated is cumulative. Active leaves exclude terminal and inactive parent records. The pending area becomes transmitted at completion.
5. Toggle **Wide 4×** and **Binary 2×** to compare the same geometry. **Travel** cycles S, SE, E, NE, N, NW, W, SW. Diagonals show entry masks only. **Entry mask** inspects cardinal coverage. **Traverse** leaves the mask view, advancing to a cardinal direction if needed. **Reset** restores the initial setup.

The left panel shows exact inlet ownership. The right panel projects the longitudinal corridor. Lines show footprint centers. The mask view uses a separate 4 m cube with unit faces.

[Worked results](Sandbox.4B-R.md) · [Two branches](evidence/sandbox.4b-r/branch.png) · [Missing evidence](evidence/sandbox.4b-r/unknown.png) · [Southeast entry](evidence/sandbox.4b-r/southeast.png)
