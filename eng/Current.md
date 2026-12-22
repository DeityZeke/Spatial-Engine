# SpatialLab · current development selection

Open `eng/SpatialLab.Current.slnx` in an editor. From the tree root with .NET SDK 11.0.101 run the following.

```powershell
dotnet build eng/SpatialLab.Current.slnx -c Release
powershell -ExecutionPolicy Bypass -NoProfile -File eng/Verify.ps1 -Selection Supported
```

* `eng/SpatialLab.Foundation.slnx` builds only Spatial.Core.Next (occupancy), Spatial.Objects, Spatial.Volumes and Spatial.Observations. `-Selection Spatial` runs Next proof and concurrency, a DLL-based Next consumer, volume discovery, voxel editing and free-form panels. Next.Sample uses a prebuilt Next DLL and runs after the solution build.
* `eng/SpatialLab.Supported.slnx` adds independent Dynamics. `-Selection Supported` adds the public numerical tests, contract inventory, independent samples and observation integration. `eng/Verify-Dynamics.ps1` runs just that numerical client suite.
* Reference the matching library project or its Release net11.0 DLL. Occupancy and Dynamics each stand alone. Volumes needs Objects. Observations needs both. Try `dotnet run -c Release --project examples/Dynamics.Public.Sample -- heat` or replace heat with velocity or combined.
* Dynamics.Motion.PrescribedVelocity and Axes use right-handed world metres (+X east, +Y up, −Z north), seconds and m/s. Dynamics.Energy.HeatPair advances caller-owned HeatBalance in K and J. Check SupportsStep for each interval and split at power changes. Only these four types are supported. Private experimental code remains compiled.

A Current export contains these sources, checks and examples. Other selections of the shared verification script require the full repository. There, the unqualified command retains compatibility tests. Use the workspace guide for archives and research.
