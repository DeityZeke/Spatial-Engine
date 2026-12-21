# Sample a thermal field

Register a heater at a position and advance the field in seconds. Publish once, then use that view to read temperatures in °C at positions or averaged over a box.

```csharp
using SpatialLab;
using SpatialLab.Thermal;

var heat = new ThermalField(new ThermalGrid(new(-2, 0, 0), 2, 1, 1));
var left = new DomainPoint(-1.5, .5, .5);
var right = new DomainPoint(-.5, .5, .5);
heat.RegisterSource(7, left, 1000);
heat.Advance(1);
var warm = heat.Publish();
heat.RemoveSource(7);
heat.Advance(1);
var later = heat.Publish();
double[] readings = new double[2];
later.SamplePositions([left, right], readings);
if (warm.Sample(left) != 21 || readings[0] != 20.9 || readings[1] != 20.1 ||
    later.Average(later.Grid.Bounds) != 20.5 || later.Measure().CurrentJ != 1000)
    throw new InvalidOperationException();

var world = new OccupancyWorld(new DomainLattice(4,4,4,4));
var field = new ThermalField(later.Grid, world.Acquire(), new(1000,100), new(4000,50,22));
field.RegisterSource(1, left, 1000);
field.Advance(1);
var air = field.Publish();
world.StageCell(new(-2,0,0), true);
field.BindGeometry(world.Publish());
field.Publish();
var view = field.Acquire();
if (air.Sample(left) != 21 || view.Sample(left) != 22 || view.Average(view.Grid.Bounds) != 21 ||
    view.ExportedJ != 1000 || view.ImportedJ != 8000 || view.Measure().ResidualJ != 0)
    throw new InvalidOperationException();

var geometry = new ThermalGeometry();
var local = new RefinedThermalField(new ThermalGrid(new(-4,0,0),2,1,1,4),
    geometry.Acquire(), new(1000,100), new(4000,0,22));
var original = local.Acquire();
local.BindGeometry(geometry.Apply([new(new(-1,0,0),true)]));
local.Advance(1);
local.Publish();
var snapshot = local.Acquire();
if (snapshot.Sample(right) != 22 || original.Sample(right) != 20 ||
    snapshot.Average(snapshot.Grid.Bounds) != 20 + 2d/128 || snapshot.Measure().CurrentJ != 8000)
    throw new InvalidOperationException();

Console.WriteLine("PASS independent thermal reader | dense and locally refined | 8000 J stored");
```

The two 1 m cells start at 20 °C. The left cell receives 1,000 J during the first second. After removal, 100 J crosses the shared face in the second interval. Retaining the first view keeps its original reading.

Serialize writer calls. Duplicate registration fails. `MoveSource`, `SetPower` and `RemoveSource` require a registered ID and affect future input only. `Acquire()` returns the last published observation, even during private advances. Bounds include their minimum and exclude their maximum. Boxes must be nonempty and contained, with fractional overlap weighted by volume. Check `field.StableSeconds` after each geometry bind when choosing an interval. Split requests requiring more than 4,096 substeps. [Model and evidence](Sandbox.3A.md)

## Add occupancy

The second field maps known empty and occupied cells to two thermal materials. Arguments are volumetric heat capacity in J/(m³ K), conductivity in W/(m K) and optional incoming temperature in °C (default 20). Existing material starts at the initial field temperature. At placement, 1,000 J leaves with the warm air and 8,000 J enters with the block. The heater stays registered. The old view still uses the old capacity.

Call `BindGeometry(world.Acquire())` at the chosen reconciliation boundary. It sees final published differences only. Pass `new ThermalPartition(0)` as the second argument to insulate an interior plane at x = 0 in a grid spanning that coordinate. Keep supplying it on each bind while closed. An optional opening uses lower and upper Y, then lower and upper Z in metres. Omit the partition to transmit. Publish even for paused edits. The grid describes the homogeneous control. Use `view.CapacityAt(point)` for mapped readings.

Use 1 m isotropic occupancy. All cells in a 2 or 4 m thermal cube must agree. Mixed and unavailable coverage throw before mutation. [Geometry tests and interactive instructions](Sandbox.3B.md)

## Keep local detail

The third example uses a 4 m background aligned to multiples of four metres. The source of 1 m occupancy is a small Compact writer. Each mixed parent gets 64 leaves. The introduced insulating block retains 8,000 J. The mean over the 128 m³ box rises by 2/128 K. Reading a point or a volume works at either resolution.

Use `ThermalGeometry.Apply` for serialized groups of edits and pass its result to `BindGeometry`. Only a matching previous publication permits a local update. For other occupancy writers pass their acquired view directly. This classifies the whole directory on a changed publication. Missing coverage throws. Only the final observed differences cause physical transactions.

Pin a homogeneous block with `SetRefined(position,true)`. Releasing the pin permits merge when material is homogeneous and the temperature span is at most .01 K. Positive advances reconsider deferred blocks. Use `StableSeconds` on the writer for the current bound. Call `Publish` after edits to expose them to readers. Retained views reproduce their own topology. [Local detail experiment](Sandbox.3C.md)

Run `dotnet run --project examples/Spatial.Thermal.Sample -c Release` or use [independent binary verification](../scripts/Check-Thermal.ps1).

## Thermal advection lab

Build the viewer from the repository root. Choose **Advection** on the SpatialLab home screen or launch directly.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer -- --thermal --advection
```

1. Select **Uniform**, set **Initial** to 50 °C and advance **T2**. Compare the drift and divergence layers with **T3** at the same speed. Model and fixture buttons restart the state. The T3 projection can visibly pause on edits. T2 can create impossible temperatures.
2. In **Workshop**, choose T3, set 5 m/s toward −X, select a warm interior cell and press **Heat here**. Advance with the door shut, then open it. Reverse and try **Partial**. Click another air cell and use **Move here**, then **Remove 5 kW**. The lower right view advances the same controls with conduction alone. **Exterior** changes the reservoir now and the exterior initial state on reset. Door edits retain 3B replacement accounting.
3. Select a cell on the main horizontal slice to inspect instantaneous outward rates. Wind and tracers show the original sampled input, volume and air heat rates use the selected thermal faces. Divergence is net outward volume rate divided by cell volume. Blue means negative, orange positive. Temperature uses a fixed 20–50 °C ramp. Read the numbers beyond saturation. All scenes require known coverage. Unknown data rejects setup.
4. **Pulse** supports 1, 2 and 4 m in T0/T1. **Wall** uses insulated solids. **Seam** is a separate periodic 4 m to 1 m control with a shared 0.1 s step and at most 5 m/s. **Play** schedules one 0.1 s advance when due. **+ 0.1 s** steps manually. Pause before stepping to compare exact times.

[Eight replay captures and results](Sandbox.5A.md#laboratory-and-verification) · [Frozen plan](Sandbox.5A-plan.md). This experiment uses internal APIs. The public conduction example above is unchanged.

## Independent air and heat grids

Choose **Advection → Independent grids** on the home screen. After the viewer build above, launch directly with the following command.

```powershell
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer -- --thermal --advection --opening
```

Select **Play** or advance in 0.2 s increments. The first second heats a closed channel. The next step opens the 1 m aperture. At 5 s the next step reverses the two ports. At 9 s forcing stops and the opening closes. Use **Reset** to replay.

The top slice outlines 4 m and 1 m air volumes. Color exaggerates the small signed outward rate imbalance at each heat cell. The lower slice shows 1 m heat cells on a fixed 20–40 °C scale, including the probe just east of the opening. Its readout compares with the synchronized dense air control. The signed aperture rate is positive to the right. This closed-start demonstration differs from the open-start quantitative pulse. [Results and captures](Sandbox.5B.md#laboratory-and-verification)

## Predictive heater room

Choose **Advection → Heater room** or launch directly after building the viewer.

```powershell
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer -- --thermal --advection --room
```

Start in still air. Click **Turn on**, then **Play** or **+ 0.1 s**. Click the left slice to move the heater. Use **Raise Y** and **Lower Y** to inspect other heights. The ring appears at the heater's own slice. Click the wattage to cycle 100–1,600 W. Turn off or remove to watch the stored heat redistribute. Raise playback speed for retreat. The synthetic run stops at 360 s. Reset starts over.

The left map colors actual heat volumes. Teal fill at right means activity in the latest step. Gold outlines preview requests from current transfers. Mint, blue and pink outline new splits, held branches and merges. Counts include all slices. Strategy or wind buttons restart. The fixed halo covers the two benchmark placements and stays put if you move elsewhere. **Circuit** adds a prescribed loop. In **5B channel** the right view outlines air, arrows show signed in-plane transfers above the display threshold, and heat events move to the left map. The visible 8 m window belongs to a 32 m channel. Heat stops at the supplied 1 m face pitch. Wind builds once per channel reset.

[Results and captures](Sandbox.5C.md) · [Frozen protocol](Sandbox.5C-plan.md)

The internal RoomHeat experiments use one-metre occupancy and aligned 4 m roots. [Architecture Review.1D.1](Architecture-Review.1D.1.md) reads mixed roots through a bounded regional copy where supported. Lean keeps 64 point reads per mixed root. Classes counts classifications and Reads counts individual point reads only. A zero point count can include regional work. Unavailable coverage rejects replacement before material changes. Supply airflow tied to the accepted geometry publication after replacement.

### Inspect thermal connections

Use the bottom row of **Heater room**. **L0** rebuilds every contact. **L1** retains unaffected connections. **L2** also reuses eligible prediction and condensation decisions. **L3** creates an aligned halo only around current active heaters. Each selection resets the experiment. The original fixed, reactive and predictive buttons remain available. **Predictive** restores L0.

Select **L1**, then **Show contacts** and **Turn on**. Step to 1.3 s. In the right slice gray lines survived, mint lines appeared and pink lines disappeared. Gold dots mark tested prediction sites. On the left, blue outlines indicate held branches, mint marks splits and pink marks merges. Pending requests use gold outlines. Only links with both endpoints intersecting the slice are drawn. **Show activity** restores the air or activity overlay.

Kept, new and retired compare geometric identities before and after the call. Built counts actual connection construction, which includes unchanged identities under L0. Unchanged slots visited counts surviving slots scanned on local repairs. L0 visits all slots. Repair includes contact reconstruction and detach work. Total advance includes diagnostics inside the step. Use [Release measurements](Sandbox.5C-L.md) for costs. [Example](evidence/sandbox.5c-l/links.png)

### Inspect air-to-heat transfers

In the advection opening lab choose **Transfers** or start the built viewer directly.

```powershell
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 -- --thermal --advection --opening --transport
```

Choose **D0** for expanded faces, **D1** for direct rates with full fallback or **D2** for selective reconstruction. Switching restarts. Press **Play** or **+ 0.2 s**. A 3 kW heater starts upstream, the door opens at 1 s, the heater moves at 3 s, flow reverses at 5 s, the heater stops at 6 s and the door recloses at 9 s. Events take effect on the next step. **Back** restores the 5B opening controls.

At 3.2 s pause and click a mint arrow in the upper map. Compare its 16 m² support to an amber subdivided connection near the heater. The ring selects the nearest displayed face center. The panel shows air volume IDs, the meter address on side A, signed rate along the indicated normal and any parent tile's total area, rate, generated fine faces and distinct receiving heat volumes. An exterior sink has zero heat recipients. Standalone, fallback and internal faces have no parent ID and show their own footprint. Blue arrows show ordinary meter faces.

The lower map shows heat volumes and directed links. Pink and mint mark withdrawals and additions at the last observed change. Orange pairs transport in both directions. Both maps cut through Y = 0.5 m. Out-of-plane transfers and reservoir links can appear in totals without a visible heat wire. Counts cover the whole field. Air arrow length indicates spatial support. Flow speed is not encoded by length. Air reads count producer samples. Air + bind excludes staging the door edit. Diagnostic rendering and a second inspection read are outside the reported advance. [Results](Sandbox.5D.md) · [Example](evidence/sandbox.5d/D2-open.png)
