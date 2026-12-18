# Fixed room test plan

One closed 4 × 2.5 × 3 m room starts at 20 °C. A single modulating floor convector warms it toward 24 °C. Use a 25 cm Cartesian air mesh. The exterior remains at 20 °C. Compare the 0.2 s run with a 0.1 s repeat at the same resolution. One measured run per step size after warm-up. Keep Godot rendering outside the integration timings.

* Require a delayed ceiling response above the source before the far ceiling warms by 0.25 K. Expect the top layer to warm before the bottom layer away from the source. Record volume fractions above 21 °C.
* Require **every** air cell within 0.5 K of the target, max minus min ≤ 0.9 K and absolute mean drift ≤ 0.002 K/s continuously for 2 s with positive power. Reset the hold on failure. No forced temperature assignments. Stop cooling when even the warmest air and liner are within 0.1 K of ambient. Fail on timeout at 6 simulated hours.
* Require closed faces, a stationary ambient control, a known energy pulse in an insulated room, finite temperatures, stable explicit transport weights and < 0.01 J absolute net energy error. Compare ceiling arrival, switch time, peak air temperature and cooldown duration. Flag switch or cooling changes above 5%, or peak changes above 0.5 K. This tests time discretization only.
* Record per-tick solver stage costs, statistics, process wall and CPU time, allocations and RAM. No performance target, core scaling claim or calibration against a physical room.
